// 奇遇侧载助手 (Qiyu Sideload Helper)
// 通过 USB 把任意 APK 侧载安装到头显。
//
// 编译（用 Windows 自带 .NET 编译器，无需任何开发环境）：
//   csc /target:winexe /out:奇遇侧载助手.exe ^
//       /resource:payload\adb.exe,adb.exe ^
//       /resource:payload\AdbWinApi.dll,AdbWinApi.dll ^
//       /resource:payload\AdbWinUsbApi.dll,AdbWinUsbApi.dll ^
//       QiyuSideload.cs
//
// 功能：
//   · 自动检测头显（USB）
//   · 拖拽 / 多选 APK → 一键侧载安装
//   · 同时把 APK 放进头显 Download\apk —— 头显里的「侧载管家」也能装
//   · 列出头显已装应用，可一键卸载
//   · 整文件夹批量安装

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace QiyuSideload
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SideloadForm());
        }
    }

    public class SideloadForm : Form
    {
        static readonly string WorkDir =
            Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "tools");

        string adb;
        TextBox log;
        Label status, deviceLabel;
        ListBox appList;
        TabControl tabs;
        List<string> appPackages = new List<string>();
        Timer devTimer;

        public SideloadForm()
        {
            Text = "奇遇侧载助手 — USB 侧载装任意 APK";
            Size = new Size(900, 640);
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            // ---- 顶部 ----
            var head = new Label
            {
                Text = "奇遇侧载助手",
                Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold),
                Dock = DockStyle.Top, Height = 44,
                TextAlign = ContentAlignment.MiddleCenter
            };
            deviceLabel = new Label
            {
                Text = "正在检测设备 ...",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                ForeColor = Color.DimGray,
                Dock = DockStyle.Top, Height = 28,
                TextAlign = ContentAlignment.MiddleCenter
            };

            // ---- 按钮行 ----
            var bar = new Panel { Dock = DockStyle.Top, Height = 104 };
            bar.Controls.Add(MakeButton("选 APK 安装", 14, 8, 150, Color.FromArgb(0, 120, 200), (s, e) => PickApks()));
            bar.Controls.Add(MakeButton("选文件夹批量装", 172, 8, 170, Color.FromArgb(0, 140, 120), (s, e) => PickFolder()));
            bar.Controls.Add(MakeButton("重新检测设备", 350, 8, 150, Color.FromArgb(120, 120, 130), (s, e) => Detect(true)));
            bar.Controls.Add(MakeButton("把头显里的 APK 拉回来", 508, 8, 210, Color.FromArgb(120, 120, 130), (s, e) => PullApks()));
            bar.Controls.Add(MakeButton("🚑 救黑屏（强制停止 + 回主页）", 14, 54, 330, Color.FromArgb(200, 60, 60), (s, e) => Rescue()));
            var rescHint = new Label
            {
                Text = "头显黑屏 / 卡住时点左边这个：会杀掉在 VR 模式里等流的应用，并拉回系统主页",
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = Color.DimGray,
                Location = new Point(354, 58),
                Size = new Size(520, 40)
            };
            bar.Controls.Add(rescHint);

            var drop = new Label
            {
                Text = "把 APK 文件（或整个文件夹）拖到这里，或点上面的按钮",
                Font = new Font("Microsoft YaHei UI", 10F),
                ForeColor = Color.FromArgb(80, 80, 90),
                Dock = DockStyle.Top, Height = 30,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(238, 244, 250)
            };

            status = new Label
            {
                Text = "就绪",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 90, 160),
                Dock = DockStyle.Bottom, Height = 30,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0)
            };

            // ---- 主体：日志 + 已装应用 ----
            tabs = new TabControl { Dock = DockStyle.Fill };

            var tpLog = new TabPage("安装日志");
            log = new TextBox
            {
                Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill,
                Font = new Font("Consolas", 9.5F), ReadOnly = true,
                BackColor = Color.FromArgb(252, 252, 254)
            };
            tpLog.Controls.Add(log);

            var tpApps = new TabPage("头显已装应用");
            var ap = new Panel { Dock = DockStyle.Fill };
            appList = new ListBox { Dock = DockStyle.Fill, Font = new Font("Microsoft YaHei UI", 10F), IntegralHeight = false };
            var apBar = new Panel { Dock = DockStyle.Bottom, Height = 50 };
            apBar.Controls.Add(MakeButton("刷新列表", 10, 8, 120, Color.FromArgb(120, 120, 130), (s, e) => LoadApps()));
            apBar.Controls.Add(MakeButton("卸载选中", 140, 8, 120, Color.FromArgb(190, 70, 70), (s, e) => UninstallSelected()));
            apBar.Controls.Add(MakeButton("启动选中", 270, 8, 120, Color.FromArgb(0, 140, 120), (s, e) => LaunchSelected()));
            ap.Controls.Add(appList);
            ap.Controls.Add(apBar);
            tpApps.Controls.Add(ap);

            tabs.TabPages.Add(tpLog);
            tabs.TabPages.Add(tpApps);

            Controls.Add(tabs);
            Controls.Add(status);
            Controls.Add(drop);
            Controls.Add(bar);
            Controls.Add(deviceLabel);
            Controls.Add(head);

            DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += async (s, e) =>
            {
                var paths = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (paths != null && paths.Length > 0)
                    await Task.Run(() => InstallPaths(paths));
            };

            Load += (s, e) =>
            {
                try { ExtractTools(); }
                catch (Exception ex) { Log("[错误] 释放内置 adb 失败: " + ex.Message); return; }
                Log("== 奇遇侧载助手 ==");
                Log("内置 adb 就绪: " + adb);
                Detect(true);
                devTimer = new Timer { Interval = 4000 };
                devTimer.Tick += (a, b) => { if (deviceLabel.Text.Contains("未检测")) Detect(false); };
                devTimer.Start();
            };
        }

        Button MakeButton(string text, int x, int y, int w, Color c, EventHandler h)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, y), Size = new Size(w, 40),
                FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold)
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += h;
            return b;
        }

        // ================= adb =================
        void ExtractTools()
        {
            Directory.CreateDirectory(WorkDir);
            foreach (var name in new[] { "adb.exe", "AdbWinApi.dll", "AdbWinUsbApi.dll" })
            {
                string target = Path.Combine(WorkDir, name);
                using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (src == null) continue;
                    if (File.Exists(target) && new FileInfo(target).Length == src.Length) continue;
                    using (var dst = File.Create(target)) src.CopyTo(dst);
                }
            }
            adb = Path.Combine(WorkDir, "adb.exe");
            if (!File.Exists(adb)) throw new FileNotFoundException("缺少内置 adb.exe");
        }

        string Adb(string args)
        {
            try
            {
                var psi = new ProcessStartInfo(adb, args)
                {
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    UseShellExecute = false, CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
                    WorkingDirectory = WorkDir
                };
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    string er = p.StandardError.ReadToEnd();
                    p.WaitForExit(180000);
                    return (o + er).Trim();
                }
            }
            catch (Exception ex) { return "[adb 异常] " + ex.Message; }
        }

        bool Detect(bool verbose)
        {
            string dev = Adb("devices");
            string serial = null;
            foreach (var line in dev.Split('\n'))
            {
                string t = line.Trim();
                if (t.Length > 0 && t.Contains("\tdevice"))
                {
                    serial = t.Split('\t')[0];
                    break;
                }
            }
            if (serial != null)
            {
                SetDevice("已连接: " + serial + "  ✓", Color.SeaGreen);
                if (verbose) { Log("检测到设备: " + serial); LoadApps(); }
                return true;
            }
            SetDevice("未检测到头显 —— 请插好数据线，并在头显里允许 USB 调试", Color.Firebrick);
            if (verbose)
            {
                Log("未检测到设备。adb devices 输出:");
                Log(dev);
                Log("排查: 1) 换一根能传数据的线  2) 头显里弹出「允许 USB 调试」时点允许  3) 头显不要锁屏");
            }
            return false;
        }

        void SetDevice(string s, Color c)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string, Color>(SetDevice), s, c); return; }
            deviceLabel.Text = s;
            deviceLabel.ForeColor = c;
        }

        void SetStatus(string s, Color c)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string, Color>(SetStatus), s, c); return; }
            status.Text = s;
            status.ForeColor = c;
        }

        void Log(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), s); return; }
            log.AppendText(s + Environment.NewLine);
            log.SelectionStart = log.TextLength;
            log.ScrollToCaret();
        }

        // ================= 安装 =================
        void PickApks()
        {
            using (var d = new OpenFileDialog())
            {
                d.Filter = "安卓应用 (*.apk)|*.apk|所有文件 (*.*)|*.*";
                d.Multiselect = true;
                d.Title = "选择要侧载到头显的 APK（可多选）";
                if (d.ShowDialog() == DialogResult.OK)
                    Task.Run(() => InstallPaths(d.FileNames));
            }
        }

        void PickFolder()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "选择包含 APK 的文件夹（会递归找所有 .apk）";
                if (d.ShowDialog() == DialogResult.OK)
                    Task.Run(() => InstallPaths(new[] { d.SelectedPath }));
            }
        }

        void InstallPaths(string[] paths)
        {
            var apks = new List<string>();
            foreach (var p in paths)
            {
                try
                {
                    if (Directory.Exists(p))
                        apks.AddRange(Directory.GetFiles(p, "*.apk", SearchOption.AllDirectories));
                    else if (File.Exists(p) && p.ToLower().EndsWith(".apk"))
                        apks.Add(p);
                }
                catch { }
            }
            if (apks.Count == 0) { Log("[X] 没有找到 .apk 文件"); return; }
            InstallApks(apks);
        }

        void InstallApks(List<string> apks)
        {
            Log("");
            Log("======== 侧载安装 " + apks.Count + " 个 APK ========");
            if (!Detect(false)) { Log("[X] 没有设备，安装取消"); return; }

            int ok = 0, pushed = 0;
            for (int i = 0; i < apks.Count; i++)
            {
                string name = Path.GetFileName(apks[i]);
                SetStatus(string.Format("({0}/{1}) 正在安装 {2} ...", i + 1, apks.Count, name), Color.FromArgb(0, 90, 160));
                Log(">> " + name + "   (" + new FileInfo(apks[i]).Length / 1024 / 1024 + " MB)");

                // 1) 先推给设备（保证即使直接安装被拦，头显里的管家也能装）
                string pr = Adb("push \"" + apks[i] + "\" /sdcard/Download/apk/");
                if (pr.Contains("1 file pushed") || pr.Contains("file pushed"))
                {
                    pushed++;
                    Log("   已放入头显 Download/apk/");
                }

                // 2) 直接安装
                string r = Adb("install -r -d \"" + apks[i] + "\"");
                string rl = r.Replace("\r", "");
                foreach (var l in rl.Split('\n'))
                    if (l.Trim().Length > 0) Log("   " + l.Trim());

                if (r.Contains("Success"))
                {
                    ok++;
                    Log("   ✓ 安装成功");
                }
                else if (r.Contains("INSTALL_FAILED_UPDATE_INCOMPATIBLE"))
                {
                    Log("   ! 签名不一致（这个包已用别的签名装过）。要先卸载：");
                    string pkg = Adb("shell pm list packages -3");
                    Log("      在「头显已装应用」页找到同名应用，点【卸载选中】再回来装");
                }
                else if (r.Contains("INSTALL_FAILED_ALREADY_EXISTS"))
                {
                    Log("   ! 已存在同包名应用，先卸载再装");
                }
                else
                {
                    Log("   - 直接安装未成功，文件已放进头显。戴上头显打开「侧载管家」点一下即可");
                }
            }
            SetStatus(string.Format("完成: 直接安装 {0}/{1} 个, 已推送 {2} 个到头显 Download/apk/",
                                    ok, apks.Count, pushed),
                      ok > 0 ? Color.SeaGreen : Color.DarkOrange);
            Log("======== 结束 ========");
            if (ok > 0) LoadApps();
        }

        // ================= 应用列表 =================
        void LoadApps()
        {
            string outp = Adb("shell pm list packages -3");
            var list = new List<string>();
            foreach (var l in outp.Replace("\r", "").Split('\n'))
            {
                string t = l.Trim();
                if (t.StartsWith("package:")) list.Add(t.Substring(8));
            }
            list.Sort();
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => {
                    appList.Items.Clear();
                    appPackages = list;
                    foreach (var p in list) appList.Items.Add(p);
                    Log("头显第三方应用: " + list.Count + " 个");
                }));
            }
        }

        void UninstallSelected()
        {
            int i = appList.SelectedIndex;
            if (i < 0 || i >= appPackages.Count) { Log("[X] 先在上面选中一个应用"); return; }
            string pkg = appPackages[i];
            if (MessageBox.Show("确定要从头显卸载 " + pkg + " 吗？", "确认",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            Task.Run(() =>
            {
                Log("卸载 " + pkg);
                Log(Adb("uninstall " + pkg));
                LoadApps();
            });
        }

        void LaunchSelected()
        {
            int i = appList.SelectedIndex;
            if (i < 0 || i >= appPackages.Count) { Log("[X] 先在上面选中一个应用，再点【启动选中】"); return; }
            string pkg = appPackages[i];
            Task.Run(() =>
            {
                Log("---- 启动 " + pkg + " ----");
                string a = Adb("shell cmd package resolve-activity --brief " + pkg);
                string comp = null;
                foreach (var line in a.Replace("\r", "").Split('\n'))
                {
                    string t = line.Trim();
                    if (t.Length == 0 || t.Contains("priority=") || t.Contains(" ")) continue;
                    if (t.Contains("/")) { comp = t; break; }
                }
                if (comp == null) { Log("[X] 找不到可启动的入口（这个应用可能没有界面）"); return; }
                // 补全形如 com.xx/.MainActivity
                if (comp.Contains("/."))
                    comp = comp.Replace("/.", "/" + pkg + ".");
                string r = Adb("shell am start -n " + comp);
                Log("   " + comp);
                foreach (var l in r.Replace("\r", "").Split('\n'))
                    if (l.Trim().Length > 0) Log("   " + l.Trim());
                Log("   （戴上头显就能看到它被调起来了）");
            });
        }

        // ================= 从设备拉 APK =================
        void PullApks()
        {
            Task.Run(() =>
            {
                Log("");
                Log("---- 把头显 Download/apk 里的文件拉回来 ----");
                string outDir = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "头显取回");
                Directory.CreateDirectory(outDir);
                string r = Adb("pull /sdcard/Download/apk/ \"" + outDir + "\"");
                Log(r);
                Log("保存位置: " + outDir);
            });
        }

        // ================= 救黑屏 =================
        // 头显黑屏最常见的原因：某个 VR 串流应用进了 VR 模式，在等电脑推流，
        // 没有流就只显示黑色，而且它会一直霸占显示。这里把它强制停掉并拉回主页。
        void Rescue()
        {
            Task.Run(() =>
            {
                Log("");
                Log("======== 救黑屏 ========");
                if (!Detect(false)) { Log("[X] 没检测到头显，请插好数据线"); return; }

                // 已知会进 VR 模式、没流就黑屏的应用
                string[] vrApps = {
                    "alvr.client.quest",   // 本机编译的 ALVR 客户端
                    "pjhp.atfjdd.iaaqts",  // 奇遇VR串流 P宝版
                    "com.dsh.sideloadhub", // 侧载管家（2D 面板，一般不需要杀，保险起见）
                };
                foreach (var p in vrApps)
                {
                    Adb("shell am force-stop " + p);
                    Log("   已强制停止: " + p);
                }

                // 先唤醒，再回主页，最后显式拉起系统主页
                Adb("shell input keyevent KEYCODE_WAKEUP");
                Log("   已唤醒屏幕");
                System.Threading.Thread.Sleep(600);
                Adb("shell input keyevent KEYCODE_HOME");
                Log("   已发送【回主页】");
                System.Threading.Thread.Sleep(600);
                string r = Adb("shell am start -n com.iqiyi.KiwiPlayer/com.iqiyi.launcher.kiwiplayer.KiwiAndroidActivity");
                foreach (var l in r.Replace("\r", "").Split('\n'))
                    if (l.Trim().Length > 0) Log("   " + l.Trim());

                Log("");
                Log("   戴上头显看看。如果还是黑的，按顺序试：");
                Log("     1) 把头显拿开再戴上（触发贴近传感器）");
                Log("     2) 拔掉数据线再插上");
                Log("     3) 长按头显电源键 10 秒重启");
                SetStatus("已执行救黑屏：停掉 VR 应用 + 回主页", Color.SeaGreen);
            });
        }
    }
}
