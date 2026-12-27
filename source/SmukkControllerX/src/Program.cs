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
                    if(args.Length>0&&args[0]=="--setup-output")Application.Run(new DriverSetupForm());
                    else
                    {
                        if(!state.GuideSeen&&StateStore.LoadWarning==""){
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
                                Application.Run(main);
                                restart=main.RestartRequested;
                            }
                        }while(restart);
                    }
                }
                catch(Exception ex){MessageBox.Show(ex.ToString(),L.T("ControllerX – startup error"),MessageBoxButtons.OK,MessageBoxIcon.Error);Environment.ExitCode=1;}
                finally { mutex.ReleaseMutex(); }
            }
        }
    }
}
