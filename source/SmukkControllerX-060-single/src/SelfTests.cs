using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Runtime.Serialization.Json;

namespace Smukk.ControllerX
{
    internal static class SelfTests
    {
        private static int passed,failed;
        private sealed class VigemBusNotFoundException:Exception{}
        private static StringBuilder report;
        private static void Check(string name, bool b)
        {
            if(b)passed++;else failed++;
            report.AppendLine((b?"PASS  ":"FAIL  ")+name);
        }
        private static bool Close(double a,double b){return Math.Abs(a-b)<.00001;}
        // A synthetic package tests archive/metadata selection only, not DLL authenticity.
        private static bool InspectTestPackage(string version,string dllPath,bool duplicate)
        {
            using(MemoryStream stream=new MemoryStream())
            {
                using(ZipArchive zip=new ZipArchive(stream,ZipArchiveMode.Create,true))
                {
                    using(StreamWriter w=new StreamWriter(zip.CreateEntry("Nefarius.ViGEm.Client.nuspec").Open()))
                        w.Write("<package xmlns='http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd'><metadata><id>Nefarius.ViGEm.Client</id><version>"+version+"</version></metadata></package>");
                    using(Stream dll=zip.CreateEntry(dllPath).Open()){byte[] bytes=new byte[12000];dll.Write(bytes,0,bytes.Length);}
                    if(duplicate)using(Stream dup=zip.CreateEntry(dllPath).Open()){dup.WriteByte(0);}
                }
                stream.Position=0;
                using(ZipArchive zip=new ZipArchive(stream,ZipArchiveMode.Read,true))
                {
                    try{return SdkInstaller.Inspect(zip)!=null;}
                    catch(InvalidDataException){return false;}
                }
            }
        }
        public static int Run()
        {
            passed=failed=0;report=new StringBuilder("Smukk ControllerX 0.6.0 - self tests\r\n\r\n");
            try
            {
                var bundleTest=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"))).FullName;
                try {
                    foreach(var name in new[]{OfflineFiles.Sdl,OfflineFiles.Client,"LICENSE.txt","THIRD-PARTY.txt"}){
                        var outputPath=Path.Combine(bundleTest,name);
                        OfflineFiles.Save(name,outputPath);
                        OfflineFiles.Save(name,outputPath);
                        Check("Offline resource "+name,new FileInfo(outputPath).Length>0);
                    }
                    var corrupt=Path.Combine(bundleTest,OfflineFiles.Sdl);
                    File.WriteAllText(corrupt,"invalid");
                    bool rejected=false;
                    try{OfflineFiles.Save(OfflineFiles.Sdl,corrupt);}catch(InvalidDataException){rejected=true;}
                    Check("Reject corrupted native library",rejected);
                } finally{Directory.Delete(bundleTest,true);}
                Check("Sony VID product mapping",Sony.Model(0x5c4)!=null&&Sony.Model(0x9cc)!=null&&Sony.Model(0xce6)!=null&&Sony.Model(0xdf2)=="DualSense Edge"&&Sony.Model(0)==null);
                int power;
                foreach(bool five in new[]{false,true}) foreach(bool wireless in new[]{false,true}){
                    string padName=(five?"DualSense":"DS4")+(wireless?" BT":" USB");
                    byte[] dataPS=new byte[wireless?78:64];int off=wireless?(five?2:3):1;
                    dataPS[0]=(byte)(wireless?(five?49:17):1);
                    dataPS[off]=0;dataPS[off+1]=0;dataPS[off+2]=255;dataPS[off+3]=255;
                    dataPS[off+(five?7:4)]=0x21;dataPS[off+(five?8:5)]=0x33;
                    dataPS[off+(five?4:7)]=255;dataPS[off+(five?5:8)]=51;
                    dataPS[off+(five?52:29)]=7;
                    if(wireless)BitConverter.GetBytes(Sony.Crc(0xa1,dataPS,74)).CopyTo(dataPS,74);
                    InputFrame ps=Sony.Parse(five,dataPS,dataPS.Length,out power);
                    Check(padName+" buttons, diagonal and battery",ps!=null&&ps.Sony&&power==70&&ps.Buttons==0x1339);
                    Check(padName+" axes and triggers",ps!=null&&ps.Left.X==-1&&ps.Left.Y==1&&ps.Right.X==1&&ps.Right.Y==-1&&ps.LT==1&&Close(ps.RT,.2));
                    var packet=Sony.Packet(five,wireless,200,50);
                    Check(padName+" motor channels",packet.Length==(wireless?78:five?48:32)&&packet[five?(wireless?5:3):(wireless?6:4)]==(five?25:50));
                    if(wireless){dataPS[off]^=1;Check(padName+" damaged report discarded",Sony.Parse(five,dataPS,78,out power)==null);}
                }
                Check("CRC32 published check value",Sony.Crc(49,System.Text.Encoding.ASCII.GetBytes("23456789"),8)==0xcbf43926);
                Check("Reject incomplete report",Sony.Parse(true,new byte[2],2,out power)==null);
                Timing metric=new Timing();metric.Hit(1);metric.Hit(1+System.Diagnostics.Stopwatch.Frequency/100);
                byte[] simplePS=new byte[78];simplePS[0]=1;simplePS[5]=40;simplePS[8]=255;
                InputFrame basic=Sony.Parse(true,simplePS,78,out power);
                Check("BT simple DualSense layout",basic!=null&&basic.Buttons==4096&&power==-1&&basic.LT==1);
                Check("Sony to virtual Xbox neutral",VirtualReport.Create(Sony.Parse(false,new byte[]{1,128,128,128,128,8,0,0,0,0},10,out power),Vec.Zero,Vec.Zero).Buttons==0);
                Check("No remote package",!SdkInstaller.LocalPath(@"\\server\folder\test.nupkg"));
                Check("No URL",!SdkInstaller.LocalPath("remote:package"));
                using(MemoryStream fake=new MemoryStream(new byte[64]))Check("Reject unknown SDK",!SdkInstaller.Matches(fake));
                using(var wrongSize=new MemoryStream(new byte[290305]))
                    Check("Wrong sized DLL rejected before reading",!SdkInstaller.Matches(wrongSize)&&wrongSize.Position==0);
                var maxState=new AppState();
                for(int i=0;i<200;i++)maxState.Profiles.Add(new Profile());
                using(var data=new MemoryStream()){
                    new DataContractJsonSerializer(typeof(AppState)).WriteObject(data,maxState);
                    data.Position=0;
                    Check("Full 200 profile library loads",StateStore.ReadProfile(data).Profiles.Count==200);
                }
                bool oversizedRejected=false;
                string tooMany="{\"Profiles\":["+new StringBuilder().Insert(0,"{},",50001).ToString()+"{}]}";
                using(var data=new MemoryStream(Encoding.UTF8.GetBytes(tooMany))){
                    try{StateStore.ReadProfile(data);}catch(System.Runtime.Serialization.SerializationException){oversizedRejected=true;}
                }
                Check("Profile reader limits object count",oversizedRejected);
                string tmp=Path.Combine(Path.GetTempPath(),"cx-test-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tmp);
                try{
                    string target=Path.Combine(tmp,"profiles.json");
                    File.WriteAllText(target,"damaged");File.WriteAllText(target+".bak","good");
                    File.WriteAllText(target+".tmp","replacement");
                    StateStore.Commit(target+".tmp",target,true);
                    string[] retained=Directory.GetFiles(tmp,"*.invalid-*");
                    Check("Recovery preserves last backup",File.ReadAllText(target+".bak")=="good");
                    Check("Recovery preserves original",retained.Length==1&&File.ReadAllText(retained[0])=="damaged");
                    File.WriteAllText(target+".tmp","next");
                    StateStore.Commit(target+".tmp",target,false);
                    Check("Normal backup resumes",File.ReadAllText(target+".bak")=="replacement"&&File.ReadAllText(target)=="next");
                }finally{foreach(string item in Directory.GetFiles(tmp))File.Delete(item);Directory.Delete(tmp);}
                AppState oldHud=new AppState{Overlay=null};oldHud.Normalize();
                Check("HUD oldHud defaults",oldHud.Overlay.Size==100&&oldHud.Overlay.Y==100);
                HudOptions changed=oldHud.Overlay.Copy();changed.Size=350;changed.X=-2;changed.Alpha=0;changed.Tint=6;changed.Normalize();
                Check("HUD bounds",changed.Size==175&&changed.X==0&&changed.Alpha==20&&changed.Tint==5);
                Check("HUD cancel isolation",oldHud.Overlay.Alpha==94&&oldHud.Overlay.Tint==0);

                StickSettings s=new StickSettings();
                Check("Default radial deadzone removes small center drift", MathUtil.Transform(new Vec(.02,.03),s).Length==0);
                Check("Radial endpoint is full output", Close(MathUtil.Transform(new Vec(1,0),s).X,1));
                Check("Radial direction preserved", Close(MathUtil.Transform(new Vec(.6,.3),s).X/MathUtil.Transform(new Vec(.6,.3),s).Y,2));
                Check("Radial diagonal output length bounded", MathUtil.Transform(new Vec(1,1),s).Length<=1.00001);
                s.Enabled=false; s.InvertX=true;s.CenterX=.25;
                Check("Disabled processing bypasses all settings", Close(MathUtil.Transform(new Vec(.2,-.4),s).X,.2)&&Close(MathUtil.Transform(new Vec(.2,-.4),s).Y,-.4));
                s=new StickSettings { Deadzone=.1,Anti=.2 };
                Check("Anti-deadzone only acts outside inner zone", MathUtil.Response(.1,s)==0&&MathUtil.Response(.1001,s)>.2);
                s=new StickSettings { Deadzone=.1,Outer=.2 };
                Check("Outer deadzone reaches saturation at 80%", Close(MathUtil.Response(.8,s),1));
                s=new StickSettings { Deadzone=0,Curve=2 };
                Check("Exponent 2 at half travel produces 25%", Close(MathUtil.Response(.5,s),.25));
                s.Curve=.5;
                Check("Exponent below 1 increases initial response", MathUtil.Response(.5,s)>.5);
                s=new StickSettings { Deadzone=.1,Shape=DeadzoneShape.Axial };
                Check("Axial suppresses smaller axis independently", MathUtil.Transform(new Vec(.8,.05),s).Y==0);
                s.Shape=DeadzoneShape.Hybrid;
                Check("Hybrid assists cardinal direction", MathUtil.Transform(new Vec(.95,.05),s).Y==0);
                s.Shape=DeadzoneShape.Square;
                Vec square=MathUtil.Transform(new Vec(1,1),s);
                Check("Square allows both axes full scale", Close(square.X,1)&&Close(square.Y,1));
                s=new StickSettings { Deadzone=0, CenterX=.15, CenterY=-.12 };
                Check("Calibration shifts rest to zero", MathUtil.Transform(new Vec(.15,-.12),s).Length==0);
                Check("Calibration keeps positive endpoint", Close(MathUtil.Transform(new Vec(1,-.12),s).X,1));
                Check("Calibration keeps negative endpoint", Close(MathUtil.Transform(new Vec(-1,-.12),s).X,-1));
                s.InvertX=true;
                Check("Inversion flips processed signal", Close(MathUtil.Transform(new Vec(1,-.12),s).X,-1));
                s=new StickSettings { Deadzone=0,Smoothing=.8 };
                StickFilter filter=new StickFilter();filter.Update(Vec.Zero,s,.016);
                Vec v=filter.Update(new Vec(1,0),s,.016);
                Check("Smoothing limits first transition", v.X>0&&v.X<1);
                for(int i=0;i<150;i++)v=filter.Update(new Vec(1,0),s,.016);
                Check("Smoothing converges on steady input", v.X>.999);
                filter.Reset();
                Check("Filter resets across devices", Close(filter.Update(Vec.Zero,s,.016).X,0));
                s.Enabled=false;
                Check("Smoothing bypassed when disabled", Close(filter.Update(new Vec(.8,0),s,.016).X,.8));
                s=new StickSettings{Deadzone=999,Outer=-1,Curve=Double.NaN,Smoothing=Double.PositiveInfinity};
                s.Normalize();
                Check("Invalid profile values normalized", Close(s.Deadzone,.45)&&s.Outer==0&&s.Curve>=.4&&s.Smoothing==0);
                Profile p=new Profile();p.Left.Deadzone=.19;p.Mapping.RX=5;p.Name="Test";
                Profile copy=p.Clone();copy.Left.Deadzone=.22;
                Check("Profile clone does not modify original", Close(p.Left.Deadzone,.19));
                AppState app=new AppState();app.Current=p;app.Profiles.Add(copy);app.HudEnabled=true;
                using(MemoryStream stream=new MemoryStream())
                {
                    DataContractJsonSerializer serializer=new DataContractJsonSerializer(typeof(AppState));
                    serializer.WriteObject(stream,app);stream.Position=0;
                    AppState decoded=(AppState)serializer.ReadObject(stream);decoded.Normalize();
                    Check("Profile JSON round trip", decoded.Current.Name=="Test"&&Close(decoded.Current.Left.Deadzone,.19)&&decoded.Current.Mapping.RX==5&&Close(decoded.Profiles[0].Left.Deadzone,.22)&&decoded.Current.Left.Enabled&&decoded.HudEnabled);
                }
                Vec display=MathUtil.UnitCircle(new Vec(1,1));
                Check("Diagonal markers cannot leave the visualizer circle",Close(display.Length,1)&&Close(display.X,display.Y));
                display=MathUtil.UnitCircle(new Vec(.3,-.4));
                Check("In-circle visualization keeps actual direction and magnitude",Close(display.X,.3)&&Close(display.Y,-.4));
                s=new StickSettings{Shape=DeadzoneShape.Square,Deadzone=0};
                Check("Circle projection never changes actual square processing values",Close(MathUtil.Transform(new Vec(1,1),s).X,1)&&Close(MathUtil.Transform(new Vec(1,1),s).Y,1));
                // Released sticks may be displaced; stable samples should recenter exactly.
                CenterSampler sampler=new CenterSampler();
                for(int i=0;i<80;i++)sampler.Add(new Vec(.14+((i%3)-1)*.005,-.09+((i%5)-2)*.002));
                Vec center;string why;
                bool ok=sampler.TryGetCenter(out center,out why);
                Check("Stable drift samples accepted",ok&&Math.Abs(center.X-.14)<.002&&Math.Abs(center.Y+.09)<.002);
                s=new StickSettings{Deadzone=0,CenterX=center.X,CenterY=center.Y};
                Check("A measured displaced center maps to exact zero",ok&&MathUtil.Transform(center,s).Length==0);
                Check("Calibrated endpoints still reach full axis travel",Close(MathUtil.Transform(new Vec(1,center.Y),s).X,1)&&Close(MathUtil.Transform(new Vec(-1,center.Y),s).X,-1));
                sampler=new CenterSampler();for(int i=0;i<60;i++)sampler.Add(new Vec(i%2==0?.02:.17,0));
                Check("Moving stick is rejected",!sampler.TryGetCenter(out center,out why));
                sampler=new CenterSampler();for(int i=0;i<60;i++)sampler.Add(new Vec(.4,0));
                Check("Out-of-range center is rejected",!sampler.TryGetCenter(out center,out why));
                sampler=new CenterSampler();for(int i=0;i<24;i++)sampler.Add(new Vec(.1,0));
                Check("Too few calibration samples rejected",!sampler.TryGetCenter(out center,out why));
                sampler.Add(new Vec(Double.NaN,0));for(int i=0;i<40;i++)sampler.Add(Vec.Zero);
                Check("Invalid calibration input rejected",!sampler.TryGetCenter(out center,out why));
                s=new StickSettings { Shape=DeadzoneShape.Axial,Deadzone=0,OuterX=.2 };
                v=MathUtil.Transform(new Vec(.8,.4),s);
                Check("Independent X outer edge saturates without changing Y",Close(v.X,1)&&Close(v.Y,.4));
                Check("Outer edge leaves inner half untouched",Close(MathUtil.Transform(new Vec(.3,0),s).X,.3));
                s=new StickSettings { Deadzone=0,XGain=1.5,YGain=.5,OutputCap=.7 };
                v=MathUtil.Transform(new Vec(.6,.4),s);
                Check("Independent sensitivity and output cap",Close(v.X,.7)&&Close(v.Y,.2));
                s=new StickSettings { Shape=DeadzoneShape.Radial,Deadzone=.15,AxialMix=1 };
                v=MathUtil.Transform(new Vec(.7,.1),s);
                s.Shape=DeadzoneShape.Axial;
                Vec axial=MathUtil.Transform(new Vec(.7,.1),s);
                Check("Full axial mix equals axial processing",Close(v.X,axial.X)&&Close(v.Y,axial.Y));
                s=new StickSettings { Deadzone=0,CustomCurve=true,CurveY1=.1,CurveY2=.3,CurveY3=.6 };
                Check("Custom curve honors editable points",Close(MathUtil.CurveValue(.25,s),.1)&&Close(MathUtil.CurveValue(.5,s),.3)&&Close(MathUtil.CurveValue(.875,s),.8));
                s.SetCurvePoint(1,.99,-.8);
                Check("Custom point drag preserves increasing X and nondecreasing Y",s.CurveX2<=s.CurveX3-.03+.000001&&s.CurveY2>=s.CurveY1&&s.CurveY2<=s.CurveY3);
                Check("Custom curve endpoints are fixed",MathUtil.CurveValue(0,s)==0&&Close(MathUtil.CurveValue(1,s),1));
                s=new StickSettings { Deadzone=0,Diagonal=1 };
                v=MathUtil.Transform(new Vec(.6,.5),s);
                Check("Diagonal stabilization moves near-diagonal toward 45 degrees",Math.Abs(v.X-v.Y)<.1&&Close(v.Length,Math.Sqrt(.61)));
                Check("Diagonal stabilization preserves cardinal direction",Close(MathUtil.Transform(new Vec(.6,0),s).X,.6));
                s=new StickSettings { Deadzone=0,Shape=DeadzoneShape.Axial,EdgeSmoothingX=.8 };
                filter=new StickFilter();filter.Update(Vec.Zero,s,.008);v=filter.Update(new Vec(1,.3),s,.008);
                Check("Edge smoothing applies independently per axis",v.X>0&&v.X<1&&Close(v.Y,.3));
                s=new StickSettings { Deadzone=0,CenterSmoothing=.8 };
                filter.Reset();filter.Update(new Vec(.6,0),s,.008);v=filter.Update(Vec.Zero,s,.008);
                Check("Center smoothing damps a near-center transition",v.X>0&&v.X<.6);
                s.OutputCap=.5;v=filter.Update(Vec.Zero,s,.008);
                Check("Smoothed output obeys reduced maximum",Math.Abs(v.X)<=.5&&Math.Abs(v.Y)<=.5);
                using(MemoryStream old=new MemoryStream(Encoding.UTF8.GetBytes("{\"Enabled\":true,\"Deadzone\":0.08,\"Curve\":1}")))
                {
                    DataContractJsonSerializer serializer=new DataContractJsonSerializer(typeof(StickSettings));
                    StickSettings legacy=(StickSettings)serializer.ReadObject(old);legacy.Normalize();
                    Check("Old profiles preserve neutral new settings",legacy.Enabled&&Close(legacy.XGain,1)&&Close(legacy.YGain,1)&&Close(legacy.OutputCap,1)&&Close(legacy.CrossWidth,.75)&&!legacy.CustomCurve&&legacy.AxialMix==0);
                }
                s=new StickSettings { OuterX=.2,AxialMix=.6,CustomCurve=true,CurveX1=.14,CurveY1=.05 };
                using(MemoryStream stream=new MemoryStream())
                {
                    DataContractJsonSerializer serializer=new DataContractJsonSerializer(typeof(StickSettings));
                    serializer.WriteObject(stream,s);stream.Position=0;
                    StickSettings decoded=(StickSettings)serializer.ReadObject(stream);decoded.Normalize();
                    Check("Advanced profile JSON round trip",Close(decoded.OuterX,.2)&&Close(decoded.AxialMix,.6)&&decoded.CustomCurve&&Close(decoded.CurveX1,.14)&&Close(decoded.CurveY1,.05));
                }
                InputFrame input=new InputFrame{Buttons=0xFFFF,LT=1,RT=.5};
                VirtualReport vr=VirtualReport.Create(input,new Vec(-1,1),new Vec(1,-1));
                Check("Virtual report retains native signed endpoints",vr.LX==-32768&&vr.LY==32767&&vr.RX==32767&&vr.RY==-32768);
                Check("Virtual report preserves every standard Xbox button and trigger",vr.Buttons==0xF3FF&&vr.LT==255&&vr.RT==128);
                vr=VirtualReport.Create(null,new Vec(1,1),new Vec(1,1));
                Check("Disconnected report is neutral",vr.Buttons==0&&vr.LT==0&&vr.RT==0&&vr.LX==0&&vr.LY==0&&vr.RX==0&&vr.RY==0);
                Check("XInput slot discovery rejects ambiguous changes",VirtualSession.NewSlot(1,3)==1&&VirtualSession.NewSlot(1,7)==-1&&VirtualSession.NewSlot(1,2)==-1&&VirtualSession.NewSlot(3,3)==-1);
                Check("Player 1 mode accepts only one new physical slot and verified target 0",VirtualSession.PlayerOneSourceSlot(3,0)==1&&VirtualSession.PlayerOneSourceSlot(5,0)==2&&VirtualSession.PlayerOneSourceSlot(9,0)==3&&VirtualSession.PlayerOneSourceSlot(1,0)==-1&&VirtualSession.PlayerOneSourceSlot(7,0)==-1&&VirtualSession.PlayerOneSourceSlot(2,0)==-1&&VirtualSession.PlayerOneSourceSlot(3,1)==-1&&VirtualSession.PlayerOneSourceSlot(3,-1)==-1);
                const string sdkEntry="lib/netstandard2.0/Nefarius.ViGEm.Client.dll";
                Check("SDK archive accepts expected metadata and entry",InspectTestPackage("1.21.256",sdkEntry,false));
                Check("SDK archive rejects unexpected version",!InspectTestPackage("1.21.255",sdkEntry,false));
                Check("SDK archive rejects unexpected DLL location",!InspectTestPackage("1.21.256","../Nefarius.ViGEm.Client.dll",false));
                Check("SDK archive rejects duplicate entries",!InspectTestPackage("1.21.256",sdkEntry,true));
                using(MemoryStream oldUI=new MemoryStream(Encoding.UTF8.GetBytes("{}")))
                {
                    DataContractJsonSerializer serializer=new DataContractJsonSerializer(typeof(AppState));
                    AppState decoded=(AppState)serializer.ReadObject(oldUI);decoded.Normalize();
                    Check("Old app state defaults to opaque UI",decoded.SolidUi);
                }
                using(MemoryStream stream=new MemoryStream())
                {
                    DataContractJsonSerializer serializer=new DataContractJsonSerializer(typeof(AppState));
                    serializer.WriteObject(stream,new AppState{SolidUi=false});stream.Position=0;
                    AppState decoded=(AppState)serializer.ReadObject(stream);decoded.Normalize();
                    Check("Solid UI toggle is retained in state",!decoded.SolidUi);
                }
                Exception wrappedBus=new System.Reflection.TargetInvocationException(new VigemBusNotFoundException());
                Check("Missing bus detection unwraps reflection exceptions",VirtualXboxLink.IsMissingBus(wrappedBus)&&!VirtualXboxLink.IsMissingBus(new InvalidOperationException()));
                Check("Missing bus error names official driver",VirtualXboxLink.Describe(wrappedBus).Contains("ViGEmBus 1.22.0"));
                L.Set("hu");
                try
                {
                    Check("Hungarian localization covers settings and actions",L.T("Settings")=="Beállítások"&&L.T("Start output")=="Kimenet indítása");
                    Check("Hungarian missing driver explanation is translated",VirtualXboxLink.Describe(wrappedBus).Contains("nem található"));
                    Check("Unknown user-facing text is preserved",L.T("My custom profile")=="My custom profile");
                }
                finally{L.Set("en");}
                Check("English language restores original text",L.T("Settings")=="Settings");
                using(MemoryStream stream=new MemoryStream())
                {
                    DataContractJsonSerializer serializer=new DataContractJsonSerializer(typeof(AppState));
                    serializer.WriteObject(stream,new AppState{Language="hu"});stream.Position=0;
                    AppState decoded=(AppState)serializer.ReadObject(stream);decoded.Normalize();
                    Check("Selected language survives settings round trip",decoded.Language=="hu");
                    decoded.Language="xx";decoded.Normalize();
                    Check("Unknown language falls back to English",decoded.Language=="en");
                }
                // Validate all shapes over a grid, including extreme legal parameters.
                bool finite=true;
                Random random=new Random(42);
                for(int k=0;k<4;k++)
                for(int i=0;i<3000;i++)
                {
                    s=new StickSettings{Shape=(DeadzoneShape)k,Deadzone=random.NextDouble()*.45,Outer=random.NextDouble()*.35,Anti=random.NextDouble()*.5,
                        Curve=.4+random.NextDouble()*2.6,CenterX=(random.NextDouble()-.5)*.7,CenterY=(random.NextDouble()-.5)*.7,
                        OuterX=random.NextDouble()*.35,OuterY=random.NextDouble()*.35,AxialMix=random.NextDouble(),Diagonal=random.NextDouble(),
                        XGain=.5+random.NextDouble(),YGain=.5+random.NextDouble(),OutputCap=.5+random.NextDouble()*.5,
                        CrossWidth=random.NextDouble()*1.5,CustomCurve=(i%2==0),CurveY1=random.NextDouble(),CurveY2=random.NextDouble(),CurveY3=random.NextDouble()};
                    s.Normalize();
                    v=MathUtil.Transform(new Vec(random.NextDouble()*2-1,random.NextDouble()*2-1),s);
                    if(Double.IsNaN(v.X)||Double.IsNaN(v.Y)||Math.Abs(v.X)>s.OutputCap+.000001||Math.Abs(v.Y)>s.OutputCap+.000001)finite=false;
                }
                Check("12,000 combination grid: finite and bounded outputs",finite);
            }
            catch(Exception ex){failed++;report.AppendLine(ex.ToString());}
            report.AppendLine();
            report.AppendLine(passed+" passed / "+failed+" failed");
            try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test.log"),report.ToString());}
            catch{return 2;}
            return failed==0?0:1;
        }
    }
}
