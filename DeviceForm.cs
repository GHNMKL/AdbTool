using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdbTool
{
    /// <summary>截图远程控制 / 遥控器。showPreview=false 时不显示画面，只发按键。</summary>
    public class DeviceForm : SoftForm
    {
        private readonly string serial;
        private readonly bool showPreview;
        private PictureBox picPreview = new PictureBox();
        private Label lblDevice = new Label();
        private Label lblModel = new Label();
        private Label lblSerial = new Label();
        private TextBox txtLog = new TextBox();
        private TextBox txtInput = new TextBox();
        private CheckBox chkControl = new CheckBox();
        private CheckBox chkAuto = new CheckBox();
        private Panel rightPanel = new Panel();
        private Button btnReflash = new SoftButton();
        private Button btnGetProp = new SoftButton();
        private Button btnInstall = new SoftButton();
        private Button btnUninstall = new SoftButton();
        private GroupBox grpLog = new SoftGroup();
        private int imgW;
        private int imgH;
        private bool busy;
        private bool pressed;
        private Point pressPoint;
        private string captureError;

        public DeviceForm(string serial, bool showPreview)
        {
            this.serial = serial;
            this.showPreview = showPreview;
            Text = showPreview ? "截图控制 - " + serial : "遥控器 - " + serial;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            BuildUi();
            if (showPreview)
            {
                Load += async delegate
                {
                    try
                    {
                        await LoadInfo();
                        if (IsDisposed) return;
                        await RefreshPreview();
                    }
                    catch { }
                };
            }
            else
            {
                Load += async delegate { try { await LoadInfo(); } catch { } };
            }
            FormClosed += delegate
            {
                if (picPreview.Image != null) { try { picPreview.Image.Dispose(); } catch { } }
            };
        }

        private void BuildUi()
        {
            if (showPreview)
            {
                ClientSize = new Size(1066, 642);
                picPreview.Location = new Point(12, 12);
                picPreview.Size = new Size(640, 428);
                picPreview.BackColor = Color.FromArgb(24, 24, 24);
                picPreview.BorderStyle = BorderStyle.FixedSingle;
                picPreview.SizeMode = PictureBoxSizeMode.Zoom;
                picPreview.TabStop = false;
                picPreview.MouseDown += picPreview_MouseDown;
                picPreview.MouseUp += picPreview_MouseUp;
                Controls.Add(picPreview);
                rightPanel.Location = new Point(662, 10);
                grpLog.Location = new Point(12, 448);
                grpLog.Size = new Size(640, 180);
            }
            else
            {
                ClientSize = new Size(420, 646);
                rightPanel.Location = new Point(12, 10);
                grpLog.Location = new Point(12, 470);
                grpLog.Size = new Size(392, 160);
            }
            rightPanel.Size = new Size(390, 456);
            Controls.Add(rightPanel);

            // 设备信息
            lblDevice.Text = "设备：" + serial;
            lblDevice.Location = new Point(0, 2);
            lblDevice.AutoSize = true;
            lblModel.Text = "Model：读取中...";
            lblModel.Location = new Point(0, 24);
            lblModel.AutoSize = true;
            lblSerial.Text = "序列号：读取中...";
            lblSerial.Location = new Point(0, 46);
            lblSerial.AutoSize = true;

            btnReflash.Location = new Point(0, 72);
            btnReflash.Size = new Size(82, 28);
            btnReflash.Text = showPreview ? "刷新截图" : "刷新信息";
            btnReflash.Click += async delegate
            {
                if (showPreview) await RefreshPreview();
                else await LoadInfo();
            };
            btnGetProp.Location = new Point(88, 72);
            btnGetProp.Size = new Size(82, 28);
            btnGetProp.Text = "设备信息";
            btnGetProp.Click += async delegate { await ShowDeviceInfo(); };

            chkControl.Text = "启用控制";
            chkControl.Location = new Point(178, 76);
            chkControl.AutoSize = true;
            chkControl.Checked = showPreview;
            chkAuto.Text = "操作后刷新截图";
            chkAuto.Location = new Point(272, 76);
            chkAuto.AutoSize = true;
            chkAuto.Checked = true;
            if (!showPreview)
            {
                chkControl.Visible = false;
                chkAuto.Visible = false;
            }

            // 模拟键盘
            GroupBox grpKeys = new SoftGroup();
            grpKeys.Text = "模拟键盘";
            grpKeys.Location = new Point(0, 108);
            grpKeys.Size = new Size(390, 222);
            txtInput.Location = new Point(12, 24);
            txtInput.Width = 240;
            Button btnInput = new SoftButton();
            btnInput.Text = "输入";
            btnInput.Location = new Point(258, 22);
            btnInput.Size = new Size(80, 28);
            btnInput.Click += delegate
            {
                string s = txtInput.Text;
                if (s.Length == 0) { Log("请输入要输入的内容"); return; }
                SendInputText(s);
            };
            grpKeys.Controls.Add(txtInput);
            grpKeys.Controls.Add(btnInput);

            string[] row0 = { "音量+", "音量-", "Home", "Back", "Menu", "Tab" };
            string[] row0k = { "24", "25", "3", "4", "82", "61" };
            string[] row1 = { "↑", "↓", "←", "→", "OK", "Del" };
            string[] row1k = { "19", "20", "21", "22", "66", "67" };
            string[] row2 = { "1", "2", "3", "4", "5", "6" };
            string[] row2k = { "8", "9", "10", "11", "12", "13" };
            string[] row3 = { "7", "8", "9", "0", "*", "#" };
            string[] row3k = { "14", "15", "16", "7", "17", "18" };

            for (int c = 0; c < 6; c++)
            {
                AddKeyButton(grpKeys, row0[c], c, 0, KeyAction(row0k[c]));
                AddKeyButton(grpKeys, row1[c], c, 1, KeyAction(row1k[c]));
                AddKeyButton(grpKeys, row2[c], c, 2, KeyAction(row2k[c]));
                AddKeyButton(grpKeys, row3[c], c, 3, KeyAction(row3k[c]));
            }
            string[] row4 = { "设置", "开发者", "无障碍", "桌面", "清日志" };
            for (int c = 0; c < row4.Length; c++)
            {
                string cmd = null;
                if (c == 0) cmd = "am start -n com.android.settings/.Settings";
                if (c == 1) cmd = "am start -n com.android.settings/com.android.settings.DevelopmentSettings";
                if (c == 2) cmd = "am start -a android.settings.ACCESSIBILITY_SETTINGS";
                if (c == 3) cmd = "am start -a android.settings.HOME_SETTINGS";
                if (c == 4)
                {
                    Button b = AddRawButton(grpKeys, row4[c], 12 + c * 62, 60 + 4 * 30, 56, 26);
                    b.Click += delegate { txtLog.Clear(); };
                }
                else
                {
                    Button b = AddRawButton(grpKeys, row4[c], 12 + c * 62, 60 + 4 * 30, 56, 26);
                    string c2 = cmd;
                    b.Click += delegate { RunShell(c2); };
                }
            }

            // 安装 / 卸载
            btnInstall.Text = "安装应用";
            btnInstall.Location = new Point(0, 338);
            btnInstall.Size = new Size(110, 30);
            btnInstall.Click += btnInstall_Click;
            btnUninstall.Text = "卸载应用";
            btnUninstall.Location = new Point(116, 338);
            btnUninstall.Size = new Size(110, 30);
            btnUninstall.Click += btnUninstall_Click;

            Label tip = new Label();
            tip.Location = new Point(0, 378);
            tip.Size = new Size(388, 42);
            tip.ForeColor = Color.DimGray;
            tip.Text = showPreview ? "点按画面=点击，按住拖动=滑动（需先勾选“启用控制”）。\r\nADB 键盘输入仅支持英文/数字。" : "仅发送按键/输入，不显示屏幕画面。";

            rightPanel.Controls.AddRange(new Control[] {
                lblDevice, lblModel, lblSerial, btnReflash, btnGetProp, chkControl, chkAuto, grpKeys, btnInstall, btnUninstall, tip });

            grpLog.Text = "日志";
            grpLog.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.White;
            txtLog.Location = new Point(10, 22);
            txtLog.Size = new Size(grpLog.Width - 20, grpLog.Height - 32);
            txtLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grpLog.Controls.Add(txtLog);
            Controls.Add(grpLog);
        }

        private EventHandler KeyAction(string keycode)
        {
            return delegate { RunShell("input keyevent " + keycode); };
        }

        private Button AddRawButton(Control parent, string text, int x, int y, int w, int h)
        {
            Button b = new SoftButton();
            b.Text = text;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.TabStop = false;
            parent.Controls.Add(b);
            return b;
        }

        private void AddKeyButton(Control parent, string text, int col, int row, EventHandler handler)
        {
            Button b = AddRawButton(parent, text, 12 + col * 62, 60 + row * 30, 56, 26);
            b.Click += handler;
        }

        private void Log(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(Log), s); return; }
            txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + s + Environment.NewLine);
        }

        private async Task LoadInfo()
        {
            string model = await Task.Run(delegate { return Tools.AdbOn(serial, "shell getprop ro.product.model"); });
            if (IsDisposed) return;
            string sn = await Task.Run(delegate { return Tools.AdbOn(serial, "shell getprop ro.boot.serialno"); });
            if (IsDisposed) return;
            model = (model ?? "").Trim();
            sn = (sn ?? "").Trim();
            if (model.Length == 0) model = "未知";
            if (sn.Length == 0) sn = serial;
            lblModel.Text = "Model：" + model.Replace("\r", "").Replace("\n", " ");
            lblSerial.Text = "序列号：" + sn.Replace("\r", "").Replace("\n", " ");
            lblDevice.Text = "设备：" + serial;
        }

        private Image DoCapture()
        {
            string err;
            Image img = Tools.CaptureScreenshot(serial, out err);
            captureError = err;
            return img;
        }

        private async Task RefreshPreview()
        {
            if (!showPreview || busy) return;
            busy = true;
            try
            {
                Image img = await Task.Run(delegate { return DoCapture(); });
                if (IsDisposed) { if (img != null) img.Dispose(); return; }
                if (img != null)
                {
                    Image old = picPreview.Image;
                    imgW = img.Width;
                    imgH = img.Height;
                    picPreview.Image = img;
                    if (old != null) { try { old.Dispose(); } catch { } }
                    Log("刷新截图完成，设备画面 " + imgW + " x " + imgH);
                }
                else
                {
                    Log("刷新截图失败：" + (captureError ?? "未知错误"));
                }
            }
            finally { busy = false; }
        }

        private async void RunShell(string shellCmd)
        {
            Log("adb shell " + shellCmd);
            string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "shell " + shellCmd, 15000); });
            string t = (outp ?? "").Trim();
            if (t.Length > 0) Log(t);
            if (showPreview && chkAuto.Checked) { await Task.Delay(150); await RefreshPreview(); }
        }

        private void SendInputText(string s)
        {
            string t = s.Replace(" ", "%s");
            t = t.Replace("'", "'\\''");
            Log("输入文本：" + s);
            RunShell("input text '" + t + "'");
        }

        private async void btnInstall_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "APK 安装包 (*.apk)|*.apk|所有文件 (*.*)|*.*";
                dlg.Title = "选择要安装的 APK";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string path = dlg.FileName;
                Log("开始安装：" + path);
                btnInstall.Enabled = false;
                string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "install -r " + Tools.Q(path), 180000); });
                Log((outp ?? "").Trim());
                btnInstall.Enabled = true;
                if (showPreview) await RefreshPreview();
            }
        }

        private async void btnUninstall_Click(object sender, EventArgs e)
        {
            string pkg = Prompt.Ask(this, "卸载应用", "要卸载的应用包名：", "");
            if (string.IsNullOrEmpty(pkg)) return;
            Log("卸载应用：" + pkg);
            string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "uninstall " + pkg); });
            Log((outp ?? "").Trim());
            if (showPreview) await RefreshPreview();
        }

        private async Task ShowDeviceInfo()
        {
            await RunShellAsync("getprop ro.product.model ; getprop ro.build.version.release ; wm size ; wm density");
        }

        private async Task RunShellAsync(string cmd)
        {
            Log("adb shell " + cmd);
            string outp = await Task.Run(delegate { return Tools.AdbOn(serial, "shell " + cmd, 15000); });
            if (IsDisposed) return;
            string t = (outp ?? "").Trim();
            if (t.Length > 0) Log(t);
        }

        private bool ToDevice(Point p, out Point d)
        {
            d = Point.Empty;
            if (picPreview.Image == null) return false;
            int iw = picPreview.Image.Width;
            int ih = picPreview.Image.Height;
            float sx = (float)picPreview.ClientSize.Width / iw;
            float sy = (float)picPreview.ClientSize.Height / ih;
            float s = Math.Min(sx, sy);
            float dw = iw * s;
            float dh = ih * s;
            float ox = (picPreview.ClientSize.Width - dw) / 2f;
            float oy = (picPreview.ClientSize.Height - dh) / 2f;
            if (p.X < ox || p.Y < oy || p.X >= ox + dw || p.Y >= oy + dh) return false;
            int x = (int)((p.X - ox) / s);
            int y = (int)((p.Y - oy) / s);
            if (x < 0) x = 0; if (x > iw - 1) x = iw - 1;
            if (y < 0) y = 0; if (y > ih - 1) y = ih - 1;
            d = new Point(x, y);
            return true;
        }

        private void picPreview_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            pressed = true;
            pressPoint = e.Location;
        }

        private async void picPreview_MouseUp(object sender, MouseEventArgs e)
        {
            if (!pressed) return;
            pressed = false;
            if (e.Button != MouseButtons.Left) return;
            if (!chkControl.Checked) { Log("没有开启控制，请先勾选“启用控制”"); return; }
            Point a, b;
            if (!ToDevice(pressPoint, out a) || !ToDevice(e.Location, out b)) return;
            int dx = b.X - a.X, dy = b.Y - a.Y;
            if (Math.Abs(dx) < 8 && Math.Abs(dy) < 8)
            {
                string cmd = "input tap " + a.X + " " + a.Y;
                await RunShellAsync(cmd);
            }
            else
            {
                string cmd = "input swipe " + a.X + " " + a.Y + " " + b.X + " " + b.Y + " 300";
                await RunShellAsync(cmd);
            }
            if (chkAuto.Checked) { await Task.Delay(150); await RefreshPreview(); }
        }
    }
}
