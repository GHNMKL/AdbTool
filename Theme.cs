using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace AdbTool {
 public class SoftForm : Form {
    internal static readonly Color Canvas=Color.FromArgb(239,244,250), Ink=Color.FromArgb(33,53,81),
      Blue=Color.FromArgb(34,100,211), Line=Color.FromArgb(211,222,237);
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr h,int key,ref int v,int size);
    private static readonly Icon AppIcon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    public SoftForm(){
        Icon = AppIcon;
        BackColor=Canvas; ForeColor=Ink; DoubleBuffered=true;
    }
    bool styled;
    protected override void OnLoad(EventArgs e){
        if(!styled){
            styled=true; Style(this);
            if(Environment.OSVersion.Version.Major>=6){
                int round=2; DwmSetWindowAttribute(Handle,33,ref round,4);
            }
        }
        base.OnLoad(e);
    }
    internal static void Box(Graphics g,Rectangle r,int radius,Color fill,Color edge){
        int d=Math.Min(radius*2,Math.Min(r.Width-1,r.Height-1));
        if(d<1)return;
        var prev=g.SmoothingMode;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var p=new GraphicsPath())
        using(var b=new SolidBrush(fill))
        using(var pen=new Pen(edge)){
            p.AddArc(r.X,r.Y,d,d,180,90);
            p.AddArc(r.Right-d-1,r.Y,d,d,270,90);
            p.AddArc(r.Right-d-1,r.Bottom-d-1,d,d,0,90);
            p.AddArc(r.X,r.Bottom-d-1,d,d,90,90);
            p.CloseFigure(); g.FillPath(b,p); g.DrawPath(pen,p);
        }
        g.SmoothingMode=prev;
    }
    internal static void Style(Control parent){
        if(!(parent is SoftGroup))parent.Paint+=DrawFields;
        foreach(Control c in parent.Controls){
            TextBox t=c as TextBox;
            ListView lv=c as ListView;
            if(t!=null){
                Rectangle r=t.Bounds;
                t.BorderStyle=BorderStyle.None;
                t.BackColor=Color.White; t.ForeColor=Ink;
                if(!t.Multiline){
                    t.Width=Math.Max(12,r.Width-14);
                    t.Location=new Point(r.X+7,r.Y+(r.Height-t.Height)/2);
                }
                t.Enter+=delegate{parent.Invalidate();};
                t.Leave+=delegate{parent.Invalidate();};
            }else if(lv!=null){
                lv.BorderStyle=BorderStyle.None; lv.GridLines=false;
                lv.ForeColor=Ink; lv.OwnerDraw=true;
                lv.DrawItem+=delegate(object s,DrawListViewItemEventArgs e){e.DrawDefault=true;};
                lv.DrawSubItem+=delegate(object s,DrawListViewSubItemEventArgs e){e.DrawDefault=true;};
                lv.DrawColumnHeader+=delegate(object s,DrawListViewColumnHeaderEventArgs e){
                    using(var brush=new SolidBrush(Color.FromArgb(239,245,253)))
                        e.Graphics.FillRectangle(brush,e.Bounds);
                    Rectangle r=e.Bounds; r.Inflate(-4,0);
                    TextRenderer.DrawText(e.Graphics,e.Header.Text,lv.Font,r,Color.FromArgb(66,90,124),
                        TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
                };
            }else if(c is SoftGroup || c is Panel)Style(c);
            else if(c is Label && c.ForeColor==Color.DimGray)c.ForeColor=Color.FromArgb(86,105,130);
        }
    }
    internal static void DrawFields(object sender,PaintEventArgs e){
        foreach(Control c in ((Control)sender).Controls){
            if(!c.Visible || !(c is TextBox || c is ListView))continue;
            Rectangle r=c.Bounds;
            bool single=c is TextBox && !((TextBox)c).Multiline;
            r.Inflate(single?7:3,single?5:3);
            Box(e.Graphics,r,7,Color.White,c.Focused?Blue:Line);
        }
    }
 }
 internal class SoftGroup : GroupBox {
    public SoftGroup(){BackColor=Color.White;DoubleBuffered=true;SetStyle(ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);}
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(Parent.BackColor);
        SoftForm.Box(e.Graphics,ClientRectangle,13,Color.White,SoftForm.Line);
        int y=Parent is MainForm?8:2;
        SoftForm.Box(e.Graphics,new Rectangle(13,y+3,4,14),2,SoftForm.Blue,SoftForm.Blue);
        using(var font=new Font(Font.FontFamily,Parent is MainForm?10F:9F,FontStyle.Bold))
            TextRenderer.DrawText(e.Graphics,Text,font,new Point(23,y),SoftForm.Ink);
        // GroupBox draws its own frame, so draw the field outlines directly.
        SoftForm.DrawFields(this,e);
    }
 }
 internal class SoftButton : Button {
    bool over,down;
    public SoftButton(){
        FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0;
        DoubleBuffered=true; Cursor=Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e){over=true;base.OnMouseEnter(e);Invalidate();}
    protected override void OnMouseLeave(EventArgs e){over=down=false;base.OnMouseLeave(e);Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){down=e.Button==MouseButtons.Left;base.OnMouseDown(e);Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){
        bool primary=Text=="扫描" || Text.StartsWith("流畅投屏") || Text=="连接" || Text=="指定 IP 连接设备" || Text=="安装 APK" || Text=="发送" || Text=="确定";
        bool warn=Text.StartsWith("断开") || Text.StartsWith("卸载") || Text.StartsWith("清除应用数据") || Text.Contains("停止");
        Color fg=warn?Color.FromArgb(170,54,59):primary?Color.White:SoftForm.Ink;
        Color bg=warn?Color.FromArgb(255,245,245):primary?SoftForm.Blue:Color.FromArgb(245,248,253);
        Color edge=warn?Color.FromArgb(243,207,210):primary?bg:SoftForm.Line;
        if(!Enabled){fg=SystemColors.GrayText;bg=Color.WhiteSmoke;edge=Color.Gainsboro;}
        else if(over || Focused){
            bg=primary?Color.FromArgb(24,80,180):warn?Color.MistyRose:Color.FromArgb(225,237,255);
            edge=warn?Color.IndianRed:SoftForm.Blue;
        }
        if(down)bg=ControlPaint.Dark(bg,0.05f);
        e.Graphics.Clear(Parent.BackColor);
        SoftForm.Box(e.Graphics,ClientRectangle,8,bg,edge);
        string[] lines=Text.Split('\n');
        TextFormatFlags flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding;
        if(lines.Length==2){
            using(var title=new Font(Font,FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics,lines[0],title,new Rectangle(0,3,Width,Height/2-2),fg,flags);
            TextRenderer.DrawText(e.Graphics,lines[1],Font,new Rectangle(0,Height/2-1,Width,Height/2-2),primary?fg:Color.FromArgb(72,99,135),flags);
        }else TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,fg,flags);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-4,-4),fg,bg);
    }
 }
}


