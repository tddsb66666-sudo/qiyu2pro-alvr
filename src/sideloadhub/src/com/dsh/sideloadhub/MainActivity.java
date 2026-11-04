package com.dsh.sideloadhub;

import android.Manifest;
import android.app.Activity;
import android.content.Context;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.content.pm.ResolveInfo;
import android.graphics.Color;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.os.Environment;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.AdapterView;
import android.widget.BaseAdapter;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.ListView;
import android.widget.TextView;
import android.widget.Toast;

import java.io.File;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Comparator;
import java.util.List;

/**
 * 奇遇2 Pro 侧载管家 / Sideload Hub
 *
 * 解决两件事：
 *  1) 侧载进来的 2D 程序在 Unity 桌面（com.iqiyi.KiwiPlayer）里没有入口
 *     -> 本应用列出所有带 LAUNCHER 的应用，点一下直接拉起。
 *  2) 系统自带"文件管理"只索引媒体文件，/sdcard 上的 .apk 根本不显示
 *     -> 本应用递归扫描存储，列出所有 .apk，点一下调起安装器。
 */
public class MainActivity extends Activity {

    private static final int REQ_STORAGE = 1001;
    private static final String DANG_BEI = "com.dangbeimarket";
    private static final String DANG_BEI_APK_MGR = "com.dangbeimarket.ui.apkmanager.ApkManagerActivity";

    private ListView list;
    private TextView status;
    private RowAdapter adapter;

    private final ArrayList<String> labels = new ArrayList<String>();
    private final ArrayList<String> subLabels = new ArrayList<String>();
    private final ArrayList<Object> targets = new ArrayList<Object>();
    private String mode = "apk";

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        LinearLayout root = new LinearLayout(this);
        root.setOrientation(LinearLayout.VERTICAL);
        root.setBackgroundColor(Color.rgb(14, 16, 22));
        int p = dp(16);
        root.setPadding(p, p, p, p);

        TextView title = new TextView(this);
        title.setText("奇遇2 Pro · 侧载管家");
        title.setTextColor(Color.WHITE);
        title.setTextSize(26);
        root.addView(title);

        status = new TextView(this);
        status.setTextColor(Color.rgb(120, 200, 255));
        status.setTextSize(16);
        status.setPadding(0, dp(4), 0, dp(10));
        status.setText("准备就绪。方向键移动，OK 键确认。");
        root.addView(status);

        LinearLayout row1 = new LinearLayout(this);
        row1.setOrientation(LinearLayout.HORIZONTAL);
        row1.addView(mkButton("① 扫描 APK 并安装", new View.OnClickListener() {
            public void onClick(View v) {
                scanApks();
            }
        }), lp());
        row1.addView(mkButton("② 已安装应用", new View.OnClickListener() {
            public void onClick(View v) {
                listApps();
            }
        }), lp());
        root.addView(row1);

        LinearLayout row2 = new LinearLayout(this);
        row2.setOrientation(LinearLayout.HORIZONTAL);
        row2.addView(mkButton("③ 当贝市场", new View.OnClickListener() {
            public void onClick(View v) {
                startPkg(DANG_BEI, null);
            }
        }), lp());
        row2.addView(mkButton("④ 安装包管理", new View.OnClickListener() {
            public void onClick(View v) {
                startPkg(DANG_BEI, DANG_BEI_APK_MGR);
            }
        }), lp());
        root.addView(row2);

