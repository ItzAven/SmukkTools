using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    internal sealed class AdvancedForm:Form
    {
        public readonly StickSettings Working;
        private readonly List<SettingRow> sliders=new List<SettingRow>();
        private readonly List<Func<double>> readers=new List<Func<double>>();
        private CheckBox custom;
        private EditableCurveView plot;
        private Label pointInfo;
        private bool syncing;
        public AdvancedForm(StickSettings original,bool right)
        {
            Working=original.Clone();Working.Normalize();
            Text="ControllerX · "+(right?L.T("Right"):L.T("Left"))+L.T(" advanced tuning");
            BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Normal;
            StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;ShowInTaskbar=false;
            AutoScaleMode=AutoScaleMode.Font;ClientSize=new Size(850,590);
            TableLayoutPanel shell=Grid(1,3,Theme.Bg);shell.Padding=new Padding(17);
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            shell.RowStyles.Add(new RowStyle(SizeType.Absolute,45));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
            Controls.Add(shell);
            Label title=Theme.Label((right?L.T("Right"):L.T("Left"))+L.T(" stick  ·  Advanced"),Theme.Title,Theme.Text);title.Dock=DockStyle.Fill;shell.Controls.Add(title,0,0);
            TableLayoutPanel content=Grid(2,1,Theme.Bg);content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,47));content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,53));content.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.Controls.Add(content,0,1);
            Panel geo=Theme.Panel(Theme.Card,13);geo.Margin=new Padding(0,0,7,0);content.Controls.Add(geo,0,0);
            TableLayoutPanel left=Grid(1,9,Theme.Card);left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Row(left,29);for(int i=0;i<8;i++)Row(left,44);geo.Controls.Add(left);
            left.Controls.Add(Theme.Label(L.T("Geometry and edge response"),Theme.Strong,Theme.Text),0,0);
            Add(left,1,L.T("Outer edge X"),0,35,delegate{return Working.OuterX;},delegate(double x){Working.OuterX=x;});
            Add(left,2,L.T("Outer edge Y"),0,35,delegate{return Working.OuterY;},delegate(double x){Working.OuterY=x;});
            Add(left,3,L.T("Horizontal sensitivity"),50,150,delegate{return Working.XGain;},delegate(double x){Working.XGain=x;});
            Add(left,4,L.T("Vertical sensitivity"),50,150,delegate{return Working.YGain;},delegate(double x){Working.YGain=x;});
            Add(left,5,L.T("Axial mix"),0,100,delegate{return Working.AxialMix;},delegate(double x){Working.AxialMix=x;});
            Add(left,6,L.T("Hybrid cross width"),0,150,delegate{return Working.CrossWidth;},delegate(double x){Working.CrossWidth=x;});
            Add(left,7,L.T("Diagonal stability"),0,100,delegate{return Working.Diagonal;},delegate(double x){Working.Diagonal=x;});
            Add(left,8,L.T("Maximum axis output"),50,100,delegate{return Working.OutputCap;},delegate(double x){Working.OutputCap=x;});

            Panel stability=Theme.Panel(Theme.Card,13);stability.Margin=new Padding(7,0,0,0);content.Controls.Add(stability,1,0);
            TableLayoutPanel rightCol=Grid(1,8,Theme.Card);rightCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            Row(rightCol,29);Row(rightCol,43);Row(rightCol,43);Row(rightCol,43);Row(rightCol,34);
            rightCol.RowStyles.Add(new RowStyle(SizeType.Percent,100));Row(rightCol,23);Row(rightCol,38);stability.Controls.Add(rightCol);
            rightCol.Controls.Add(Theme.Label(L.T("Stability and custom response"),Theme.Strong,Theme.Text),0,0);
            Add(rightCol,1,L.T("Center smoothing"),0,90,delegate{return Working.CenterSmoothing;},delegate(double x){Working.CenterSmoothing=x;});
            Add(rightCol,2,L.T("Edge smoothing X"),0,90,delegate{return Working.EdgeSmoothingX;},delegate(double x){Working.EdgeSmoothingX=x;});
            Add(rightCol,3,L.T("Edge smoothing Y"),0,90,delegate{return Working.EdgeSmoothingY;},delegate(double x){Working.EdgeSmoothingY=x;});
            custom=Theme.Check(L.T("Custom response curve"));custom.CheckedChanged+=delegate{if(!syncing){Working.CustomCurve=custom.Checked;plot.Invalidate();}};rightCol.Controls.Add(custom,0,4);
            plot=new EditableCurveView(Working);plot.Changed+=delegate{UpdateCurveText();};rightCol.Controls.Add(plot,0,5);
            pointInfo=Theme.Label(L.T("Drag the three points in the graph."),Theme.Small,Theme.Muted);pointInfo.AutoSize=false;pointInfo.Dock=DockStyle.Fill;rightCol.Controls.Add(pointInfo,0,6);
            FlowLayoutPanel curves=Flow();curves.BackColor=Theme.Card;
            curves.Controls.Add(Theme.Button(L.T("Linear"),delegate{SetCurve(.25,.5,.75);},false));
            curves.Controls.Add(Theme.Button(L.T("Fine aim"),delegate{SetCurve(.09,.30,.62);},false));
            curves.Controls.Add(Theme.Button(L.T("Fast"),delegate{SetCurve(.43,.69,.87);},false));
            rightCol.Controls.Add(curves,0,7);
            FlowLayoutPanel actions=Flow();actions.Padding=new Padding(0,8,0,0);
            actions.Controls.Add(Theme.Button(L.T("Apply"),delegate{Working.Normalize();DialogResult=DialogResult.OK;Close();},true));
            actions.Controls.Add(Theme.Button(L.T("Cancel"),delegate{DialogResult=DialogResult.Cancel;Close();},false));
            actions.Controls.Add(Theme.Button(L.T("Reset advanced"),delegate{Working.ResetAdvanced();LoadValues();},false));
            shell.Controls.Add(actions,0,2);
            LoadValues();
        }
        private static TableLayoutPanel Grid(int cols,int rows,Color bg)
        {return new TableLayoutPanel{ColumnCount=cols,RowCount=rows,Dock=DockStyle.Fill,BackColor=bg,Margin=new Padding(0),Padding=new Padding(0)};}
        private static void Row(TableLayoutPanel t,int h){t.RowStyles.Add(new RowStyle(SizeType.Absolute,h));}
        private static FlowLayoutPanel Flow(){return new FlowLayoutPanel{Dock=DockStyle.Fill,BackColor=Theme.Bg,WrapContents=false,Margin=new Padding(0),Padding=new Padding(0)};}
        private void Add(TableLayoutPanel grid,int row,string name,int min,int max,Func<double> get,Action<double> set)
        {
            SettingRow r=new SettingRow(name,min,max,delegate(int n){return n+"%";});
            sliders.Add(r);readers.Add(get);grid.Controls.Add(r,0,row);
            r.Slider.ValueChanged+=delegate{if(!syncing){set(r.Slider.Value/100.0);if(plot!=null)plot.Invalidate();}};
        }
        private void LoadValues()
        {
            syncing=true;
            for(int i=0;i<sliders.Count;i++)sliders[i].SetValue((int)Math.Round(readers[i]()*100));
            custom.Checked=Working.CustomCurve;syncing=false;plot.Invalidate();UpdateCurveText();
        }
        private void SetCurve(double y1,double y2,double y3)
        {
            Working.ResetCurve();Working.CurveY1=y1;Working.CurveY2=y2;Working.CurveY3=y3;
            Working.CustomCurve=true;LoadValues();
        }
        private void UpdateCurveText()
        {
            pointInfo.Text=String.Format("P1 {0:P0}/{1:P0}   P2 {2:P0}/{3:P0}   P3 {4:P0}/{5:P0}",
                Working.CurveX1,Working.CurveY1,Working.CurveX2,Working.CurveY2,Working.CurveX3,Working.CurveY3);
        }
    }

    internal sealed class EditableCurveView:Control
    {
        private readonly StickSettings settings;
        private int drag=-1;
        public event Action Changed;
        public EditableCurveView(StickSettings s)
        {
            settings=s;Dock=DockStyle.Fill;BackColor=Theme.Card;Margin=new Padding(0,0,0,4);
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
            Cursor=Cursors.Cross;
        }
        private RectangleF Plot{get{return new RectangleF(29,12,Math.Max(1,Width-43),Math.Max(1,Height-35));}}
        private PointF P(double x,double y){RectangleF r=Plot;return new PointF(r.Left+(float)x*r.Width,r.Bottom-(float)y*r.Height);}
        private PointF HandlePoint(int i)
        {
            if(i==0)return P(settings.CurveX1,settings.CurveY1);
            if(i==1)return P(settings.CurveX2,settings.CurveY2);
            return P(settings.CurveX3,settings.CurveY3);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g=e.Graphics;g.Clear(Theme.Card);g.SmoothingMode=SmoothingMode.AntiAlias;
            Theme.RoundFill(g,Theme.Bg,new RectangleF(1,1,Width-2,Height-2),11);
            RectangleF r=Plot;
            using(Pen p=new Pen(Theme.Line))for(int i=0;i<=4;i++){float x=r.Left+r.Width*i/4,y=r.Top+r.Height*i/4;g.DrawLine(p,x,r.Top,x,r.Bottom);g.DrawLine(p,r.Left,y,r.Right,y);}
            using(Pen p=new Pen(Theme.Muted,1)){p.DashStyle=DashStyle.Dash;g.DrawLine(p,P(0,0),P(1,1));}
            PointF[] curve=new PointF[101];
            for(int i=0;i<curve.Length;i++){double x=i/100.0;curve[i]=P(x,MathUtil.CurveValue(x,settings));}
            using(Pen p=new Pen(Theme.Purple,2.4f))g.DrawLines(p,curve);
            if(settings.CustomCurve)
                for(int i=0;i<3;i++){PointF q=HandlePoint(i);using(Brush b=new SolidBrush(Theme.Purple))g.FillEllipse(b,q.X-5,q.Y-5,10,10);using(Pen p=new Pen(Theme.Ink,1.4f))g.DrawEllipse(p,q.X-5,q.Y-5,10,10);}
            Theme.Draw(g,"1",Theme.Small,Theme.Muted,9,5);Theme.Draw(g,"0",Theme.Small,Theme.Muted,9,r.Bottom-8);
            Theme.Draw(g,settings.CustomCurve?L.T("Drag points"):L.T("Enable the custom curve to edit"),Theme.Small,Theme.Muted,30,r.Bottom+3);
        }
        private void DragAt(MouseEventArgs e)
        {
            if(drag<0)return;RectangleF r=Plot;
            settings.SetCurvePoint(drag,(e.X-r.Left)/r.Width,(r.Bottom-e.Y)/r.Height);Invalidate();if(Changed!=null)Changed();
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);if(!settings.CustomCurve||e.Button!=MouseButtons.Left)return;
            double best=200;drag=-1;
            for(int i=0;i<3;i++){PointF q=HandlePoint(i);double d=(q.X-e.X)*(q.X-e.X)+(q.Y-e.Y)*(q.Y-e.Y);if(d<best){best=d;drag=i;}}
            if(drag>=0){Capture=true;DragAt(e);}
        }
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)DragAt(e);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);drag=-1;Capture=false;}
        protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)drag=-1;}
    }
}
