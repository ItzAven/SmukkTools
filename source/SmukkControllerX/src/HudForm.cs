using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    // A read-only, click-through desktop HUD. It does not inject, hook or send input.
    internal sealed class HudForm : Form
    {
        private const int BaseWidth=408, BaseHeight=144;
        private readonly float dpi;
        private float scale;
        private HudOptions options;
        private Color accent;
        private static readonly Color[] colors={Theme.Purple,Theme.Teal,Color.SkyBlue,Color.HotPink,Color.LightSalmon,Color.White};
        private InputFrame frame;
        private Vec left, right;
        private StickSettings ls, rs;
        private bool demo,outputLive;
        private static readonly string[] StandardNames={"LB","RB","View","Menu","L3","R3","A","B","X","Y","↑","↓","←","→"};
        private static readonly uint[] StandardMasks={0x100,0x200,0x20,0x10,0x40,0x80,0x1000,0x2000,0x4000,0x8000,1,2,4,8};
        private static readonly Font HudSmall=new Font("Segoe UI",11f,FontStyle.Regular,GraphicsUnit.Pixel);
        private static readonly Font HudBold=new Font("Segoe UI Semibold",11f,FontStyle.Regular,GraphicsUnit.Pixel);
        private static readonly Font HudTitle=new Font("Segoe UI Semibold",14f,FontStyle.Regular,GraphicsUnit.Pixel);
        public HudForm(float dpiScale)
        {
            dpi=Math.Max(.75f,Math.Min(2f,dpiScale));
            Text="ControllerX HUD";AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;
            StartPosition=FormStartPosition.Manual;BackColor=Theme.Bg;
            DoubleBuffered=true;
        }
        public void Configure(HudOptions value){
            options=value;accent=colors[value.Tint];Opacity=value.Alpha/100.0;
            Place();Invalidate();
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p=base.CreateParams;
                // TOOLWINDOW, NOACTIVATE, TRANSPARENT, LAYERED.
                p.ExStyle|=0x80|0x08000000|0x20|0x80000;
                return p;
            }
        }
        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x84){m.Result=new IntPtr(-1);return;} // HTTRANSPARENT
            if(m.Msg==0x21){m.Result=new IntPtr(3);return;}  // MA_NOACTIVATE
            base.WndProc(ref m);
        }
        public void Place()
        {
            if(options==null)return;
            Screen[] screens=Screen.AllScreens;
            Rectangle work=(options.Display>0&&options.Display<=screens.Length?screens[options.Display-1]:Screen.PrimaryScreen).WorkingArea;
            int w=options.Gamepad?306:BaseWidth,h=options.Gamepad?196:BaseHeight;
            scale=Math.Min(dpi*options.Size/100f,Math.Min((work.Width-24f)/w,(work.Height-24f)/h));
            Size target=new Size((int)Math.Round(w*scale),(int)Math.Round(h*scale));
            if(ClientSize!=target){
                ClientSize=target;
                using(GraphicsPath path=Theme.RoundedPath(new RectangleF(0,0,Width,Height),17*scale))Region=new Region(path);
            }
            Location=new Point(work.Left+12+(work.Width-Width-24)*options.X/100,work.Top+12+(work.Height-Height-24)*options.Y/100);
        }
        public void UpdateFrame(InputFrame input,Vec lo,Vec ro,StickSettings l,StickSettings r,bool simulation,bool activeOutput)
        {
            frame=input;left=lo;right=ro;ls=l;rs=r;demo=simulation;outputLive=activeOutput;Invalidate();
        }
        private void TextAt(Graphics g,string text,Font font,Color col,float x,float y,float width,float height)
        {
            // Font sizes use device pixels inside the scaled drawing transform.
            using(StringFormat f=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            using(Brush b=new SolidBrush(col))
                g.DrawString(text,font,b,new RectangleF(x,y,width,height),f);
        }
        private void Chip(Graphics g,string name,bool on,float x,float y,float w,float h)
        {
            Theme.RoundFill(g,on?accent:Theme.Field,new RectangleF(x,y,w,h),h/2);
            Theme.CenterText(g,name,HudBold,on?Theme.Bg:Theme.Muted,new RectangleF(x,y,w,h));
        }
        private void Trigger(Graphics g,string name,double value,float x,float y,float w)
        {
            TextAt(g,name,HudBold,Theme.Muted,x,y-4,25,17);
            Theme.RoundFill(g,Theme.Field,new RectangleF(x+23,y+2,w-23,7),3.5f);
            Theme.RoundFill(g,Theme.Teal,new RectangleF(x+23,y+2,(w-23)*(float)MathUtil.Clamp(value,0,1),7),3.5f);
        }
        private static string Shape(StickSettings s)
        {
            if(!s.Enabled)return L.T("BYPASS");
            switch(s.Shape){case DeadzoneShape.Axial:return L.T("AXIAL");case DeadzoneShape.Hybrid:return L.T("HYBRID");case DeadzoneShape.Square:return L.T("SQUARE");default:return L.T("RADIAL");}
        }
        private void Stick(Graphics g,string name,float x,Vec raw,Vec output,StickSettings settings)
        {
            if(settings==null)settings=new StickSettings();
            const float cy=68,r=26;
            using(Brush b=new SolidBrush(Theme.Card))g.FillEllipse(b,x-r,cy-r,2*r,2*r);
            using(Pen border=new Pen(Theme.Line))
            {
                g.DrawEllipse(border,x-r,cy-r,2*r,2*r);g.DrawEllipse(border,x-r/2,cy-r/2,r,r);
                g.DrawLine(border,x-r,cy,x+r,cy);g.DrawLine(border,x,cy-r,x,cy+r);
            }
            if(settings.Enabled)
            {
                float dz=r*(float)settings.Deadzone;
                float dx=x+(float)settings.CenterX*r,dy=cy-(float)settings.CenterY*r;
                using(Brush b=new SolidBrush(Color.FromArgb(50,accent)))
                {
                    if(settings.Shape==DeadzoneShape.Square)g.FillRectangle(b,dx-dz,dy-dz,dz*2,dz*2);
                    else if(settings.Shape==DeadzoneShape.Axial)
                    {
                        GraphicsState state=g.Save();
                        using(GraphicsPath clip=new GraphicsPath()){clip.AddEllipse(x-r,cy-r,2*r,2*r);g.SetClip(clip);}
                        g.FillRectangle(b,dx-dz,cy-r,2*dz,2*r);g.FillRectangle(b,x-r,dy-dz,2*r,2*dz);
                        g.Restore(state);
                    }
                    else g.FillEllipse(b,dx-dz,dy-dz,2*dz,2*dz);
                }
            }
            if(frame!=null)
            {
                Vec rawPlot=MathUtil.UnitCircle(raw), outPlot=MathUtil.UnitCircle(output);
                const float plotRadius=r-6;
                PointF p=new PointF(x+(float)rawPlot.X*plotRadius,cy-(float)rawPlot.Y*plotRadius);
                PointF q=new PointF(x+(float)outPlot.X*plotRadius,cy-(float)outPlot.Y*plotRadius);
                using(Pen b=new Pen(Theme.Teal,1.3f))g.DrawEllipse(b,p.X-3.5f,p.Y-3.5f,7,7);
                using(Pen b=new Pen(accent,2f))
                {
                    if(output.Length>.07){b.EndCap=LineCap.ArrowAnchor;g.DrawLine(b,new PointF(x,cy),q);}
                }
                using(Brush b=new SolidBrush(accent))g.FillEllipse(b,q.X-3.2f,q.Y-3.2f,6.4f,6.4f);
            }
            Theme.CenterText(g,name,HudBold,Theme.Text,new RectangleF(x-32,26,64,14));
            Theme.CenterText(g,settings.Enabled?L.T("DZ ")+(int)Math.Round(settings.Deadzone*100)+"%":L.T("OFF"),HudBold,
                settings.Enabled?accent:Theme.Muted,new RectangleF(x-36,99,72,16));
            Theme.CenterText(g,Shape(settings),HudSmall,Theme.Muted,new RectangleF(x-36,115,72,16));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.Clear(Theme.Bg);g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            if(options==null)return;
            if(options.Gamepad){
                g.ScaleTransform(Width/306f,Height/196f);
                Pad.Draw(g,new Rectangle(4,23,298,169),frame,left,right,accent);
                TextAt(g,"ControllerX",HudBold,accent,14,4,110,18);
                TextAt(g,demo?L.T("DEMO • PREVIEW"):frame==null?L.T("NO DEVICE"):outputLive?L.T("VIRTUAL LIVE"):L.T("FILTER PREVIEW"),HudSmall,Theme.Muted,154,4,148,18);
                return;
            }
            g.ScaleTransform((float)Width/BaseWidth,(float)Height/BaseHeight);
            Theme.RoundedStroke(g,Theme.Line,new RectangleF(.6f,.6f,BaseWidth-1.2f,BaseHeight-1.2f),17,1);
            using(Brush b=new SolidBrush(accent))g.FillEllipse(b,12,12,7,7);
            TextAt(g,"Smukk ControllerX",HudTitle,Theme.Text,23,5,157,22);
            string info=demo?L.T("DEMO • PREVIEW"):frame==null?L.T("NO DEVICE"):outputLive?L.T("VIRTUAL LIVE"):L.T("FILTER PREVIEW");
            Theme.CenterText(g,info,HudBold,frame==null?Theme.Muted:Theme.Teal,new RectangleF(265,6,130,20));
            Stick(g,L.T("L STICK"),43,frame==null?Vec.Zero:frame.Left,left,ls);
            Stick(g,L.T("R STICK"),114,frame==null?Vec.Zero:frame.Right,right,rs);
            using(Pen p=new Pen(Theme.Line))g.DrawLine(p,153,31,153,131);
            uint buttons=frame==null?0:frame.Buttons;
            if(frame==null||frame.XInput)
            {
                for(int i=0;i<6;i++)Chip(g,StandardNames[i],(buttons&StandardMasks[i])!=0,163+i*39,34,36,21);
                for(int i=6;i<14;i++)Chip(g,StandardNames[i],(buttons&StandardMasks[i])!=0,163+(i-6)*29.3f,62,26.5f,23);
                Trigger(g,"LT",frame==null?0:frame.LT,164,92,110);
                Trigger(g,"RT",frame==null?0:frame.RT,282,92,110);
                TextAt(g,L.T("○ Raw  •  → Filtered"),HudSmall,Theme.Muted,163,111,225,18);
            }
            else
            {
                for(int i=0;i<32;i++)Chip(g,(i+1).ToString(),(buttons&(1u<<i))!=0,163+(i%8)*29.3f,31+(i/8)*20,26.5f,17);
                string pov=frame.Pov>=36000?L.T("POV —"):("POV "+(frame.Pov/100.0).ToString("0.#")+"°");
                TextAt(g,pov+L.T("  ·  ○ Raw  → Filtered"),HudSmall,Theme.Muted,163,113,235,20);
            }
        }
    }
}
