using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace AdbTool
{
    /// <summary>发送免疫云屏显地址的 UDP 广播（MSG_TYPE_URL，端口 8077）。</summary>
    public class BroadcastForm : SoftForm
    {
        private TextBox txtTarget = new TextBox();
        private TextBox txtHttp = new TextBox();
        private TextBox txtWs = new TextBox();
        private TextBox txtPort = new TextBox();

        public BroadcastForm()
        {
            Text = "屏显地址配置（UDP）";
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(500, 310);

            AddLabel("发送 IP：", 24, 24);
            txtTarget.Location = new Point(110, 21);
            txtTarget.Width = 330;
            txtTarget.Text = "255.255.255.255";
            AddLabel("http 地址：", 24, 60);
            txtHttp.Location = new Point(110, 57);
            txtHttp.Width = 330;
            txtHttp.Text = "http://192.168.200.237:6608/gateway/";
            AddLabel("ws 地址：", 24, 96);
            txtWs.Location = new Point(110, 93);
            txtWs.Width = 330;
            txtWs.Text = "ws://192.168.200.237:6608/gateway/";
            AddLabel("端口：", 24, 132);
            txtPort.Location = new Point(110, 129);
            txtPort.Width = 80;
            txtPort.Text = "8077";

            Label tip = new Label();
            tip.Location = new Point(24, 176);
            tip.Size = new Size(452, 76);
            tip.Text = "发送内容：{\"msgType\":\"MSG_TYPE_URL\",\"data\":{\"url\":\"<http地址>\",\"wsUrl\":\"<ws地址>\"}}\r\n" +
                       "注意：免疫云屏显 1.1.10 及以上版本才支持接收地址；目标 IP 可填广播地址或指定终端 IP。";
            tip.ForeColor = Color.DimGray;

            Button btnSend = new SoftButton();
            btnSend.Text = "发送";
            btnSend.Location = new Point(110, 252);
            btnSend.Size = new Size(90, 30);
            btnSend.Click += btnSend_Click;
            Button btnClose = new SoftButton();
            btnClose.Text = "关闭";
            btnClose.Location = new Point(350, 252);
            btnClose.Size = new Size(90, 30);
            btnClose.Click += delegate { Close(); };

            Controls.AddRange(new Control[] { txtTarget, txtHttp, txtWs, txtPort, tip, btnSend, btnClose });
        }

        private void AddLabel(string text, int x, int y)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = new Point(x, y);
            l.AutoSize = true;
            Controls.Add(l);
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            string target = txtTarget.Text.Trim();
            string web = txtHttp.Text.Trim();
            string ws = txtWs.Text.Trim();
            int port = 8077;
            if (target.Length == 0) { MessageBox.Show(this, "请输入发送 IP", "提示"); return; }
            if (!int.TryParse(txtPort.Text.Trim(), out port) || port < 1 || port > 65535)
            { MessageBox.Show(this, "端口不正确", "提示"); return; }
            IPAddress addr;
            if (!IPAddress.TryParse(target, out addr))
            { MessageBox.Show(this, "发送 IP 格式不正确", "提示"); return; }
            string content = "{\"msgType\":\"MSG_TYPE_URL\",\"data\":{\"url\":\"" + web + "\",\"wsUrl\":\"" + ws + "\"}}";
            try
            {
                byte[] data = Encoding.ASCII.GetBytes(content);
                using (Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    s.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, true);
                    s.SendTo(data, new IPEndPoint(addr, port));
                }
                MessageBox.Show(this, "已发送到 " + target + ":" + port, "提示");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "发送失败：" + ex.Message, "提示");
            }
        }
    }
}
