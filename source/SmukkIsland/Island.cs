using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using F = System.Windows.Forms;
using NAudio.CoreAudioApi;
using Windows.Media.Control;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;

class Options
{
    public bool Hu { get; set; } = true;
    public bool Started { get; set; }
    public int Theme { get; set; }
    public double Size { get; set; } = 1;
    public double Alpha { get; set; } = .97;
    public double Speed { get; set; } = 1;
    public double Offset { get; set; } = 12;
    public List<int> Order {get;set;}
    public bool SoundFirst {get;set;}
    public bool ExtrasFirst {get;set;}
    public bool Wave {get;set;}=true;
    public bool Art {get;set;}=true;
    public bool Hover {get;set;}=true;
    public bool Outline {get;set;}=true;
    public double Radius {get;set;}=26;
    public int CustomColor {get;set;}=-1;
    public int Monitor { get; set; }
    public string Note { get; set; } = "";
    public string Exe { get; set; } = "";
    public HashSet<int> Enabled { get; set; } = new() { 0, 1, 2, 3, 6, 7, 9, 10 };
}
class Island : Window
{
    static readonly string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmukkIsland");
    static string file = Path.Combine(dir, "settings.json");
    Options o = new();
    bool On(int i) => o.Enabled.Contains(i);
    string T(string hu, string en) => o.Hu ? hu : en;
    static SolidColorBrush B(string s) => new((Color)ColorConverter.ConvertFromString(s));
    static Brush grad => new LinearGradientBrush(B("#50ECD9").Color, B("#BC82FF").Color, 25);
    string[] colors = { "#76EFCE", "#EA85FF", "#9AAFFF", "#80DCFF", "#FFD38F", "#91F1F8" };
    string[] names = { "Midnight", "Cyber RGB", "Aurora", "Frost", "Dusk", "Dynamic" };
    string accent => o.CustomColor>=0 && o.CustomColor<colors.Length ? colors[o.CustomColor] : o.Theme == 5 && tint != null ? tint : colors[o.Theme];
    string tint;
    const string dim = "#ADB2C6", panel = "#1C1F2D", dark = "#10121B";
    F.NotifyIcon tray;

