using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdbTool
{
    internal static class Tools
    {
        public static readonly string BaseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        public static readonly bool Is64 = IntPtr.Size == 8;

        public static string ToolsDir
        {
            get { return Path.Combine(BaseDir, Is64 ? @"tools\x64" : @"tools\x32"); }
        }

        public static string AdbPath { get { return Resolve("adb.exe"); } }
        public static string ScrcpyPath { get { return Resolve("scrcpy.exe"); } }

        private static string Resolve(string name)
        {
            string p = Path.Combine(ToolsDir, name);
            if (File.Exists(p)) return p;
            try
            {
                string path = Environment.GetEnvironmentVariable("PATH") ?? "";
                foreach (string d in path.Split(';'))
                {
                    try
                    {
                        string q = Path.Combine(d.Trim(), name);
                        if (File.Exists(q)) return q;
                    }
                    catch { }
                }
            }
            catch { }
            return p;
        }

        /// <summary>Quote one argument for a Windows command line (ProcessStartInfo.Arguments).</summary>
        public static string Q(string s)
        {
            if (s == null) s = "";
            return "\"" + s.Replace("\"", "\\\"") + "\"";
        }

        public static bool ToolsReady(out string msg)
        {
            if (!File.Exists(AdbPath))
            {
                msg = "未找到 adb.exe，请确认 tools\\x64 目录完整（" + ToolsDir + "）";
                return false;
            }
            msg = "";
            return true;
        }

        /// <summary>Run a console program hidden and return combined stdout+stderr text.</summary>
        public static string Run(string exe, string args, int timeoutMs)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.Arguments = args;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                psi.StandardErrorEncoding = Encoding.UTF8;
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.Start();
                    Task<string> to = p.StandardOutput.ReadToEndAsync();
                    Task<string> te = p.StandardError.ReadToEndAsync();
                    if (!p.WaitForExit(timeoutMs))
                    {
                        try { p.Kill(); } catch { }
                        return "（命令执行超时 " + (timeoutMs / 1000) + " 秒）" + Environment.NewLine + SafeResult(to) + SafeResult(te);
                    }
                    string o = SafeResult(to);
                    string e = SafeResult(te);
                    return (o + Environment.NewLine + e).Trim();
                }
            }
            catch (Exception ex)
            {
                return "执行失败: " + ex.Message;
            }
        }

        private static string SafeResult(Task<string> t)
        {
            try { if (t.Wait(1500)) return t.Result ?? ""; } catch { }
            return "";
        }

        public static string Adb(string args)
        {
            return Run(AdbPath, args, 25000);
        }

        public static string AdbOn(string serial, string args)
        {
            return Run(AdbPath, "-s " + Q(serial) + " " + args, 25000);
        }

        public static string AdbOn(string serial, string args, int timeoutMs)
        {
            return Run(AdbPath, "-s " + Q(serial) + " " + args, timeoutMs);
        }

        /// <summary>Grab a PNG screenshot with adb exec-out. Returns null on failure.</summary>
        public static Image CaptureScreenshot(string serial, out string error)
        {
            error = null;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = AdbPath;
                psi.Arguments = "-s " + Q(serial) + " exec-out screencap -p";
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = new Process())
                {
                    p.StartInfo = psi;
                    p.Start();
                    Task<string> errTask = p.StandardError.ReadToEndAsync();
                    Process pp = p;
                    Task<byte[]> readTask = Task.Factory.StartNew<byte[]>(delegate
                    {
                        MemoryStream ms = new MemoryStream();
                        pp.StandardOutput.BaseStream.CopyTo(ms);
                        return ms.ToArray();
                    });
                    if (!p.WaitForExit(12000))
                    {
                        try { p.Kill(); } catch { }
                        error = "截图超时";
                        return null;
                    }
                    if (!readTask.Wait(3000))
                    {
                        error = "读取截图数据超时";
                        return null;
                    }
                    byte[] data = readTask.Result;
                    int idx = FindPng(data);
                    if (idx < 0)
                    {
                        error = "截图失败: " + (errTask.Wait(500) ? errTask.Result.Trim() : "");
                        return null;
                    }
                    if (idx > 0)
                    {
                        byte[] copy = new byte[data.Length - idx];
                        Buffer.BlockCopy(data, idx, copy, 0, copy.Length);
                        data = copy;
                    }
                    using (MemoryStream s = new MemoryStream(data))
                    {
                        Image img = Image.FromStream(s);
                        return new Bitmap(img);
                    }
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        private static int FindPng(byte[] data)
        {
            for (int i = 0; i < data.Length - 7; i++)
            {
                if (data[i] == 0x89 && data[i + 1] == 0x50 && data[i + 2] == 0x4E && data[i + 3] == 0x47)
                    return i;
            }
            return -1;
        }

        public static void OpenFolder(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", Q(dir));
            }
            catch { }
        }
    }
}
