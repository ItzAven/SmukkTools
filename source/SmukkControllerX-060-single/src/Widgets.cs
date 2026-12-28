using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(11,13,22);
        public static readonly Color Card = Color.FromArgb(21,24,39);
        public static readonly Color Field = Color.FromArgb(33,38,57);
        public static readonly Color Line = Color.FromArgb(51,58,81);
        public static readonly Color Text = Color.FromArgb(242,240,247);
        public static readonly Color Muted = Color.FromArgb(166,177,204);
        public static readonly Color Purple = Color.FromArgb(176,155,255);
        public static readonly Color Teal = Color.FromArgb(70,234,203);
        public static readonly Color Orange = Color.FromArgb(238,188,126);
        public static readonly Color Accent = Color.FromArgb(176,155,255);
        public static readonly Color Ink=Color.FromArgb(24,20,37);
        public static readonly Color Selected=Color.FromArgb(54,46,87);
        public static readonly Font Small = new Font("Segoe UI", 9F);
        public static readonly Font Normal = new Font("Segoe UI", 10F);
        public static readonly Font Strong = new Font("Segoe UI Semibold", 10F);
        public static readonly Font Title = new Font("Segoe UI Semibold", 13F);

        public static Label Label(string t, Font f, Color c)
        {
            return new Label { Text=t, Font=f, ForeColor=c, AutoSize=true, BackColor=Color.Transparent, Margin=new Padding(0,0,8,0), Anchor=AnchorStyles.Left };
        }
        public static Button Button(string t, Action click, bool accent)
        {
            Button b = new SoftButton { Text=t, Font=Normal, ForeColor=accent?Ink:Text,
                BackColor=accent?Accent:Field, FlatStyle=FlatStyle.Flat,
                AutoSize=true, AutoSizeMode=AutoSizeMode.GrowAndShrink, Padding=new Padding(10,4,10,4),
                Margin=new Padding(0,0,8,0), Cursor=Cursors.Hand, Height=34, UseVisualStyleBackColor=false };
            b.FlatAppearance.BorderColor = accent?Purple:Line;
            b.FlatAppearance.MouseOverBackColor = accent?Color.FromArgb(200,177,255):Color.FromArgb(45,42,58);
            b.FlatAppearance.MouseDownBackColor = accent?Color.FromArgb(167,137,231):Color.FromArgb(54,48,75);
            b.Click += delegate { click(); };
            return b;
        }
        public static ChoiceBox Combo()
        {
            return new ChoiceBox { Font=Normal, BackColor=Field, ForeColor=Text, Margin=new Padding(0,0,8,0), Height=32 };
        }
        public static CheckBox Check(string text)
        {
            return new SoftCheck { Text=text, ForeColor=Text, BackColor=Color.Transparent, AutoSize=true, Font=Normal,
                Margin=new Padding(0,0,12,0), Anchor=AnchorStyles.Left, Cursor=Cursors.Hand };
        }
        public static Panel Panel(Color c, int pad)
        {
            return new SoftCard{BackColor=c,Padding=new Padding(pad),Dock=DockStyle.Fill,Margin=new Padding(0)};
        }
        public static void RoundFill(Graphics g, Color c, RectangleF r, float rad)
        {
            if (r.Width<=0 || r.Height<=0) return;
            rad=Math.Max(0,Math.Min(rad,Math.Min(r.Width,r.Height)/2f));
            using (SolidBrush b=new SolidBrush(c))
            {
                if(rad<1) {g.FillRectangle(b,r);return;}
                using (GraphicsPath p=new GraphicsPath())
                {
                    float d=rad*2;
                    p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);
                    p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);
                    p.CloseFigure();g.FillPath(b,p);
                }
            }
        }
        public static GraphicsPath RoundedPath(RectangleF r,float rad)
        {
            GraphicsPath p=new GraphicsPath();
            rad=Math.Max(0,Math.Min(rad,Math.Min(r.Width,r.Height)/2f));
            if(rad<1){p.AddRectangle(r);return p;}
            float d=rad*2;
            p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();
            return p;
        }
        public static void RoundedStroke(Graphics g, Color color, RectangleF r, float rad, float thickness)
        {
            if(r.Width<=0||r.Height<=0)return;
            using(GraphicsPath path=RoundedPath(r,rad))using(Pen p=new Pen(color,thickness))g.DrawPath(p,path);
        }
        public static void CenterText(Graphics g,string t,Font f,Color c,RectangleF rect)
        {
            using(Brush b=new SolidBrush(c))
            using(StringFormat format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter})
                g.DrawString(t,f,b,rect,format);
        }
        public static void Draw(Graphics g,string t,Font f,Color c,float x,float y)
        {
            using(Brush b=new SolidBrush(c)) g.DrawString(t,f,b,x,y);
        }
    }

    // Native controls keep keyboard navigation and click semantics; owner-painted visuals
    // remove the default square Windows chrome.
    internal sealed class SoftButton : Button
    {
        private bool hovered, down;
        public SoftButton()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(Parent==null?Theme.Bg:Parent.BackColor);
            Color fill=Enabled?(down?FlatAppearance.MouseDownBackColor:hovered?FlatAppearance.MouseOverBackColor:BackColor):Color.FromArgb(31,30,38);
            RectangleF r=new RectangleF(1,1,Math.Max(1,Width-2),Math.Max(1,Height-2));
            Theme.RoundFill(g,fill,r,10);
            Theme.RoundedStroke(g,Enabled?FlatAppearance.BorderColor:Theme.Line,r,10,1);
            if(Focused&&ShowFocusCues)Theme.RoundedStroke(g,Theme.Purple,new RectangleF(2,2,Math.Max(1,Width-4),Math.Max(1,Height-4)),10,1.5f);
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,Enabled?ForeColor:Color.FromArgb(100,97,111),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hovered=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hovered=false;down=false;Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=e.Button==MouseButtons.Left;Invalidate();}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);down=false;Invalidate();}
        protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);down=false;Invalidate();}
    }
    internal sealed class SoftCheck : CheckBox
    {
        public SoftCheck()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        public override Size GetPreferredSize(Size proposedSize)
        {
            Size t=TextRenderer.MeasureText(Text,Font);
            return new Size(t.Width+(int)(44*Math.Max(1,Font.Height/17f)),Math.Max(25,t.Height+4));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(Parent==null?Theme.Card:Parent.BackColor);
            float scale=Math.Max(1,Font.Height/17f), w=31*scale,h=16*scale,y=(Height-h)/2;
            Theme.RoundFill(g,Checked&&Enabled?Theme.Selected:Theme.Field,new RectangleF(1,y,w,h),h/2);
            if(!Checked||!Enabled)Theme.RoundedStroke(g,Theme.Line,new RectangleF(1,y,w,h),h/2,1);
            float d=h-5*scale;
            using(Brush b=new SolidBrush(Checked&&Enabled?Theme.Purple:Theme.Muted))
                g.FillEllipse(b,Checked?w-d-1:3.5f,y+(h-d)/2,d,d);
            TextRenderer.DrawText(g,Text,Font,new Rectangle((int)(w+9),0,Math.Max(1,Width-(int)(w+9)),Height),
                Enabled?Theme.Text:Theme.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
            if(Focused&&ShowFocusCues)Theme.RoundedStroke(g,Theme.Purple,new RectangleF(0,1,Width-1,Height-2),5,1);
        }
        protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
    }
    internal sealed class ChoiceBox : Control
    {
        public readonly List<object> Items=new List<object>();
        private int selected=-1;
        private int itemsRevision;
        private ContextMenuStrip menu;
        private bool updating,hover;
        public event EventHandler SelectedIndexChanged;
        public ChoiceBox()
        {
            Height=32;TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.ComboBox;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        }
        public int SelectedIndex
        {
            get{return selected>=0&&selected<Items.Count?selected:-1;}
            set
            {
                int next=value>=0&&value<Items.Count?value:-1;
                if(selected==next)return;selected=next;Invalidate();
                if(!updating&&SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);
            }
        }
        public object SelectedItem{get{return SelectedIndex>=0?Items[SelectedIndex]:null;}}
        public void BeginUpdate()
        {
            updating=true;selected=-1;itemsRevision++;
            // A device/profile list may change while a popup is visible.
            // Close it without disposing it; any queued click will be rejected.
            if(menu!=null&&!menu.IsDisposed&&menu.Visible)menu.Close();
        }
        public void EndUpdate(){updating=false;Invalidate();}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent==null?Theme.Bg:Parent.BackColor);
            RectangleF r=new RectangleF(1,1,Math.Max(1,Width-2),Math.Max(1,Height-2));
            Theme.RoundFill(g,Enabled&&hover?Color.FromArgb(42,40,55):Theme.Field,r,9);
            Theme.RoundedStroke(g,Focused?Theme.Purple:Theme.Line,r,9,1);
            string text=SelectedItem==null?L.T("Select…"):SelectedItem.ToString();
            TextRenderer.DrawText(g,text,Font,new Rectangle(10,0,Math.Max(1,Width-35),Height),Enabled?Theme.Text:Theme.Muted,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.Left);
            using(Pen p=new Pen(Enabled?Theme.Muted:Theme.Line,1.65f))
            {p.StartCap=p.EndCap=LineCap.Round;float x=Width-17,y=Height*.5f;g.DrawLines(p,new PointF[]{new PointF(x-4,y-2),new PointF(x,y+2),new PointF(x+4,y-2)});}
        }
        private void Open()
        {
            if(IsDisposed||Disposing||!Enabled||updating||Items.Count==0)return;
            // Keep the popup owned by this control for its entire lifetime.
            // Disposing in Closed is unsafe: WinForms may still be processing
            // ToolStripDropDown.OnItemClicked and restoring the owner window.
            if(menu==null||menu.IsDisposed)
                menu=new ContextMenuStrip{BackColor=Theme.Card,ForeColor=Theme.Text,ShowImageMargin=false,ShowCheckMargin=false,
                    Renderer=new ToolStripProfessionalRenderer(new DarkMenuColors())};
            if(menu.Visible)return;
            menu.MinimumSize=new Size(Width,0);
            // Old items are retired only on a subsequent open, never in the
            // item-click or popup-closed event stack.
            while(menu.Items.Count>0)
            {
                ToolStripItem old=menu.Items[0];menu.Items.RemoveAt(0);old.Dispose();
            }
            int revision=itemsRevision;
            for(int i=0;i<Items.Count;i++)
            {
                int index=i;
                object choice=Items[i];
                ToolStripMenuItem item=new ToolStripMenuItem((i==SelectedIndex?"✓  ":"    ")+(choice==null?"":choice.ToString())){ForeColor=Theme.Text,Font=Font};
                item.Click+=delegate{QueueSelection(index,choice,revision);};menu.Items.Add(item);
            }
            menu.Show(this,new Point(0,Height+3));
        }
        private void QueueSelection(int index,object choice,int revision)
        {
            if(IsDisposed||Disposing||!IsHandleCreated)return;
            // Dispatch the selection after WinForms finishes the click/close
            // sequence. User code is then free to rebuild or close a form.
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    if(IsDisposed||Disposing||!Enabled||updating||itemsRevision!=revision)return;
                    if(index<0||index>=Items.Count||!Object.ReferenceEquals(Items[index],choice))return;
                    SelectedIndex=index;
                });
            }
            catch(InvalidOperationException)
            {
                // BeginInvoke can race with the owner's HWND being destroyed.
                // There is nothing to select once the owner is gone.
                if(!IsDisposed&&!Disposing&&IsHandleCreated)throw;
            }
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing&&menu!=null)
            {
                ContextMenuStrip owned=menu;menu=null;
                // The selection callback is deferred, so disposal occurs outside
                // the popup's click/close event stack.
                owned.Dispose();
            }
            base.Dispose(disposing);
        }
        protected override void OnMouseClick(MouseEventArgs e){base.OnMouseClick(e);if(e.Button==MouseButtons.Left){Focus();Open();}}
        protected override bool IsInputKey(Keys k){Keys key=k&Keys.KeyCode;return key==Keys.Down||key==Keys.Up||key==Keys.Enter||key==Keys.Space||base.IsInputKey(k);}
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Space){Open();e.Handled=true;e.SuppressKeyPress=true;}
            else if(e.KeyCode==Keys.Down){SelectedIndex=Math.Min(Items.Count-1,SelectedIndex+1);e.Handled=true;}
            else if(e.KeyCode==Keys.Up){SelectedIndex=Math.Max(0,SelectedIndex-1);e.Handled=true;}
        }
        protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            if(!Enabled&&menu!=null&&!menu.IsDisposed&&menu.Visible)menu.Close();
            Invalidate();
        }
    }
    internal sealed class DarkMenuColors:ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground{get{return Theme.Card;}}
        public override Color MenuItemSelected{get{return Theme.Selected;}}
        public override Color MenuItemBorder{get{return Theme.Line;}}
        public override Color MenuBorder{get{return Theme.Line;}}
        public override Color ImageMarginGradientBegin{get{return Theme.Card;}}
        public override Color ImageMarginGradientMiddle{get{return Theme.Card;}}
        public override Color ImageMarginGradientEnd{get{return Theme.Card;}}
        public override Color SeparatorDark{get{return Theme.Line;}}
        public override Color SeparatorLight{get{return Theme.Line;}}
    }
    internal sealed class BrandMark : Control
    {
        public BrandMark(){Size=new Size(38,38);SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.Clear(Parent==null?Theme.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
            float w=Width,h=Height;Theme.RoundFill(g,Theme.Accent,new RectangleF(1,1,w-2,h-2),12);
            using(Pen p=new Pen(Theme.Ink,2.1f))
            {
                p.StartCap=p.EndCap=LineCap.Round;
                float x=w*.5f,y=h*.5f;
                using(GraphicsPath path=new GraphicsPath())
                {
                    path.AddBezier(x-5,y-7,x-16,y-10,x-17,y+14,x-9,y+10);
                    path.AddLine(x-9,y+10,x-4,y+5);path.AddLine(x-4,y+5,x+4,y+5);path.AddLine(x+4,y+5,x+9,y+10);
                    path.AddBezier(x+9,y+10,x+17,y+14,x+16,y-10,x+5,y-7);path.AddLine(x+5,y-7,x-5,y-7);g.DrawPath(p,path);
                }
                g.DrawLine(p,x-9,y-3,x-3,y-3);g.DrawLine(p,x-6,y-6,x-6,y);
            }
            using(Brush b=new SolidBrush(Theme.Ink)){g.FillEllipse(b,w*.65f,h*.39f,3,3);g.FillEllipse(b,w*.73f,h*.49f,3,3);}
        }
    }

    internal sealed class SoftCard : Panel
    {
        public SoftCard(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);}
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if(Width>0&&Height>0)
            {
                Region old=Region;
                using(GraphicsPath p=Theme.RoundedPath(new RectangleF(0,0,Width,Height),17))Region=new Region(p);
                if(old!=null)old.Dispose();
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
            Theme.RoundedStroke(e.Graphics,Theme.Line,new RectangleF(.5f,.5f,Width-1,Height-1),17,1);
        }
    }

    internal sealed class RangeSlider : Control
    {
        private int value, min, max;
        public event EventHandler ValueChanged;
        public RangeSlider(int minValue,int maxValue,string accessibility)
        {
            min=minValue;max=maxValue;value=min;
            AccessibleName=accessibility;AccessibleRole=AccessibleRole.Slider;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
            TabStop=true;Height=22;Dock=DockStyle.Fill;Cursor=Cursors.Hand;BackColor=Theme.Card;
        }
        public int Value
        {
            get { return value; }
            set {
                int n=Math.Max(min,Math.Min(max,value));
                if(n==this.value)return;
                this.value=n;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);
            }
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
            float left=9,right=Math.Max(left+1,Width-9),y=Height/2f, x=left+(right-left)*(value-min)/(max-min);
            Theme.RoundFill(g,Theme.Line,new RectangleF(left,y-2.5f,right-left,5),2.5f);
            Theme.RoundFill(g,Enabled?Theme.Purple:Theme.Muted,new RectangleF(left,y-2.5f,x-left,5),2.5f);
            using(Brush b=new SolidBrush(Enabled?Theme.Purple:Theme.Muted))g.FillEllipse(b,x-6,y-6,12,12);
            
            if(Focused){using(Pen p=new Pen(Theme.Purple,1.5f))g.DrawEllipse(p,x-7,y-7,14,14);}
        }
        private void UpdateValue(int x)
        {
            Value=min+(int)Math.Round((max-min)*MathUtil.Clamp((x-9.0)/Math.Max(1,Width-18),0,1));
        }
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;UpdateValue(e.X);}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)UpdateValue(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Capture=false;}
        protected override bool IsInputKey(Keys keyData)
        {
            Keys k=keyData&Keys.KeyCode;
            return k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down||k==Keys.Home||k==Keys.End||base.IsInputKey(keyData);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Down){Value-=1;e.Handled=true;}
            if(e.KeyCode==Keys.Right||e.KeyCode==Keys.Up){Value+=1;e.Handled=true;}
            if(e.KeyCode==Keys.Home){Value=min;e.Handled=true;}
            if(e.KeyCode==Keys.End){Value=max;e.Handled=true;}
        }
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    }

    internal sealed class SettingRow : TableLayoutPanel
    {
        public readonly RangeSlider Slider;
        private Label number;
        private Func<int,string> format;
        public SettingRow(string name,int min,int max,Func<int,string> formatter)
        {
            format=formatter;Dock=DockStyle.Fill;Margin=new Padding(0);Padding=new Padding(0);
            ColumnCount=2;RowCount=2;ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,70));
            RowStyles.Add(new RowStyle(SizeType.Absolute,20));RowStyles.Add(new RowStyle(SizeType.Percent,100));
            Label label=Theme.Label(name,Theme.Small,Theme.Text);
            number=Theme.Label(format(min),Theme.Strong,Theme.Purple);number.AutoSize=false;number.Dock=DockStyle.Fill;number.TextAlign=ContentAlignment.MiddleRight;
            Slider=new RangeSlider(min,max,name);
            Controls.Add(label,0,0);Controls.Add(number,1,0);Controls.Add(Slider,0,1);SetColumnSpan(Slider,2);
            Slider.ValueChanged+=delegate{number.Text=format(Slider.Value);};
        }
        public void SetValue(int n){Slider.Value=n;number.Text=format(Slider.Value);}
    }

    internal sealed class StickView : Control
    {
        public string Heading;
        public Vec Raw, Filtered;
        public StickSettings Settings = new StickSettings();
        public bool Demo;
        public event Action<Vec> DemoChanged;
        public StickView(string heading)
        {
            Heading=heading;Dock=DockStyle.Fill;BackColor=Theme.Card;Margin=new Padding(2);
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        }
        private float Radius { get { return Math.Max(12,Math.Min(Width-34,Height-92)*.5f); } }
        private PointF Center { get { return new PointF(Width*.5f, 35+(Height-85)*.5f); } }
        private PointF Point(Vec v,PointF c,float r){return new PointF(c.X+(float)v.X*r,c.Y-(float)v.Y*r);}
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
            Theme.Draw(g,Heading,Theme.Title,Theme.Text,7,5);
            if(Demo)Theme.Draw(g,L.T("Drag"),Theme.Small,Theme.Teal,Math.Max(7,Width-45),9);
            float r=Radius;PointF c=Center;
            using(Brush b=new SolidBrush(Theme.Bg))g.FillEllipse(b,c.X-r,c.Y-r,r*2,r*2);
            using(Pen p=new Pen(Theme.Line))
            {
                for(int i=1;i<=2;i++){float rr=r*i/2f;g.DrawEllipse(p,c.X-rr,c.Y-rr,2*rr,2*rr);}
                g.DrawLine(p,c.X-r,c.Y,c.X+r,c.Y);g.DrawLine(p,c.X,c.Y-r,c.X,c.Y+r);
            }
            if(Settings.Enabled)
            {
                float dz=r*(float)Settings.Deadzone;
                PointF dc=Point(new Vec(Settings.CenterX,Settings.CenterY),c,r);
                GraphicsState zoneState=g.Save();
                using(GraphicsPath zoneClip=new GraphicsPath()){zoneClip.AddEllipse(c.X-r,c.Y-r,r*2,r*2);g.SetClip(zoneClip);}
                using(Brush b=new SolidBrush(Color.FromArgb(48,Theme.Purple)))
                {
                    if(Settings.Shape==DeadzoneShape.Square)Theme.RoundFill(g,Color.FromArgb(48,Theme.Purple),new RectangleF(dc.X-dz,dc.Y-dz,dz*2,dz*2),0);
                    else if(Settings.Shape==DeadzoneShape.Axial)
                    {
                        GraphicsState state=g.Save();
                        using(GraphicsPath path=new GraphicsPath()){path.AddEllipse(c.X-r,c.Y-r,r*2,r*2);g.SetClip(path);}
                        g.FillRectangle(b,dc.X-dz,c.Y-r,dz*2,r*2);g.FillRectangle(b,c.X-r,dc.Y-dz,r*2,dz*2);
                        g.Restore(state);
                    }
                    else g.FillEllipse(b,dc.X-dz,dc.Y-dz,dz*2,dz*2);
                }
                g.Restore(zoneState);
                if(Settings.Outer>0)
                {
                    float rr=r*(float)(1-Settings.Outer);
                    using(Pen p=new Pen(Color.FromArgb(155,Theme.Purple))){p.DashStyle=DashStyle.Dash;g.DrawEllipse(p,c.X-rr,c.Y-rr,rr*2,rr*2);}
                }
            }
            // Keep the full marker (including its outline) inside the circle.
            float plotRadius=Math.Max(0,r-8);
            PointF raw=Point(MathUtil.UnitCircle(Raw),c,plotRadius), output=Point(MathUtil.UnitCircle(Filtered),c,plotRadius);
            using(Pen p=new Pen(Color.FromArgb(105,Theme.Teal),1.5f))g.DrawLine(p,c,raw);
            using(Pen p=new Pen(Color.FromArgb(166,Theme.Purple),2f))
            {
                if(Filtered.Length>.05){p.EndCap=LineCap.ArrowAnchor;g.DrawLine(p,c,output);}
            }
            using(Pen p=new Pen(Theme.Teal,2))g.DrawEllipse(p,raw.X-6,raw.Y-6,12,12);
            using(Brush b=new SolidBrush(Theme.Purple))g.FillEllipse(b,output.X-5,output.Y-5,10,10);
            Theme.Draw(g,String.Format(L.T("IN   X {0:+0.00;-0.00;0.00}   Y {1:+0.00;-0.00;0.00}"),Raw.X,Raw.Y),Theme.Small,Theme.Teal,7,Height-43);
            Theme.Draw(g,String.Format(L.T("OUT X {0:+0.00;-0.00;0.00}   Y {1:+0.00;-0.00;0.00}"),Filtered.X,Filtered.Y),Theme.Small,Theme.Purple,7,Height-23);
        }
        private void DemoAt(MouseEventArgs e)
        {
            if(!Demo||DemoChanged==null)return;
            PointF c=Center;Vec v=new Vec((e.X-c.X)/Radius,(c.Y-e.Y)/Radius);
            if(v.Length>1)v=new Vec(v.X/v.Length,v.Y/v.Length);
            DemoChanged(v);
        }
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(Demo&&e.Button==MouseButtons.Left){Capture=true;DemoAt(e);}}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)DemoAt(e);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(Capture){Capture=false;if(DemoChanged!=null)DemoChanged(Vec.Zero);}}
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture&&DemoChanged!=null)DemoChanged(Vec.Zero);}
    }

    internal sealed class CurveView : Control
    {
        public StickSettings Settings = new StickSettings();
        public double RawMagnitude;
        public CurveView()
        {
            Dock=DockStyle.Fill;Margin=new Padding(0);BackColor=Theme.Card;
            SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
            Theme.RoundFill(g,Theme.Bg,new RectangleF(0,0,Width,Height),12);
            float l=35,t=10,w=Math.Max(1,Width-49),h=Math.Max(1,Height-31);
            using(Pen p=new Pen(Theme.Line))
                for(int i=0;i<=4;i++){float x=l+w*i/4f,y=t+h*i/4f;g.DrawLine(p,x,t,x,t+h);g.DrawLine(p,l,y,l+w,y);}
            using(Pen p=new Pen(Theme.Muted,1)){p.DashStyle=DashStyle.Dash;g.DrawLine(p,l,t+h,l+w,t);}
            PointF[] points=new PointF[151];
            for(int i=0;i<points.Length;i++)
            {
                double x=(double)i/(points.Length-1),y=Settings.Enabled?MathUtil.Response(x,Settings):x;
                points[i]=new PointF(l+(float)x*w,t+h-(float)y*h);
            }
            using(Pen p=new Pen(Theme.Purple,2.4f)) g.DrawLines(p,points);
            float m=(float)MathUtil.Clamp(RawMagnitude,0,1);
            float o=(float)(Settings.Enabled?MathUtil.Response(m,Settings):m);
            using(Brush b=new SolidBrush(Theme.Teal))g.FillEllipse(b,l+m*w-4,t+h-o*h-4,8,8);
            Theme.Draw(g,"100%",Theme.Small,Theme.Muted,0,t-4);
            Theme.Draw(g,"0",Theme.Small,Theme.Muted,15,t+h-8);
            Theme.Draw(g,L.T("Input  →"),Theme.Small,Theme.Muted,l+w-62,t+h+2);
        }
    }

    internal sealed class ButtonView : Control
    {
        public InputFrame Frame;
        public bool XInputMode = true;
        private static readonly string[] Names={"A","B","X","Y","LB","RB","View","Menu","L3","R3","↑","↓","←","→"};
        private static readonly string[] SonyLabels={"×","○","□","△","L1","R1","Share","Opt","L3","R3","↑","↓","←","→"};
        private static readonly uint[] Masks={0x1000,0x2000,0x4000,0x8000,0x100,0x200,0x20,0x10,0x40,0x80,1,2,4,8};
        public ButtonView()
        {
            Dock=DockStyle.Fill;Margin=new Padding(0);BackColor=Theme.Card;
            SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
        }
        private void Chip(Graphics g,string name,bool on,float x,float y,float w,float h)
        {
            Theme.RoundFill(g,on?Theme.Purple:Theme.Field,new RectangleF(x,y,w,h),7);
            using(Brush b=new SolidBrush(on?Theme.Bg:Theme.Muted))
            using(StringFormat f=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                g.DrawString(name,Theme.Small,b,new RectangleF(x,y,w,h),f);
        }
        private void Bar(Graphics g,string name,double value,float x,float y,float w)
        {
            Theme.Draw(g,name,Theme.Small,Theme.Muted,x,y-2);
            float left=x+30;
            Theme.RoundFill(g,Theme.Field,new RectangleF(left,y+4,Math.Max(1,w-35),8),4);
            Theme.RoundFill(g,Theme.Teal,new RectangleF(left,y+4,Math.Max(0,w-35)*(float)MathUtil.Clamp(value,0,1),8),4);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(BackColor);
            bool standard=Frame!=null?Frame.XInput:XInputMode;
            uint buttons=Frame!=null?Frame.Buttons:0;
            Theme.Draw(g,L.T("Button test"),Theme.Title,Theme.Text,6,1);
            int cols=standard?7:8, count=standard?Names.Length:32;
            float w=Math.Max(20,(Width-12-(cols-1)*5f)/cols);
            float y=27,h=standard?27:18;
            for(int i=0;i<count;i++)
            {
                uint mask=standard?Masks[i]:1u<<i;
                Chip(g,standard?(Frame!=null&&Frame.Sony?SonyLabels[i]:Names[i]):(i+1).ToString(),(buttons&mask)!=0,6+(i%cols)*(w+5),y+(i/cols)*(h+4),w,h);
            }
            float bottom=y+(float)Math.Ceiling((double)count/cols)*(h+4)+2;
            if(standard)
            {
                Bar(g,"LT",Frame!=null?Frame.LT:0,6,bottom,Width*.5f-9);
                Bar(g,"RT",Frame!=null?Frame.RT:0,Width*.5f+2,bottom,Width*.5f-9);
            }
            else
            {
                uint pov=Frame!=null?Frame.Pov:65535;
                Theme.Draw(g,pov>=36000?L.T("POV: centered / unavailable"):"POV: "+(pov/100.0).ToString("0.#")+"°",Theme.Small,Theme.Muted,6,bottom);
            }
        }
    }
}
