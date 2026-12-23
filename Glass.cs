using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal static class Glass {
    public static readonly Color Ink = Color.FromArgb(17,17,20);
    public static readonly Color Quiet = Color.FromArgb(99,99,106);
    public static readonly Color Jade = Color.FromArgb(17,128,93);
    public static readonly Color Air = Color.FromArgb(243,244,246);
    public static GraphicsPath Shape(Rectangle r, int radius) {
        GraphicsPath path=new GraphicsPath();
        int d=Math.Min(2*radius,Math.Min(r.Width,r.Height));
        if(d<2){path.AddRectangle(r);return path;}
        path.AddArc(r.Left,r.Top,d,d,180,90);
        path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
        path.AddArc(r.Left,r.Bottom-d,d,d,90,90); path.CloseFigure();
        return path;
    }
    public static void Plate(Graphics g,Rectangle bounds,int r,bool glass) {
        if(bounds.Width<3||bounds.Height<3)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        for(int i=1;i<=8;i++) {
            Rectangle s=bounds; s.Inflate(i,i); s.Offset(0,i/2+1);
            using(var p=Shape(s,r+i))
            using(var shadow=new SolidBrush(Color.FromArgb(9-i,49,65,81))) g.FillPath(shadow,p);
        }
        using(var p=Shape(bounds,r))
        using(var brush=new LinearGradientBrush(bounds,glass?Color.FromArgb(235,255,255,255):Color.White,glass?Color.FromArgb(178,248,250,255):Color.White,91f))
        using(var pen=new Pen(Color.White,1.6f)) {
            g.FillPath(brush,p);g.DrawPath(pen,p);
        }
    }
    public static void Background(Graphics g, Rectangle r) {
        if(r.Width<2||r.Height<2)return;
        using(var b=new LinearGradientBrush(r,Air,Air,39f)){
            var mix=new ColorBlend(4);
            mix.Positions=new float[]{0,.36f,.75f,1};
            mix.Colors=new Color[]{Color.FromArgb(221,234,250),Air,Color.FromArgb(235,240,246),Color.FromArgb(217,241,233)};
            b.InterpolationColors=mix;g.FillRectangle(b,r);
        }
    }
}
internal sealed class GlassButton : Button {
    bool hot, down;
    public bool IsOption;
    protected override void OnMouseCaptureChanged(EventArgs e){down=false;Invalidate();base.OnMouseCaptureChanged(e);}
    protected override void OnEnabledChanged(EventArgs e){down=hot=false;Invalidate();base.OnEnabledChanged(e);}
    protected override void OnLostFocus(EventArgs e){down=false;Invalidate();base.OnLostFocus(e);}
    bool chosen;
    public bool Active {get{return chosen;}set{if(chosen==value)return;chosen=value;Invalidate();}}
    public GlassButton() {
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        SetStyle(ControlStyles.Opaque,false);
        BackColor=Glass.Air; Cursor=Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){down=hot=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){down=e.Button==MouseButtons.Left;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
    // Clear the entire button, including corners and deselected segments.
    protected override void OnPaintBackground(PaintEventArgs e) {
        var g=e.Graphics;
        g.Clear(Glass.Air);
        if(Parent==null)return;
        var state=g.Save();
        g.TranslateTransform(-Left,-Top);
        using(var args=new PaintEventArgs(g,Bounds))InvokePaintBackground(Parent,args);
        g.Restore(state);
    }
    protected override void OnPaint(PaintEventArgs e) {

        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        var b=new Rectangle(1,1,Width-3,Height-3);
        bool black=Active&&Enabled;
        var top=black?Color.FromArgb(57,57,62):Color.White;
        var bottom=black?Glass.Ink:Color.FromArgb(237,240,245);
        if(hot&&Enabled)bottom=black?Color.FromArgb(44,45,49):Color.FromArgb(216,238,231);
        if(down)top=bottom;
        using(var path=Glass.Shape(b,b.Height/2))
        using(var brush=new LinearGradientBrush(b,top,bottom,90f))
        using(var outline=new Pen(Focused&&ShowFocusCues?Glass.Jade:(black?Glass.Ink:Color.FromArgb(224,227,231)),Focused&&ShowFocusCues?2f:1f)){
            if(Active||(hot&&Enabled)||(Focused&&ShowFocusCues)||!IsOption){g.FillPath(brush,path);g.DrawPath(outline,path);}
        }
        TextRenderer.DrawText(g,Text,Font,b,!Enabled?Color.FromArgb(134,135,142):(black?Color.White:Glass.Ink), TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.EndEllipsis);
    }
}
