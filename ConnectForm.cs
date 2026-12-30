using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AdbTool
{
    public class ConnectForm : SoftForm
    {
        private TextBox txtIp = new TextBox();
        private TextBox txtPort = new TextBox();
        private Button btnConnect = new SoftButton();

        public ConnectForm()
        {
            Text = "连接 ADB 设备";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Microsoft YaHei UI", 9F);
            ClientSize = new Size(340, 130);

            Label l = new Label();
            l.Text = "地址：";
            l.Location = new Point(14, 22);
            l.AutoSize = true;
            txtIp.Location = new Point(60, 19);
            txtIp.Width = 160;
            txtIp.Text = "192.168.1.100";
            Label l2 = new Label();
            l2.Text = "端口：";
            l2.Location = new Point(226, 22);
            l2.AutoSize = true;
            txtPort.Location = new Point(268, 19);
            txtPort.Width = 56;
            txtPort.Text = "5555";

            btnConnect.Text = "连接";
            btnConnect.Location = new Point(60, 72);
            btnConnect.Size = new Size(82, 30);
            btnConnect.Click += btnConnect_Click;
            Button cancel = new SoftButton();
            cancel.Text = "取消";
            cancel.Location = new Point(152, 72);
            cancel.Size = new Size(82, 30);
            cancel.DialogResult = DialogResult.Cancel;

            Controls.AddRange(new Control[] { l, txtIp, l2, txtPort, btnConnect, cancel });
            AcceptButton = btnConnect;
            CancelButton = cancel;
        }

        public string ConnectedSerial { get; private set; }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            string ip = txtIp.Text.Trim();
            string portText = txtPort.Text.Trim();
            int port;
            if (ip.Length == 0) { MessageBox.Show(this, "请输入 IP 地址", "提示"); return; }
            if (!int.TryParse(portText, out port) || port < 1 || port > 65535)
            { MessageBox.Show(this, "请输入正确的端口（1-65535）", "提示"); return; }
            string addr = ip + ":" + port;
            btnConnect.Enabled = false;
            btnConnect.Text = "连接中...";
            string outp = await Task.Run(delegate { return Tools.Adb("connect " + addr); });
            if (IsDisposed) return;
            btnConnect.Enabled = true;
            btnConnect.Text = "连接";
            bool ok = outp.IndexOf("connected to", StringComparison.OrdinalIgnoreCase) >= 0
                      || outp.IndexOf("already connected", StringComparison.OrdinalIgnoreCase) >= 0;
            MessageBox.Show(this, outp.Length == 0 ? "无返回" : outp, ok ? "连接成功" : "连接失败");
            if (ok)
            {
                ConnectedSerial = addr;
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
