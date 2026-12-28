using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace Smukk.ControllerX
{
    internal sealed class Pad : Control
    {
        public InputFrame Frame;
        public Vec LeftOut,RightOut;
        public Pad(){DoubleBuffered=true;ResizeRedraw=true;Dock=DockStyle.Fill;BackColor=Theme.Card;}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;
            using(Brush dots=new SolidBrush(Theme.Line))
                for(int y=10;y<Height;y+=18)for(int x=10;x<Width;x+=18)g.FillEllipse(dots,x,y,2,2);
            Draw(g,ClientRectangle,Frame,LeftOut,RightOut,Theme.Purple);
        }
        static void Disc(Graphics g,float x,float y,float r,Color c)
        {
            using(Brush b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,2*r,2*r);
        }
        static void Thumb(Graphics g,int x,int y,Vec v,Vec raw,Color accent,bool down)
        {
            v=MathUtil.UnitCircle(v);raw=MathUtil.UnitCircle(raw);
            Disc(g,x,y,33,Theme.Line);Disc(g,x,y,31,Theme.Bg);
            float a=x+18*(float)v.X,b=y-18*(float)v.Y;
            Disc(g,a,b,16,accent);Disc(g,a,b,14,down?accent:Theme.Field);
            Disc(g,a,b,5,accent);
            using(Pen p=new Pen(Theme.Teal,1.5f))g.DrawEllipse(p,x+18*(float)raw.X-8,y-18*(float)raw.Y-8,16,16);
        }
        static readonly Font face=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel);
        public static void Draw(Graphics g,Rectangle bounds,InputFrame f,Vec l,Vec r,Color accent)
        {
            if(bounds.Width<1||bounds.Height<1)return;
            GraphicsState old=g.Save();
            float s=Math.Min(bounds.Width/460f,bounds.Height/260f);
            g.TranslateTransform(bounds.X+bounds.Width/2f,bounds.Y+bounds.Height/2f);
            g.ScaleTransform(s,s);g.TranslateTransform(-230,-130);g.SmoothingMode=SmoothingMode.AntiAlias;
            bool ps=f!=null&&f.Sony;bool xbox=f==null||f.XInput;
            uint keys=f==null?0:f.Buttons;
            using(GraphicsPath body=new GraphicsPath())
            {
                body.AddBezier(62,70,76,30,112,28,149,38);
                body.AddBezier(149,38,190,47,270,47,311,38);
                body.AddBezier(311,38,348,28,384,30,398,70);
                body.AddBezier(398,70,435,178,455,290,389,240);
                body.AddBezier(389,240,350,207,353,174,309,178);
                body.AddLine(309,178,151,178);
                body.AddBezier(151,178,107,174,110,207,71,240);
                body.AddBezier(71,240,5,290,25,178,62,70);
                body.CloseFigure();
                for(int i=10;i>0;i-=2)using(Pen p=new Pen(Color.FromArgb(10,accent),i*2))g.DrawPath(p,body);
                using(Brush b=new LinearGradientBrush(new Point(0,30),new Point(0,235),Color.FromArgb(56,60,90),Color.FromArgb(17,19,33)))g.FillPath(b,body);
                using(Pen p=new Pen(Color.FromArgb(185,accent),2))g.DrawPath(p,body);
            }
            for(int i=0;i<2;i++){
                int x=i==0?80:298;
                double t=f==null?0:i==0?f.LT:f.RT;
                Theme.RoundFill(g,xbox&&(keys&(256<<i))!=0?accent:Theme.Line,new RectangleF(x,20,82,10),5);
                if(xbox&&t>0)Theme.RoundFill(g,Theme.Teal,new RectangleF(x,7,Math.Max(6,(float)t*82),6),3);
                Theme.RoundFill(g,xbox&&(keys&(32>>i))!=0?accent:Theme.Bg,new RectangleF(180+i*80,76,20,10),5);
            }
            if(ps)Theme.RoundFill(g,Theme.Bg,new RectangleF(195,57,70,42),10);Disc(g,230,78,16,Theme.Bg);Theme.CenterText(g,ps?"PS":"CX",face,accent,new RectangleF(214,62,32,32));
            Thumb(g,ps?178:111,ps?136:92,l,f==null?Vec.Zero:f.Left,accent,xbox&&(keys&64)!=0);
            Thumb(g,282,136,r,f==null?Vec.Zero:f.Right,accent,xbox&&(keys&128)!=0);
            if(xbox){
                for(int i=0;i<4;i++){
                    int dx=i==2?-1:i==3?1:0,dy=i==0?-1:i==1?1:0;
                    Theme.RoundFill(g,(keys&(1<<i))!=0?accent:Theme.Bg,new RectangleF((ps?102:169)+dx*16,(ps?83:127)+dy*16,18,18),4);
                    float x=350+(i==1?25:i==2?-25:0),y=92+(i==0?25:i==3?-25:0);
                    bool on=(keys&(4096<<i))!=0;
                    Disc(g,x,y,13,on?accent:Theme.Bg);
                    Theme.CenterText(g,(ps?"×○□△":"ABXY")[i].ToString(),face,on?Theme.Bg:Theme.Text,new RectangleF(x-13,y-13,26,26));
                }
            }else for(int i=0;i<32;i++)Disc(g,318+(i%8)*9,70+(i/8)*12,4,(keys&(1u<<i))!=0?accent:Theme.Bg);
            g.Restore(old);
        }
    }
}
