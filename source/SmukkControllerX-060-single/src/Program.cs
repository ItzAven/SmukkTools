using System;
using System.Threading;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    internal static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            if(args.Length>0 && args[0]=="--self-test")
            {
                Environment.ExitCode=SelfTests.Run();
                return;
            }
            bool first;
            using(Mutex mutex=new Mutex(true,@"Local\SmukkControllerX",out first))
            {
                if(!first){MessageBox.Show(L.T("Smukk ControllerX is already running."),"ControllerX",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try
                {
                    AppState state=StateStore.Load();state.Normalize();L.Set(state.Language);
                    try { OfflineFiles.Prepare(); }
                    catch(Exception issue){
                        MessageBox.Show((state.Language=="hu"?"Az offline fájlok ellenőrzése sikertelen. Ellenőrizd a jogosultságokat és a fájlokat. A program korlátozott módban indul.":"Offline file verification failed. Check file permissions and integrity. Some functions may be unavailable.")+"\n"+issue.Message+"\n"+OfflineFiles.Folder,"ControllerX",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                    }
                    if(args.Length>0&&args[0]=="--setup-output")Application.Run(new DriverSetupForm());
                    else
                    {
                        bool studioDemo=args.Length>0&&args[0]=="--studio-demo";
                        if(!studioDemo&&!state.GuideSeen&&StateStore.LoadWarning==""){
                            using(Guide intro=new Guide(state.Language=="hu"||(!System.IO.File.Exists(StateStore.FilePath)&&System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="hu"),true)){
                                if(intro.ShowDialog()!=DialogResult.OK)return;
                                state.Language=intro.Hu?"hu":"en";state.GuideSeen=true;
                                try{StateStore.Save(state);}catch(Exception ex){MessageBox.Show(ex.Message,"ControllerX");}
                            }
                        }
                        bool restart;
                        do
                        {
                            L.Set(state.Language);
                            using(MainForm main=new MainForm(state))
                            {
                                if(studioDemo)main.Shown+=delegate{main.StudioDemo();};
                                Application.Run(main);
                                restart=main.RestartRequested;
                            }
                        }while(restart);
                    }
                }
                catch(Exception ex){MessageBox.Show(ex.ToString(),L.T("ControllerX – startup error"),MessageBoxButtons.OK,MessageBoxIcon.Error);Environment.ExitCode=1;}
                finally { Sony.Shutdown();mutex.ReleaseMutex(); }
            }
        }
    }
}
