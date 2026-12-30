using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdbTool
{
    /// <summary>列出设备第三方应用，并可把 APK 拉回电脑。</summary>
    public class AppListForm : SoftForm
    {
        private string serial;
        private ListView lvList = new ListView();
        private Label lblStatus = new Label();
        private Button btnRefresh = new SoftButton();
        private Button btnPull = new SoftButton();
        private Button btnOpenDir = new SoftButton();

        public AppListForm(string serial)
        {
            this.serial = serial;
            Text = "应用列表 - " + serial;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 540);
            Font = new Font("Microsoft YaHei UI", 9F);

            lblStatus.Text = "第三方应用（pm list packages -3）";
            lblStatus.Location = new Point(12, 12);
            lblStatus.AutoSize = true;

            lvList.Location = new Point(12, 40);
            lvList.Size = new Size(536, 420);
            lvList.View = View.Details;
            lvList.FullRowSelect = true;
            lvList.GridLines = true;
            lvList.Columns.Add("#", 40);
            lvList.Columns.Add("包名", 470);

            btnRefresh.Text = "刷新";
            btnRefresh.Location = new Point(12, 470);
            btnRefresh.Size = new Size(84, 30);
            btnRefresh.Click += async delegate { await LoadPackages(); };
            btnPull.Text = "导出 APK 到电脑";
            btnPull.Location = new Point(104, 470);
            btnPull.Size = new Size(140, 30);
            btnPull.Click += btnPull_Click;
            btnOpenDir.Text = "打开导出目录";
            btnOpenDir.Location = new Point(252, 470);
            btnOpenDir.Size = new Size(110, 30);
            btnOpenDir.Click += delegate { EnsureDir(); Tools.OpenFolder(ExportDir); };

            Controls.AddRange(new Control[] { lblStatus, lvList, btnRefresh, btnPull, btnOpenDir });
            Load += async delegate { await LoadPackages(); };
        }

        private static string ExportDir
        {
            get { return Path.Combine(Tools.BaseDir, "导出APK"); }
        }

        private static void EnsureDir()
        {
            try { if (!Directory.Exists(ExportDir)) Directory.CreateDirectory(ExportDir); } catch { }
        }

        private async Task LoadPackages()
        {
            lblStatus.Text = "正在读取应用列表...";
            lvList.Items.Clear();
            string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "shell pm list packages -3"); });
            List<string> pkgs = new List<string>();
            foreach (string raw in outp.Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("package:")) pkgs.Add(line.Substring(8).Trim());
            }
            pkgs.Sort(StringComparer.OrdinalIgnoreCase);
            int n = 0;
            foreach (string p in pkgs)
            {
                n++;
                lvList.Items.Add(new ListViewItem(new string[] { n.ToString(), p }));
            }
            lblStatus.Text = "第三方应用共 " + n + " 个" + (n == 0 ? "  (" + outp + ")" : "");
        }

        private async void btnPull_Click(object sender, EventArgs e)
        {
            if (lvList.SelectedItems.Count == 0) { MessageBox.Show(this, "请先选择一个应用", "提示"); return; }
            string pkg = lvList.SelectedItems[0].SubItems[1].Text;
            btnPull.Enabled = false;
            lblStatus.Text = "正在查找 " + pkg + " 的 APK 路径...";
            string pathOut = await Task.Run(delegate { return Tools.AdbOn(serial, "shell pm path " + pkg); });
            string apkPath = null;
            foreach (string raw in pathOut.Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("package:")) { apkPath = line.Substring(8).Trim(); break; }
            }
            if (string.IsNullOrEmpty(apkPath))
            {
                lblStatus.Text = "获取路径失败：" + pathOut.Replace("\r", " ").Replace("\n", " ");
                btnPull.Enabled = true;
                return;
            }
            EnsureDir();
            string dest = Path.Combine(ExportDir, pkg + ".apk");
            lblStatus.Text = "正在导出 " + pkg + ".apk ...";
            string outp = await Task.Run(delegate
            {
                return Tools.AdbOn(serial, "pull " + Tools.Q(apkPath) + " " + Tools.Q(dest), 120000);
            });
            bool ok = File.Exists(dest);
            lblStatus.Text = (ok ? "导出完成：" : "导出失败：") + dest;
            if (ok) lblStatus.Text += "   (" + (new FileInfo(dest).Length / 1024) + " KB)";
            btnPull.Enabled = true;
        }
    }
}
