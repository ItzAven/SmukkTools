using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    internal sealed class DriverSetupForm : Form
    {
        private Label sdkStatus,detail,busStatus;
        private Button import,done;
        private BackgroundWorker worker;
        private bool busy;
        public DriverSetupForm()
        {
            Text=L.T("Virtual controller setup");StartPosition=FormStartPosition.CenterParent;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;ShowInTaskbar=false;
            AutoScaleMode=AutoScaleMode.Font;ClientSize=new Size(714,534);BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Normal;
            TableLayoutPanel grid=new TableLayoutPanel{Dock=DockStyle.Fill,BackColor=Theme.Bg,Padding=new Padding(20),ColumnCount=1,RowCount=11};
            int[] heights={34,42,30,50,42,43,48,57,44,40,59};
            foreach(int n in heights)grid.RowStyles.Add(new RowStyle(SizeType.Absolute,n));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            Controls.Add(grid);
            Label title=Theme.Label(L.T("Virtual Xbox 360 output"),Theme.Title,Theme.Text);title.Dock=DockStyle.Fill;grid.Controls.Add(title,0,0);
            Label warning=Theme.Label((L.T("Settings")=="Beállítások"?"Beépített offline kliens. A ViGEmBus külön telepítendő.":"Offline client included. ViGEmBus is required separately."),Theme.Small,Theme.Muted);
            warning.AutoSize=false;warning.Dock=DockStyle.Fill;grid.Controls.Add(warning,0,1);
            sdkStatus=Theme.Label("",Theme.Strong,Theme.Muted);sdkStatus.AutoSize=false;sdkStatus.Dock=DockStyle.Fill;grid.Controls.Add(sdkStatus,0,2);
            detail=Theme.Label(VirtualXboxLink.SdkPath,Theme.Small,Theme.Muted);detail.AutoSize=false;detail.Dock=DockStyle.Fill;grid.Controls.Add(detail,0,3);
            FlowLayoutPanel first=Flow();
            import=Theme.Button(L.T("Import .nupkg"),ImportSdk,false);first.Controls.Add(import);
            grid.Controls.Add(first,0,4);
            FlowLayoutPanel driver=Flow();
            driver.Controls.Add(Theme.Label(L.T("Driver:"),Theme.Normal,Theme.Muted));
            driver.Controls.Add(Theme.Label("ViGEmBus 1.22.0",Theme.Small,Theme.Text));
            driver.Controls.Add(Theme.Button(L.T("Check driver"),CheckDriver,false));
            busStatus=Theme.Label(L.T("Not checked"),Theme.Small,Theme.Muted);busStatus.Margin=new Padding(5,9,0,0);driver.Controls.Add(busStatus);grid.Controls.Add(driver,0,5);
            Label guide=Theme.Label(L.T("If a game reacts twice, use HidHide to hide ONLY the physical controller from games. Add this exact ControllerX.exe to Applications first. Leave the virtual Xbox device visible."),Theme.Small,Theme.Text);
            guide.AutoSize=false;guide.Dock=DockStyle.Fill;grid.Controls.Add(guide,0,6);
            FlowLayoutPanel second=Flow();second.Controls.Add(Theme.Button("HidHide",Guide.OpenClient,false));

            second.Controls.Add(Theme.Button(L.T("Copy EXE path"),delegate{try{Clipboard.SetText(Application.ExecutablePath);}catch(Exception ex){MessageBox.Show(this,ex.Message);}},false));grid.Controls.Add(second,0,7);
            Label note=Theme.Label(L.T("Reconnect after changing HidHide. Disable its hiding switch to restore normal controller access. Use only in games that allow remapping."),Theme.Small,Theme.Muted);
            note.AutoSize=false;note.Dock=DockStyle.Fill;grid.Controls.Add(note,0,8);
            Label note2=Theme.Label("Nefarius.ViGEm.Client 1.21.256   /   SHA-256",Theme.Small,Theme.Purple);grid.Controls.Add(note2,0,9);
            FlowLayoutPanel last=Flow();
            last.Controls.Add(Theme.Button(L.T("Windows controller test"),delegate{try{Process.Start(new ProcessStartInfo{FileName=Path.Combine(Environment.SystemDirectory,"control.exe"),Arguments="\""+Path.Combine(Environment.SystemDirectory,"joy.cpl")+"\"",WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false});}catch(Exception ex){MessageBox.Show(this,ex.Message);}},false));
            done=Theme.Button(L.T("Done"),delegate{Close();},true);last.Controls.Add(done);grid.Controls.Add(last,0,10);
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy){e.Cancel=true;MessageBox.Show(this,L.T("Wait until the SDK operation finishes."),"ControllerX");}};
            Shown+=delegate{WindowStyle.Apply(this,true);};
            RefreshState();
        }
        private FlowLayoutPanel Flow(){return new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=new Padding(0),Padding=new Padding(0,4,0,0),BackColor=Theme.Bg};}
        private void RefreshState()
        {
            bool yes=File.Exists(VirtualXboxLink.SdkPath);
            sdkStatus.Text=yes?L.T("●  Client SDK found  ·  Driver checked when output starts"):L.T("○  Client SDK not installed");
            if(yes)try{using(FileStream f=File.OpenRead(VirtualXboxLink.SdkPath))SdkInstaller.Verify(f);}catch(Exception ex){yes=false;sdkStatus.Text=ex.Message;}
            sdkStatus.ForeColor=yes?Theme.Teal:Theme.Orange;
        }
        private void CheckDriver()
        {
            if(busy)return;
            if(!File.Exists(VirtualXboxLink.SdkPath))
            {
                detail.Text=L.T("Local client SDK missing.");
                busStatus.Text=L.T("○ Not ready");busStatus.ForeColor=Theme.Orange;return;
            }
            try
            {
                VirtualXboxLink.ProbeDriver();
                busStatus.Text=L.T("● Ready");busStatus.ForeColor=Theme.Teal;
                detail.Text=L.T("ViGEmBus is reachable. Close setup and start output.");
            }
            catch(Exception ex)
            {
                busStatus.Text=L.T("○ Not ready");busStatus.ForeColor=Theme.Orange;
                detail.Text=VirtualXboxLink.Describe(ex);
                MessageBox.Show(this,detail.Text,L.T("Driver check"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }

        private void ImportSdk()
        {
            using(OpenFileDialog dlg=new OpenFileDialog{Title=L.T("Select the official Nefarius.ViGEm.Client 1.21.256 package"),Filter=L.T("NuGet packages (*.nupkg)|*.nupkg|ZIP archive (*.zip)|*.zip"),CheckFileExists=true,Multiselect=false})
                if(dlg.ShowDialog(this)==DialogResult.OK)BeginInstall(dlg.FileName);
        }
        private void BeginInstall(string local)
        {
            if(busy)return;
            if(File.Exists(VirtualXboxLink.SdkPath)&&MessageBox.Show(this,L.T("Replace the existing local SDK? Restart ControllerX afterwards. If the DLL is in use, close ControllerX and use SETUP-OUTPUT.cmd instead."),L.T("Replace SDK"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            busy=true;import.Enabled=done.Enabled=false;
            sdkStatus.Text=L.T("○  Installing SDK…");sdkStatus.ForeColor=Theme.Purple;
            worker=new BackgroundWorker{WorkerReportsProgress=true};
            worker.DoWork+=delegate(object sender,DoWorkEventArgs e)
            {
                SdkInstaller.Install((string)e.Argument,delegate(string stage){worker.ReportProgress(0,stage);});
            };
            worker.ProgressChanged+=delegate(object sender,ProgressChangedEventArgs e){detail.Text=(string)e.UserState;};
            worker.RunWorkerCompleted+=delegate(object sender,RunWorkerCompletedEventArgs e)
            {
                busy=false;import.Enabled=done.Enabled=true;RefreshState();
                if(e.Error!=null)
                {
                    detail.Text=L.T("SDK installation failed. See the exact stage and Windows error in the dialog.");
                    MessageBox.Show(this,e.Error.Message+L.T("\r\n\r\nIf access is denied, check that the local SDK folder is writable and the app is not using the DLL. Do not disable Windows protections."),L.T("SDK setup failed"),MessageBoxButtons.OK,MessageBoxIcon.Error);
                }
                else
                {
                    sdkStatus.Text=L.T("●  SDK installed successfully");sdkStatus.ForeColor=Theme.Teal;busStatus.Text=L.T("Not checked");busStatus.ForeColor=Theme.Muted;
                    detail.Text=L.T("Install ViGEmBus if required. Restart ControllerX if replacing an existing SDK.");
                }
                worker.Dispose();worker=null;
            };
            worker.RunWorkerAsync(local);
        }

    }
}
