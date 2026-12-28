using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace Smukk.ControllerX {
 internal static class Motors {
   [DllImport("xinput1_4.dll")] static extern uint XInputSetState(uint i,ref uint m);
   [DllImport("xinput1_4.dll")] static extern uint XInputGetBatteryInformation(uint i,byte type,out ushort state);
   static readonly System.Threading.Timer[] timers=new System.Threading.Timer[4];
   static readonly int[] generation=new int[4];
   internal static bool Set(DeviceInfo d,int left,int right,int duration){
     if(d==null||!d.XInput)return false;
     if(d.PS!=null){d.PS.Vibrate(left,right,duration);return !d.PS.OutputError;}
     uint i=d.Index;if(i>=4)return false;
     lock(timers){
       try{
         uint m=(uint)(left*257)|((uint)(right*257)<<16);
         if(XInputSetState(i,ref m)!=0)return false;
         int key=++generation[i];if(timers[i]!=null)timers[i].Dispose();
         if(m!=0)timers[i]=new System.Threading.Timer(delegate(object x){
           lock(timers){if(generation[i]==key){uint off=0;try{XInputSetState(i,ref off);}catch{}}}
         },null,duration,-1);
         return true;
       }catch{return false;}
     }
   }
   internal static string Power(DeviceInfo d,bool hu){
     if(d==null||!d.XInput)return "—";
     if(d.PS!=null)return d.PS.Battery<0?"—":"~"+d.PS.Battery+"%";
     try{
       ushort b;if(XInputGetBatteryInformation(d.Index,0,out b)!=0)return "—";
       if((b&255)==1)return "USB";
       if((b&255)==0||(b&255)==255)return "—";
       return (hu?new[]{"üres","kevés","közepes","tele"}:new[]{"empty","low","medium","full"})[(b>>8)&3];
     }catch{return "—";}
   }
 }
 internal sealed partial class MainForm {
    Form lab;string lastLinked;
    void AutoLink(string id){
      if(lastLinked==id)return;
      lastLinked=id;string name;
      if(calibrating||!state.Links.TryGetValue(id,out name))return;
      Profile p=state.Profiles.Find(delegate(Profile x){return x.Name==name;});
      if(p!=null){state.Current=p.Clone();ResetFilters();SyncSettings();SyncProfiles(name);MarkDirty();}
    }
    void OpenLab(){
      if(lab!=null&&!lab.IsDisposed){lab.Activate();return;}
      lab=new Lab(this);lab.Show(this);
    }
    sealed class Lab:Form {
      readonly MainForm owner;readonly bool hu;
      readonly Timer pulse=new Timer{Interval=33};
      readonly Pad preview=new Pad();
      Timing local=new Timing(); readonly double[] demoTrace=new double[145];
      readonly Plot graph=new Plot();
      readonly Label device,stats,drift,result;
      readonly TrackBar low,high;
      readonly ComboBox profiles;
      DeviceInfo previous;long seen;
      double maxL,maxR;int count;
      Stopwatch sample=new Stopwatch();
      string T(string en,string h){return hu?h:en;}
      Label LabelAt(string text,int x,int y,int w,int h,Color c,float size){
        var label=new Label{Text=text,ForeColor=c,Font=new Font("Segoe UI",size),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
        label.SetBounds(x,y,w,h);Controls.Add(label);return label;
      }
      Button Btn(string name,int x,int y,int w,Action action){
        Button b=Theme.Button(name,action,true);b.AutoSize=false;b.SetBounds(x,y,w,38);Controls.Add(b);return b;
      }
      TrackBar Slider(int x,int y){
        var tr=new TrackBar{Maximum=100,Value=30,TickFrequency=10,BackColor=Theme.Bg};tr.SetBounds(x,y,176,42);Controls.Add(tr);return tr;
      }
      public Lab(MainForm parent){
        owner=parent;hu=owner.state.Language=="hu";BackColor=Theme.Bg;ForeColor=Theme.Text;
        Text="Controller Studio  ·  0.6.0";StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
        ClientSize=new Size(866,580);AutoScroll=true;Icon=parent.Icon;AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
        LabelAt("CONTROLLER   /   STUDIO",22,10,345,48,Theme.Purple,17);
        device=LabelAt("",380,11,460,44,Theme.Teal,11);
        preview.Dock=DockStyle.None;preview.SetBounds(22,70,402,240);Controls.Add(preview);
        LabelAt(T("Connection monitor","Kapcsolatfigyelő"),452,64,380,34,Theme.Text,14);
        stats=LabelAt("",452,99,390,64,Theme.Teal,10);
        graph.SetBounds(452,168,390,94);Controls.Add(graph);
        LabelAt(T("Report spacing and host-side sample age. Not end-to-end delay.","Jelentésköz és a minta kora a gépen. A teljes késést nem méri."),452,264,390,46,Theme.Muted,9);
        LabelAt("VIBRATION LAB",22,324,210,29,Theme.Purple,11);
        LabelAt(T("Left","Bal"),22,357,80,28,Theme.Text,10);low=Slider(98,356);
        LabelAt(T("Right","Jobb"),22,405,80,28,Theme.Text,10);high=Slider(98,404);
        Btn(T("Pulse","Rezgés"),284,367,139,delegate{
          bool ok=!owner.demo&&owner.frame!=null&&Motors.Set(owner.SelectedDevice,low.Value*255/100,high.Value*255/100,450);
          result.Text=ok?"450 ms   ·   "+low.Value+"% / "+high.Value+"%":T("No supported controller","Nincs támogatott kontroller");
        });
        LabelAt("STICK DRIFT",452,324,200,29,Theme.Purple,11);
        Btn(T("Test · 5 s","Teszt · 5 mp"),691,321,151,delegate{
          if(owner.frame==null||owner.demo){drift.Text=T("Connect a controller.","Csatlakoztass kontrollert.");return;}
          maxL=maxR=0;count=0;sample.Restart();
        });
        drift=LabelAt(T("Release both sticks before starting.","Teszt előtt engedd el mindkét kart."),452,365,390,74,Theme.Text,10);
        LabelAt(T("SMART PROFILES   /   choose a saved profile","OKOS PROFILOK   /   válassz mentett profilt"),22,454,800,32,Theme.Purple,11);
        profiles=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=Theme.Field,ForeColor=Theme.Text,Font=Theme.Normal};profiles.SetBounds(22,496,306,35);Controls.Add(profiles);
        profiles.DropDown+=delegate{RefreshProfiles();};RefreshProfiles();
        Btn(T("Link profile","Társítás"),345,490,165,delegate{
          DeviceInfo d=owner.SelectedDevice;
          if(owner.demo||d==null||owner.session!=null||profiles.SelectedIndex<0){result.Text=T("Stop output and select a saved profile.","Állítsd le a kimenetet és válassz mentett profilt.");return;}
          owner.state.Links[d.Id]=profiles.Text;owner.MarkDirty();result.Text=T("Loads on next connection • ","Következő kapcsolódáskor betöltődik • ")+profiles.Text;
        });
        Btn(T("Unlink","Leválasztás"),522,490,150,delegate{
          if(owner.SelectedDevice!=null){owner.state.Links.Remove(owner.SelectedDevice.Id);owner.MarkDirty();result.Text=T("Unlinked","Társítás törölve");}
        });
        result=LabelAt("",22,533,820,38,Theme.Muted,10);
        pulse.Tick+=delegate{RefreshLab();};pulse.Start();FormClosed+=delegate{pulse.Dispose();};
      }
      void RefreshProfiles(){
        profiles.Items.Clear();foreach(Profile p in owner.state.Profiles)profiles.Items.Add(p.Name);
        string name;if(previous!=null&&owner.state.Links.TryGetValue(previous.Id,out name))profiles.SelectedItem=name;
      }
      void RefreshLab(){
        DeviceInfo d=owner.demo?null:owner.SelectedDevice;InputFrame f=owner.frame;
        if(previous!=d){previous=d;local=new Timing();sample.Reset();drift.Text=T("Release sticks before testing.","Teszt előtt engedd el a karokat.");RefreshProfiles();result.Text="";seen=0;}
        preview.Frame=f;preview.LeftOut=owner.leftView.Filtered;preview.RightOut=owner.rightView.Filtered;preview.Invalidate();
        device.Text=owner.demo?"DEMO":d==null?T("No device","Nincs eszköz")+"  "+Sony.Error:d.Name+"   /   "+Motors.Power(d,hu);
        if(d!=null&&d.PS!=null&&d.PS.FeedbackReady)device.Text+="   ·   RUMBLE";
        if(d!=null&&d.PS!=null&&d.PS.OutputError)result.Text=T("Vibration write failed.","Sikertelen rezgésvezérlés.");
        if(owner.demo){
          stats.Text=T("DEMO    /    Trigger movement","DEMÓ    /    Ravaszmozgás");
          Array.Copy(demoTrace,1,demoTrace,0,demoTrace.Length-1);
          demoTrace[demoTrace.Length-1]=f==null?0:f.LT*8;
          sample.Reset();graph.Set(demoTrace);return;
        }
        if(f==null||d==null){stats.Text="—";sample.Reset();graph.Set(new double[0]);return;}
        if(f.Stamp!=0&&f.Stamp!=seen){local.Hit(f.Stamp);seen=f.Stamp;}
        double[] a=d.PS!=null?d.PS.Time.Read():local.Read();graph.Set(a);
        double avg=0,sd=0;
        foreach(double x in a)avg+=x;
        if(a.Length>0)avg/=a.Length;
        foreach(double x in a)sd+=(x-avg)*(x-avg);
        stats.Text=avg<=0?"—":String.Format("{0}   {1:0} Hz    /    {2:0.00} ms\nJitter   {3:0.00} ms    ·    {4}   {5:0.00} ms",d.PS!=null?"HID":T("UI samples","UI minták"),1000/avg,avg,Math.Sqrt(sd/a.Length),T("Age","Kor"),(Stopwatch.GetTimestamp()-f.Stamp)*1000.0/Stopwatch.Frequency);
        if(owner.session!=null&&owner.session.Live)stats.Text+="\nHID / API → ViGEm   "+(owner.session.HostMicros/1000.0).ToString("0.00")+" ms";
        if(sample.IsRunning){
          count++;maxL=Math.Max(maxL,f.Left.Length);maxR=Math.Max(maxR,f.Right.Length);
          drift.Text=T("Hands off • ","Ne mozgasd • ")+(5-(int)sample.Elapsed.TotalSeconds)+" s";
          if(sample.Elapsed.TotalSeconds>=5){
            sample.Reset();
            drift.Text=count<50||Math.Max(maxL,maxR)>.30?T("Movement detected. Try again.","Mozgás észlelve. Próbáld újra."):
              String.Format(T("Peak L {0:P1}   R {1:P1}\nSuggested deadzone L {2:P1}   R {3:P1}","Csúcs B {0:P1}   J {1:P1}\nJavasolt holtzóna B {2:P1}   J {3:P1}"),maxL,maxR,maxL+.01,maxR+.01);
          }
        }
      }
    }
    sealed class Plot:Control {
       double[] data=new double[0];
       public Plot(){DoubleBuffered=true;BackColor=Theme.Card;}
       public void Set(double[] x){data=x;Invalidate();}
       protected override void OnPaint(PaintEventArgs e){
         double cap=8;foreach(double v in data)cap=Math.Max(cap,v);
         using(Pen grid=new Pen(Theme.Line))for(int i=1;i<4;i++)e.Graphics.DrawLine(grid,0,i*Height/4,Width,i*Height/4);
         using(Pen p=new Pen(Theme.Teal,1.6f))for(int i=1;i<data.Length;i++){
           float dx=(float)Width/(data.Length-1);
           e.Graphics.DrawLine(p,(i-1)*dx,Height-4-(float)(data[i-1]/cap*(Height-8)),i*dx,Height-4-(float)(data[i]/cap*(Height-8)));
         }
       }
    }
 }
}
