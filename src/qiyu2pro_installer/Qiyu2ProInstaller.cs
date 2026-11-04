// 奇遇2 Pro 一键装应用
// 编译（无需任何开发环境，用 Windows 自带的 .NET 编译器）：
//   csc /target:winexe /out:奇遇2Pro一键装应用.exe /resource:payload\adb.exe,adb.exe ^
//       /resource:payload\AdbWinApi.dll,AdbWinApi.dll /resource:payload\AdbWinUsbApi.dll,AdbWinUsbApi.dll ^
//       /resource:payload\sideloadhub.apk,sideloadhub.apk Qiyu2ProInstaller.cs
//
// 功能：
//   ① 一键解禁：写 7 个系统设置（非市场安装 / USB调试 / 关校验 / 关上传 / 开空气鼠标）
//   ② 自动把「侧载管家」装进头显 —— 之后脱离电脑也能装应用
//   ③ 拖拽或选择任意 APK → 一键安装

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Qiyu2ProInstaller
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        const string APP_TITLE = "奇遇2 Pro 一键装应用";
        static readonly string WorkDir =
            Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "tools");

        TextBox log;
        Label status;
        Button btnUnlock, btnInstall, btnPickApk;
        string adb;

        public MainForm()
        {
            Text = APP_TITLE;
            Size = new Size(760, 560);
            MinimumSize = new Size(680, 480);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            var head = new Label
            {
                Text = "奇遇2 Pro 一键装应用",
                Font = new Font("Microsoft YaHei UI", 18F, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 52,
                TextAlign = ContentAlignment.MiddleCenter
            };

            status = new Label
            {
                Text = "准备就绪。先点【① 一键解禁 + 装管家】",
                Font = new Font("Microsoft YaHei UI", 11F),
                ForeColor = Color.FromArgb(0, 90, 160),
                Dock = DockStyle.Top,
                Height = 34,
                TextAlign = ContentAlignment.MiddleCenter
            };

            var panel = new Panel { Dock = DockStyle.Top, Height = 116 };
            btnUnlock = MakeButton("① 一键解禁 + 装管家", 16, 8, 330, 44, Color.FromArgb(0, 120, 200));
            btnUnlock.Click += async (s, e) => await Task.Run(() => DoUnlock());
            panel.Controls.Add(btnUnlock);

            btnPickApk = MakeButton("② 选 APK 安装", 360, 8, 200, 44, Color.FromArgb(0, 140, 120));
            btnPickApk.Click += async (s, e) => await Task.Run(() => PickAndInstall());
            panel.Controls.Add(btnPickApk);

            btnInstall = MakeButton("③ 装进去的 APK 都在这里", 574, 8, 0, 44, Color.Gray);
            btnInstall.Visible = false;
            panel.Controls.Add(btnInstall);

            var hint = new Label
            {
                Text = "也可以直接把 APK 文件【拖进这个窗口】。装过管家之后，以后不接电脑也能在头显里装。",
                Font = new Font("Microsoft YaHei UI", 9F),
                ForeColor = Color.DimGray,
                Location = new Point(18, 66),
                Size = new Size(700, 40)
            };
            panel.Controls.Add(hint);

            log = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", 9.5F),
                BackColor = Color.FromArgb(250, 250, 252),
                ReadOnly = true
            };

            Controls.Add(log);
            Controls.Add(panel);
            Controls.Add(status);
            Controls.Add(head);

            DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += async (s, e) =>
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                    await Task.Run(() => InstallFiles(files));
            };

            Load += (s, e) =>
            {
                Log("== " + APP_TITLE + " ==");
                try
                {
                    ExtractTools();
                    Log("内置工具已就绪: " + WorkDir);
                    string v = RunAdb("version");
                    Log(v.Trim());
                    Log("点【① 一键解禁 + 装管家】开始。");
                }
                catch (Exception ex)
                {
                    Log("[错误] 释放内置工具失败: " + ex.Message);
                }
            };
        }

        Button MakeButton(string text, int x, int y, int w, int h, Color back)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w <= 0 ? 160 : w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = back,
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold)
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        // ---------- 释放内置的 adb 与管家 ----------
        void ExtractTools()
        {
            Directory.CreateDirectory(WorkDir);
            foreach (var name in new[] { "adb.exe", "AdbWinApi.dll", "AdbWinUsbApi.dll", "sideloadhub.apk" })
            {
                string target = Path.Combine(WorkDir, name);
                using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                {
                    if (src == null) { Log("[警告] 内置资源缺失: " + name); continue; }
                    if (File.Exists(target) && new FileInfo(target).Length == src.Length) continue;
                    using (var dst = File.Create(target)) src.CopyTo(dst);
                }
            }
            adb = Path.Combine(WorkDir, "adb.exe");
            if (!File.Exists(adb))
                throw new FileNotFoundException("找不到内置的 adb.exe");
        }

        // ---------- 执行 adb ----------
        string RunAdb(string args)
        {
            var psi = new ProcessStartInfo(adb, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                WorkingDirectory = WorkDir
            };
            using (var p = Process.Start(psi))
            {
                string o = p.StandardOutput.ReadToEnd();
                string er = p.StandardError.ReadToEnd();
                p.WaitForExit(120000);
                return (o + er).Trim();
            }
        }

        void Log(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), s); return; }
            log.AppendText(s + Environment.NewLine);
            log.SelectionStart = log.TextLength;
            log.ScrollToCaret();
        }

        void SetStatus(string s, Color c)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string, Color>(SetStatus), s, c); return; }
            status.Text = s;
            status.ForeColor = c;
        }

        bool DeviceReady()
        {
            string dev = RunAdb("devices");
            Log(dev);
            // 形如: 938862dc\tdevice
            foreach (var line in dev.Split('\n'))
            {
                string t = line.Trim();
                if (t.EndsWith("\tdevice") || t.EndsWith(" device"))
                    return true;
            }
            return false;
        }

        // ---------- ① 一键解禁 + 装管家 ----------
        void DoUnlock()
        {
            try
            {
                SetStatus("正在检测头显 ...", Color.FromArgb(0, 90, 160));
                Log("");
                Log("---- ① 一键解禁 ----");
                if (!DeviceReady())
                {
                    Log("[X] 没检测到头显。请：");
                    Log("    1) 用数据线连上电脑");
                    Log("    2) 头显里如果有「允许 USB 调试」的提示，点允许");
                    Log("    3) 再点一次本按钮");
                    SetStatus("未检测到头显", Color.Firebrick);
                    return;
                }
                Log("[ok] 头显已连接");

                string[] settings = {
                    "put global install_non_market_apps 1",
                    "put secure install_non_market_apps 1",
                    "put global adb_enabled 1",
                    "put global package_verifier_enable 0",
                    "put global verifier_verify_adb_installs 0",
                    "put global upload_apk_enable 0",
                    "put global vr_air_mouse_enable 1",
                    "put secure vr_air_mouse_enable 1",
                };
                foreach (var s in settings)
                {
                    RunAdb("shell settings " + s);
                    Log("   设置: " + s);
                }
                Log("[ok] 解禁完成（允许装非市场应用 / 关安装校验 / 开空气鼠标）");

                Log("");
                Log("---- ② 安装侧载管家 ----");
                string hub = Path.Combine(WorkDir, "sideloadhub.apk");
                if (File.Exists(hub))
                {
                    string r = RunAdb("install -r -d \"" + hub + "\"");
                    Log(r);
                    if (r.Contains("Success"))
                    {
                        Log("[ok] 侧载管家已装进头显 —— 以后不接电脑也能装应用");
                        SetStatus("解禁完成，管家已装好。现在可以拖 APK 进来安装", Color.SeaGreen);
                    }
                    else
                    {
                        Log("[!] 管家没能直接安装成功（不影响下面的步骤）");
                        SetStatus("已解禁。管家请用【②】方式再试一次", Color.DarkOrange);
                    }
                }
                else Log("[!] 没有内置管家 APK");

                Log("");
                Log("下一步：把任意 APK 拖进本窗口，或点【② 选 APK 安装】");
            }
            catch (Exception ex)
            {
                Log("[错误] " + ex.Message);
                SetStatus("出错了，看下面日志", Color.Firebrick);
            }
        }

        void PickAndInstall()
        {
            using (var d = new OpenFileDialog())
            {
                d.Filter = "安卓应用 (*.apk)|*.apk|所有文件 (*.*)|*.*";
                d.Multiselect = true;
                d.Title = "选择要装进头显的 APK（可多选）";
                if (d.ShowDialog() == DialogResult.OK)
                    InstallFiles(d.FileNames);
            }
        }

        // ---------- ③ 安装任意 APK ----------
        void InstallFiles(string[] files)
        {
            var apks = new List<string>();
            foreach (var f in files)
                if (f.ToLower().EndsWith(".apk")) apks.Add(f);
            if (apks.Count == 0) { Log("[X] 没有选中 .apk 文件"); return; }

            try
            {
                Log("");
                Log("---- ③ 安装 APK ----");
                if (!DeviceReady())
                {
                    Log("[X] 没检测到头显，请插好数据线后重试");
                    SetStatus("未检测到头显", Color.Firebrick);
                    return;
                }

                int ok = 0;
                foreach (var apk in apks)
                {
                    string name = Path.GetFileName(apk);
                    SetStatus("正在安装 " + name + " ...", Color.FromArgb(0, 90, 160));
                    Log(">> " + name);

                    // 先推到设备（这样即使直接安装被拦，头显里的管家也能装）
                    RunAdb("push \"" + apk + "\" /sdcard/Download/apk/");
                    Log("   已放入头显 Download/apk/");

                    string r = RunAdb("install -r -d \"" + apk + "\"");
                    Log("   " + r.Replace("\n", "\n   "));
                    if (r.Contains("Success"))
                    {
                        ok++;
                        Log("   [成功] " + name);
                    }
                    else
                    {
                        Log("   [未成功] 戴上头显，打开「侧载管家」点一下 " + name + " 即可");
                    }
                }
                SetStatus(string.Format("完成：{0}/{1} 个直接安装成功", ok, apks.Count),
                          ok > 0 ? Color.SeaGreen : Color.DarkOrange);
            }
            catch (Exception ex)
            {
                Log("[错误] " + ex.Message);
                SetStatus("出错了，看下面日志", Color.Firebrick);
            }
        }
    }
}
