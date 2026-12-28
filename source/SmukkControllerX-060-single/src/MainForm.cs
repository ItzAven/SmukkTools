using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    internal sealed partial class MainForm : Form
    {
        private AppState state;
        private readonly StickFilter leftFilter=new StickFilter(), rightFilter=new StickFilter();
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private Timer timer;
        private double lastTick, lastScan, lastChange;
        private bool syncing, dirty, demo, editRight, closing, scanFailed;
        private InputFrame frame;
        private Vec demoLeft, demoRight;
        private List<DeviceInfo> devices=new List<DeviceInfo>();
        private ChoiceBox deviceBox, profileBox, shapeBox;
        private Label status, footer, calibration, selectedStick, curveTitle;
        private Button mapButton, demoButton, leftTab, rightTab, loadButton, deleteButton, calibrateButton, driftButton, hudButton, refreshButton, outputButton;
        public bool RestartRequested { get; private set; }
        private VirtualSession session;
        private string outputMessage="";
        private double lastFooterUpdate,outputStartAllowedAt;
        private bool outputSourceShown;
        private Button offlineSetup;
        private HudForm hud;
        private Pad pad;
        private Panel plots;
        private Button viewButton;
        private void ViewMode(bool axes){
            plots.Visible=axes;pad.Visible=!axes;
            viewButton.Text=axes?(state.Language=="hu"?"Kontroller":"Gamepad"):(state.Language=="hu"?"Tengelyek":"Axes");
        }
        private void OpenGuide(){using(Guide guide=new Guide(state.Language=="hu",false))guide.ShowDialog(this);}
        protected override bool ProcessCmdKey(ref Message msg,Keys key){
            if(key==Keys.F2){OpenLab();return true;}
            if(key==Keys.F1){OpenGuide();return true;}
            return base.ProcessCmdKey(ref msg,key);
        }
        private void EditHud(){
            bool keep=state.HudEnabled;
            SetHud(true,false);
            if(!state.HudEnabled)return;
            using(HudEditor edit=new HudEditor(state,delegate(HudOptions opt){hud.Configure(opt);})){
                if(edit.ShowDialog(this)==DialogResult.OK){state.Overlay=edit.Options;keep=edit.EnabledHud;}
            }
            SetHud(keep,true);
        }
        private double lastHudUpdate;
        private CheckBox enable, invX, invY;
        private SettingRow deadzone, outer, anti, curve, smoothing;
        private StickView leftView, rightView;
        private CurveView curveView;
        private ButtonView buttonView;
        private string saveError="";
        private bool calibrating, calibrateBoth, calibrateRight;
        private double calibrationStart;
        private CenterSampler calibrationLeft, calibrationRight;

        private Profile Current { get { return state.Current; } }
        private StickSettings Settings { get { return editRight?Current.Right:Current.Left; } }
        private DeviceInfo SelectedDevice { get { return deviceBox.SelectedItem as DeviceInfo; } }
        private bool Connected { get { return frame!=null; } }

        public MainForm(AppState appState)
        {
            state=appState;state.Normalize();
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="Smukk ControllerX  |  0.6.0";
            Opacity=1;TransparencyKey=Color.Empty;
            Font=Theme.Normal;BackColor=Theme.Bg;ForeColor=Theme.Text;
            AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);
            StartPosition=FormStartPosition.CenterScreen;
            Rectangle work=Screen.PrimaryScreen.WorkingArea;
            ClientSize=new Size(Math.Min(1250,Math.Max(960,work.Width-60)),Math.Min(820,Math.Max(655,work.Height-55)));
            MinimumSize=new Size(1000,690);
            BuildUi();
            SyncSettings(); SyncProfiles(null); ScanDevices();
            if(StateStore.LoadWarning!="")outputMessage=StateStore.LoadWarning;
            UpdateFooter();
            timer=new Timer{Interval=16};timer.Tick+=delegate{Tick();};timer.Start();
            FormClosing+=OnClosing;
            Shown+=delegate{ApplyWindowStyle();SetHud(state.HudEnabled,false);};
        }
        private void ApplyWindowStyle(){WindowStyle.Apply(this,state.SolidUi);}
        private void ShowPreferences()
        {
            using(PreferencesForm dialog=new PreferencesForm(state.Language,state.SolidUi,session==null))
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                string old=state.Language;
                bool changed=old!=dialog.Language;
                if(changed&&session!=null&&MessageBox.Show(this,L.T("Changing language reloads the app and stops virtual output. Continue?"),L.T("Settings"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                state.SolidUi=dialog.SolidUi;state.Language=dialog.Language;
                dirty=true;lastChange=clock.Elapsed.TotalSeconds;
                ApplyWindowStyle();
                if(!SaveNow(true)){state.Language=old;dirty=true;return;}
                if(changed)
                {
                    RestartRequested=true;
                    Close();
                    if(!IsDisposed){RestartRequested=false;state.Language=old;dirty=true;SaveNow(false);}
                }
            }
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if(state!=null&&state.SolidUi)e.Graphics.Clear(Theme.Bg);
            else base.OnPaintBackground(e);
        }
        private static TableLayoutPanel Table(int cols,int rows,Color bg)
        {
            TableLayoutPanel t=new TableLayoutPanel{ColumnCount=cols,RowCount=rows,Dock=DockStyle.Fill,BackColor=bg,Margin=new Padding(0),Padding=new Padding(0)};
            if(rows==1)t.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            return t;
        }
        private static FlowLayoutPanel Flow()
        {
            return new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,FlowDirection=FlowDirection.LeftToRight,Padding=new Padding(0,4,0,0),Margin=new Padding(0),AutoScroll=false,BackColor=Theme.Card};
        }
        private static void Row(TableLayoutPanel t,int px){t.RowStyles.Add(new RowStyle(SizeType.Absolute,px));}
        private static void FitButton(Button button)
        {
            button.AutoSize=false;button.Dock=DockStyle.Fill;button.Margin=new Padding(0,1,7,2);button.Padding=new Padding(4);
        }
        private static TableLayoutPanel ToolbarGrid(int count,int[] widths)
        {
            TableLayoutPanel grid=Table(count,1,Theme.Card);
            for(int i=0;i<widths.Length;i++)grid.ColumnStyles.Add(widths[i]==0?new ColumnStyle(SizeType.Percent,100):new ColumnStyle(SizeType.Absolute,widths[i]));
            return grid;
        }
        private void BuildUi()
        {
            SuspendLayout();
            TableLayoutPanel shell=Table(1,4,Theme.Bg);shell.Padding=new Padding(18,9,18,8);
            shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            Row(shell,76);Row(shell,100);shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));Row(shell,30);
            Controls.Add(shell);

            // Independent, non-flowing header cells. Title/version have their own rows;
            // status, offlineSetup and settings cannot overlap even at high DPI.
            TableLayoutPanel header=Table(6,1,Theme.Bg);
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,185));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,110));header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,125));header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,148));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,52));
            TableLayoutPanel brand=Table(2,1,Theme.Bg);
            brand.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,55));brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            BrandMark symbol=new BrandMark();symbol.Anchor=AnchorStyles.Left;symbol.Margin=new Padding(3,0,9,0);
            TableLayoutPanel identity=Table(1,2,Theme.Bg);identity.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            identity.RowStyles.Add(new RowStyle(SizeType.Percent,58));identity.RowStyles.Add(new RowStyle(SizeType.Percent,42));
            Label product=Theme.Label("Smukk ControllerX",new Font("Segoe UI Semibold",18F),Theme.Text);
            product.AutoSize=false;product.Dock=DockStyle.Fill;product.TextAlign=ContentAlignment.BottomLeft;product.AutoEllipsis=true;product.Margin=new Padding(0);
            Label suite=Theme.Label("0.6.0 BETA   /   OFFLINE   ·   Studio ↗  F2",Theme.Small,Theme.Purple);suite.AutoSize=false;suite.Dock=DockStyle.Fill;suite.TextAlign=ContentAlignment.TopLeft;suite.Margin=new Padding(0,3,0,0);
            suite.Cursor=Cursors.Hand;suite.Click+=delegate{OpenLab();};
            identity.Controls.Add(product,0,0);identity.Controls.Add(suite,0,1);brand.Controls.Add(symbol,0,0);brand.Controls.Add(identity,1,0);
            status=Theme.Label(L.T("●  Searching"),Theme.Small,Theme.Muted);status.Dock=DockStyle.Fill;status.AutoSize=false;status.AutoEllipsis=true;
            status.TextAlign=ContentAlignment.MiddleRight;status.Margin=new Padding(0,0,15,0);
            offlineSetup=Theme.Button("Offline   /   SDK",ShowDriverSetup,false);FitButton(offlineSetup);offlineSetup.Margin=new Padding(0,14,7,17);
            offlineSetup.AccessibleName=L.T("Virtual controller setup");
            Button gear=Theme.Button("⚙",ShowPreferences,false);FitButton(gear);gear.Font=new Font("Segoe UI Symbol",17F);gear.Margin=new Padding(0,14,0,17);
            gear.AccessibleName=L.T("Settings");ToolTip gearTip=new ToolTip();gearTip.SetToolTip(gear,L.T("Settings"));gear.Disposed+=delegate{gearTip.Dispose();};
            header.Controls.Add(brand,0,0);header.Controls.Add(status,1,0);Button studio=Theme.Button("HUD Studio",EditHud,true);FitButton(studio);studio.Margin=offlineSetup.Margin;
            Button guide=Theme.Button(state.Language=="hu"?"Útmutató":"Guide",OpenGuide,false);
            FitButton(guide);guide.Margin=offlineSetup.Margin;
            header.Controls.Add(guide,2,0);header.Controls.Add(studio,3,0);header.Controls.Add(offlineSetup,4,0);header.Controls.Add(gear,5,0);
            shell.Controls.Add(header,0,0);

            Panel toolCard=Theme.Panel(Theme.Card,8);toolCard.Margin=new Padding(0,0,0,10);shell.Controls.Add(toolCard,0,1);
            TableLayoutPanel toolbar=Table(1,2,Theme.Card);toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Row(toolbar,36);Row(toolbar,36);toolCard.Controls.Add(toolbar);
            TableLayoutPanel hardware=ToolbarGrid(7,new int[]{85,0,92,100,128,100,140});
            Label deviceLabel=Theme.Label(L.T("DEVICE"),Theme.Small,Theme.Muted);
            deviceBox=Theme.Combo();deviceBox.Dock=DockStyle.Fill;deviceBox.AccessibleName=L.T("Controller device");deviceBox.Margin=new Padding(0,1,8,2);
            deviceBox.SelectedIndexChanged+=delegate{if(syncing)return;DeviceSelectionChanged();};
            refreshButton=Theme.Button(L.T("Refresh"),delegate{ScanDevices();},false);
            demoButton=Theme.Button(L.T("Demo"),ToggleDemo,false);
            mapButton=Theme.Button(L.T("Axis mapping"),ShowMapping,false);
            hudButton=Theme.Button(L.T("HUD off"),delegate{SetHud(!state.HudEnabled,true);},false);
            hudButton.AccessibleName=L.T("Toggle desktop HUD");
            outputButton=Theme.Button(L.T("Start output"),ToggleOutput,true);
            hardware.Controls.Add(deviceLabel,0,0);hardware.Controls.Add(deviceBox,1,0);
            Button[] hw={refreshButton,demoButton,mapButton,hudButton,outputButton};
            for(int i=0;i<hw.Length;i++){FitButton(hw[i]);hardware.Controls.Add(hw[i],i+2,0);}
            toolbar.Controls.Add(hardware,0,0);

            TableLayoutPanel profiles=ToolbarGrid(7,new int[]{85,0,92,106,88,108,155});
            Label profileLabel=Theme.Label(L.T("PROFILE"),Theme.Small,Theme.Muted);
            profileBox=Theme.Combo();profileBox.Dock=DockStyle.Fill;profileBox.Margin=new Padding(0,1,8,2);profileBox.AccessibleName=L.T("Saved profiles");
            profileBox.SelectedIndexChanged+=delegate{UpdateProfileButtons();};
            loadButton=Theme.Button(L.T("Load"),LoadProfile,false);
            Button save=Theme.Button(L.T("Save as…"),SaveProfile,true);
            deleteButton=Theme.Button(L.T("Delete"),DeleteProfile,false);
            Button reset=Theme.Button(L.T("Reset all"),ResetAll,false);
            selectedStick=Theme.Label("",Theme.Small,Theme.Muted);selectedStick.Margin=new Padding(5,0,0,0);selectedStick.AutoSize=false;selectedStick.Dock=DockStyle.Fill;selectedStick.TextAlign=ContentAlignment.MiddleLeft;selectedStick.AutoEllipsis=true;
            profiles.Controls.Add(profileLabel,0,0);profiles.Controls.Add(profileBox,1,0);
            Button[] prof={loadButton,save,deleteButton,reset};
            for(int i=0;i<prof.Length;i++){FitButton(prof[i]);profiles.Controls.Add(prof[i],i+2,0);}
            profiles.Controls.Add(selectedStick,6,0);toolbar.Controls.Add(profiles,0,1);

            TableLayoutPanel content=Table(2,1,Theme.Bg);
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38));content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,62));
            shell.Controls.Add(content,0,2);

            // Monitor
            Panel monitor=Theme.Panel(Theme.Card,18);monitor.Margin=new Padding(8,0,0,0);
            TableLayoutPanel mon=Table(1,3,Theme.Card);
            mon.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            Row(mon,40);mon.RowStyles.Add(new RowStyle(SizeType.Percent,100));Row(mon,153);
            monitor.Controls.Add(mon);content.Controls.Add(monitor,1,0);
            FlowLayoutPanel legend=Flow();legend.Padding=new Padding(2,0,0,0);
            legend.Controls.Add(Theme.Label(L.T("Live input"),Theme.Title,Theme.Text));
            Label raw=Theme.Label(L.T("◯  Raw"),Theme.Small,Theme.Teal);raw.Margin=new Padding(14,4,8,0);legend.Controls.Add(raw);
            Label filtered=Theme.Label(L.T("●  Filtered"),Theme.Small,Theme.Purple);filtered.Margin=new Padding(8,4,8,0);legend.Controls.Add(filtered);
            TableLayoutPanel bar=Table(2,1,Theme.Card);bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,116));
            viewButton=Theme.Button("",delegate{state.ShowAxes=!plots.Visible;ViewMode(state.ShowAxes);MarkDirty();},false);
            FitButton(viewButton);bar.Controls.Add(legend,0,0);bar.Controls.Add(viewButton,1,0);mon.Controls.Add(bar,0,0);
            TableLayoutPanel sticks=Table(2,1,Theme.Card);
            sticks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));sticks.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            leftView=new StickView(L.T("Left stick"));rightView=new StickView(L.T("Right stick"));
            leftView.DemoChanged+=delegate(Vec v){demoLeft=v;};rightView.DemoChanged+=delegate(Vec v){demoRight=v;};
            sticks.Controls.Add(leftView,0,0);sticks.Controls.Add(rightView,1,0);plots=sticks;pad=new Pad();
            Panel stage=new Panel{Dock=DockStyle.Fill,Margin=new Padding(0),BackColor=Theme.Card};
            stage.Controls.Add(sticks);stage.Controls.Add(pad);mon.Controls.Add(stage,0,1);ViewMode(state.ShowAxes);
            TableLayoutPanel bottom=Table(2,1,Theme.Card);
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,46));bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,54));
            TableLayoutPanel chart=Table(1,2,Theme.Card);chart.Margin=new Padding(0,0,8,0);
            chart.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Row(chart,26);chart.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            curveTitle=Theme.Label(L.T("Curve · Left (X)"),Theme.Strong,Theme.Text);curveTitle.Dock=DockStyle.Fill;
            chart.Controls.Add(curveTitle,0,0);curveView=new CurveView();chart.Controls.Add(curveView,0,1);
            buttonView=new ButtonView();buttonView.Margin=new Padding(5,0,0,0);
            bottom.Controls.Add(chart,0,0);bottom.Controls.Add(buttonView,1,0);mon.Controls.Add(bottom,0,2);

            // Editor: scrollable only when smaller screens need it.
            Panel editor=Theme.Panel(Theme.Card,18);editor.Margin=new Padding(0,0,8,0);content.Controls.Add(editor,0,0);
            TableLayoutPanel ed=Table(1,3,Theme.Card);ed.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Row(ed,42);ed.RowStyles.Add(new RowStyle(SizeType.Percent,100));Row(ed,112);
            editor.Controls.Add(ed);
            TableLayoutPanel tabs=Table(3,1,Theme.Card);
            tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));tabs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,103));
            leftTab=Theme.Button(L.T("Left stick"),delegate{SwitchStick(false);},true);leftTab.Dock=DockStyle.Fill;leftTab.AutoSize=false;leftTab.Margin=new Padding(0,0,4,6);
            rightTab=Theme.Button(L.T("Right stick"),delegate{SwitchStick(true);},false);rightTab.Dock=DockStyle.Fill;rightTab.AutoSize=false;rightTab.Margin=new Padding(4,0,4,6);
            Button advanced=Theme.Button(L.T("Advanced…"),ShowAdvanced,false);advanced.Dock=DockStyle.Fill;advanced.AutoSize=false;advanced.Margin=new Padding(4,0,0,6);advanced.Padding=new Padding(3);
            tabs.Controls.Add(leftTab,0,0);tabs.Controls.Add(rightTab,1,0);tabs.Controls.Add(advanced,2,0);ed.Controls.Add(tabs,0,0);
            Panel scroll=new Panel { Dock=DockStyle.Fill,AutoScroll=true,BackColor=Theme.Card,Margin=new Padding(0) };
            ed.Controls.Add(scroll,0,1);
            TableLayoutPanel opts=Table(1,10,Theme.Card);opts.Dock=DockStyle.Top;opts.AutoSize=false;opts.Height=349;opts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            Row(opts,32);Row(opts,34);for(int i=0;i<5;i++)Row(opts,36);Row(opts,34);Row(opts,27);Row(opts,42);
            scroll.Controls.Add(opts);
            enable=Theme.Check(L.T("Enable processing"));enable.CheckedChanged+=delegate{ApplySettings();};opts.Controls.Add(enable,0,0);
            TableLayoutPanel shapeRow=Table(2,1,Theme.Card);
            shapeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,102));shapeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            shapeRow.Controls.Add(Theme.Label(L.T("Deadzone type"),Theme.Small,Theme.Muted),0,0);
            shapeBox=Theme.Combo();shapeBox.Dock=DockStyle.Fill;shapeBox.Margin=new Padding(0,2,0,3);shapeBox.Items.AddRange(new object[]{L.T("Radial (circle)"),L.T("Axial (cross)"),L.T("Hybrid"),L.T("Square")});shapeBox.SelectedIndexChanged+=delegate{ApplySettings();};shapeRow.Controls.Add(shapeBox,1,0);opts.Controls.Add(shapeRow,0,1);
            Func<int,string> percent=delegate(int n){return n+"%";};
            deadzone=new SettingRow(L.T("Inner deadzone"),0,45,percent);outer=new SettingRow(L.T("Outer deadzone"),0,35,percent);
            anti=new SettingRow(L.T("Anti-deadzone"),0,50,percent);curve=new SettingRow(L.T("Response exponent"),40,300,delegate(int n){return (n/100.0).ToString("0.00")+"×";});
            smoothing=new SettingRow(L.T("Smoothing"),0,90,percent);
            SettingRow[] rows={deadzone,outer,anti,curve,smoothing};
            for(int i=0;i<rows.Length;i++){opts.Controls.Add(rows[i],0,i+2);rows[i].Slider.ValueChanged+=delegate{ApplySettings();};}
            FlowLayoutPanel inversion=Flow();inversion.Padding=new Padding(0,4,0,0);
            invX=Theme.Check(L.T("Invert X"));invY=Theme.Check(L.T("Invert Y"));
            invX.CheckedChanged+=delegate{ApplySettings();};invY.CheckedChanged+=delegate{ApplySettings();};inversion.Controls.Add(invX);inversion.Controls.Add(invY);opts.Controls.Add(inversion,0,7);
            bool hu=state.Language=="hu";
            opts.Controls.Add(Theme.Label(hu?"GYORSBEÁLLÍTÁS   /   AKTÍV KAR":"QUICK TUNING   /   ACTIVE STICK",Theme.Small,Theme.Teal),0,8);
            TableLayoutPanel quick=Table(3,1,Theme.Card);
            string[] names=hu?new string[]{"Pontos","Lineáris","Gyors"}:new string[]{"Precision","Linear","Fast"};
            for(int i=0;i<3;i++){
                quick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/3));int k=i;
                Button preset=Theme.Button(names[i],delegate{
                    Settings.Enabled=true;Settings.Deadzone=k==0?.06:k==1?.08:.04;
                    Settings.Curve=k==0?1.55:k==1?1:.75;Settings.Smoothing=k==0?.12:0;
                    ResetFilters();SyncSettings();MarkDirty();
                },false);
                FitButton(preset);quick.Controls.Add(preset,i,0);
            }
            opts.Controls.Add(quick,0,9);
            TableLayoutPanel fix=Table(1,3,Theme.Card);fix.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Row(fix,35);Row(fix,36);Row(fix,41);ed.Controls.Add(fix,0,2);
            TableLayoutPanel cal=Table(3,1,Theme.Card);cal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,38));cal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,37));cal.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
            calibrateButton=Theme.Button(L.T("Calibrate stick"),delegate{StartCalibration(false);},false);
            Button clearCenter=Theme.Button(L.T("Clear offset"),delegate{Settings.CenterX=Settings.CenterY=0;ResetFilters();SyncSettings();MarkDirty();},false);
            Button resetOne=Theme.Button(L.T("Reset"),ResetStick,false);FitButton(calibrateButton);FitButton(clearCenter);FitButton(resetOne);cal.Controls.Add(calibrateButton,0,0);cal.Controls.Add(clearCenter,1,0);cal.Controls.Add(resetOne,2,0);fix.Controls.Add(cal,0,0);
            driftButton=Theme.Button(L.T("Fix stick drift · both sticks"),delegate{StartCalibration(true);},true);
            driftButton.AutoSize=false;driftButton.Dock=DockStyle.Fill;driftButton.Margin=new Padding(0,1,0,1);fix.Controls.Add(driftButton,0,1);
            calibration=Theme.Label("",Theme.Small,Theme.Muted);calibration.AutoSize=false;calibration.Dock=DockStyle.Fill;
            calibration.TextAlign=ContentAlignment.MiddleLeft;fix.Controls.Add(calibration,0,2);

            footer=Theme.Label(L.T("●  OUTPUT OFF  ·  Start output to use filtered input in games."),Theme.Small,Theme.Muted);
            footer.AutoSize=false;footer.Dock=DockStyle.Fill;footer.TextAlign=ContentAlignment.MiddleLeft;footer.AutoEllipsis=true;
            shell.Controls.Add(footer,0,3);
            ResumeLayout(true);
        }

        private void ShowDriverSetup()
        {
            if(session!=null)return;
            using(DriverSetupForm setup=new DriverSetupForm())setup.ShowDialog(this);
            UpdateFooter();
        }
        private void ToggleOutput()
        {
            if(session!=null)
            {
                session.RequestStop();UpdateDeviceControls();UpdateFooter();return;
            }
            DeviceInfo d=SelectedDevice;
            if(demo||clock.Elapsed.TotalSeconds<outputStartAllowedAt)return;
            if(!File.Exists(VirtualXboxLink.SdkPath)){ShowDriverSetup();return;}
            DialogResult mode=d!=null&&d.PS!=null?DialogResult.No:MessageBox.Show(this,L.T("Player 1 mode (recommended for Rocket League)?\n\nYes: reserve virtual Player 1. Close the game and other controller tools, turn off/unplug all physical controllers, then reconnect only your Xbox controller when the status tells you.\n\nNo: standard output, using the currently selected physical controller."),L.T("Virtual output mode"),MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button1);
            if(mode==DialogResult.Cancel)return;
            bool playerOne=mode==DialogResult.Yes;
            d=SelectedDevice;
            if(!playerOne&&(d==null||!d.XInput||!Connected))
            {
                MessageBox.Show(this,L.T("Select a connected physical Xbox / XInput controller first. WinMM remains available for diagnostics."),L.T("Virtual output"));return;
            }
            if(calibrating)CancelCalibration(L.T("Calibration canceled: starting virtual output."));
            try
            {
                outputMessage="";frame=null;outputSourceShown=false;session=new VirtualSession(d,Current,playerOne);
                UpdateDeviceControls();UpdateFooter();
            }
            catch(Exception ex){outputMessage=ex.Message;UpdateFooter();}
        }
        private void UpdateOutputControls()
        {
            offlineSetup.Enabled=session==null;
            if(outputButton==null)return;
            bool busy=session!=null;
            deviceBox.Enabled=!busy;refreshButton.Enabled=!busy;demoButton.Enabled=!busy;
            outputButton.Enabled=busy?!session.Stopping:!demo&&clock.Elapsed.TotalSeconds>=outputStartAllowedAt;
            string wanted=busy?(session.Stopping?L.T("Stopping…"):session.Live?L.T("Stop output"):L.T("Cancel start")):L.T("Start output");
            if(outputButton.Text!=wanted)outputButton.Text=wanted;
            outputButton.BackColor=busy?Theme.Selected:Theme.Accent;
            outputButton.ForeColor=busy?Theme.Purple:Theme.Ink;
            outputButton.FlatAppearance.MouseOverBackColor=busy?Theme.Selected:Color.FromArgb(200,177,255);
            outputButton.Invalidate();
        }
        private void UpdateFooter()
        {
            if(footer==null)return;
            OutputSnapshot snap=session==null?null:session.Snapshot;
            string text;
            Color color;
            if(demo){
                text=state.Language=="hu"?"DEMÓ    /    A Tengelyek nézetben húzd a pontokat. A Kontroller nézet automatikus.":"DEMO    /    Drag the dots in Axes or switch to Gamepad for automatic playback.";
                color=Theme.Teal;
            }
            else if(session!=null&&session.Live&&snap!=null)
            {
                text=L.T("●  VIRTUAL XBOX LIVE  ·  Player ")+(snap.Slot+1)+"  ·  "+(snap.Rate>0?snap.Rate+" Hz":L.T("measuring…"))+(snap.SourceSlot<0?"  ·  PlayStation":L.T("  ·  Source slot ")+(snap.SourceSlot+1));
                if(snap.Slot!=0&&snap.SourceSlot>=0)text+=L.T("  ·  For Rocket League, restart in Player 1 mode");
                color=snap.Slot==0?Theme.Teal:Theme.Orange;
            }
            else if(session!=null)
            {
                text=session.Stopping?L.T("○  Disconnecting virtual controller…"):session.StartupMessage;color=Theme.Purple;
            }
            else
            {
                text=String.IsNullOrEmpty(outputMessage)?L.T("○  OUTPUT OFF  ·  Enable Start output for games supporting XInput."):outputMessage;
                color=String.IsNullOrEmpty(outputMessage)||outputMessage.StartsWith(L.T("○  OUTPUT OFF"))?Theme.Muted:Theme.Orange;
            }
            if(!String.IsNullOrEmpty(saveError)){text+=L.T("  ·  Save failed: ")+saveError;color=Theme.Orange;}
            footer.Text=text;footer.ForeColor=color;
        }
        private void ScanDevices()
        {
            if(session!=null)return;
            lastScan=clock.Elapsed.TotalSeconds;
            List<DeviceInfo> next;
            try { next=Devices.Enumerate();scanFailed=false; }
            catch(Exception ex){scanFailed=true;status.Text=L.T("●  Device scan failed");outputMessage=L.T("Device scan failed: ")+ex.Message;UpdateFooter();return;}
            string selected=SelectedDevice!=null?SelectedDevice.Id:state.DeviceId;
            bool same=next.Count==devices.Count&&deviceBox.Items.Count>0&&(next.Count>0||SelectedDevice==null);
            if(same)for(int i=0;i<next.Count;i++)if(next[i].PS!=devices[i].PS||next[i].Id!=devices[i].Id||next[i].Name!=devices[i].Name){same=false;break;}
            if(same){UpdateDeviceControls();if(hud!=null&&hud.Visible)hud.Place();return;}
            syncing=true;
            try
            {
                devices=next;deviceBox.BeginUpdate();deviceBox.Items.Clear();int index=-1;
                for(int i=0;i<devices.Count;i++){deviceBox.Items.Add(devices[i]);if(devices[i].Id==selected)index=i;}
                if(index<0&&devices.Count>0)index=0;
                if(devices.Count==0){deviceBox.Items.Add(L.T("No controller detected"));index=0;}
                deviceBox.SelectedIndex=index;deviceBox.EndUpdate();
            }finally{syncing=false;}
            if(SelectedDevice!=null&&state.DeviceId!=SelectedDevice.Id){state.DeviceId=SelectedDevice.Id;MarkDirty();}
            if(SelectedDevice==null||SelectedDevice.Id!=selected){ResetFilters();frame=null;}UpdateDeviceControls();if(hud!=null&&hud.Visible)hud.Place();
        }
        private void DeviceSelectionChanged()
        {
            if(session!=null)return;
            if(SelectedDevice!=null){state.DeviceId=SelectedDevice.Id;MarkDirty();}
            if(demo)ViewMode(state.ShowAxes);demo=false;demoLeft=demoRight=Vec.Zero;frame=null;ResetFilters();UpdateDeviceControls();UpdateFooter();
        }
        private void UpdateDeviceControls()
        {
            DeviceInfo d=SelectedDevice;
            mapButton.Enabled=session==null&&!demo&&d!=null&&!d.XInput;
            demoButton.Text=demo?L.T("Exit demo"):L.T("Demo");
            demoButton.ForeColor=demo?Theme.Teal:Theme.Text;
            leftView.Demo=rightView.Demo=demo;
            calibrateButton.Enabled=!demo&&Connected&&!calibrating;
            driftButton.Enabled=!demo&&Connected&&!calibrating;
            if(demo){status.Text=L.T("●  SIMULATED INPUT");status.ForeColor=Theme.Teal;}
            else if(session!=null&&session.Live&&Connected){status.Text=L.T("●  XINPUT CONNECTED");status.ForeColor=Theme.Teal;}
            else if(scanFailed){status.Text=L.T("●  Device scan failed");status.ForeColor=Theme.Orange;}
            else if(Connected&&d!=null){status.Text=d.PS!=null?"●  PLAYSTATION":d.XInput?L.T("●  XINPUT CONNECTED"):L.T("●  JOYSTICK CONNECTED");status.ForeColor=Theme.Teal;}
            else {status.Text=session!=null?L.T("○  STARTING OUTPUT"):L.T("○  NO CONTROLLER");status.ForeColor=Theme.Muted;}
            UpdateOutputControls();
        }
        internal void StudioDemo(){
            if(!demo)ToggleDemo();OpenLab();
        }
        private void ToggleDemo()
        {
            if(session!=null)return;
            demo=!demo;if(demo&&scanFailed)outputMessage="";ViewMode(demo||state.ShowAxes);demoLeft=demoRight=Vec.Zero;frame=null;ResetFilters();UpdateDeviceControls();UpdateFooter();
        }
        private void Tick()
        {
            if(closing)return;
            double now=clock.Elapsed.TotalSeconds, dt=lastTick==0?.016:MathUtil.Clamp(now-lastTick,.001,.1);lastTick=now;
            if(session!=null&&session.Finished)
            {
                string err=session.Error;bool missingBus=session.BusMissing;session=null;frame=null;devices.Clear();ResetFilters();
                outputMessage=String.IsNullOrEmpty(err)?L.T("○  OUTPUT OFF  ·  Virtual controller disconnected."):L.T("Output stopped: ")+err;
                // Give Windows a short time to remove the virtual slot before
                // displaying devices again. Keep the existing source selected.
                lastScan=now;outputStartAllowedAt=now+1.6;UpdateDeviceControls();UpdateFooter();
                if(missingBus&&MessageBox.Show(this,L.T("The client SDK is present, but the ViGEmBus driver could not be contacted. Open driver setup?"),L.T("Driver missing"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning)==DialogResult.Yes)
                {
                    ShowDriverSetup();
                    return;
                }
            }
            if(!demo&&session==null&&now-lastScan>=1.5)ScanDevices();
            bool wasConnected=frame!=null;
            OutputSnapshot snap=session==null?null:session.Snapshot;
            if(session!=null)
            {
                frame=snap==null?null:snap.Raw;
                if(snap!=null&&snap.SourceSlot>=0&&!outputSourceShown)
                {
                    syncing=true;
                    try
                    {
                        deviceBox.BeginUpdate();
                        deviceBox.Items.Clear();
                        deviceBox.Items.Add(new DeviceInfo{Id="X:"+snap.SourceSlot,Name="Xbox / XInput  "+(snap.SourceSlot+1),XInput=true,Index=(uint)snap.SourceSlot});
                        deviceBox.SelectedIndex=0;outputSourceShown=true;
                    }
                    finally{deviceBox.EndUpdate();syncing=false;}
                }
            }
            else if(demo&&(pad.Visible||lab!=null&&!lab.IsDisposed))frame=new InputFrame{XInput=true,Sony=lab!=null&&!lab.IsDisposed,
                Left=new Vec(.8*Math.Cos(now*2),.8*Math.Sin(now*2)),Right=new Vec(.54*Math.Sin(now*3),.65*Math.Cos(now)),
                LT=.5+.5*Math.Sin(now*2),RT=.5+.5*Math.Cos(now*2),Buttons=4096u<<((int)(now*2)%4)};
            else if(demo)frame=new InputFrame{XInput=true,Left=demoLeft,Right=demoRight};
            else if(now<outputStartAllowedAt)frame=null;
            else
            {
                try { InputFrame f;frame=Devices.Poll(SelectedDevice,Current.Mapping,out f)?f:null; }
                catch(Exception){frame=null;scanFailed=true;}
            }
            if(session==null&&!demo&&frame!=null&&SelectedDevice!=null)AutoLink(SelectedDevice.Id);
            if(!Connected||demo)lastLinked=null;
            if(wasConnected!=(frame!=null))
            {
                if(frame==null&&calibrating)CancelCalibration(L.T("Calibration canceled: device disconnected."));
                leftFilter.Reset();rightFilter.Reset();UpdateDeviceControls();
            }
            Vec l=frame==null?Vec.Zero:frame.Left,r=frame==null?Vec.Zero:frame.Right;
            leftView.Raw=l;rightView.Raw=r;
            leftView.Filtered=snap!=null?snap.Left:frame==null?Vec.Zero:leftFilter.Update(l,Current.Left,dt);
            rightView.Filtered=snap!=null?snap.Right:frame==null?Vec.Zero:rightFilter.Update(r,Current.Right,dt);
            curveView.RawMagnitude=Math.Abs(editRight?r.X:l.X);
            buttonView.Frame=frame;
            if(pad.Visible){pad.Frame=frame;pad.LeftOut=leftView.Filtered;pad.RightOut=rightView.Filtered;pad.Invalidate();}
            buttonView.XInputMode=session!=null||SelectedDevice==null||SelectedDevice.XInput||demo;
            if(calibrating)UpdateCalibration(now,l,r);
            if(hud!=null&&hud.Visible&&now-lastHudUpdate>=.033)
            {
                lastHudUpdate=now;
                hud.UpdateFrame(frame,leftView.Filtered,rightView.Filtered,Current.Left,Current.Right,demo,session!=null&&session.Live);
            }
            leftView.Invalidate();rightView.Invalidate();curveView.Invalidate();buttonView.Invalidate();
            if(now-lastFooterUpdate>=.25){lastFooterUpdate=now;UpdateOutputControls();UpdateFooter();}
            if(dirty&&now-lastChange>1.1)SaveNow(false);
        }
        private void ResetFilters()
        {
            leftFilter.Reset();rightFilter.Reset();
            if(calibrating)CancelCalibration(L.T("Calibration canceled."));
        }
        private void SwitchStick(bool right)
        {
            if(editRight==right)return;
            if(calibrating&&!calibrateBoth)CancelCalibration(L.T("Calibration canceled."));editRight=right;SyncSettings();UpdateDeviceControls();
        }
        private void SyncSettings()
        {
            syncing=true;
            try
            {
                StickSettings s=Settings;
                enable.Checked=s.Enabled;shapeBox.SelectedIndex=(int)s.Shape;invX.Checked=s.InvertX;invY.Checked=s.InvertY;
                deadzone.SetValue((int)Math.Round(s.Deadzone*100));outer.SetValue((int)Math.Round(s.Outer*100));
                anti.SetValue((int)Math.Round(s.Anti*100));curve.SetValue((int)Math.Round(s.Curve*100));smoothing.SetValue((int)Math.Round(s.Smoothing*100));
                leftTab.BackColor=editRight?Theme.Field:Theme.Selected;leftTab.ForeColor=editRight?Theme.Text:Theme.Purple;
                rightTab.BackColor=editRight?Theme.Selected:Theme.Field;rightTab.ForeColor=editRight?Theme.Purple:Theme.Text;
                leftTab.FlatAppearance.BorderColor=editRight?Theme.Line:Theme.Purple;rightTab.FlatAppearance.BorderColor=editRight?Theme.Purple:Theme.Line;
                leftTab.FlatAppearance.MouseOverBackColor=editRight?Theme.Line:Theme.Selected;
                rightTab.FlatAppearance.MouseOverBackColor=editRight?Theme.Selected:Theme.Line;
                if(!calibrating){calibration.ForeColor=Theme.Muted;calibration.Text=String.Format(L.T("Center offset:  X {0:+0.000;-0.000;0.000}   Y {1:+0.000;-0.000;0.000}"),s.CenterX,s.CenterY);}
                selectedStick.Text=L.T("Working: ")+Current.Name;
                curveTitle.Text=(s.CustomCurve?L.T("Custom curve · "):L.T("Core curve · "))+(editRight?L.T("Right"):L.T("Left"));
                leftView.Settings=Current.Left;rightView.Settings=Current.Right;curveView.Settings=s;
                UpdateSettingControls();
            }finally{syncing=false;}
            leftView.Invalidate();rightView.Invalidate();curveView.Invalidate();
        }
        private void UpdateSettingControls()
        {
            bool yes=Settings.Enabled;
            shapeBox.Enabled=yes;invX.Enabled=invY.Enabled=yes;
            deadzone.Slider.Enabled=outer.Slider.Enabled=anti.Slider.Enabled=smoothing.Slider.Enabled=yes;
            curve.Slider.Enabled=yes&&!Settings.CustomCurve;
            UpdateDeviceControls();
        }
        private void ApplySettings()
        {
            if(syncing)return;
            StickSettings s=Settings;
            s.Enabled=enable.Checked;if(shapeBox.SelectedIndex>=0)s.Shape=(DeadzoneShape)shapeBox.SelectedIndex;
            s.Deadzone=deadzone.Slider.Value/100.0;s.Outer=outer.Slider.Value/100.0;s.Anti=anti.Slider.Value/100.0;
            s.Curve=curve.Slider.Value/100.0;s.Smoothing=smoothing.Slider.Value/100.0;
            s.InvertX=invX.Checked;s.InvertY=invY.Checked;
            s.Normalize();UpdateSettingControls();MarkDirty();
        }
        private void ShowAdvanced()
        {
            if(calibrating)CancelCalibration(L.T("Calibration canceled: advanced settings opened."));
            bool right=editRight;
            using(AdvancedForm dialog=new AdvancedForm(Settings,right))
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                if(right)Current.Right=dialog.Working.Clone();else Current.Left=dialog.Working.Clone();
                ResetFilters();SyncSettings();MarkDirty();
            }
        }
        private void ResetStick()
        {
            if(editRight)Current.Right=new StickSettings();else Current.Left=new StickSettings();
            ResetFilters();SyncSettings();MarkDirty();
        }
        private void ResetAll()
        {
            if(MessageBox.Show(this,L.T("Reset the working profile? Saved profiles will be kept."),"ControllerX",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            state.Current=new Profile();ResetFilters();SyncSettings();MarkDirty();
        }
        private bool AxisAvailable(int index)
        {
            return frame!=null&&(frame.XInput||(frame.AxisMask&(1<<index))!=0);
        }
        private void StartCalibration(bool both)
        {
            if(!Connected||demo||calibrating)return;
            AxisMapping m=Current.Mapping;
            bool leftOk=AxisAvailable(m.LX)&&AxisAvailable(m.LY)&&(frame.XInput||m.LX!=m.LY);
            bool rightOk=AxisAvailable(m.RX)&&AxisAvailable(m.RY)&&(frame.XInput||m.RX!=m.RY);
            if(((both||!editRight)&&!leftOk)||((both||editRight)&&!rightOk))
            {
                calibration.Text=L.T("Check the joystick axis mapping before calibration.");
                calibration.ForeColor=Theme.Orange;return;
            }
            calibrating=true;calibrateBoth=both;calibrateRight=editRight;
            calibrationStart=clock.Elapsed.TotalSeconds;
            calibrationLeft=new CenterSampler();calibrationRight=new CenterSampler();
            calibration.ForeColor=Theme.Purple;
            calibration.Text=both?L.T("Release both sticks and keep them still…"):L.T("Release the selected stick and keep it still…");
            UpdateDeviceControls();
        }
        private void CancelCalibration(string reason)
        {
            calibrating=false;calibrationLeft=null;calibrationRight=null;
            if(calibration!=null){calibration.ForeColor=Theme.Orange;calibration.Text=reason;}
            if(calibrateButton!=null)UpdateDeviceControls();
        }
        private void UpdateCalibration(double now,Vec left,Vec right)
        {
            if(frame==null||demo){CancelCalibration(L.T("Calibration canceled: device disconnected."));return;}
            double elapsed=now-calibrationStart;
            if(elapsed>=.35)
            {
                if(calibrateBoth||!calibrateRight)calibrationLeft.Add(left);
                if(calibrateBoth||calibrateRight)calibrationRight.Add(right);
            }
            if(elapsed<1.65)
            {
                calibration.Text=String.Format(L.T("Keep {0} still… {1}%"),calibrateBoth?L.T("both sticks"):L.T("the stick"),(int)MathUtil.Clamp(elapsed/1.65*100,0,99));
                return;
            }
            Vec l=Vec.Zero,r=Vec.Zero;
            string reason="";
            if((calibrateBoth||!calibrateRight)&&!calibrationLeft.TryGetCenter(out l,out reason)){CancelCalibration(L.T("Left: ")+reason);return;}
            if((calibrateBoth||calibrateRight)&&!calibrationRight.TryGetCenter(out r,out reason)){CancelCalibration(L.T("Right: ")+reason);return;}
            // Both sampled successfully before changing either offset.
            if(calibrateBoth||!calibrateRight){Current.Left.CenterX=l.X;Current.Left.CenterY=l.Y;}
            if(calibrateBoth||calibrateRight){Current.Right.CenterX=r.X;Current.Right.CenterY=r.Y;}
            bool disabled=((calibrateBoth||!calibrateRight)&&!Current.Left.Enabled)||((calibrateBoth||calibrateRight)&&!Current.Right.Enabled);
            calibrating=false;calibrationLeft=null;calibrationRight=null;
            ResetFilters();SyncSettings();MarkDirty();
            calibration.ForeColor=disabled?Theme.Orange:Theme.Teal;
            if(disabled)calibration.Text=L.T("Center saved. Enable processing to apply the correction.");
            else if(calibrateBoth)calibration.Text=String.Format(L.T("Drift fixed · L {0:P0} / R {1:P0} offset"),l.Length,r.Length);
            else calibration.Text=String.Format(L.T("Center corrected: X {0:+0.000;-0.000;0.000}  Y {1:+0.000;-0.000;0.000}"),
                Settings.CenterX,Settings.CenterY);
            UpdateDeviceControls();
        }
        private void SetHud(bool wanted,bool persist)
        {
            try
            {
                if(wanted)
                {
                    if(hud==null||hud.IsDisposed)
                    {
                        float scale;
                        using(Graphics g=CreateGraphics())scale=g.DpiX/96f;
                        hud=new HudForm(scale);
                    }
                    hud.Configure(state.Overlay);
                    hud.UpdateFrame(frame,leftView.Filtered,rightView.Filtered,Current.Left,Current.Right,demo,session!=null&&session.Live);
                    if(!hud.Visible)hud.Show();
                }
                else if(hud!=null&&!hud.IsDisposed)hud.Hide();
                state.HudEnabled=wanted;
            }
            catch(Exception ex)
            {
                state.HudEnabled=false;
                if(hud!=null&&!hud.IsDisposed)hud.Hide();
                outputMessage=L.T("HUD could not open: ")+ex.Message;UpdateFooter();
            }
            hudButton.Text=state.HudEnabled?L.T("HUD on"):L.T("HUD off");
            hudButton.BackColor=state.HudEnabled?Theme.Selected:Theme.Field;
            hudButton.ForeColor=state.HudEnabled?Theme.Purple:Theme.Text;
            hudButton.FlatAppearance.MouseOverBackColor=state.HudEnabled?Theme.Selected:Theme.Line;
            hudButton.Invalidate();
            if(persist)MarkDirty();
        }
        private void ShowMapping()
        {
            DeviceInfo d=SelectedDevice;
            if(d==null||d.XInput||demo||session!=null)return;
            if(calibrating)CancelCalibration(L.T("Calibration canceled: axis mapping opened."));
            using(MappingForm dialog=new MappingForm(d,Current.Mapping))
            {
                if(dialog.ShowDialog(this)==DialogResult.OK){Current.Mapping=dialog.Mapping;ResetFilters();MarkDirty();}
            }
        }
        private void MarkDirty(){dirty=true;lastChange=clock.Elapsed.TotalSeconds;if(session!=null)session.UpdateProfile(Current);}
        private bool SaveNow(bool show)
        {
            try
            {
                StateStore.Save(state);dirty=false;saveError="";
                UpdateFooter();
                return true;
            }
            catch(Exception ex)
            {
                dirty=true;lastChange=clock.Elapsed.TotalSeconds;saveError=ex.Message;UpdateFooter();
                if(show)MessageBox.Show(this,L.T("Could not save your settings.\n")+saveError,"ControllerX",MessageBoxButtons.OK,MessageBoxIcon.Error);
                return false;
            }
        }
        private void SyncProfiles(string selectName)
        {
            profileBox.BeginUpdate();profileBox.Items.Clear();
            if(state.Profiles.Count==0){profileBox.Items.Add(L.T("No saved profiles"));profileBox.SelectedIndex=0;}
            else
            {
                int index=0;
                for(int i=0;i<state.Profiles.Count;i++){profileBox.Items.Add(state.Profiles[i].Name);if(String.Equals(state.Profiles[i].Name,selectName,StringComparison.OrdinalIgnoreCase))index=i;}
                profileBox.SelectedIndex=index;
            }
            profileBox.EndUpdate();UpdateProfileButtons();
        }
        private void UpdateProfileButtons()
        {
            bool valid=profileBox!=null&&profileBox.SelectedIndex>=0&&profileBox.SelectedIndex<state.Profiles.Count;
            if(loadButton!=null)loadButton.Enabled=valid;if(deleteButton!=null)deleteButton.Enabled=valid;
        }
        private void SaveProfile()
        {
            using(NameForm prompt=new NameForm(Current.Name))
            {
                if(prompt.ShowDialog(this)!=DialogResult.OK)return;
                string name=prompt.ProfileName;
                int index=state.Profiles.FindIndex(delegate(Profile p){return String.Equals(p.Name,name,StringComparison.OrdinalIgnoreCase);});
                if(index>=0&&MessageBox.Show(this,L.T("Replace saved profile “")+name+L.T("”?"),"ControllerX",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                if(index<0&&state.Profiles.Count>=200){MessageBox.Show(this,L.T("Maximum 200 profiles."));return;}
                Current.Name=name;Profile copy=Current.Clone();
                if(index>=0)state.Profiles[index]=copy;else state.Profiles.Add(copy);
                MarkDirty();SyncProfiles(name);SyncSettings();SaveNow(true);
            }
        }
        private void LoadProfile()
        {
            int i=profileBox.SelectedIndex;if(i<0||i>=state.Profiles.Count)return;
            if(MessageBox.Show(this,L.T("Load “")+state.Profiles[i].Name+L.T("”? This replaces the working settings."),"ControllerX",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            state.Current=state.Profiles[i].Clone();ResetFilters();SyncSettings();MarkDirty();SaveNow(true);
        }
        private void DeleteProfile()
        {
            int i=profileBox.SelectedIndex;if(i<0||i>=state.Profiles.Count)return;
            if(MessageBox.Show(this,L.T("Delete “")+state.Profiles[i].Name+L.T("” from saved profiles?"),"ControllerX",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            state.Profiles.RemoveAt(i);SyncProfiles(null);MarkDirty();SaveNow(true);
        }
        private void OnClosing(object sender,FormClosingEventArgs e)
        {
            if(session!=null)
            {
                if(!session.WaitForStop(4000))
                {
                    e.Cancel=true;MessageBox.Show(this,L.T("Virtual output is still disconnecting. Wait a few seconds and close again."),"ControllerX");return;
                }
                session=null;UpdateDeviceControls();
            }
            if(dirty&&!SaveNow(false))
            {
                if(MessageBox.Show(this,L.T("Settings could not be saved. Exit anyway?\n")+saveError,"ControllerX",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes){e.Cancel=true;return;}
            }
            if(lab!=null)lab.Close(); closing=true;timer.Stop();timer.Dispose();
            if(hud!=null&&!hud.IsDisposed){hud.Close();hud.Dispose();hud=null;}
        }
    }

    internal sealed class NameForm:Form
    {
        private TextBox name;
        public string ProfileName { get { return name.Text.Trim(); } }
        public NameForm(string initial)
        {
            Text=L.T("Save profile");StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=false;ShowInTaskbar=false;ClientSize=new Size(360,125);BackColor=Theme.Card;ForeColor=Theme.Text;Font=Theme.Normal;
            Label label=Theme.Label(L.T("Profile name"),Theme.Strong,Theme.Text);label.Location=new Point(16,13);
            name=new TextBox{Text=initial,MaxLength=60,Location=new Point(16,39),Width=328,BackColor=Theme.Field,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle,Font=Theme.Normal};
            Button ok=Theme.Button(L.T("Save"),delegate{if(ProfileName.Length==0){MessageBox.Show(this,L.T("Enter a profile name."));return;}DialogResult=DialogResult.OK;Close();},true);
            Button cancel=Theme.Button(L.T("Cancel"),delegate{DialogResult=DialogResult.Cancel;Close();},false);
            ok.Location=new Point(265,78);cancel.Location=new Point(170,78);
            Controls.Add(label);Controls.Add(name);Controls.Add(ok);Controls.Add(cancel);
            AcceptButton=ok;CancelButton=cancel;Shown+=delegate{name.Focus();name.SelectAll();};
        }
    }

    internal sealed class MappingForm:Form
    {
        public AxisMapping Mapping;
        private readonly DeviceInfo device;
        private readonly ChoiceBox[] choices=new ChoiceBox[4];
        private CheckBox yl,yr;
        private Label axes;
        private Timer timer;
        public MappingForm(DeviceInfo d,AxisMapping initial)
        {
            device=d;Mapping=initial.Clone();
            Text=L.T("Axis mapping");StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=false;ShowInTaskbar=false;ClientSize=new Size(430,330);BackColor=Theme.Card;ForeColor=Theme.Text;Font=Theme.Normal;
            Label intro=Theme.Label(L.T("Move each stick to identify its Windows axes."),Theme.Normal,Theme.Text);intro.Location=new Point(16,16);Controls.Add(intro);
            axes=Theme.Label("",Theme.Small,Theme.Teal);axes.AutoSize=false;axes.Size=new Size(400,60);axes.Location=new Point(16,45);Controls.Add(axes);
            string[] labels={L.T("Left X"),L.T("Left Y"),L.T("Right X"),L.T("Right Y")};int[] values={Mapping.LX,Mapping.LY,Mapping.RX,Mapping.RY};
            for(int i=0;i<4;i++)
            {
                Label l=Theme.Label(labels[i],Theme.Normal,Theme.Text);l.Location=new Point(16,111+i*34);Controls.Add(l);
                choices[i]=Theme.Combo();choices[i].Items.AddRange(new object[]{"X","Y","Z","R","U","V"});choices[i].SelectedIndex=values[i];
                choices[i].Location=new Point(122,107+i*34);choices[i].Width=92;Controls.Add(choices[i]);
            }
            yl=Theme.Check(L.T("Reverse Y"));yr=Theme.Check(L.T("Reverse Y"));
            yl.Checked=Mapping.ReverseLY;yr.Checked=Mapping.ReverseRY;yl.Location=new Point(240,142);yr.Location=new Point(240,210);Controls.Add(yl);Controls.Add(yr);
            Button apply=Theme.Button(L.T("Apply"),delegate{
                Mapping.LX=choices[0].SelectedIndex;Mapping.LY=choices[1].SelectedIndex;Mapping.RX=choices[2].SelectedIndex;Mapping.RY=choices[3].SelectedIndex;
                Mapping.ReverseLY=yl.Checked;Mapping.ReverseRY=yr.Checked;
                DialogResult=DialogResult.OK;Close();
            },true);
            Button cancel=Theme.Button(L.T("Cancel"),delegate{DialogResult=DialogResult.Cancel;Close();},false);
            apply.Location=new Point(328,278);cancel.Location=new Point(232,278);Controls.Add(apply);Controls.Add(cancel);AcceptButton=apply;CancelButton=cancel;
            timer=new Timer{Interval=40};timer.Tick+=delegate{UpdateAxes();};timer.Start();
            FormClosed+=delegate{timer.Stop();timer.Dispose();};
        }
        private void UpdateAxes()
        {
            InputFrame f;
            try
            {
                if(!Devices.Poll(device,Mapping,out f)){axes.Text=L.T("Controller disconnected.");return;}
                string[] n={"X","Y","Z","R","U","V"};string[] vals=new string[6];
                for(int i=0;i<6;i++)vals[i]=n[i]+": "+((f.AxisMask&(1<<i))!=0?f.Axes[i].ToString("+0.00;-0.00;0.00"):"—");
                axes.Text=String.Join("     ",new string[]{vals[0],vals[1],vals[2]})+"\n"+String.Join("     ",new string[]{vals[3],vals[4],vals[5]});
            }catch{axes.Text=L.T("Unable to read joystick.");}
        }
    }
}
