using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.Serialization;

namespace Smukk.ControllerX
{
    [DataContract]
    public sealed class HudOptions
    {
        [DataMember] public int Size=100, Alpha=94, X=0, Y=100, Display=0, Tint=0;
        [DataMember] public bool Gamepad;
        public HudOptions Copy(){return (HudOptions)MemberwiseClone();}
        public void Normalize(){
            Size=Math.Max(55,Math.Min(175,Size));Alpha=Math.Max(20,Math.Min(100,Alpha));
            X=Math.Max(0,Math.Min(100,X));Y=Math.Max(0,Math.Min(100,Y));
            Tint=Math.Max(0,Math.Min(5,Tint));
        }
    }
    internal sealed class HudEditor:Form
    {
        public HudOptions Options;
        public bool EnabledHud {get{return enabledBox.Checked;}}
        readonly CheckBox enabledBox;
        bool hu;
        string T(string en,string magyar){return hu?magyar:en;}
        public HudEditor(AppState state,Action<HudOptions> preview)
        {
            hu=state.Language=="hu";Options=state.Overlay.Copy();
            Text="ControllerX   /   HUD Studio";StartPosition=FormStartPosition.CenterParent;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
            AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(508,552);BackColor=Theme.Bg;Font=Theme.Normal;
            TableLayoutPanel grid=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),ColumnCount=2,RowCount=11,BackColor=Theme.Card};
            Controls.Add(grid);
            foreach(int h in new int[]{38,32,28,44,28,44,52,52,52,52,80})grid.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            for(int i=0;i<2;i++)grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            grid.Controls.Add(Theme.Label("HUD Studio",Theme.Title,Theme.Text),0,0);
            enabledBox=Theme.Check(T("Keep HUD on","HUD bekapcsolva"));enabledBox.Checked=true;grid.Controls.Add(enabledBox,1,0);
            Label tip=Theme.Label(T("Live preview on the desktop while editing","Szerkesztés közben élő előnézet látható az asztalon"),Theme.Small,Theme.Teal);
            grid.Controls.Add(tip,0,1);grid.SetColumnSpan(tip,2);
            string[] labels={T("Layout","Elrendezés"),T("Accent","Kiemelőszín"),T("Display","Kijelző"),T("Anchor","Elhelyezés")};
            ChoiceBox[] lists=new ChoiceBox[4];
            for(int i=0;i<4;i++){
                grid.Controls.Add(Theme.Label(labels[i],Theme.Small,Theme.Muted),i%2,2+i/2*2);
                ChoiceBox box=lists[i]=Theme.Combo();box.AccessibleName=labels[i];box.Dock=DockStyle.Fill;box.Margin=new Padding(0,0,10,10);
                grid.Controls.Add(box,i%2,3+i/2*2);
            }
            lists[0].Items.AddRange(new object[]{T("Telemetry","Telemetria"),T("Controller","Kontroller")});lists[0].SelectedIndex=Options.Gamepad?1:0;
            lists[1].Items.AddRange(hu?new object[]{"Lila","Menta","Jégkék","Rózsa","Barack","Fehér"}:new object[]{"Violet","Mint","Ice","Rose","Peach","White"});
            lists[1].SelectedIndex=Options.Tint;
            lists[2].Items.Add(T("Primary","Elsődleges"));
            foreach(Screen s in Screen.AllScreens)lists[2].Items.Add(s.DeviceName+"  "+s.Bounds.Width+" × "+s.Bounds.Height);
            lists[2].SelectedIndex=Options.Display>=0&&Options.Display<lists[2].Items.Count?Options.Display:0;
            lists[3].Items.AddRange(hu?new object[]{"Egyéni","Bal felső","Felül középen","Jobb felső","Bal alsó","Alul középen","Jobb alsó"}:new object[]{"Custom","Top left","Top center","Top right","Bottom left","Bottom center","Bottom right"});
            lists[3].SelectedIndex=0;
            SettingRow[] rows=new SettingRow[4];
            string[] names={T("Scale","Méret"),T("Opacity","Fedettség"),T("Horizontal position","Vízszintes helyzet"),T("Vertical position","Függőleges helyzet")};
            int[] initial={Options.Size,Options.Alpha,Options.X,Options.Y};
            for(int i=0;i<4;i++){
                SettingRow row=rows[i]=new SettingRow(names[i],i==0?55:i==1?20:0,i==0?175:100,n=>n+"%");
                row.SetValue(initial[i]);grid.Controls.Add(row,0,i+6);grid.SetColumnSpan(row,2);
            }
            Action update=delegate{
                Options.Gamepad=lists[0].SelectedIndex==1;Options.Tint=lists[1].SelectedIndex;Options.Display=lists[2].SelectedIndex;
                Options.Size=rows[0].Slider.Value;Options.Alpha=rows[1].Slider.Value;
                Options.X=rows[2].Slider.Value;Options.Y=rows[3].Slider.Value;
                preview(Options);
            };
            bool positioning=false;
            for(int i=0;i<3;i++)lists[i].SelectedIndexChanged+=delegate{update();};
            lists[3].SelectedIndexChanged+=delegate{
                int n=lists[3].SelectedIndex-1;if(n<0)return;
                positioning=true;rows[2].SetValue(n%3*50);rows[3].SetValue(n/3*100);positioning=false;update();
            };
            for(int i=0;i<4;i++){int k=i;rows[i].Slider.ValueChanged+=delegate{if(positioning)return;if(k>=2)lists[3].SelectedIndex=0;update();};}
            FlowLayoutPanel actions=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(0,14,0,0)};
            Button apply=Theme.Button(L.T("Apply"),delegate{DialogResult=DialogResult.OK;},true);
            Button cancel=Theme.Button(L.T("Cancel"),delegate{DialogResult=DialogResult.Cancel;},false);
            actions.Controls.Add(apply);actions.Controls.Add(cancel);
            actions.Controls.Add(Theme.Button(T("Reset","Alaphelyzet"),delegate{lists[0].SelectedIndex=lists[1].SelectedIndex=lists[2].SelectedIndex=0;rows[0].SetValue(100);rows[1].SetValue(94);lists[3].SelectedIndex=4;update();},false));
            grid.Controls.Add(actions,0,10);grid.SetColumnSpan(actions,2);AcceptButton=apply;CancelButton=cancel;
            Shown+=delegate{WindowStyle.Apply(this,true);update();};
        }
    }
}