        list = new ListView(this);
        list.setBackgroundColor(Color.rgb(24, 28, 38));
        list.setDividerHeight(1);
        list.setAdapter(adapter = new RowAdapter(this, labels, subLabels));
        list.setOnItemClickListener(new AdapterView.OnItemClickListener() {
            public void onItemClick(AdapterView<?> parent, View view, int position, long id) {
                onRow(position);
            }
        });
        LinearLayout.LayoutParams llp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, 0, 1f);
        root.addView(list, llp);

        setContentView(root);

        requestStorageIfNeeded();

        Intent it = getIntent();
        if (it != null && it.getData() != null && Intent.ACTION_VIEW.equals(it.getAction())) {
            File f = new File(it.getData().getPath());
            if (f.exists()) {
                installApk(f);
                return;
            }
        }
        scanApks();
    }

    // ------------------------------------------------------------------
    // 列表
    // ------------------------------------------------------------------

    private void onRow(int position) {
        if (position < 0 || position >= targets.size()) {
            return;
        }
        Object t = targets.get(position);
        if (t instanceof File) {
            installApk((File) t);
        } else if (t instanceof String) {
            String s = (String) t;
            if (s.startsWith("pkg:")) {
                startPkg(s.substring(4), null);
            }
        }
    }

    private void clearRows() {
        labels.clear();
        subLabels.clear();
        targets.clear();
    }

    private void refresh() {
        adapter.notifyDataSetChanged();
    }

    // ------------------------------------------------------------------
    // ① 扫描本地 APK
    // ------------------------------------------------------------------

    private void scanApks() {
        mode = "apk";
        clearRows();
        ArrayList<File> found = new ArrayList<File>();
        ArrayList<File> roots = new ArrayList<File>();

        File sd = Environment.getExternalStorageDirectory();
        if (sd != null && sd.isDirectory()) {
            roots.add(sd);
        }
        File storage = new File("/storage");
        File[] vols = storage.listFiles();
        if (vols != null) {
            for (int i = 0; i < vols.length; i++) {
                String n = vols[i].getName();
                if ("emulated".equals(n) || "self".equals(n)) {
                    continue;
                }
                if (vols[i].isDirectory()) {
                    roots.add(vols[i]);
                }
            }
        }

        for (int i = 0; i < roots.size(); i++) {
            walk(roots.get(i), 0, found);
        }

        Collections.sort(found, new Comparator<File>() {
            public int compare(File a, File b) {
                return Long.valueOf(b.lastModified()).compareTo(Long.valueOf(a.lastModified()));
            }
        });

        for (int i = 0; i < found.size(); i++) {
            File f = found.get(i);
            labels.add(f.getName());
            subLabels.add(f.getParent() + "   " + mb(f.length()));
            targets.add(f);
        }

        if (found.isEmpty()) {
            labels.add("(没扫到 .apk)");
            subLabels.add("把 apk 放进 /sdcard/Download/apk/ 或用 adb push 推一个再点①");
            targets.add("none");
        } else {
            status.setText("找到 " + found.size() + " 个 APK —— 点一条即可安装。");
        }
        refresh();
    }

    private void walk(File dir, int depth, ArrayList<File> out) {
        if (depth > 6 || out.size() > 400) {
            return;
        }
        File[] fs = dir.listFiles();
        if (fs == null) {
            return;
        }
        for (int i = 0; i < fs.length; i++) {
            File f = fs[i];
            if (f.isDirectory()) {
                String n = f.getName();
                if ("Android".equals(n) || ".thumbnails".equals(n) || "LOST.DIR".equals(n)) {
                    continue;
                }
                walk(f, depth + 1, out);
            } else if (f.getName().toLowerCase().endsWith(".apk")) {
                out.add(f);
            }
        }
    }

    private static String mb(long bytes) {
        if (bytes >= 1024L * 1024L) {
            return (bytes / 1024L / 1024L) + " MB";
        }
        return (bytes / 1024L) + " KB";
    }

    // ------------------------------------------------------------------
    // ② 已安装应用
    // ------------------------------------------------------------------

    private void listApps() {
        mode = "app";
        clearRows();

        final PackageManager pm = getPackageManager();
        Intent main = new Intent(Intent.ACTION_MAIN, null);
        main.addCategory(Intent.CATEGORY_LAUNCHER);
        List<ResolveInfo> ris = pm.queryIntentActivities(main, 0);

        Collections.sort(ris, new Comparator<ResolveInfo>() {
            public int compare(ResolveInfo a, ResolveInfo b) {
                return a.loadLabel(pm).toString().compareToIgnoreCase(b.loadLabel(pm).toString());
            }
        });

        for (int i = 0; i < ris.size(); i++) {
            ResolveInfo ri = ris.get(i);
            String pkg = ri.activityInfo.packageName;
            String label = ri.loadLabel(pm).toString();
            boolean third = (ri.activityInfo.applicationInfo.flags
                    & android.content.pm.ApplicationInfo.FLAG_SYSTEM) == 0;
            labels.add((third ? "[侧载] " : "[系统] ") + label);
            subLabels.add(pkg);
            targets.add("pkg:" + pkg);
        }

        if (ris.isEmpty()) {
            labels.add("(没有可启动的应用)");
            subLabels.add("");
            targets.add("none");
        } else {
            status.setText("共 " + ris.size() + " 个可启动应用 —— 点一条直接打开。");
        }
        refresh();
    }

    // ------------------------------------------------------------------
    // 动作
    // ------------------------------------------------------------------

    private void startPkg(String pkg, String activity) {
        try {
            Intent i;
            if (activity != null) {
                i = new Intent(Intent.ACTION_MAIN);
                i.setComponent(new android.content.ComponentName(pkg, activity));
            } else {
                i = getPackageManager().getLaunchIntentForPackage(pkg);
                if (i == null) {
                    i = new Intent(Intent.ACTION_MAIN);
                    i.setPackage(pkg);
                }
            }
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            startActivity(i);
            toast("已启动 " + pkg);
        } catch (Exception e) {
            toast("启动失败：" + pkg + " / " + e.getMessage());
        }
    }

    private void installApk(File f) {
        if (!f.exists()) {
            toast("文件不存在：" + f.getAbsolutePath());
            return;
        }
        try {
            Intent i = new Intent(Intent.ACTION_INSTALL_PACKAGE);
            i.setData(Uri.fromFile(f));
            i.putExtra(Intent.EXTRA_NOT_UNKNOWN_SOURCE, true);
            i.putExtra(Intent.EXTRA_INSTALLER_PACKAGE_NAME, getPackageName());
            i.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            i.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            startActivity(i);
            status.setText("已调起安装器：" + f.getName());
        } catch (Exception e) {
            try {
                Intent i2 = new Intent(Intent.ACTION_VIEW);
                i2.setDataAndType(Uri.fromFile(f), "application/vnd.android.package-archive");
                i2.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
                startActivity(i2);
                status.setText("已调起安装器(VIEW)：" + f.getName());
            } catch (Exception e2) {
                toast("调不起安装器：" + e2.getMessage());
            }
        }
    }

    private void requestStorageIfNeeded() {
        if (Build.VERSION.SDK_INT >= 23) {
            if (checkSelfPermission(Manifest.permission.READ_EXTERNAL_STORAGE)
                    != PackageManager.PERMISSION_GRANTED) {
                requestPermissions(new String[]{Manifest.permission.READ_EXTERNAL_STORAGE}, REQ_STORAGE);
            }
        }
    }

    @Override
    public void onRequestPermissionsResult(int code, String[] perms, int[] grant) {
        super.onRequestPermissionsResult(code, perms, grant);
        if (code == REQ_STORAGE) {
            scanApks();
        }
    }

    // ------------------------------------------------------------------
    // UI 小工具
    // ------------------------------------------------------------------

    private Button mkButton(String text, View.OnClickListener l) {
        Button b = new Button(this);
        b.setText(text);
        b.setTextSize(18);
        b.setAllCaps(false);
        b.setOnClickListener(l);
        b.setFocusable(true);
        return b;
    }

    private LinearLayout.LayoutParams lp() {
        LinearLayout.LayoutParams p = new LinearLayout.LayoutParams(0,
                ViewGroup.LayoutParams.WRAP_CONTENT, 1f);
        p.setMargins(dp(4), dp(4), dp(4), dp(4));
        return p;
    }

    private int dp(int v) {
        return (int) (v * getResources().getDisplayMetrics().density + 0.5f);
    }

    private void toast(String s) {
        Toast.makeText(this, s, Toast.LENGTH_SHORT).show();
        if (status != null) {
            status.setText(s);
        }
    }

    private class RowAdapter extends BaseAdapter {
        private final Context ctx;
        private final ArrayList<String> a;
        private final ArrayList<String> b;

        RowAdapter(Context c, ArrayList<String> a, ArrayList<String> b) {
            this.ctx = c;
            this.a = a;
            this.b = b;
        }

        public int getCount() {
            return a.size();
        }

        public Object getItem(int position) {
            return a.get(position);
        }

        public long getItemId(int position) {
            return position;
        }

        public View getView(int position, View convertView, ViewGroup parent) {
            LinearLayout box;
            TextView t1;
            TextView t2;
            if (convertView instanceof LinearLayout && convertView.getTag() != null) {
                box = (LinearLayout) convertView;
                Object[] tag = (Object[]) box.getTag();
                t1 = (TextView) tag[0];
                t2 = (TextView) tag[1];
            } else {
                box = new LinearLayout(ctx);
                box.setOrientation(LinearLayout.VERTICAL);
                box.setPadding(dp(12), dp(10), dp(12), dp(10));
                t1 = new TextView(ctx);
                t1.setTextColor(Color.WHITE);
                t1.setTextSize(19);
                t2 = new TextView(ctx);
                t2.setTextColor(Color.rgb(150, 160, 175));
                t2.setTextSize(13);
                box.addView(t1);
                box.addView(t2);
                box.setTag(new Object[]{t1, t2});
            }
            t1.setText(position < a.size() ? a.get(position) : "");
            t2.setText(position < b.size() ? b.get(position) : "");
            box.setBackgroundColor(position == selectedIndex()
                    ? Color.rgb(40, 70, 110) : Color.TRANSPARENT);
            box.setGravity(Gravity.CENTER_VERTICAL);
            return box;
        }

        private int selectedIndex() {
            return list == null ? -1 : list.getSelectedItemPosition();
        }
    }
}
