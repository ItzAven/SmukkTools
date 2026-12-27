using Microsoft.Win32;
using System.Diagnostics;
using System.Text.Json;
static partial class Program {
    static void Native(Form host,string why){
        bool hu=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="hu";
        string T(string en,string magyar)=>hu?magyar:en;
        var accent=Color.FromArgb(255,154,103);
        var panel=new Panel{Dock=DockStyle.Fill,BackColor=host.BackColor,ForeColor=Color.White,Font=new Font("Segoe UI",10)};
        host.Controls.Add(panel);panel.BringToFront();
        var top=new Label{Dock=DockStyle.Top,Height=78,Font=new Font("Segoe UI",13,FontStyle.Bold),ForeColor=accent,Padding=new Padding(17,12,5,0)};
        var foot=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=108,Padding=new Padding(10),AutoScroll=true};
        var table=new TableLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,ColumnCount=2,Padding=new Padding(14,4,22,4),RowCount=Names.Length};
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));
        panel.Controls.Add(table);panel.Controls.Add(foot);panel.Controls.Add(top);
        Button Add(string text,Action action,bool hot=false){
            var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,AutoSize=true,Padding=new Padding(8,4,8,4),BackColor=hot?accent:Color.FromArgb(42,44,55),ForeColor=hot?Color.Black:Color.White};
            b.FlatAppearance.BorderSize=0;
            b.Click+=(_,_)=>{try{action();}catch(Exception ex){MessageBox.Show(host,ex.Message,"Brave Fix");}};
            foot.Controls.Add(b);return b;
        }
        var menus=new ComboBox[Names.Length];
        var machines=new bool[Names.Length];var values=new string[Names.Length];
        var labels=new Label[Names.Length];
        string[] en={"Password saving","Address autofill","Payment autofill","Ask where to save","Home button","Bookmarks bar","Leo AI","Brave News","Brave Rewards","Brave Wallet"};
        string[] magyar={"Jelszómentés","Címek kitöltése","Fizetési adatok","Letöltési hely megkérdezése","Kezdőlap gomb","Könyvjelzősáv","Leo AI","Brave News","Brave Rewards","Brave Wallet"};
        for(int i=0;i<Names.Length;i++){
            table.RowStyles.Add(new RowStyle(SizeType.Absolute,49));
            labels[i]=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};
            menus[i]=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList,Margin=new Padding(4,10,4,3)};
            table.Controls.Add(labels[i],0,i);table.Controls.Add(menus[i],1,i);
        }
        string[] Options(int i)=>new[]{"-",i>=7?"0":"1",i>=7?"1":"0"};
        bool Confirm(string msg)=>MessageBox.Show(host,msg,"Brave Fix 4.0.2",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        void Refresh(){
            top.Text="Brave Fix  4.0.2    /    "+T("Native mode","Natív mód")+"    •    "+why+"\n"+T("Machine = all accounts · Default removes policy","Gépszintű = minden fiók · Alap = szabály törlése");
            foot.Controls.Clear();
            for(int i=0;i<Names.Length;i++){
                var m=menus[i];m.Items.Clear();
                string machine=Read(Registry.LocalMachine,Names[i]);
                machines[i]=machine!="-";values[i]=machines[i]?machine:Read(Registry.CurrentUser,Names[i]);
                labels[i].Text=(hu?magyar:en)[i]+(machine=="-"?"":T("  · Machine policy","  · Gépszintű"));
                m.Items.AddRange(new[]{T("Default","Alap"),T("On","Be"),T("Off","Ki"),"?"});
                int idx=Array.IndexOf(Options(i),machine=="-"?values[i]:machine);
                m.SelectedIndex=idx<0?3:idx;m.Enabled=idx>=0;
            }
            Add(T("Review","Áttekintés"),()=>{
                var changes=new List<Change>();string summary="";
                for(int i=0;i<Names.Length;i++){
                    var m=menus[i];if(!m.Enabled)continue;
                    string v=Options(i)[m.SelectedIndex];
                    if(v==values[i])continue;
                    changes.Add(new(Names[i],values[i],v,machines[i]));summary+=labels[i].Text+" → "+m.Text+"\n";
                }
                if(changes.Count==0||!Confirm(summary+T("\nApply changes? Machine policies affect all accounts.","\nAlkalmazod? A gépszintű szabály minden fiókot érint.")))return;
                Apply(changes.ToArray(),false,hu);Refresh();MessageBox.Show(host,T("Restart Brave. Check brave://policy","Indítsd újra a Brave-et, majd ellenőrizd a brave://policy oldalt."));
            },true);
            Add(T("Undo","Visszavonás"),()=>{
                if(!Confirm(T("Undo last change?","Visszavonod az utolsó módosítást?")))return;
                Undo(hu);Refresh();
            }).Enabled=File.Exists(Last);
            Add(T("Refresh","Frissítés"),Refresh);
            Add(hu?"EN":"HU",()=>{hu=!hu;Refresh();});
            Add(T("Copy brave://policy","brave://policy másolása"),()=>Clipboard.SetText("brave://policy"));
            Add("SmukkTools",()=>Process.Start(new ProcessStartInfo("https://itzaven.github.io/SmukkTools/index.html"){UseShellExecute=true}));
        }
        try{Refresh();}catch(Exception ex){table.Enabled=false;top.Text=ex.Message;}
    }
}
