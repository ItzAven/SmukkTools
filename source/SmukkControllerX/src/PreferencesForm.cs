using System;
using System.Drawing;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    internal sealed class PreferencesForm:Form
    {
        private readonly ChoiceBox language;
        private readonly CheckBox solid;
        public string Language {get{return language.SelectedIndex==1?"hu":"en";}}
        public bool SolidUi {get{return solid.Checked;}}
        public PreferencesForm(string selected,bool opaque,bool canConfigureDrivers)
        {
            Text=L.T("Settings");StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=false;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.Font;ClientSize=new Size(500,340);BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Normal;
            TableLayoutPanel grid=new TableLayoutPanel{Dock=DockStyle.Fill,BackColor=Theme.Bg,Padding=new Padding(20),ColumnCount=1,RowCount=8};
            int[] heights={40,28,40,38,38,42,38,36};
            foreach(int h in heights)grid.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Controls.Add(grid);
            Label heading=Theme.Label(L.T("Settings"),Theme.Title,Theme.Text);heading.Dock=DockStyle.Fill;grid.Controls.Add(heading,0,0);
            grid.Controls.Add(Theme.Label("Language / Nyelv",Theme.Strong,Theme.Text),0,1);
            language=Theme.Combo();language.Dock=DockStyle.Fill;language.Margin=new Padding(0,2,0,5);language.Items.AddRange(new object[]{"English","Magyar"});language.SelectedIndex=selected=="hu"?1:0;grid.Controls.Add(language,0,2);
            Label reload=Theme.Label(L.T("Changing language reloads the app."),Theme.Small,Theme.Muted);reload.AutoSize=false;reload.Dock=DockStyle.Fill;grid.Controls.Add(reload,0,3);
            solid=Theme.Check(L.T("Solid UI (opaque window)"));solid.Checked=opaque;grid.Controls.Add(solid,0,4);
            Button drivers=Theme.Button(L.T("Virtual controller setup"),delegate{using(DriverSetupForm dialog=new DriverSetupForm())dialog.ShowDialog(this);},false);
            drivers.AutoSize=false;drivers.Dock=DockStyle.Fill;drivers.Enabled=canConfigureDrivers;drivers.Margin=new Padding(0,3,0,4);grid.Controls.Add(drivers,0,5);
            Label hint=Theme.Label(canConfigureDrivers?L.T("Manage SDK, ViGEmBus and HidHide."):L.T("Stop virtual output before changing drivers."),Theme.Small,Theme.Muted);
            hint.AutoSize=false;hint.Dock=DockStyle.Fill;grid.Controls.Add(hint,0,6);
            FlowLayoutPanel actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=new Padding(0),BackColor=Theme.Bg};
            Button apply=Theme.Button(L.T("Apply"),delegate{DialogResult=DialogResult.OK;Close();},true);
            Button cancel=Theme.Button(L.T("Cancel"),delegate{DialogResult=DialogResult.Cancel;Close();},false);
            actions.Controls.Add(apply);actions.Controls.Add(cancel);grid.Controls.Add(actions,0,7);AcceptButton=apply;CancelButton=cancel;
            Shown+=delegate{WindowStyle.Apply(this,true);};
        }
    }
}