    Border shell = new(), inner = new();
    StackPanel body = new(), details = new(), waves;
    TextBlock label, clock, stats, title, artist, vol, mic, timer, net, battery;
    Image art;
    Slider volume;
    ProgressBar progress;
    bool expanded, sync, reading;
    DateTime? end;
    DateTime closeAt, noticeUntil;
    string notice = "", track = "", author = "";
    BitmapSource cover;
    Session session;
    Manager manager;
    MMDeviceEnumerator devices;
    MMDevice speaker, input;
    int ticks;
    DispatcherTimer beat = new() { Interval = TimeSpan.FromMilliseconds(250) };
    [STAThread]
    static void Main()
    {
        using var gate = new System.Threading.Mutex(true, "Local\\SmukkIslandDesktop", out bool first);
        if (!first) { MessageBox.Show("Smukk Island • Már fut a tálcán / Already running in the system tray."); return; }
        Directory.CreateDirectory(dir);
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (s, e) => { File.WriteAllText(Path.Combine(dir, "error.log"), e.Exception.ToString()); MessageBox.Show(e.Exception.Message, "Smukk Island"); };
        app.Run(new Island());
    }
    void Save() { try { File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(o)); File.Move(file + ".tmp", file, true); } catch { Flash("Save error"); } }
    void Flash(string s) { notice = s; noticeUntil = DateTime.Now.AddSeconds(2); }
    TextBlock Txt(string s, double size = 14, string color = "#F6F7FF", bool bold = false) => new() { Text = s, FontSize = size, Foreground = B(color), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(5, 2, 5, 2) };
    StackPanel Row(params UIElement[] a) { var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; foreach (var v in a) p.Children.Add(v); return p; }
    Border Card(UIElement c, int r = 14, string bg = panel, int pad = 10) => new() { Child = c, CornerRadius = new CornerRadius(r), Background = B(bg), Padding = new Thickness(pad), Margin = new Thickness(3) };
    Button Btn(string s, Action click, bool hot = false)
    {
        var b = new Button { Content = s, Foreground = B(hot ? dark : "#FFFFFF"), Background = B(hot ? accent : "#2A2D40"), Margin = new Thickness(3), Padding = new Thickness(12, 7, 12, 7), FontWeight = FontWeights.SemiBold, Cursor = Cursors.Hand };
        var f = new FrameworkElementFactory(typeof(Border)); f.SetValue(Border.CornerRadiusProperty, new CornerRadius(10)); f.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty)); f.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var cp = new FrameworkElementFactory(typeof(ContentPresenter)); cp.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center); f.AppendChild(cp);
        b.Template = new ControlTemplate(typeof(Button)) { VisualTree = f };
        b.MouseEnter += (_, _) => b.Opacity = .76; b.MouseLeave += (_, _) => b.Opacity = 1; b.Click += (_, _) => click(); return b;
    }
    Slider Slide(double lo, double hi, double val, Action<double> change, double w = 190)
    {
        var s = new Slider { Minimum = lo, Maximum = hi, Value = val, Width = w, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5), Foreground = B(accent) };
        s.ValueChanged += (_, _) => change(s.Value); return s;
    }
    void Rise(UIElement c)
    {
        if (o.Speed == 0) return;
        var t = new TranslateTransform(); c.RenderTransform = t;
        var d = TimeSpan.FromMilliseconds(360 / o.Speed);
        t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-13, 0, d) { EasingFunction = new BackEase { Amplitude = .45 } });
        c.BeginAnimation(OpacityProperty, new DoubleAnimation(.1, 1, d));
    }
    Island()
    {
        try { o = JsonSerializer.Deserialize<Options>(File.ReadAllText(file)) ?? new(); if (o.Enabled == null || o.Theme < 0 || o.Theme >= 6 || o.Size < .7 || o.Size > 1.5 || o.Alpha < .4 || o.Alpha > 1 || o.Speed < 0 || o.Speed > 2) o = new(); } catch { }
        o.Order=ModuleOrder.Normalize(o.Order,o.SoundFirst,o.ExtrasFirst);
        o.Offset=Math.Clamp(o.Offset,0,150);
        Title = "Smukk Island"; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize; SizeToContent = SizeToContent.WidthAndHeight;
        Content = shell; shell.Child = inner; inner.Child = body; shell.Padding = new Thickness(1.6); inner.Padding = new Thickness(9, 6, 9, 6);
        SizeChanged += (_, _) => Place();
        MouseEnter += (_, _) => { if (!editing && o.Hover) Open(true); }; MouseLeave += (_, _) => closeAt = DateTime.Now.AddMilliseconds(450);
        MouseRightButtonUp += (_, _) => {if(!editing&&!arranging)Settings(2);};
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){if(arranging)ArrangeMode(false,true);else if(editing)Back();else{pinned=false;Open(false);}e.Handled=true;}};
        tray = new F.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath), Text = "Smukk Island", Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == F.MouseButtons.Left) Settings(2); };
        MenuTray(); Build();
        Loaded += async (_, _) =>
        {
            try { devices = new(); AudioDevices(); } catch { }
            beat.Tick += (_, _) => Tick(); beat.Start();
            if (!o.Started) Settings(-1);
            try { manager = await Manager.RequestAsync(); ReadMedia(); } catch { }
        };
    }
    void MenuTray()
    {
        var menu = new F.ContextMenuStrip();
        menu.Items.Add(T("Beállítások", "Settings"), null, (_, _) => Settings(2));
        menu.Items.Add(T("Elrejtés / Mutatás", "Hide / Show"), null, (_, _) => { manual = !manual; Visibility = manual ? Visibility.Hidden : Visibility.Visible; });
        menu.Items.Add(T("Kilépés", "Exit"), null, (_, _) => { if(arranging)o.Order=initial; Save(); beat.Stop(); tray.Dispose(); Application.Current.Shutdown(); });
        tray.ContextMenuStrip?.Dispose(); tray.ContextMenuStrip = menu;
    }
    bool manual;
    F.Screen Screen => F.Screen.AllScreens.ElementAtOrDefault(o.Monitor) ?? F.Screen.PrimaryScreen;
    void Place()
    {
        var a = Screen.WorkingArea; var dpi = VisualTreeHelper.GetDpi(this);
        Left = (a.Left + a.Width * .5) / dpi.DpiScaleX - ActualWidth / 2; Top = a.Top / dpi.DpiScaleY + o.Offset;
    }
    bool editing, pinned;
    Border drawer=new(){ClipToBounds=true,HorizontalAlignment=HorizontalAlignment.Center};
    ScrollViewer home=new(){HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
    DockPanel editor;
    Button play;
    double HeightLimit => Math.Max(170,(Screen.WorkingArea.Height/VisualTreeHelper.GetDpi(this).DpiScaleY-o.Offset-25)/o.Size-48);
    void Reveal(FrameworkElement content,bool animate=true)
    {
        double old=drawer.ActualHeight;
        drawer.BeginAnimation(HeightProperty,null);
        drawer.Height=double.NaN;
        if(!ReferenceEquals(drawer.Child,content))drawer.Child=content;
        if(content==null)return;
        content.BeginAnimation(OpacityProperty,null);
        content.RenderTransform=Transform.Identity;
        content.MaxHeight=Math.Min(content==home?600:510,HeightLimit);
        content.Measure(new Size(content.Width,content.MaxHeight));
        if(!animate||o.Speed<=0)return;
        var duration=TimeSpan.FromMilliseconds(310/Math.Max(.25,o.Speed));
        var motion=new DoubleAnimation(Math.Min(old,content.MaxHeight),content.DesiredSize.Height,duration){
            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
        drawer.BeginAnimation(HeightProperty,motion);
        Rise(content);
    }
    void Open(bool value)
    {
        if(editing||expanded==value)return;
        expanded=value;
        StyleIsland();
        Reveal(value?home:null);
        UpdateText();
    }
    void Back()
    {
        Save();editing=false;editor=null;expanded=true;
        Build();Reveal(home);closeAt=DateTime.Now.AddMilliseconds(700);
    }
    Button Glyph(string glyph,string hint,Action action,bool selected=false)
    {
        var b=Btn(glyph,action,selected);
        b.FontFamily=new FontFamily("Segoe MDL2 Assets");b.FontSize=16;
        b.Width=42;b.Height=36;b.Padding=new Thickness(0,9,0,9);
        b.ToolTip=hint;
        System.Windows.Automation.AutomationProperties.SetName(b,hint);
        return b;
    }
    void StyleIsland()
    {
        double fit=Math.Min(o.Size,Screen.WorkingArea.Width/VisualTreeHelper.GetDpi(this).DpiScaleX/420);
        shell.LayoutTransform = new ScaleTransform(fit,fit); Opacity = editing?1:expanded?Math.Max(.9,o.Alpha):o.Alpha;
        shell.Padding=new Thickness(o.Outline?1.2:0);
        double radius=expanded||editing?Math.Clamp(o.Radius,10,36):24;
        shell.CornerRadius=new CornerRadius(radius);inner.CornerRadius=new CornerRadius(radius-1);
        if(editor!=null)editor.MaxHeight=Math.Min(510,HeightLimit);
        home.MaxHeight=Math.Min(600,HeightLimit);
        shell.Background = o.Theme == 1 ? new LinearGradientBrush(new GradientStopCollection { new(B("#00FFD9").Color, 0), new(B("#8175FF").Color, .42), new(B("#FF47AD").Color, .8), new(B("#FFCD60").Color, 1) }, 15) : B(o.Theme == 0 ? "#363946" : accent);
        inner.Background = B(new[] { "#08090D", "#10091B", "#171332", "#182B3B", "#281B20", "#090C11" }[o.Theme]);
        Place();
    }
    bool arranging;
    List<int> initial;
    Border held, marker;
    int targetId;
    bool below;
    void ArrangeMode(bool start,bool cancel=false)
    {
        StopDrag();
        if(start)initial=new(o.Order);
        else if(cancel)o.Order=initial;
        else Save();
        arranging=start;
        Build();
        home.ScrollToTop();
        closeAt=DateTime.Now.AddMilliseconds(700);
    }
    void StopDrag()
    {
        if(marker!=null)marker.BorderBrush=Brushes.Transparent;
        marker=null;
        if(held==null)return;
        var card=held;held=null;
        card.Opacity=1;
        if(card.IsMouseCaptured)card.ReleaseMouseCapture();
    }
    void DragOverRow()
    {
        if(held==null)return;
        var pt=Mouse.GetPosition(home);
        if(marker!=null)marker.BorderBrush=Brushes.Transparent;
        marker=null;
        if(pt.X<0||pt.X>home.ActualWidth||pt.Y<0||pt.Y>home.ActualHeight)return;
        if(pt.Y<22)home.ScrollToVerticalOffset(home.VerticalOffset-14);
        if(pt.Y>home.ActualHeight-22)home.ScrollToVerticalOffset(home.VerticalOffset+14);
        var hit=details.Children.OfType<Border>().Where(b=>b.Tag is int)
            .OrderBy(b=>Math.Abs(Mouse.GetPosition(b).Y-b.ActualHeight/2)).FirstOrDefault();
        if(hit==null||hit==held)return;
        below=Mouse.GetPosition(hit).Y>hit.ActualHeight/2;
        marker=hit;targetId=(int)hit.Tag;
        hit.BorderBrush=new LinearGradientBrush(new GradientStopCollection{
            new(below?Colors.Transparent:B(accent).Color,.05),
            new(Colors.Transparent,.06),new(Colors.Transparent,.94),
            new(below?B(accent).Color:Colors.Transparent,.95)},90);
    }
    Border Movable(int id,string name)
    {
        var content=new DockPanel();
        var grip=Txt("\uE700",16,accent);grip.FontFamily=new FontFamily("Segoe MDL2 Assets");
        content.Children.Add(grip);
        content.Children.Add(Txt(name,14,"#FFFFFF",true));
        var b=Card(content,10,panel,6);
        b.Tag=id;b.Cursor=Cursors.SizeNS;b.BorderThickness=new Thickness(0,3,0,3);
        b.MouseLeftButtonDown+=(_,e)=>{if(b.CaptureMouse()){held=b;b.Opacity=.5;}e.Handled=true;};
        b.MouseMove+=(_,e)=>{if(held==b)DragOverRow();};
        b.LostMouseCapture+=(_,_)=>{if(held==b)StopDrag();};
        b.MouseLeftButtonUp+=(_,e)=>{
            if(held!=b)return;
            DragOverRow();
            bool valid=marker!=null;
            StopDrag();e.Handled=true;
            if(valid){
                o.Order=ModuleOrder.Insert(o.Order,id,targetId,below);
                Build();
                details.Children.OfType<Border>().FirstOrDefault(row=>row.Tag is int key&&key==id)?.BringIntoView();
            }
        };
        return b;
    }
    void Build()
    {
        StyleIsland(); body.Children.Clear(); details.Children.Clear(); 
        // The previous header still owns its waveform after removal from body.
        waves = new StackPanel { Orientation = Orientation.Horizontal };
        waves.VerticalAlignment = VerticalAlignment.Center; waves.Height = 26;
        for (int i = 0; i < 7; i++) waves.Children.Add(new Border { Width = 3, Height = 5 + i % 3 * 4, Background = B(accent), CornerRadius = new CornerRadius(3), Margin = new Thickness(1) });
        label = Txt("", 13, "#F6F7FF", true); label.MaxWidth = 162; clock = Txt("", 13, accent, true);
        var head=Row(waves,label,clock);
        head.MinWidth=176;head.Cursor=Cursors.Hand;
        head.MouseLeftButtonUp+=(_,_)=>{
            if(arranging)ArrangeMode(false,true);
            else if(editing)Back();
            else if(!expanded)Open(true);
            else {pinned=false;Open(false);}
        };
        waves.Visibility=o.Wave?Visibility.Visible:Visibility.Collapsed;
        body.Children.Add(head);body.Children.Add(drawer);
        if(home.Content==null)home.Content=details;
        home.Width=356;details.Margin=new Thickness(5,2,5,6);
        var modules=new Dictionary<int,UIElement>();
        int slot=0;
        void Add(UIElement el)=>modules[slot]=el;
        void Music(){
            if(!On(0))return;
            art=new Image{Width=56,Height=56,Stretch=Stretch.UniformToFill,Source=cover,Clip=new RectangleGeometry(new Rect(0,0,56,56),12,12)};
            var square=new Grid{Width=56,Height=56,Margin=new Thickness(0,0,10,0)};
            var placeholder=Txt("♫",23,accent);placeholder.HorizontalAlignment=HorizontalAlignment.Center;
            square.Children.Add(placeholder);square.Children.Add(art);
            title=Txt("",17,"#FAFAFC",true);artist=Txt("",13,dim);
            var info=new StackPanel{Width=o.Art?244:310,VerticalAlignment=VerticalAlignment.Center};
            info.Children.Add(title);info.Children.Add(artist);
            var player=new StackPanel();
            player.Children.Add(o.Art?Row(square,info):Row(info));
            progress=new ProgressBar{Maximum=1,Height=3,Margin=new Thickness(6,12,6,6),Foreground=B(accent),Background=B("#394052"),BorderThickness=new Thickness(0)};
            player.Children.Add(progress);
            play=Glyph("\uE768",T("Lejátszás / Szünet","Play / Pause"),()=>Media(1),true);
            play.Width=60;
            player.Children.Add(Row(Glyph("\uE892",T("Előző","Previous"),()=>Media(0)),play,Glyph("\uE893",T("Következő","Next"),()=>Media(2))));
            Add(Card(player,20,"#17181F",9));
        }
        void Sound(){
            if(!On(1)&&!On(2))return;
            var line=Row();
            if(On(1)){
                line.Children.Add(Glyph("\uE767",T("Némítás","Mute"),()=>Mute(false)));
                volume=Slide(0,100,0,v=>{if(!sync)try{speaker.AudioEndpointVolume.MasterVolumeLevelScalar=(float)v/100;}catch{Flash("Audio ?");}},206);
                volume.IsMoveToPointEnabled=true;
                volume.Template=(ControlTemplate)controls["IslandSlider"];
                vol=Txt("",12);vol.Width=38;
                line.Children.Add(volume);line.Children.Add(vol);
            }
            if(On(1)){slot=1;Add(line);}
            if(On(2)){
                slot=2;line=Row();
                line.Children.Add(Txt(T("Mikrofon","Microphone"),13,dim));
                mic=Txt("",11,accent,true);mic.Width=45;
                line.Children.Add(Glyph("\uE720",T("Mikrofon","Microphone"),()=>Mute(true)));line.Children.Add(mic);
                Add(line);
            }
        }
        Music();Sound();
        void Status(){
            if(!On(3)&&!On(4)&&!On(5))return;
            void Metric(int key,TextBlock text){slot=key;text.HorizontalAlignment=HorizontalAlignment.Center;Add(Card(text,12,"#181A21",5));}
            if(On(3))Metric(3,stats=Txt("",13));
            if(On(4))Metric(4,net=Txt("",13,dim));
            if(On(5))Metric(5,battery=Txt("",13,dim));
        }
        void Extras(){
            if(On(7)||On(8)){
                slot=7;timer=Txt("",14,accent,true);
                var bar=Row(timer);
                foreach(int n in new[]{1,5,25})if(On(n==25?8:7))bar.Children.Add(Btn(n+"m",()=>end=DateTime.Now.AddMinutes(n)));
                bar.Children.Add(Glyph("\uE711",T("Leállítás","Stop"),()=>end=null));Add(bar);
            }else end=null;
            if(On(11)){slot=11;
                var note=Txt(string.IsNullOrWhiteSpace(o.Note)?T("Jegyzet írása a beállításokban","Add a note in Settings"):o.Note,13,accent);note.TextWrapping=TextWrapping.Wrap;Add(Card(note,14,"#181A21",6));
            }
        }
        Status();Extras();
        if(On(9)){
            slot=9;var name=File.Exists(o.Exe)?Path.GetFileName(o.Exe):T("Gyorsindító","Launcher");
            Add(Btn(name.Length>32?name.Substring(0,29)+"…":name,Launch));
        }
        var names=o.Hu?new[]{"Zene","Hangerő","Mikrofon","CPU és memória","Hálózat","Akkumulátor","","Időzítő / Fókusz","","Gyorsindító","","Jegyzet"}
            :new[]{"Music","Volume","Microphone","Performance","Network","Battery","","Timer / Focus","","Launcher","","Notes"};
        var bottom=Row();
        bottom.Margin=new Thickness(0,4,0,0);
        if(arranging){
            details.Children.Add(Txt(T("Húzd a sorokat a kívánt helyre","Drag rows to reorder"),14,accent,true));
            details.Children.Add(Row(Btn(T("Mégse","Cancel"),()=>ArrangeMode(false,true)),Btn(T("Alaphelyzet","Reset"),()=>{o.Order=ModuleOrder.Normalize(null);Build();}),Btn(T("Mentés","Save"),()=>ArrangeMode(false),true)));
        }
        foreach(int id in o.Order)if(modules.TryGetValue(id,out var node))details.Children.Add(arranging?Movable(id,names[id]):node);
        if(arranging){
            if(modules.Count<2)details.Children.Add(Txt(T("Kapcsolj be legalább két modult.","Enable at least two modules."),13,dim));
            UpdateText();return;
        }
        bottom.Children.Add(Glyph("\uE8FD",T("Átrendezés","Reorder"),()=>ArrangeMode(true)));
        bottom.Children.Add(Glyph("\uE718",T("Rögzítés","Pin"),()=>{pinned=!pinned;Build();},pinned));
        bottom.Children.Add(Glyph("\uE790",T("Megjelenés","Appearance"),()=>Settings(0)));
        bottom.Children.Add(Glyph("\uECA5","Plugin Store",()=>Settings(1)));
        bottom.Children.Add(Glyph("\uE713",T("Beállítások","Settings"),()=>Settings(2)));
        details.Children.Add(bottom);UpdateText();
    }
    void AudioDevices()
    {
        speaker?.Dispose(); input?.Dispose(); speaker = input = null;
        try { if (On(0) || On(1)) speaker = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia); } catch { }
        try { if (On(2)) input = devices.GetDefaultAudioEndpoint(DataFlow.Capture, Role.Multimedia); } catch { }
    }
    void Mute(bool record)
    {
        try { var a = (record ? input : speaker).AudioEndpointVolume; a.Mute = !a.Mute; Flash((record ? "Mic" : "Vol") + (a.Mute ? " OFF" : " ON")); } catch { Flash("Audio ?"); }
    }
    async void Media(int n)
    {
        try { var s = manager.GetCurrentSession(); bool ok = n switch { 0 => await s.TrySkipPreviousAsync(), 1 => await s.TryTogglePlayPauseAsync(), _ => await s.TrySkipNextAsync() }; if (!ok) Flash("Media ?"); } catch { Flash(T("Nincs lejátszó", "No player")); }
    }
    async void ReadMedia()
    {
        if (reading || manager == null || !On(0)) return; reading = true;
        try
        {
            session = manager.GetCurrentSession();
            var m = session == null ? null : await session.TryGetMediaPropertiesAsync();
            if(!On(0))return;
            string next = m?.Title ?? "";
            if (track != next || author != (m?.Artist ?? ""))
            {
                track = next; author = m?.Artist ?? ""; art.Source = cover = null; tint = null;
                if (m?.Thumbnail != null)
                {
                    using var stream = await m.Thumbnail.OpenReadAsync();
                    if(!On(0))return;
                    using var src = stream.AsStreamForRead();
                    var img = new BitmapImage(); img.BeginInit(); img.CacheOption = BitmapCacheOption.OnLoad; img.DecodePixelWidth = 96; img.StreamSource = src; img.EndInit(); img.Freeze(); art.Source = cover = img;
                    var data = new FormatConvertedBitmap(img, PixelFormats.Bgra32, null, 0);
                    byte[] px = new byte[4]; data.CopyPixels(new Int32Rect(img.PixelWidth / 2, img.PixelHeight / 2, 1, 1), px, 4, 0);
                    tint = $"#{100 + px[2] / 2:X2}{100 + px[1] / 2:X2}{100 + px[0] / 2:X2}";
                }
                if (o.Theme == 5 && !editing && !arranging && o.CustomColor<0 && !IsMouseCaptureWithin) Build();
            }
            if(!On(0))return;
            play.Content=session?.GetPlaybackInfo()?.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing?"\uE769":"\uE768";
            var time = session?.GetTimelineProperties(); double duration = time?.EndTime.TotalSeconds ?? 0;
            progress.Value = duration > 0 ? Math.Clamp(time.Position.TotalSeconds / duration, 0, 1) : 0;
        }
        catch { }
        finally { reading = false; }
    }
    void UpdateText()
    {
        var now = DateTime.Now;
        string remain = end.HasValue ? (end.Value - now).ToString(@"mm\:ss") : "";
        label.Text = now < noticeUntil ? notice : remain != "" ? remain : !expanded && !editing && On(0) && track != "" ? track : "Smukk Island";
        clock.Text = On(6) ? now.ToString("HH:mm") : "";
        if (On(0)) { title.Text = track == "" ? T("Nincs lejátszás", "Nothing playing") : track; artist.Text = author == "" ? "Windows Media" : author; }
        if (On(7) || On(8)) timer.Text = remain == "" ? "--:--" : remain;
        if (On(5)) { var p = F.SystemInformation.PowerStatus; battery.Text = p.BatteryLifePercent is >= 0 and <= 1 && !p.BatteryChargeStatus.HasFlag(F.BatteryChargeStatus.NoSystemBattery) ? T("Akkumulátor ", "Battery ") + p.BatteryLifePercent.ToString("P0") : "AC"; }
    }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [StructLayout(LayoutKind.Sequential)] struct RectI { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RectI rect);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
    bool Full()
    {
        var h = GetForegroundWindow(); var b = Screen.Bounds; var name = new System.Text.StringBuilder(100); GetClassName(h, name, 100);
        return name.ToString() is not ("WorkerW" or "Progman") && GetWindowRect(h, out var r) && r.L <= b.Left && r.T <= b.Top && r.R >= b.Right && r.B >= b.Bottom;
    }
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] ulong[] mem);
    long total, idle, rx, tx; DateTime last;
    void Metrics()
    {
        if (On(3) && GetSystemTimes(out var i, out var k, out var u))
        {
            var m = new ulong[8]; m[0] = 64; GlobalMemoryStatusEx(m);
            if (k + u > total) stats.Text = $"CPU  {100 - 100 * (i - idle) / (k + u - total)}%       RAM  {m[0] >> 32}%";
            total = k + u; idle = i;
        }
        if (On(4)) try
            {
                long a = 0, b = 0;
                foreach (var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && n.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback))
                {
                    var s = nic.GetIPStatistics(); a += s.BytesReceived; b += s.BytesSent;
                }
                var dt = Math.Max(.001,(DateTime.UtcNow - last).TotalSeconds) * 1000000;
                net.Text = $"↓ {Math.Max(0, a - rx) / dt:F2} MB/s      ↑ {Math.Max(0, b - tx) / dt:F2} MB/s"; rx = a; tx = b; last = DateTime.UtcNow;
            }
            catch { net.Text = "—"; }
    }
    int prev = -1;
    void Tick()
    {
        ticks++;if(held!=null)DragOverRow();
        if (expanded && !editing && !arranging && !pinned && !IsMouseOver && !IsMouseCaptureWithin && DateTime.Now > closeAt) Open(false);
        if (end.HasValue && end.Value <= DateTime.Now) { end = null; Flash(T("Lejárt az idő!", "Time’s up!")); System.Media.SystemSounds.Exclamation.Play(); }
        if (ticks % 4 == 1)
        {
            Visibility = manual || !editing && !arranging && On(10) && Full() ? Visibility.Hidden : Visibility.Visible;
            if (ticks % 20 == 1 && !IsMouseCaptureWithin) AudioDevices();
            ReadMedia(); if (expanded && !editing) Metrics();
        }
        double peak = 0;
        try
        {
            if (o.Wave && On(0) && IsVisible && o.Speed > 0 && speaker!=null) peak = speaker.AudioMeterInformation.MasterPeakValue;
            if (On(1) && speaker==null)vol.Text="—";
            if (On(1) && speaker!=null)
            {
                var a = speaker.AudioEndpointVolume; var v = (int)Math.Round(a.MasterVolumeLevelScalar * 100);
                if (prev >= 0 && prev != v) Flash("Vol   " + v + "%"); prev = v;
                vol.Text = a.Mute ? "OFF" : v + "%";
                if (!volume.IsMouseCaptureWithin) { sync = true; volume.Value = v; sync = false; }
            }
        }
        catch { if (On(1)) vol.Text = "—"; }
        finally { sync = false; }
        if(On(2)&&input==null)mic.Text="—";
        if (On(2)&&input!=null) try { mic.Text = input.AudioEndpointVolume.Mute ? "OFF" : "ON"; } catch { mic.Text = "Mic —"; }
        if (o.Wave && IsVisible && o.Speed > 0 && On(0)) for (int i = 0; i < 7; i++)
            {
                var w = (Border)waves.Children[i]; double h = 4 + (i % 3) * 3 + Math.Sqrt(peak) * (8 + 6 * Math.Sin(ticks + i * 2));
                w.BeginAnimation(HeightProperty, new DoubleAnimation(h, TimeSpan.FromMilliseconds(225)));
            }
        UpdateText();
    }
    void Launch() { if (File.Exists(o.Exe)) Run(o.Exe); else Settings(2); }
    void Run(string path) { try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch (Exception e) { MessageBox.Show(e.Message); } }
    readonly ResourceDictionary controls = new() { Source = new Uri("/SmukkIsland;component/Controls.xaml", UriKind.Relative) };
    void Settings(int page = 2, double scroll = 0)
    {
        if(arranging)ArrangeMode(false,true);
        editing=true;expanded=true;manual=false;Visibility=Visibility.Visible;Activate();
        var root=new DockPanel{Width=386,MaxHeight=Math.Min(510,HeightLimit)};
        editor=root;StyleIsland();UpdateText();
        var p=new StackPanel {Margin=new Thickness(4,0,4,8),MaxWidth=840};
        var view=new ScrollViewer {Content=p, VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        void Add(UIElement el)=>p.Children.Add(el);
        void Redraw(){ Save(); Build(); Settings(page,view.VerticalOffset); }
        var top=new DockPanel {Margin=new Thickness(2,4,2,6)};
        DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        var lang=Btn(o.Hu?"EN":"HU",()=>{o.Hu=!o.Hu;MenuTray();Redraw();});
        DockPanel.SetDock(lang,Dock.Right);top.Children.Add(lang);
        if(page>=0){
            var nav=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,MaxWidth=475,HorizontalAlignment=HorizontalAlignment.Left};
            string[] tabs={T("Megjelenés","Appearance"),"Plugin Store",T("Beállítások","Settings")};
            for(int i=0;i<3;i++){int id=i;var item=Btn(tabs[i],()=>Settings(id),page==i);item.Padding=new Thickness(8,9,8,9);nav.Children.Add(item);}
            top.Children.Add(nav);
        }else top.Children.Add(Txt("Smukk Island",18,accent,true));
        var footer=new DockPanel{Margin=new Thickness(2,4,2,4)};
        DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var done=Btn(page==-1?T("Tovább   →","Next   →"):T("Kész","Done"),()=>{
            if(page==-1){Settings(-2);return;}
            if(page==-2)o.Started=true;
            Back();
        },true);
        done.MinWidth=96;DockPanel.SetDock(done,Dock.Right);footer.Children.Add(done);
        var web=Btn("SmukkTools ↗",()=>Run("https://itzaven.github.io/SmukkTools/index.html"));
        web.HorizontalAlignment=HorizontalAlignment.Left;footer.Children.Add(web);
        root.Children.Add(view);
        TextBlock Wrap(string text){var t=Txt(text,13,dim);t.TextWrapping=TextWrapping.Wrap;return t;}
        void Heading(string s,string sub){Add(Txt(s,22,"#FFFFFF",true));Add(Wrap(sub));Add(new Border{Height=6});}
        void Columns(System.Windows.Controls.Primitives.UniformGrid g,int wide,double threshold){
            g.Columns=1;
            p.SizeChanged+=(_,_)=>g.Columns=p.ActualWidth>=threshold?wide:wide==3?2:1;
        }
        if (page == 0 || page == -1)
        {
            Heading(page < 0 ? T("Szia! Ez a te Islanded.", "Welcome to your Island.") : T("Megjelenés", "Appearance"), T("Válassz stílust. A módosítások azonnal látszanak a kapszulán.", "Pick a style. Changes appear on your island immediately."));
            var artBox = new Grid { Height = 92, ClipToBounds = true };
            for (int j = 0; j < 20; j++)
            {
                var line = new System.Windows.Shapes.Ellipse { HorizontalAlignment=HorizontalAlignment.Stretch, Height = 50 + j * 5, Stroke = grad, Opacity = .14, StrokeThickness = 1, RenderTransform = new RotateTransform(j - 10, 270, 46) };
                artBox.Children.Add(line);
            }
            var icon = Row();
            for (int i = 0; i < 9; i++)
            {
                var bar = new Border { Width = 4, Height = 8 + i % 4 * 5, Background = B(accent), CornerRadius = new CornerRadius(3), Margin = new Thickness(1.5) };
                if (o.Speed > 0) bar.BeginAnimation(HeightProperty, new DoubleAnimation(5, 31, TimeSpan.FromMilliseconds((245 + i * 39) / o.Speed)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                icon.Children.Add(bar);
            }
            var demo = Card(Row(icon, Txt("   Smukk Island    ", 16, "#FFFFFF", true), Txt(DateTime.Now.ToString("HH:mm"), 15, accent, true)), 34, "#070810", 15);
            demo.HorizontalAlignment = HorizontalAlignment.Center; demo.VerticalAlignment = VerticalAlignment.Center; demo.BorderBrush = shell.Background; demo.BorderThickness = new Thickness(2); artBox.Children.Add(demo); Add(Card(artBox, 18, "#18192B"));
            if (o.Speed > 0) demo.BeginAnimation(WidthProperty, new DoubleAnimation(40, 290, TimeSpan.FromMilliseconds(680 / o.Speed)) { EasingFunction = new BackEase { Amplitude = .35 } });
            var styles = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
            for (int i = 0; i < 6; i++) { int id = i; var choice = Btn((id == o.Theme ? "✓   " : "") + names[i], () => { o.Theme = id; o.CustomColor=-1; Redraw(); }, id == o.Theme); choice.Height = 36; if (id != o.Theme) choice.Foreground = B(colors[i]); styles.Children.Add(choice); }
            Columns(styles,3,470); Add(styles);
            if (page < 0)
            {
                Add(Card(Wrap(T("A kapszula az egérmutató alatt kinyílik. Jobb kattintással eléred a beállításokat.","Hover to expand. Right-click for settings."))));
            }
            else
            {
                Add(Txt(T("Kiemelőszín","Accent"),14,dim,true));
                var palette=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};
                for(int i=-1;i<colors.Length;i++){
                    int id=i;
                    var swatch=Btn(i<0?"Auto":i==o.CustomColor?"✓":"",()=>{o.CustomColor=id;Redraw();},id==o.CustomColor);
                    swatch.Padding=new Thickness(1,6,1,6);
                    if(i>=0){swatch.Background=B(colors[i]);swatch.Foreground=B(dark);}
                    palette.Children.Add(swatch);
                }
                Add(palette);
                var sliders=new StackPanel();Add(Card(sliders,14,panel,6));
                void Adjust(string name,double lo,double hi,double val,Action<double> set)
                {
                    string Format(double v)=>hi>=36?$"{v:0} px":hi==2?$"{v:0.##}×":$"{v*100:0}%";
                    var row=new DockPanel {Margin=new Thickness(4,1,4,1)};
                    var key=Txt(name,13);key.Width=128;row.Children.Add(key);
                    var value=Txt(Format(val),13,accent,true);value.Width=50;value.TextAlignment=TextAlignment.Right;
                    DockPanel.SetDock(value,Dock.Right);row.Children.Add(value);
                    var slider=Slide(lo,hi,val,v=>{set(v);value.Text=Format(v);StyleIsland();},double.NaN);
                    slider.Template=(ControlTemplate)controls["IslandSlider"];
                    slider.IsMoveToPointEnabled=true;slider.Cursor=Cursors.Hand;
                    slider.TickFrequency=hi>=36?1:.01;slider.IsSnapToTickEnabled=true;
                    slider.SmallChange=slider.TickFrequency;
                    row.Children.Add(slider);sliders.Children.Add(row);
                }
                Adjust(T("Méret", "Scale"), .75, 1.35, o.Size, v => o.Size = v);
                Adjust(T("Átlátszatlanság", "Opacity"), .5, 1, o.Alpha, v => o.Alpha = v);
                Adjust(T("Felső margó", "Top offset"), 0, 150, o.Offset, v => o.Offset = v);
                Adjust(T("Animációsebesség", "Motion speed"), 0, 2, o.Speed, v => { o.Speed = v < .1 ? 0 : v; });
                Adjust(T("Lekerekítés","Corners"),10,36,o.Radius,v=>o.Radius=v);
                void Toggle(string text,bool active,Action flip){
                    var line=new DockPanel();
                    var b=Btn(active?T("BE","ON"):T("KI","OFF"),()=>{flip();Redraw();},active);
                    b.Width=64;DockPanel.SetDock(b,Dock.Right);line.Children.Add(b);line.Children.Add(Txt(text,13));Add(line);
                }
                Add(Txt(T("Elrendezés","Layout"),15,accent,true));
                Toggle(T("Albumborító","Artwork"),o.Art,()=>o.Art=!o.Art);
                Toggle(T("Hanghullám","Waveform"),o.Wave,()=>o.Wave=!o.Wave);
                Toggle(T("Keret","Outline"),o.Outline,()=>o.Outline=!o.Outline);
                Toggle(T("Nyitás rámutatásra","Open on hover"),o.Hover,()=>o.Hover=!o.Hover);
                Add(Btn(T("Megjelenés alaphelyzetbe","Reset appearance"),()=>{
                    o.Theme=0;o.CustomColor=-1;o.Radius=26;o.Wave=o.Art=o.Outline=o.Hover=true;
                    o.Order=ModuleOrder.Normalize(null);o.ExtrasFirst=o.SoundFirst=false;o.Size=o.Speed=1;o.Offset=12;o.Alpha=.97;Redraw();
                }));
            }
        }
        else if (page == 1 || page == -2)
        {
            Heading("Plugin Store", T("Minden modul ingyenes. Kapcsold be, amit használni szeretnél.", "All modules are free. Enable the ones you want."));
            string[] titles = { "Music", "Volume", "Microphone", "Performance", "Network", "Battery", "Clock", "Timer", "Focus", "Launcher", "Gaming", "Notes" };
            string[] desc = o.Hu ? new[] { "Lejátszás, borító és hangszint", "Hangerő és némítás", "Alapértelmezett mikrofon", "CPU és memória", "Le- és feltöltési sebesség", "Akkumulátor töltöttsége", "Pontos idő", "1 és 5 perces időzítő", "25 perces fókuszidő", "Program a Beállításokból", "Elrejtés teljes képernyőn", "Jegyzet a Beállításokból" } : new[] { "Controls, artwork and audio level", "Volume and mute", "Default microphone", "CPU and memory", "Download and upload speed", "Battery level", "Local time", "1 and 5 minute countdown", "25 minute focus timer", "Choose an app in Settings", "Hide in fullscreen", "Edit your note in Settings" };
            var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
            for (int i = 0; i < titles.Length; i++)
            {
                int id = i; var box = new StackPanel();
                box.Children.Add(Txt(titles[i], 16, "#FFFFFF", true)); box.Children.Add(Wrap(desc[i]));
                var toggle = Btn(On(i) ? T("BE", "ON") : T("KI", "OFF"), () =>
                {
                    if (!o.Enabled.Remove(id)) o.Enabled.Add(id);
                    if (!On(0)) { track = author = ""; cover = null; tint = null; session = null; }
                    if (id == 7 || id == 8) end = null;
                    AudioDevices(); Redraw();
                }, On(i)); toggle.Width = 66; var pair=new DockPanel();DockPanel.SetDock(toggle,Dock.Right);pair.Children.Add(toggle);pair.Children.Add(box);grid.Children.Add(Card(pair,12,panel,6));
            }
            Columns(grid,2,590); Add(grid);
        }
        else
        {
            Heading(T("Beállítások", "Settings"), T("Az adatok ezen a számítógépen maradnak.", "Preferences are stored on this PC."));
            var displays=new WrapPanel();displays.Children.Add(Txt(T("Kijelző","Display")));
            for (int i = 0; i < F.Screen.AllScreens.Length; i++) { int id = i; displays.Children.Add(Btn((id + 1).ToString(), () => { o.Monitor = id; Redraw(); }, id == o.Monitor)); }
            var displayCard=new StackPanel();displayCard.Children.Add(displays);
            Add(Card(displayCard));
            var tools=new StackPanel(); Add(Card(tools));
            void Tool(UIElement item)=>tools.Children.Add(item);
            Tool(Txt(T("Gyorsindító", "Launcher"), 15, accent, true));
            Tool(Btn(o.Exe == "" ? T("Program kiválasztása…", "Choose an app…") : Path.GetFileName(o.Exe), () =>
            {
                var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Applications|*.exe" };
                if (dialog.ShowDialog(this) == true) { o.Exe = dialog.FileName; o.Enabled.Add(9); Redraw(); }
            }));
            Tool(Txt(T("Jegyzet", "Notes"), 15, accent, true));
            var edit = new TextBox { Text = o.Note, MaxLength = 80, Padding = new Thickness(10), Margin = new Thickness(4), Background = B(dark), TextWrapping=TextWrapping.Wrap, MinHeight=44, Foreground = Brushes.White, CaretBrush = Brushes.White, BorderThickness = new Thickness(0) };
            edit.TextChanged += (_, _) => { o.Note = edit.Text; if (o.Note != "") o.Enabled.Add(11); }; Tool(edit);
            const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run";
            bool auto = Microsoft.Win32.Registry.GetValue(key, "SmukkIsland", null) != null;
            displayCard.Children.Add(Btn(T("Indítás a Windowszal  •  ", "Start with Windows  •  ") + (auto ? "ON" : "OFF"), () =>
            {
                try { if (auto) { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true); k?.DeleteValue("SmukkIsland", false); } else Microsoft.Win32.Registry.SetValue(key, "SmukkIsland", "\"" + Environment.ProcessPath + "\""); Settings(2); } catch (Exception e) { MessageBox.Show(e.Message); }
            }, auto));
            var links=new System.Windows.Controls.Primitives.UniformGrid{Rows=1};Add(links);
            links.Children.Add(Btn(T("Licencek", "Licenses"), () =>
            {
                var asm = typeof(Island).Assembly;
                var path = Path.Combine(dir, "Licenses.txt");
                using (var writer = new StreamWriter(path)) foreach (var name in asm.GetManifestResourceNames().Where(n => n.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)))
                    {
                        using var reader = new StreamReader(asm.GetManifestResourceStream(name)); writer.WriteLine(reader.ReadToEnd());
                    }
                Run(path);
            }));
            links.Children.Add(Btn(T("Bemutató újra", "Replay introduction"), () => Settings(-1)));
        }
        Reveal(root,scroll==0);
        if(scroll>0)view.ScrollToVerticalOffset(scroll);
    }
}
