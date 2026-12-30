using System;
using System.Drawing;
using System.Windows.Forms;

namespace AdbTool
{
    /// <summary>Tiny single-line input dialog.</summary>
    internal static class Prompt
    {
        public static string Ask(IWin32Window owner, string title, string label, string defaultValue)
        {
            using (Form f = new SoftForm())
            {
                f.Text = title;
                f.StartPosition = FormStartPosition.CenterParent;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.MinimizeBox = false;
                f.MaximizeBox = false;
                f.ClientSize = new Size(420, 120);
                Label l = new Label();
                l.Text = label;
                l.Location = new Point(12, 14);
                l.Size = new Size(396, 22);
                TextBox t = new TextBox();
                t.Text = defaultValue ?? "";
                t.Location = new Point(12, 40);
                t.Width = 396;
                Button ok = new SoftButton();
                ok.Text = "确定";
                ok.Location = new Point(238, 78);
                ok.Size = new Size(80, 28);
                ok.DialogResult = DialogResult.OK;
                Button cancel = new SoftButton();
                cancel.Text = "取消";
                cancel.Location = new Point(328, 78);
                cancel.Size = new Size(80, 28);
                cancel.DialogResult = DialogResult.Cancel;
                f.Controls.Add(l);
                f.Controls.Add(t);
                f.Controls.Add(ok);
                f.Controls.Add(cancel);
                f.AcceptButton = ok;
                f.CancelButton = cancel;
                if (f.ShowDialog(owner) == DialogResult.OK) return t.Text.Trim();
                return null;
            }
        }
    }
}
