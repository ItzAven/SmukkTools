using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace SmukkSight;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var form = new Studio();
        Application.Run(form);
    }
}

sealed class Studio : Form
{
    const string SiteUrl = "https://itzaven.github.io/SmukkTools/index.html";
    const string Origin = "https://sight.smukk.invalid/";
    const int Hotkey = 9001;
    const int WM_HOTKEY = 0x0312;
    const int WM_DISPLAYCHANGE = 0x007e;
    static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SmukkTools","Sight");
    static readonly string OldFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NEXUS","CrosshairStudio","current-profile.json");
    readonly WebView2 web = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(12,13,19), AllowExternalDrop = false };
    readonly SightWindow sight = new();
    bool registered, ready, active, stopped;
    byte[]? frame;
    string monitor = "";
    int offsetX, offsetY;

    [DllImport("user32.dll", SetLastError=true)]
    static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hwnd, int id);

    internal Studio()
    {
        Text = "Smukk Sight";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = web.DefaultBackgroundColor;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        var area = Screen.PrimaryScreen!.WorkingArea;
        MinimumSize = new Size(Math.Min(800, area.Width),Math.Min(580,area.Height));
        Size = new Size(Math.Min(1340, area.Width), Math.Min(895, area.Height));
        Controls.Add(web);
    }

    protected override async void OnShown(EventArgs args)
    {
        base.OnShown(args);
        try
        {
            Directory.CreateDirectory(Folder);
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Folder,"Browser"));
            if (stopped) return;
            await web.EnsureCoreWebView2Async(env);
            if (stopped) return;
            var core = web.CoreWebView2;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.NewWindowRequested += (_,e)=>e.Handled=true;
            core.PermissionRequested += (_,e)=>e.State=CoreWebView2PermissionState.Deny;
            core.NavigationStarting += (_,e)=>e.Cancel=e.Uri!=Origin+"index.html";
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += (_,e) =>
            {
                var path = e.Request.Uri.StartsWith(Origin,StringComparison.Ordinal)
                    ? new Uri(e.Request.Uri).AbsolutePath.TrimStart('/') : "";
                var mime = Path.GetExtension(path) switch
                {
                    ".html" => "text/html; charset=utf-8", ".css" => "text/css",
                    ".js" => "text/javascript", ".woff2"=>"font/woff2",
                    ".svg"=>"image/svg+xml", ".webp"=>"image/webp", _=>""
                };
                var stream = mime.Length == 0 ? null : Assembly.GetExecutingAssembly().GetManifestResourceStream("SmukkSight.UI."+path.Replace('/','.'));
                e.Response = stream == null
                    ? env.CreateWebResourceResponse(null,404,"Not found","")
                    : env.CreateWebResourceResponse(stream,200,"OK","Content-Type: "+mime+"\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff");
            };
            core.WebMessageReceived += Message;
            core.ProcessFailed += (_,e)=>{
                if (e.ProcessFailedKind is CoreWebView2ProcessFailedKind.RenderProcessExited or CoreWebView2ProcessFailedKind.BrowserProcessExited)
                { ready=false; active=false; sight.Hide(); }
            };
            core.NavigationCompleted += (_,e)=>{if(!e.IsSuccess && !stopped) MessageBox.Show("Smukk Sight – "+e.WebErrorStatus);};
            core.Navigate(Origin+"index.html");
        }
        catch (Exception ex)
        {
            if (stopped) return;
            MessageBox.Show("A felület indítása sikertelen. Ellenőrizd a Microsoft Edge WebView2 Runtime telepítését.\n\n"+ex.Message,
                Text, MessageBoxButtons.OK,MessageBoxIcon.Error);
            Close();
        }
    }

    void Send(object message)
    {
        if (ready && !stopped) web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message));
    }

    void Screens()
    {
        var all = Screen.AllScreens;
        var selected = all.FirstOrDefault(x=>x.DeviceName==monitor) ?? Screen.PrimaryScreen!;
        monitor=selected.DeviceName;
        Send(new { type="screens", monitor, registered, active,
            displays=all.Select(s=>new {id=s.DeviceName,w=s.Bounds.Width,h=s.Bounds.Height,primary=s.Primary}) });
        Repaint();
    }

    void Repaint()
    {
        if (!active || frame==null) {sight.Hide();return;}
        try
        {
            var bounds = (Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==monitor) ?? Screen.PrimaryScreen!).Bounds;
            int x = Math.Clamp(bounds.Width/2+offsetX,0,bounds.Width-1)+bounds.X;
            int y = Math.Clamp(bounds.Height/2+offsetY,0,bounds.Height-1)+bounds.Y;
            sight.PaintFrame(frame,x,y);
        }
        catch (Exception)
        {
            active=false;
            sight.Hide();
            Send(new {type="error",code="overlayError"});
        }
    }
    void Toggle()
    {
        if (!ready || frame==null) return;
        active=!active;
        Repaint();
        Send(new {type="overlay",active});
    }
    void Message(object? sender,CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (stopped || e.Source!=Origin+"index.html" || e.WebMessageAsJson.Length>1500000) return;
        try
        {
            using var doc=JsonDocument.Parse(e.WebMessageAsJson);
            var m=doc.RootElement;
            switch(m.GetProperty("type").GetString())
            {
                case "ready":
                    ready=true;
                    if(!registered) registered=RegisterHotKey(Handle,Hotkey,0x4006,(uint)Keys.X);
                    Screens();
                    if(File.Exists(OldFile) && new FileInfo(OldFile).Length<=65536)
                        Send(new { type="legacy", text=File.ReadAllText(OldFile) });
                    break;
                case "site": Process.Start(new ProcessStartInfo(SiteUrl){UseShellExecute=true}); break;
                case "monitor": monitor=m.GetProperty("id").GetString()??""; Screens(); break;
                case "frame":
                    offsetX=Math.Clamp(m.GetProperty("x").GetInt32(),-8192,8192);
                    offsetY=Math.Clamp(m.GetProperty("y").GetInt32(),-8192,8192);
                    if (m.TryGetProperty("image",out var field)) frame=Convert.FromBase64String(field.GetString()!);
                    Repaint(); break;
                case "toggle": Toggle();break;
                case "save":
                    bool png=m.GetProperty("format").GetString()=="png";
                    var bytes = png ? Convert.FromBase64String(m.GetProperty("value").GetString()!)
                        : Encoding.UTF8.GetBytes(m.GetProperty("value").GetString()!);
                    using(var save = new SaveFileDialog { Filter=png?"PNG|*.png":"JSON|*.json", FileName=png?"Smukk-Sight.png":"Smukk-Sight.json",AddExtension=true })
                    {
                        if(save.ShowDialog(this)!=DialogResult.OK) return;
                        File.WriteAllBytes(save.FileName,bytes);
                        Send(new {type="saved"});
                    }
                    break;
            }
        }
        catch (Exception) {Send(new {type="error",code="fileError"});}
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg==WM_HOTKEY && (int)m.WParam==Hotkey) Toggle();
        if (m.Msg==WM_DISPLAYCHANGE && ready && !stopped) BeginInvoke(Screens);
    }
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        stopped=true;
        if (registered) UnregisterHotKey(Handle,Hotkey);
        sight.Dispose();
        base.OnFormClosed(e);
    }
}
