using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdbTool
{
    public class MainForm : SoftForm
    {
        private TextBox txtIp = new TextBox();
        private Button btnScan = new SoftButton();
        private ProgressBar pbScan = new ProgressBar();
        private Label lblProgress = new Label();
        private Label lblLocalIp = new Label();
        private ListView lvScan = new ListView();
        private CheckBox ckbAutoConnect = new CheckBox();
        private Button btnConnect = new SoftButton();
        private Button btnPortScan = new SoftButton();

        private Label lblConn = new Label();
        private ListView lvDevice = new ListView();
        private Button btnRefresh = new SoftButton();
        private Button btnHD = new SoftButton();
        private Button btnLow = new SoftButton();
        private Button btnMirror = new SoftButton();
        private Button btnRemote = new SoftButton();
        private Button btnKeypad = new SoftButton();
        private Button btnDisconnect = new SoftButton();
        private Button btnDisconnectAll = new SoftButton();
        private TextBox txtApk = new TextBox();
        private Button btnBrowse = new SoftButton();
        private Button btnInstall = new SoftButton();
        private TextBox txtPkg = new TextBox();
        private Button btnUninstall = new SoftButton();
        private Button btnClear = new SoftButton();
        private Button btnAppList = new SoftButton();
        private Button btnAdbRoot = new SoftButton();
        private Button btnShell = new SoftButton();
        private Button btnCmdHelp = new SoftButton();
        private Button btnBroadcast = new SoftButton();
        private TextBox txtLog = new TextBox();
        private CancellationTokenSource scanCts;

        public MainForm()
        {
            Text = "ADB 设备管理工具 1.2";
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(1012, 696);
            MinimumSize = new Size(1028, 740);
            MaximizeBox = false;
            BuildUi();

            Load += async delegate { try { await OnLoadAsync(); } catch { } };
            FormClosing += delegate
            {
                if (scanCts != null) { try { scanCts.Cancel(); } catch { } }
            };
        }

        private void BuildUi()
        {
            // ---------------- 左侧：ADB 设备发现 ----------------
            GroupBox gbScan = new SoftGroup();
            gbScan.Text = "ADB 设备发现";
            gbScan.Location = new Point(12, 10);
            gbScan.Size = new Size(366, 480);
            Controls.Add(gbScan);

            Label lblScanIp = new Label();
            lblScanIp.Text = "扫描 IP 段：";
            lblScanIp.Location = new Point(12, 42);
            lblScanIp.AutoSize = true;
            txtIp.Location = new Point(92, 39);
            txtIp.Width = 161;
            txtIp.Text = "192.168.1";
            btnScan.Text = "扫描";
            btnScan.Location = new Point(264, 37);
            btnScan.Size = new Size(90, 28);
            btnScan.Click += btnScan_Click;
            pbScan.Location = new Point(12, 76);
            pbScan.Size = new Size(342, 5);
            lblProgress.Location = new Point(12, 88);
            lblProgress.AutoSize = true;
            lblProgress.Text = "扫描进度：0 / 0";
            lblLocalIp.Location = new Point(12, 110);
            lblLocalIp.AutoSize = true;
            lblLocalIp.Text = "本机 IP：读取中...";

            lvScan.Location = new Point(12, 138);
            lvScan.Size = new Size(342, 212);
            lvScan.View = View.Details;
            lvScan.FullRowSelect = true;
            lvScan.GridLines = true;
            lvScan.Columns.Add("序号", 46);
            lvScan.Columns.Add("IP 地址", 184);
            lvScan.Columns.Add("状态", 88);
            lvScan.DoubleClick += async delegate
            {
                if (lvScan.SelectedItems.Count == 0) return;
                await ConnectOneAsync(lvScan.SelectedItems[0].SubItems[1].Text);
            };

            ckbAutoConnect.Text = "扫描结束自动连接";
            ckbAutoConnect.Location = new Point(12, 358);
            ckbAutoConnect.AutoSize = true;
            btnConnect.Text = "指定 IP 连接设备";
            btnConnect.Location = new Point(12, 386);
            btnConnect.Size = new Size(166, 30);
            btnConnect.Click += btnConnect_Click;
            btnPortScan.Text = "端口扫描工具";
            btnPortScan.Location = new Point(188, 386);
            btnPortScan.Size = new Size(166, 30);
            btnPortScan.Click += delegate
            {
                string prefix = txtIp.Text.Trim();
                using (PortScanForm pf = new PortScanForm(prefix)) pf.ShowDialog(this);
            };
            Label lblTip = new Label();
            lblTip.Location = new Point(12, 431);
            lblTip.Size = new Size(342, 46);
            lblTip.ForeColor = Color.DimGray;
            lblTip.Text = "扫描 .1 至 .254 的 5555 端口，双击结果即可连接。\r\n请先在设备上开启 USB 调试或网络 ADB。";

            gbScan.Controls.AddRange(new Control[] {
                lblScanIp, txtIp, btnScan, pbScan, lblProgress, lblLocalIp, lvScan, ckbAutoConnect, btnConnect, btnPortScan, lblTip });

            // ---------------- 右侧：设备管理 ----------------
            GroupBox gbDev = new SoftGroup();
            gbDev.Text = "设备管理";
            gbDev.Location = new Point(386, 10);
            gbDev.Size = new Size(614, 480);
            Controls.Add(gbDev);

            lblConn.Text = "已连接 0 台";
            lblConn.ForeColor = SoftForm.Blue;
            lblConn.Location = new Point(514, 9);
            lblConn.AutoSize = true;
            lvDevice.Location = new Point(12, 40);
            lvDevice.Size = new Size(590, 136);
            lvDevice.View = View.Details;
            lvDevice.FullRowSelect = true;
            lvDevice.GridLines = true;
            lvDevice.Columns.Add("序号", 42);
            lvDevice.Columns.Add("设备（序列号）", 180);
            lvDevice.Columns.Add("状态", 66);
            lvDevice.Columns.Add("型号", 150);
            lvDevice.Columns.Add("产品", 128);
            lvDevice.DoubleClick += delegate
            {
                string s = GetSelectedSerial();
                if (s != null) new DeviceForm(s, true).Show(this);
            };

            SetupButton(btnHD, "高清投屏\n8 Mbps · 60 FPS", 12, 187, 143, btnMirror_Click);
            SetupButton(btnMirror, "流畅投屏\n2 Mbps · 30 FPS", 161, 187, 143, btnMirror_Click);
            SetupButton(btnLow, "低带宽投屏\n500 Kbps · 15 FPS", 310, 187, 143, btnMirror_Click);
            SetupButton(btnRemote, "截图控制\n手动或操作后刷新", 459, 187, 143, btnRemote_Click);
            btnHD.Height = btnMirror.Height = btnLow.Height = btnRemote.Height = 50;
            SetupButton(btnRefresh, "刷新列表", 12, 246, 143, btnRefresh_Click);
            SetupButton(btnKeypad, "遥控器", 161, 246, 143, btnKeypad_Click);
            SetupButton(btnDisconnect, "断开所选", 310, 246, 143, btnDisconnect_Click);
            SetupButton(btnDisconnectAll, "断开全部", 459, 246, 143, btnDisconnectAll_Click);

            Label lblApk = new Label();
            lblApk.Text = "APK 文件";
            lblApk.Location = new Point(12, 286);
            lblApk.AutoSize = true;
            txtApk.Location = new Point(78, 283);
            txtApk.Width = 324;
            SetupButton(btnBrowse, "浏览", 408, 281, 52, btnBrowse_Click);
            SetupButton(btnInstall, "安装 APK", 466, 281, 136, btnInstall_Click);

            Label lblPkg = new Label();
            lblPkg.Text = "应用包名";
            lblPkg.Location = new Point(12, 322);
            lblPkg.AutoSize = true;
            txtPkg.Location = new Point(78, 319);
            txtPkg.Width = 306;
            SetupButton(btnUninstall, "卸载应用", 390, 317, 96, btnUninstall_Click);
            SetupButton(btnClear, "清除应用数据", 492, 317, 110, btnClear_Click);

            SetupButton(btnAppList, "应用列表", 12, 355, 86, btnAppList_Click);
            SetupButton(btnAdbRoot, "adb root", 104, 355, 80, btnAdbRoot_Click);
            SetupButton(btnShell, "adb shell", 190, 355, 86, btnShell_Click);
            SetupButton(btnCmdHelp, "ADB 常见命令", 282, 355, 110, btnCmdHelp_Click);
            SetupButton(btnBroadcast, "屏显地址（UDP）", 398, 355, 204, btnBroadcast_Click);

            Label lblHint = new Label();
            lblHint.Location = new Point(12, 395);
            lblHint.Size = new Size(590, 74);
            lblHint.ForeColor = Color.DimGray;
            lblHint.Text = "在线版数字化包名：com.cybermax.digitaloutpatient\r\n免疫云数字化包名：com.cybermax.intelligentoutpatient\r\n清除应用数据会删除该应用的设置、登录信息和本地数据。\r\n双击设备打开截图控制。低带宽投屏限制长边为 800 像素，关闭音频转发。";

            gbDev.Controls.AddRange(new Control[] {
                lblConn, lvDevice, btnRefresh, btnHD, btnMirror, btnLow, btnRemote, btnKeypad, btnDisconnect, btnDisconnectAll,
                lblApk, txtApk, btnBrowse, btnInstall, lblPkg, txtPkg, btnUninstall, btnClear,
                btnAppList, btnAdbRoot, btnShell, btnCmdHelp, btnBroadcast, lblHint });

            // ---------------- 底部日志 ----------------
            GroupBox gbLog = new SoftGroup();
            gbLog.Text = "运行日志";
            gbLog.Location = new Point(12, 496);
            gbLog.Size = new Size(988, 190);
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.White;
            txtLog.Location = new Point(14, 39);
            txtLog.Size = new Size(960, 136);
            txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            gbLog.Controls.Add(txtLog);
            Controls.Add(gbLog);
        }

        private void SetupButton(Button b, string text, int x, int y, int w, EventHandler h)
        {
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, 28);
            b.Click += h;
        }

        private void Log(string s)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<string>(Log), s); } catch { } return; }
            txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + Environment.NewLine);
        }

        private async Task OnLoadAsync()
        {
            string readyMsg;
            bool ready = Tools.ToolsReady(out readyMsg);
            string localIps;
            string prefix = GetLocalPrefix(out localIps);
            string shownIp = localIps;
            string[] ipParts = localIps.Split(new string[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            if (ipParts.Length > 1)
            {
                foreach (string oneIp in ipParts) { if (prefix != null && oneIp.StartsWith(prefix + ".")) { shownIp = oneIp; break; } }
                shownIp = shownIp + " 等 " + ipParts.Length + " 个地址";
            }
            lblLocalIp.Text = "本机 IP：" + (localIps.Length == 0 ? "未检测到" : shownIp);
            if (!string.IsNullOrEmpty(prefix)) txtIp.Text = prefix;
            Log("ADB 设备管理工具 1.2 已启动 · scrcpy 5.2 · ADB 37.0.3" + (Tools.Is64 ? "（64 位）" : "（32 位）"));
            if (!ready) { Log(readyMsg); MessageBox.Show(this, readyMsg, "提示"); return; }
            await RefreshDevicesAsync();
        }

        private static string GetLocalPrefix(out string localIps)
        {
            localIps = "";
            string prefix = null;
            string fallback = null;
            string[] virtualWords = new string[] { "tun", "tap", "vpn", "clash", "wireguard", "tailscale", "zerotier",
                "vethernet", "hyper-v", "vmware", "virtualbox", "wsl", "loopback", "bluetooth", "docker", "meta", "mihomo" };
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    string nd = (ni.Name + " " + ni.Description).ToLowerInvariant();
                    bool isVirtual = false;
                    foreach (string vw in virtualWords) { if (nd.IndexOf(vw) >= 0) { isVirtual = true; break; } }
                    bool hasGateway = false;
                    try { hasGateway = ni.GetIPProperties().GatewayAddresses.Count > 0; } catch { }
                    foreach (UnicastIPAddressInformation ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("169.254.") || ip.StartsWith("127.")) continue;
                        if (localIps.Length > 0) localIps += ", ";
                        localIps += ip;
                        string[] p = ip.Split('.');
                        if (p.Length == 4)
                        {
                            string pre = p[0] + "." + p[1] + "." + p[2];
                            if (fallback == null && !ip.StartsWith("198.18.") && !ip.StartsWith("198.19.")) fallback = pre;
                            if (hasGateway && !isVirtual && prefix == null) prefix = pre;
                        }
                    }
                }
            }
            catch { }
            return prefix ?? fallback ?? "192.168.1";
        }

        private async void btnScan_Click(object sender, EventArgs e)
        {
            if (scanCts != null)
            {
                try { scanCts.Cancel(); } catch { }
                btnScan.Text = "停止中...";
                btnScan.Enabled = false;
                return;
            }
            string err;
            List<string> ips = PortScanForm.ExpandTargets(txtIp.Text, out err);
            if (ips == null) { MessageBox.Show(this, err, "提示"); return; }
            lvScan.Items.Clear();
            scanCts = new CancellationTokenSource();
            CancellationToken token = scanCts.Token;
            btnScan.Text = "停止扫描";
            pbScan.Maximum = ips.Count;
            pbScan.Value = 0;
            lblProgress.Text = "扫描进度：0 / " + ips.Count;
            int total = ips.Count;
            int done = 0;
            Log("开始扫描 " + txtIp.Text.Trim() + ".* 端口 5555 ...");

            try
            {
                await Task.Run(delegate
                {
                    ParallelOptions po = new ParallelOptions();
                    po.CancellationToken = token;
                    po.MaxDegreeOfParallelism = 64;
                    Parallel.ForEach(ips, po, delegate(string ip)
                    {
                        bool open = PortScanForm.PortOpen(ip, 5555, 350);
                        int d = Interlocked.Increment(ref done);
                        if (open)
                        {
                            try { BeginInvoke(new Action<string>(AddScanResult), ip); } catch { }
                        }
                        if (d % 4 == 0 || d == total)
                        {
                            int dd = d;
                            try
                            {
                                BeginInvoke(new Action(delegate
                                {
                                    pbScan.Value = Math.Min(dd, pbScan.Maximum);
                                    lblProgress.Text = "扫描进度：" + dd + " / " + total;
                                }));
                            }
                            catch { }
                        }
                    });
                });
            }
            catch (OperationCanceledException) { Log("扫描已停止"); }
            catch (AggregateException) { Log("扫描已停止"); }
            if (scanCts != null) { scanCts.Dispose(); scanCts = null; }
            btnScan.Enabled = true;
            btnScan.Text = "扫描";
            Log("扫描结束，发现 " + lvScan.Items.Count + " 个 5555 端口开放的地址");
            if (ckbAutoConnect.Checked && lvScan.Items.Count > 0)
            {
                foreach (ListViewItem it in lvScan.Items)
                    await ConnectOneAsync(it.SubItems[1].Text);
            }
            await RefreshDevicesAsync();
        }

        private void AddScanResult(string ip)
        {
            if (IsDisposed) return;
            lvScan.Items.Add(new ListViewItem(new string[] {
                (lvScan.Items.Count + 1).ToString(), ip, "5555 开放" }));
        }

        private async Task ConnectOneAsync(string ip)
        {
            Log("adb connect " + ip + ":5555");
            string outp = await Task.Run(delegate { return Tools.Adb("connect " + ip + ":5555"); });
            Log((outp ?? "").Trim());
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            using (ConnectForm cf = new ConnectForm())
            {
                if (cf.ShowDialog(this) == DialogResult.OK) await RefreshDevicesAsync();
            }
        }

        private async Task RefreshDevicesAsync()
        {
            string outp = await Task.Run(delegate { return Tools.Adb("devices -l"); });
            if (IsDisposed) return;
            UpdateDeviceList(outp);
        }

        private void UpdateDeviceList(string outp)
        {
            if (IsDisposed || lvDevice.IsDisposed) return;
            string sel = null;
            if (lvDevice.SelectedItems.Count > 0) sel = lvDevice.SelectedItems[0].Tag as string;
            lvDevice.BeginUpdate();
            lvDevice.Items.Clear();
            int onlineCount = 0;
            int n = 0;
            foreach (string raw in (outp ?? "").Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("List of devices")) continue;
                if (line.StartsWith("*")) continue;
                string[] t = line.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (t.Length < 2) continue;
                string serial = t[0];
                string state = t[1];
                string model = "";
                string product = "";
                for (int i = 2; i < t.Length; i++)
                {
                    if (t[i].StartsWith("model:")) model = t[i].Substring(6);
                    else if (t[i].StartsWith("product:")) product = t[i].Substring(8);
                }
                string st;
                if (state == "device") { st = "已连接"; onlineCount++; }
                else if (state == "offline") st = "离线";
                else if (state == "unauthorized") st = "未授权";
                else if (state == "recovery") st = "recovery";
                else st = state;
                n++;
                ListViewItem it = new ListViewItem(new string[] {
                    n.ToString(), serial, st, model.Length == 0 ? "未知" : model, product.Length == 0 ? "未知" : product });
                it.Tag = serial;
                lvDevice.Items.Add(it);
                if (sel != null && sel == serial) it.Selected = true;
            }
            lvDevice.EndUpdate();
            lblConn.Text = "已连接 " + onlineCount + " 台";
            Log("刷新设备列表完成，" + (n == 0 ? "当前没有已连接设备" : "共 " + n + " 条记录"));
            if (n == 0 && outp != null && outp.IndexOf("unauthorized", StringComparison.OrdinalIgnoreCase) < 0)
                Log("adb devices 输出：" + (outp ?? "").Replace("\r", " ").Replace("\n", " ").Trim());
        }

        private string GetSelectedSerial()
        {
            if (lvDevice.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, "请先在设备列表中选择一个设备", "提示");
                return null;
            }
            return lvDevice.SelectedItems[0].Tag as string;
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await RefreshDevicesAsync();
        }

        private void btnMirror_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            if (!File.Exists(Tools.ScrcpyPath))
            {
                MessageBox.Show(this, "未找到 scrcpy.exe：" + Tools.ScrcpyPath, "提示");
                return;
            }
            try
            {
                string mode = ((Button)sender).Text.Split('\n')[0];
                string options = sender == btnHD ? "--video-bit-rate=8M --max-fps=60"
                    : sender == btnLow ? "--video-bit-rate=500K --max-fps=15 --max-size=800 --no-audio"
                    : "--video-bit-rate=2M --max-fps=30";
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Tools.ScrcpyPath;
                psi.WorkingDirectory = Tools.ToolsDir;
                psi.Arguments = options + " -s " + Tools.Q(serial) + " --window-title " + Tools.Q(mode + " - " + serial);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                using (Process p = Process.Start(psi))
                {
                    Log("已启动" + mode + "：" + serial + (sender == btnLow ? "（长边上限 800 像素，关闭音频转发）" : ""));
                }
            }
            catch (Exception ex)
            {
                Log("启动 scrcpy 失败：" + ex.Message);
            }
        }

        private void btnRemote_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            new DeviceForm(serial, true).Show(this);
        }

        private void btnKeypad_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            new DeviceForm(serial, false).Show(this);
        }

        private async void btnDisconnect_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            string outp = await Task.Run(delegate { return Tools.Adb("disconnect " + serial); });
            if (IsDisposed) return;
            Log("断开 " + serial + "：" + (outp ?? "").Trim());
            await RefreshDevicesAsync();
        }

        private async void btnDisconnectAll_Click(object sender, EventArgs e)
        {
            string outp = await Task.Run(delegate { return Tools.Adb("disconnect"); });
            if (IsDisposed) return;
            Log("断开全部连接：" + (outp ?? "").Trim());
            await RefreshDevicesAsync();
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "APK 安装包 (*.apk)|*.apk|所有文件 (*.*)|*.*";
                dlg.Title = "选择 apk 安装包";
                if (dlg.ShowDialog(this) == DialogResult.OK) txtApk.Text = dlg.FileName;
            }
        }

        private async void btnInstall_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            string path = txtApk.Text.Trim();
            if (path.Length == 0) { MessageBox.Show(this, "请选择 apk 文件", "提示"); return; }
            if (!File.Exists(path)) { MessageBox.Show(this, "apk 文件不存在，请重新选择", "提示"); return; }
            btnInstall.Enabled = false;
            Log("开始安装 " + Path.GetFileName(path) + " 到 " + serial + " ...");
            string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "install -r " + Tools.Q(path), 240000); });
            if (IsDisposed) return;
            Log((outp ?? "").Trim());
            if ((outp ?? "").IndexOf("Success", StringComparison.OrdinalIgnoreCase) >= 0) Log("安装成功");
            else Log("安装失败");
            btnInstall.Enabled = true;
        }

        private async void btnUninstall_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            string pkg = txtPkg.Text.Trim();
            if (pkg.Length == 0) { MessageBox.Show(this, "请输入应用包名", "提示"); return; }
            Log("卸载应用 " + pkg + " ...");
            string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "uninstall " + pkg); });
            if (IsDisposed) return;
            Log((outp ?? "").Trim());
        }

        private async void btnClear_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            string pkg = txtPkg.Text.Trim();
            if (pkg.Length == 0) { MessageBox.Show(this, "请输入应用包名", "提示"); return; }
            Log("清除应用数据 " + pkg + " ...");
            string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "shell pm clear " + pkg); });
            if (IsDisposed) return;
            Log((outp ?? "").Trim());
        }

        private void btnAppList_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            new AppListForm(serial).Show(this);
        }

        private async void btnAdbRoot_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "root"); });
            if (IsDisposed) return;
            Log((outp ?? "").Trim());
            await Task.Delay(1200);
            if (IsDisposed) return;
            await RefreshDevicesAsync();
        }

        private void btnShell_Click(object sender, EventArgs e)
        {
            string serial = GetSelectedSerial();
            if (serial == null) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Tools.AdbPath;
                psi.Arguments = "-s " + Tools.Q(serial) + " shell";
                psi.UseShellExecute = false;
                Process.Start(psi);
                Log("已打开 adb shell 窗口：" + serial);
            }
            catch (Exception ex) { Log("打开 adb shell 失败：" + ex.Message); }
        }

        private void btnCmdHelp_Click(object sender, EventArgs e)
        {
            using (HelpForm hf = new HelpForm()) hf.ShowDialog(this);
        }

        private void btnBroadcast_Click(object sender, EventArgs e)
        {
            using (BroadcastForm bf = new BroadcastForm()) bf.ShowDialog(this);
        }
    }
}
