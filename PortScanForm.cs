using System;
using System.Collections.Generic;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdbTool
{
    /// <summary>扫描某个网段的指定端口（原工具里的“扫码端口工具”）。</summary>
    public class PortScanForm : SoftForm
    {
        private TextBox txtIp = new TextBox();
        private TextBox txtPort = new TextBox();
        private TextBox txtLog = new TextBox();
        private ListView lvList = new ListView();
        private ProgressBar pb = new ProgressBar();
        private Label lblProgress = new Label();
        private Button btnScan = new SoftButton();
        private CancellationTokenSource cts;

        public PortScanForm(string defaultIpPrefix)
        {
            Text = "端口扫描";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(660, 560);
            Font = new Font("Microsoft YaHei UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            Label l2 = new Label();
            l2.Text = "IP段：";
            l2.Location = new Point(16, 20);
            l2.AutoSize = true;
            txtIp.Location = new Point(62, 17);
            txtIp.Width = 180;
            txtIp.Text = string.IsNullOrEmpty(defaultIpPrefix) ? "192.168.1" : defaultIpPrefix;
            Label l3 = new Label();
            l3.Text = "端口：";
            l3.Location = new Point(254, 20);
            l3.AutoSize = true;
            txtPort.Location = new Point(300, 17);
            txtPort.Width = 70;
            txtPort.Text = "8080";
            btnScan.Text = "扫描";
            btnScan.Location = new Point(390, 15);
            btnScan.Size = new Size(84, 28);
            btnScan.Click += btnScan_Click;

            pb.Location = new Point(16, 58);
            pb.Size = new Size(628, 10);
            lblProgress.Location = new Point(16, 74);
            lblProgress.AutoSize = true;
            lblProgress.Text = "扫描进度：0/254";

            lvList.Location = new Point(16, 100);
            lvList.Size = new Size(628, 260);
            lvList.View = View.Details;
            lvList.FullRowSelect = true;
            lvList.GridLines = true;
            lvList.Columns.Add("序号", 50);
            lvList.Columns.Add("IP 地址", 220);
            lvList.Columns.Add("开放端口", 100);
            lvList.Columns.Add("备注", 230);

            GroupBox gb = new SoftGroup();
            gb.Text = "日志";
            gb.Location = new Point(16, 372);
            gb.Size = new Size(628, 172);
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.White;
            txtLog.Location = new Point(10, 22);
            txtLog.Size = new Size(608, 140);
            gb.Controls.Add(txtLog);

            Controls.AddRange(new Control[] { l2, txtIp, l3, txtPort, btnScan, pb, lblProgress, lvList, gb });
            FormClosed += delegate { if (cts != null) cts.Cancel(); };
        }

        private void Log(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), s); return; }
            txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + Environment.NewLine);
        }

        internal static bool PortOpen(string ip, int port, int timeoutMs)
        {
            try
            {
                using (TcpClient c = new TcpClient())
                {
                    IAsyncResult ar = c.BeginConnect(ip, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) return false;
                    c.EndConnect(ar);
                    return c.Connected;
                }
            }
            catch { return false; }
        }

        internal static List<string> ExpandTargets(string input, out string error)
        {
            error = null;
            List<string> list = new List<string>();
            string[] parts = input.Trim().Split('.');
            if (parts.Length < 3 || parts.Length > 4)
            {
                error = "请输入正确的 IP 段，例如 192.168.1（扫描 .1-.254）或完整 IP";
                return null;
            }
            int[] num = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], out num[i]) || num[i] < 0 || num[i] > 255)
                {
                    error = "IP 段格式不正确，例如 192.168.1";
                    return null;
                }
            }
            if (parts.Length == 4)
            {
                list.Add(input.Trim());
            }
            else
            {
                for (int i = 1; i <= 254; i++)
                    list.Add(parts[0] + "." + parts[1] + "." + parts[2] + "." + i);
            }
            return list;
        }

        private async void btnScan_Click(object sender, EventArgs e)
        {
            if (cts != null)
            {
                cts.Cancel();
                btnScan.Text = "扫描";
                return;
            }
            string err;
            List<string> ips = ExpandTargets(txtIp.Text, out err);
            if (ips == null) { MessageBox.Show(this, err, "提示"); return; }
            int port;
            if (!int.TryParse(txtPort.Text.Trim(), out port) || port < 1 || port > 65535)
            { MessageBox.Show(this, "请输入正确的端口（1-65535）", "提示"); return; }

            lvList.Items.Clear();
            pb.Maximum = ips.Count;
            pb.Value = 0;
            cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;
            btnScan.Text = "停止扫描";
            Log("开始扫描 " + txtIp.Text.Trim() + ".*  端口 " + port);
            int done = 0;
            int total = ips.Count;
            object gate = new object();

            try
            {
                await Task.Run(delegate
                {
                    ParallelOptions po = new ParallelOptions();
                    po.CancellationToken = token;
                    po.MaxDegreeOfParallelism = 64;
                    Parallel.ForEach(ips, po, delegate(string ip)
                    {
                        bool open = PortOpen(ip, port, 350);
                        int d = Interlocked.Increment(ref done);
                        if (open) BeginInvoke(new Action<string>(AddFound), ip);
                        if (d % 3 == 0 || d == total)
                        {
                            int dd = d;
                            BeginInvoke(new Action(delegate
                            {
                                pb.Value = Math.Min(dd, pb.Maximum);
                                lblProgress.Text = "扫描进度：" + dd + "/" + total;
                            }));
                        }
                    });
                });
            }
            catch (OperationCanceledException) { Log("扫描已停止"); }
            catch (AggregateException) { Log("扫描已停止"); }

            Log("扫描结束，共发现 " + lvList.Items.Count + " 个开放端口");
            cts.Dispose();
            cts = null;
            btnScan.Text = "扫描";
        }

        private void AddFound(string ip)
        {
            if (IsDisposed) return;
            ListViewItem it = new ListViewItem(new string[] {
                (lvList.Items.Count + 1).ToString(), ip, txtPort.Text.Trim(), "端口开放" });
            lvList.Items.Add(it);
        }
    }
}
