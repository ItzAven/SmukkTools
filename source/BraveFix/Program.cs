using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

static partial class Program {
    const string Key=@"SOFTWARE\Policies\BraveSoftware\Brave";
    const string Password="PasswordManagerEnabled";
    static readonly string[] Names={Password,"AutofillAddressEnabled","AutofillCreditCardEnabled","PromptForDownloadLocation","ShowHomeButton","BookmarkBarEnabled","BraveAIChatEnabled","BraveNewsDisabled","BraveRewardsDisabled","BraveWalletDisabled"};
    static readonly string Dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SmukkTools","BraveFix4");
    static readonly string Last=Path.Combine(Dir,"last.json");
    static string Read(RegistryKey root,string n){
        using var k=root.OpenSubKey(Key);
        if(k?.GetValue(n,null,RegistryValueOptions.DoNotExpandEnvironmentNames)==null)return "-";
        return k.GetValueKind(n)==RegistryValueKind.DWord&&k.GetValue(n) is int v&&v is 0 or 1 ? v.ToString() : "?";
    }
    static void Write(RegistryKey root,string name,string val){
        if(!Names.Contains(name)||val is not ("0" or "1" or "-"))throw new InvalidDataException();
        if(val=="-"){using var k=root.OpenSubKey(Key,true);k?.DeleteValue(name,false);}
        else {using var k=root.CreateSubKey(Key);k.SetValue(name,int.Parse(val),RegistryValueKind.DWord);}
        if(Read(root,name)!=val)throw new IOException(name);
    }
    record Change(string Name,string Before,string After,bool Machine=false);
    static void Check(Change[] changes,bool machine){
        if(changes.Length==0||changes.Length>Names.Length||changes.Select(x=>x.Name).Distinct().Count()!=changes.Length)throw new InvalidDataException();
        foreach(var c in changes){
            if(c.Machine!=machine||!Names.Contains(c.Name)||c.Before is not ("0" or "1" or "-")||c.After is not ("0" or "1" or "-")||c.After==c.Before)
                throw new InvalidDataException();
            if(Read(machine?Registry.LocalMachine:Registry.CurrentUser,c.Name)!=c.Before||(!machine&&Read(Registry.LocalMachine,c.Name)!="-"))
                throw new InvalidOperationException("Refresh / Frissítés: "+c.Name);
        }
    }
    static void Commit(Change[] batch,bool machine){
        var root=machine?Registry.LocalMachine:Registry.CurrentUser;
        var done=new Stack<Change>();
        try{
            foreach(var c in batch){
                Check(new[]{c},machine);
                done.Push(c);Write(root,c.Name,c.After);
            }
        }catch{
            foreach(var c in done)try{if(Read(root,c.Name)==c.After)Write(root,c.Name,c.Before);}catch{}
            throw;
        }
    }
    static int Elevated(string payload,bool hu){
        if(payload.Length>5000)return 2;
        var changes=JsonSerializer.Deserialize<Change[]>(Convert.FromBase64String(payload))!;
        Check(changes,true);
        string Display(Change c,string v){
            if(v=="-")return hu?"Alap":"Default";
            bool on=(v=="1")!=c.Name.EndsWith("Disabled",StringComparison.Ordinal);
            return on?(hu?"Be":"On"):(hu?"Ki":"Off");
        }
        var lines=string.Join("\n",changes.Select(c=>c.Name+"    "+Display(c,c.Before)+" → "+Display(c,c.After)));
        string msg=hu?"MINDEN Windows-felhasználót érint. Csak saját, nem felügyelt gépen, saját szabályokat módosíts. Az Alap törli a gépszintű szabályt. Folytatod?":"Affects ALL Windows users. Only change your own policies on a personal, unmanaged PC. Default removes the machine policy. Continue?";
        if(MessageBox.Show(msg+"\n\n"+lines,"Brave Fix 4.0.2 • HKLM",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return 1;
        Commit(changes,true);return 0;
    }
    static void Apply(Change[] changes,bool undo,bool hu){
        bool machine=changes.Any(c=>c.Machine);
        if(machine&&changes.Any(c=>!c.Machine))throw new InvalidOperationException(hu?"A gépszintű és a saját beállításokat külön mentsd.":"Save machine and user changes separately.");
        Check(changes,machine);
        var root=machine?Registry.LocalMachine:Registry.CurrentUser;
        string? previous=!undo&&File.Exists(Last)?File.ReadAllText(Last):null;
        if(!undo){
            File.WriteAllText(Last+".tmp",JsonSerializer.Serialize(changes));
            File.Move(Last+".tmp",Last,true);
        }
        try{
            if(machine){
                string payload=Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(changes));
                using var p=Process.Start(new ProcessStartInfo(Environment.ProcessPath!,"--machine "+payload+" "+(hu?"hu":"en")){Verb="runas",UseShellExecute=true})!;
                p.WaitForExit();
                if(p.ExitCode!=0)throw new OperationCanceledException(hu?"Megszakítva. Frissítsd az állapotot.":"Canceled. Refresh the status.");
            }else Commit(changes,false);
            if(changes.Any(c=>Read(root,c.Name)!=c.After))throw new IOException("Refresh / Frissítés");
        }catch{
            if(!undo&&(previous!=null||File.Exists(Last))&&changes.All(c=>Read(root,c.Name)==c.Before)){
                if(previous==null)File.Delete(Last);else File.WriteAllText(Last,previous);
            }
            throw;
        }
        if(undo)File.Delete(Last);
    }
    static void Undo(bool hu){
        var list=JsonSerializer.Deserialize<Change[]>(File.ReadAllText(Last))!;
        Apply(list.Select(c=>new Change(c.Name,c.After,c.Before,c.Machine)).ToArray(),true,hu);
    }
    [STAThread] static void Main(string[] args){
        ApplicationConfiguration.Initialize();
        try{
            if(args.Length>0&&args[0]!="--native"){Environment.ExitCode=2;if(args.Length==3&&args[0]=="--machine")Environment.ExitCode=Elevated(args[1],args[2]=="hu");return;}
            Directory.CreateDirectory(Dir);
            using var mutex=new Mutex(true,"Local\\SmukkToolsBraveFix4",out var first);
            if(!first){MessageBox.Show("Brave Fix 4.0.2 • Already open / Már fut.");return;}
            using var form=new Form{Text="Brave Fix 4.0.2   •   SmukkTools",StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(1070,708),MinimumSize=new Size(670,510),BackColor=Color.FromArgb(16,18,24),Icon=Icon.ExtractAssociatedIcon(Environment.ProcessPath!)};
            var web=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=form.BackColor};
            form.Controls.Add(web);
            var loading=new Label{Dock=DockStyle.Fill,BackColor=form.BackColor,ForeColor=Color.Coral,Font=new Font("Segoe UI",15),TextAlign=ContentAlignment.MiddleCenter,Text="Brave Fix 4.0.2   •   Loading / Betöltés…\nF8   ·   Native / Natív"};
            form.Controls.Add(loading);loading.BringToFront();
            using var timeout=new System.Windows.Forms.Timer{Interval=8000};
            bool fallback=false;
            void Switch(string why){
                if(fallback||form.IsDisposed)return;
                fallback=true;timeout.Stop();web.Hide();loading.Hide();
                Native(form,why);
            }
            timeout.Tick+=(_,_)=>Switch("Timeout");
            form.KeyPreview=true;
            form.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.F8)Switch("F8");};
            const string Page="https://bravefix.invalid/index.html";
            form.Shown+=async (_,_)=>{
                if(Environment.GetCommandLineArgs().Contains("--native")){Switch("Manual");return;}
                timeout.Start();
                try{
                    var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Dir,"WebView"));
                    if(fallback||form.IsDisposed)return;
                    await web.EnsureCoreWebView2Async(env);
                    if(fallback||form.IsDisposed)return;
                    var core=web.CoreWebView2;
                    core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;
                    core.Settings.AreHostObjectsAllowed=false;
                    core.NavigationStarting+=(_,e)=>e.Cancel=e.Uri!=Page;
                    core.NavigationCompleted+=(_,e)=>{if(!e.IsSuccess)Switch("Navigation");};
                    core.ProcessFailed+=(_,e)=>Switch("WebView2");
                    core.NewWindowRequested+=(_,e)=>e.Handled=true;
                    void State(string result=""){
                        var rows=Names.Select(n=>new{name=n,user=Read(Registry.CurrentUser,n),machine=Read(Registry.LocalMachine,n)}).ToArray();
                        core.PostWebMessageAsJson(JsonSerializer.Serialize(new{rows,result,undo=File.Exists(Last),hu=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="hu"}));
                    }
                    core.WebMessageReceived+=async (_,e)=>{
                        if(fallback||e.Source!=Page)return;
                        try{
                            using var doc=JsonDocument.Parse(e.WebMessageAsJson);
                            var j=doc.RootElement;
                            switch(j.GetProperty("cmd").GetString()){
                                case "native":Switch("F8");return;
                                case "ready":timeout.Stop();loading.Hide();web.BringToFront();return;
                                case "site": Process.Start(new ProcessStartInfo("https://itzaven.github.io/SmukkTools/index.html"){UseShellExecute=true});return;
                                case "copy": Clipboard.SetText("brave://policy");core.PostWebMessageAsJson("{\"copied\":true}");return;
                                case "refresh":State();return;
                                case "apply":
                                case "undo":
                                    var hu=j.GetProperty("hu").GetBoolean();
                                    bool undo=j.GetProperty("cmd").GetString()=="undo";
                                    var changes=undo?null:j.GetProperty("changes").Deserialize<Change[]>()!;
                                    form.Enabled=false;
                                    try{await Task.Run(()=>{if(undo)Undo(hu);else Apply(changes!,false,hu);});}
                                    finally{if(!form.IsDisposed)form.Enabled=true;}
                                    if(!form.IsDisposed)State(undo?"undone":"saved");return;
                            }
                        }catch(Exception ex){if(!form.IsDisposed)core.PostWebMessageAsJson(JsonSerializer.Serialize(new{error=ex.Message}));}
                    };
                    var asm=Assembly.GetExecutingAssembly();
                    using var reader=new StreamReader(asm.GetManifestResourceStream(asm.GetManifestResourceNames().Single(s=>s.EndsWith(".index.html")))!);
                    var html=System.Text.Encoding.UTF8.GetBytes(reader.ReadToEnd());
                    core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
                    core.WebResourceRequested+=(_,e)=>{
                        e.Response=e.Request.Uri==Page
                          ?env.CreateWebResourceResponse(new MemoryStream(html),200,"OK","Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store")
                          :env.CreateWebResourceResponse(null,403,"Forbidden","");
                    };
                    core.Navigate(Page);
                }catch(Exception){Switch("WebView2");}
            };
            Application.Run(form);
        }catch(Exception ex){MessageBox.Show(ex.Message,"Brave Fix 4");}
    }
}
