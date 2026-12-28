using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    internal sealed class Guide : Form
    {
        static readonly string[,] pages={
            {"First steps","Első lépések","See every input","Lásd, mit érzékel a gép",
            "Connect by USB or pair in Windows Bluetooth settings. Refresh and select DualShock 4, DualSense, Edge or Xbox. SDL3 is included. Press F2 for Studio, vibration and the five-second drift test.\n\nNo controller yet? Try Demo, then Gamepad for automatic motion or Axes to drag the dots. Demo never sends input to a game.",
            "USB vagy Windows Bluetooth párosítás után frissíts. Válaszd a DualShock 4, DualSense, Edge vagy Xbox eszközt. Az SDL3 be van építve. F2 nyitja a Studio rezgés- és drifttesztjét.\n\nNincs még kontrollered? Demó módban a Kontroller nézet automatikusan mozog, a Tengelyek nézetben egérrel húzhatod a pontokat. A demó nem küld jelet a játéknak."},
            {"Stick drift","Karsodródás","Find the neutral point","A középállás beállítása",
            "Exit Demo and choose Axes. Release both sticks on a stable surface. If a mint circle moves off center, select Fix stick drift and keep both sticks still until sampling ends.\n\nEnable processing. Raise Inner deadzone by one percentage point at a time until the purple dot rests in the center. Check that small movements still register.",
            "Lépj ki a demóból, válaszd a Tengelyek nézetet. Tedd le a kontrollert, engedd el a karokat. Ha a mentazöld kör elmozdul, kattints a Drift javítása gombra. A mérés végéig ne érj a karokhoz.\n\nKapcsold be a feldolgozást. A belső holtzónát százalékpontonként növeld, amíg a lila pont középen marad. Ellenőrizd a finom mozdulatokat is."},
            {"Tuning","Hangolás","Tune one stick at a time","Hangold külön a két kart",
            "Save your baseline with Save as. Select Left or Right. Precision softens small movements, Linear uses a 1× curve and Fast responds sooner. These presets change the inner deadzone, curve and smoothing.\n\nCompare raw mint and filtered purple dots. Too much smoothing adds delay. Save the result under a new name. Select a saved profile and press Load to restore it.",
            "Mentsd el az alapbeállítást a Mentés gombbal. Válassz kart. A Pontos finomítja a kis mozdulatokat, a Lineáris 1× görbét ad, a Gyors hamarabb reagál. A három gomb a belső holtzónát, a görbét és a simítást állítja.\n\nA mentazöld kör a nyers, a lila pont a szűrt jel. A túl sok simítás késést okoz. Mentsd új néven, majd a Betöltés gombbal válthatsz vissza."},
            {"HUD Studio","HUD Studio","Build your overlay","Saját HUD készítése",
            "Open HUD Studio in the header. Choose Telemetry for numbers or Controller for a visual overlay. Pick a display and anchor, then adjust scale, opacity and position.\n\nKeep HUD on and press Apply. Cancel restores the old layout. Toggle visibility using the HUD button. If a game covers it, try borderless windowed mode.",
            "A felső sávban nyisd meg a HUD Studiót. A Telemetria adatokat, a Kontroller rajzolt nézetet ad. Válassz kijelzőt és elhelyezést, majd állítsd be a méretet, fedettséget és pozíciót.\n\nHagyd bekapcsolva a HUD-ot, majd alkalmazd a módosítást. A Mégse visszaállítja a korábbi nézetet. Ha a játék eltakarja, próbáld keret nélküli ablakban."},
            {"Game output","Játékbeli jel","Send filtered input","Szűrt jel a játékban",
            "Preview and HUD work without extra drivers. For supported XInput games, close the game and exit Demo. Open Settings → Virtual controller setup. Check ViGEmBus. The client SDK is included. The driver is retired.\n\nSony pads use standard output automatically. With an XInput pad connected, choose Start output and No for normal mode. Wait for virtual Xbox status, then launch the game. Stop output when done.",
            "Az előnézet és a HUD külön driver nélkül működik. XInput játékhoz zárd be a játékot és lépj ki a demóból. A Beállítások virtuális kontroller menüjében ellenőrizd a ViGEmBust. A kliens az EXE része. A driver fejlesztése lezárult.\n\nSony eszközön automatikus a normál mód. XInput kontrollerrel válaszd a Kimenet indítása gombot, normál módhoz a Nemet. A virtuális Xbox jelzése után indítsd a játékot. Végül állítsd le a kimenetet."},
            {"HidHide","HidHide","Fix double inputs","Dupla bemenet javítása",
            "Optional, only if a game reacts twice and permits remapping. Close the game and stop output. Install HidHide from the official release if needed. Restart if prompted.\n\n1   Copy this EXE path. In HidHide → Applications, add that file first.\n2   Under Devices, select only the physical pad. Never select the virtual Xbox. If unsure, stop here.\n3   Enable device hiding, reconnect and test ControllerX before starting output.",
            "Csak dupla bemenetnél, ha a játék engedi az átkiosztást. Zárd be a játékot és állítsd le a kimenetet. Szükség esetén telepítsd a hivatalos HidHide-ot és indítsd újra a gépet, ha kéri.\n\n1   Másold ki az EXE útvonalát. Először add hozzá a fájlt az Applications listához.\n2   A Devices lapon csak a fizikai kontrollert jelöld ki. Ha bizonytalan vagy, állj meg.\n3   Kapcsold be az Enable device hiding opciót. Csatlakoztasd újra és ellenőrizd a jelet a kimenet indítása előtt."},
            {"Recovery","Helyreállítás","Get your controller back","Ha eltűnik a kontroller",
            "In HidHide → Devices, turn off Enable device hiding. Reconnect your pad. Press Win + R, enter joy.cpl and check Properties → Test.\n\nIf you moved ControllerX, add its new path in Applications. Check USB and Bluetooth entries separately. Leave the virtual Xbox visible. Open this guide again with F1. Change the app language in Settings.",
            "A HidHide Devices lapján kapcsold ki az Enable device hiding kapcsolót. Csatlakoztasd újra a kontrollert. Win + R után írd be a joy.cpl parancsot, majd nyisd meg a Tulajdonságok → Teszt lapot.\n\nHa áthelyezted a programot, add meg az új útvonalat az Applications listán. Az USB és a Bluetooth külön eszköz lehet. A virtuális Xbox maradjon látható. Az útmutató az F1-gyel, a nyelvváltás a Beállításokban érhető el."}
        };
        public bool Hu;
        int page;
        Button[] nav=new Button[7];
        Button language,next,back,skip,client,copy;
        Label title,body,count;
        bool first;
        string T(string en,string hu){return Hu?hu:en;}
        static string ClientPath(){
            foreach(string root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)})
                foreach(string folder in new[]{"x64","x86",""})
                    foreach(string name in new[]{"HidHideClient.exe","HidHide Configuration Client.exe"}){
                        if(String.IsNullOrEmpty(root))continue;
                        string path=Path.Combine(root,"Nefarius Software Solutions","HidHide",folder,name);
                        if(File.Exists(path))return path;
                    }
            return null;
        }
        public static void OpenClient(){
            string path=ClientPath();if(path==null){MessageBox.Show(L.T("HidHide client not found."),"HidHide");return;}
            try{Process.Start(new ProcessStartInfo(path){WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=false});}
            catch(Exception ex){MessageBox.Show(ex.Message,"HidHide");}
        }
        Button AddButton(Action action,int x,int y,int w,bool accent){
            Button b=Theme.Button("",action,accent);b.AutoSize=false;b.SetBounds(x,y,w,38);Controls.Add(b);return b;
        }
        Label AddText(Font f,Color c,int x,int y,int w,int h){
            Label l=Theme.Label("",f,c);l.Anchor=AnchorStyles.Top|AnchorStyles.Left;l.AutoSize=false;l.SetBounds(x,y,w,h);Controls.Add(l);return l;
        }
        public Guide(bool hu,bool startup){
            Hu=hu;first=startup;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
            StartPosition=startup?FormStartPosition.CenterScreen:FormStartPosition.CenterParent;
            BackColor=Theme.Bg;ClientSize=new Size(824,522);FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=false;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            AddText(Theme.Strong,Theme.Purple,26,26,350,28).Text="SMUKK   /   CONTROLLER X";
            language=AddButton(delegate{Hu=!Hu;RefreshPage();},657,16,142,false);
            for(int i=0;i<7;i++){int k=i;nav[i]=AddButton(delegate{page=k;RefreshPage();},24,78+49*i,188,false);}
            count=AddText(Theme.Small,Theme.Teal,247,85,530,24);
            title=AddText(new Font("Segoe UI",18,FontStyle.Bold),Theme.Text,245,114,558,47);
            body=AddText(new Font("Segoe UI",11),Theme.Text,248,166,548,216);
            client=AddButton(OpenClient,246,389,260,false);
            copy=AddButton(delegate{try{Clipboard.SetText(Application.ExecutablePath);copy.Text=T("Copied","Kimásolva");}catch{MessageBox.Show(Application.ExecutablePath);}},517,389,220,false);
            back=AddButton(delegate{if(page>0)page--;RefreshPage();},508,457,115,false);
            next=AddButton(delegate{if(page==6)DialogResult=DialogResult.OK;else{page++;RefreshPage();}},634,457,165,true);
            skip=AddButton(delegate{DialogResult=DialogResult.OK;},24,457,188,false);
            AcceptButton=next;CancelButton=skip;Shown+=delegate{WindowStyle.Apply(this,true);};RefreshPage();
        }
        void RefreshPage(){
            int k=Hu?1:0;
            Text=T("ControllerX  /  Guide","ControllerX  /  Útmutató");
            language.Text=Hu?"English":"Magyar";
            for(int i=0;i<7;i++){
                nav[i].Text=(i+1).ToString("00")+"    "+pages[i,k];
                nav[i].BackColor=i==page?Theme.Selected:Theme.Card;nav[i].ForeColor=i==page?Theme.Purple:Theme.Muted;
            }
            title.Text=pages[page,k+2];body.Text=pages[page,k+4];
            count.Text=(page+1).ToString("00")+"   /   07      "+pages[page,k].ToUpperInvariant();
            client.Visible=copy.Visible=page>=5;
            client.Enabled=ClientPath()!=null;client.Text=ClientPath()==null?T("HidHide not found","HidHide nem található"):T("Open HidHide","HidHide megnyitása");
            copy.Text=T("Copy EXE path","EXE útvonal másolása");
            skip.Text=first?T("Skip guide","Átugrás"):T("Close","Bezárás");
            back.Enabled=page>0;back.Text=T("Back","Vissza");next.Text=page==6?T("Finish","Befejezés"):T("Next","Tovább");
        }
    }
}
