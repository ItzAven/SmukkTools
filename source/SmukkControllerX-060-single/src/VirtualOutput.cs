using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace Smukk.ControllerX
{
    // The full Xbox report; visualization clipping must never affect these values.
    public struct VirtualReport
    {
        public ushort Buttons;
        public byte LT, RT;
        public short LX, LY, RX, RY;
        public static short Axis(double value)
        {
            value=MathUtil.Clamp(value,-1,1);
            return (short)Math.Round(value*(value<0?32768.0:32767.0),MidpointRounding.AwayFromZero);
        }
        public static byte Trigger(double value) { return (byte)Math.Round(MathUtil.Clamp(value,0,1)*255,MidpointRounding.AwayFromZero); }
        public static VirtualReport Create(InputFrame input,Vec left,Vec right)
        {
            if(input==null)return new VirtualReport();
            return new VirtualReport { Buttons=(ushort)(input.Buttons&0xF3FF), LT=Trigger(input.LT), RT=Trigger(input.RT),
                LX=Axis(left.X),LY=Axis(left.Y),RX=Axis(right.X),RY=Axis(right.Y) };
        }
    }

    // Optional official SDK is loaded only when the user requests output.
    // The base app remains buildable with the Windows .NET Framework compiler.
    internal sealed class VirtualXboxLink : IDisposable
    {
        public static readonly string SdkPath=Path.Combine(StateStore.Folder,"sdk","Nefarius.ViGEm.Client.dll");
        private object client, pad;
        private Type virtualType, xboxType;
        private MethodInfo axis, slider, allButtons, submit, reset, disconnect;
        private PropertyInfo userIndex;
        private readonly object[] axes=new object[4], triggers=new object[2];
        private bool connected;
        private static object NamedValue(Type type,string name)
        {
            FieldInfo field=type.GetField(name,BindingFlags.Public|BindingFlags.Static);
            if(field!=null)return field.GetValue(null);
            PropertyInfo prop=type.GetProperty(name,BindingFlags.Public|BindingFlags.Static);
            if(prop!=null)return prop.GetValue(null,null);
            throw new InvalidOperationException(L.T("SDK constant missing: ")+name);
        }

        public static Exception RootException(Exception ex)
        {
            while(ex.InnerException!=null&&(ex is TargetInvocationException||ex is TypeInitializationException))ex=ex.InnerException;
            return ex;
        }
        public static bool IsMissingBus(Exception ex)
        {
            return RootException(ex).GetType().Name.Equals("VigemBusNotFoundException",StringComparison.OrdinalIgnoreCase);
        }
        public static string Describe(Exception ex)
        {
            Exception root=RootException(ex);
            if(IsMissingBus(root))return L.T("ViGEmBus driver not found. Install ViGEmBus 1.22.0, then restart if requested.");
            if(root.GetType().Name.Equals("VigemBusVersionMismatchException",StringComparison.OrdinalIgnoreCase))return L.T("Incompatible ViGEmBus driver version. Install the official 1.22.0 release.");
            if(root.GetType().Name.Equals("VigemBusAccessFailedException",StringComparison.OrdinalIgnoreCase))return L.T("ViGEmBus access failed. Check the installed driver in Device Manager.");
            return root.GetType().Name+": "+root.Message;
        }
        // A probe opens and closes only the bus client, without adding a virtual pad.
        private static Assembly LoadLocalSdk()
        {
            using(FileStream check=File.OpenRead(SdkPath)){
                SdkInstaller.Verify(check);
                return Assembly.LoadFrom(SdkPath);
            }
        }
        public static void ProbeDriver()
        {
            if(!File.Exists(SdkPath))throw new FileNotFoundException(L.T("Local client SDK missing."),SdkPath);
            Assembly sdk=LoadLocalSdk();
            Type type=sdk.GetType("Nefarius.ViGEm.Client.ViGEmClient",true);
            object client=null;
            try{client=Activator.CreateInstance(type);}
            finally{IDisposable d=client as IDisposable;if(d!=null)d.Dispose();}
        }

        public void Connect()
        {
            if(!File.Exists(SdkPath))throw new FileNotFoundException(L.T("Local client SDK missing."),SdkPath);
            Assembly sdk=LoadLocalSdk();
            Type clientType=sdk.GetType("Nefarius.ViGEm.Client.ViGEmClient",true);
            virtualType=sdk.GetType("Nefarius.ViGEm.Client.IVirtualGamepad",true);
            xboxType=sdk.GetType("Nefarius.ViGEm.Client.Targets.IXbox360Controller",true);
            try
            {
                client=Activator.CreateInstance(clientType);
                pad=clientType.GetMethod("CreateXbox360Controller",Type.EmptyTypes).Invoke(client,null);
                virtualType.GetProperty("AutoSubmitReport").SetValue(pad,false,null);
                Type axisType=sdk.GetType("Nefarius.ViGEm.Client.Targets.Xbox360.Xbox360Axis",true);
                Type sliderType=sdk.GetType("Nefarius.ViGEm.Client.Targets.Xbox360.Xbox360Slider",true);
                axis=xboxType.GetMethod("SetAxisValue",new Type[]{axisType,typeof(short)});
                slider=xboxType.GetMethod("SetSliderValue",new Type[]{sliderType,typeof(byte)});
                string[] axisNames={"LeftThumbX","LeftThumbY","RightThumbX","RightThumbY"};
                for(int i=0;i<axes.Length;i++)axes[i]=NamedValue(axisType,axisNames[i]);
                triggers[0]=NamedValue(sliderType,"LeftTrigger");triggers[1]=NamedValue(sliderType,"RightTrigger");
                allButtons=xboxType.GetMethod("SetButtonsFull",new Type[]{typeof(ushort)});
                userIndex=xboxType.GetProperty("UserIndex");
                submit=virtualType.GetMethod("SubmitReport",Type.EmptyTypes);
                reset=virtualType.GetMethod("ResetReport",Type.EmptyTypes);
                disconnect=virtualType.GetMethod("Disconnect",Type.EmptyTypes);
                if(axis==null||slider==null||allButtons==null||submit==null||reset==null||disconnect==null)
                    throw new InvalidOperationException(L.T("The selected SDK is not compatible."));
                virtualType.GetMethod("Connect",Type.EmptyTypes).Invoke(pad,null);
                connected=true;
                Neutral();
            }
            catch { Dispose();throw; }
        }
        public bool SupportsPlayerIndex { get { return userIndex!=null; } }
        public int PlayerIndex()
        {
            if(!connected||userIndex==null)return -1;
            // PnP/XInput registration is asynchronous. Retry at startup.
            try{return Convert.ToInt32(userIndex.GetValue(pad,null));}
            catch(TargetInvocationException){return -1;}
        }
        DeviceInfo feedbackSource;
        EventInfo feedback;
        Delegate handler;
        public void Listen(DeviceInfo device)
        {
            try {
                feedback=xboxType.GetEvent("FeedbackReceived")??pad.GetType().GetEvent("FeedbackReceived");
                if(feedback==null)return;
                feedbackSource=device;
                handler=Delegate.CreateDelegate(feedback.EventHandlerType,this,GetType().GetMethod("Rumble"));
                feedback.AddEventHandler(pad,handler);if(device.PS!=null)device.PS.FeedbackReady=true;
            }catch{feedbackSource=null;}
        }
        public void Rumble(object sender,object data)
        {
            try{
                var t=data.GetType();
                Motors.Set(feedbackSource,Convert.ToByte(t.GetProperty("LargeMotor").GetValue(data,null)),Convert.ToByte(t.GetProperty("SmallMotor").GetValue(data,null)),2500);
            }catch{}
        }
        public void Submit(VirtualReport r)
        {
            if(!connected)throw new InvalidOperationException(L.T("Virtual target is not connected."));
            axis.Invoke(pad,new object[]{axes[0],r.LX});axis.Invoke(pad,new object[]{axes[1],r.LY});
            axis.Invoke(pad,new object[]{axes[2],r.RX});axis.Invoke(pad,new object[]{axes[3],r.RY});
            slider.Invoke(pad,new object[]{triggers[0],r.LT});slider.Invoke(pad,new object[]{triggers[1],r.RT});
            allButtons.Invoke(pad,new object[]{r.Buttons});
            submit.Invoke(pad,null);
        }
        private void Neutral()
        {
            if(connected){reset.Invoke(pad,null);submit.Invoke(pad,null);}
        }
        public void Dispose()
        {
            if(feedbackSource!=null){
                try{feedback.RemoveEventHandler(pad,handler);}catch{}
                if(feedbackSource.PS!=null)feedbackSource.PS.FeedbackReady=false;Motors.Set(feedbackSource,0,0,0);feedbackSource=null;
            }
            // Clear held buttons first, then unplug target and release the SDK.
            if(connected)
            {
                try{Neutral();}catch{}
                try{disconnect.Invoke(pad,null);}catch{}
            }
            connected=false;
            try{IDisposable d=pad as IDisposable;if(d!=null)d.Dispose();}catch{}
            try{IDisposable d=client as IDisposable;if(d!=null)d.Dispose();}catch{}
            pad=null;client=null;
        }
    }

    internal sealed class OutputSnapshot
    {
        public readonly InputFrame Raw;
        public readonly Vec Left,Right;
        public readonly int Rate, Slot, SourceSlot;
        public OutputSnapshot(InputFrame raw,Vec left,Vec right,int rate,int slot,int sourceSlot)
        { Raw=raw;Left=left;Right=right;Rate=rate;Slot=slot;SourceSlot=sourceSlot; }
    }

    // Output runs independently of the WinForms repaint loop. Selection is locked
    // for a live session. Player 1 mode identifies the single physical device
    // reconnected after the verified virtual slot is established.
    internal sealed class VirtualSession
    {
        private DeviceInfo source;
        public volatile int HostMicros;
        private readonly bool playerOne;
        private volatile string startupMessage="";
        private volatile Profile profile;
        private volatile OutputSnapshot snapshot;
        private volatile bool stopRequested,finished,live;
        private volatile string error="";
        private volatile bool busMissing;
        private readonly Thread thread;
        private const double Period=1.0/125;
        [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint period);

        public VirtualSession(DeviceInfo physical,Profile settings,bool playerOneMode)
        {
            playerOne=playerOneMode;
            if(!playerOne&&(physical==null||!physical.XInput))throw new InvalidOperationException(L.T("Choose a physical XInput controller first."));
            if(!playerOne)source=physical;
            startupMessage=L.T(playerOne?"○  Turn off / unplug the physical controller…":"○  Connecting to ViGEmBus…");
            profile=settings.Clone();
            thread=new Thread(Run){Name="ControllerX output",IsBackground=true};
            thread.Start();
        }
        public bool Finished { get { return finished; } }
        public bool Live { get { return live&&!finished&&!stopRequested; } }
        public bool Stopping { get { return stopRequested&&!finished; } }
        public string Error { get { return error; } }
        public bool BusMissing { get { return busMissing; } }
        public string StartupMessage { get { return startupMessage; } }
        public OutputSnapshot Snapshot { get { return snapshot; } }
        public void UpdateProfile(Profile p){profile=p.Clone();}
        public void RequestStop(){stopRequested=true;}
        public bool WaitForStop(int ms){RequestStop();return thread.Join(ms);}

        public static int NewSlot(int before,int after)
        {
            if((before&after)!=before)return -1;
            int bits=(after&~before)&15;
            if(bits==0||(bits&(bits-1))!=0)return -1;
            for(int i=0;i<4;i++)if(bits==(1<<i))return i;
            return -1;
        }
        // A Player 1 target must occupy slot 0, and exactly ONE distinct
        // physical XInput slot may appear after reconnect. Never read our own target.
        public static int PlayerOneSourceSlot(int mask,int virtualSlot)
        {
            return virtualSlot==0?NewSlot(1,mask):-1;
        }
        private bool WaitForEmptySlots()
        {
            startupMessage=L.T("○  Turn off / unplug the physical controller…");
            Stopwatch wait=Stopwatch.StartNew();
            double emptySince=-1;
            while(!stopRequested&&wait.Elapsed.TotalSeconds<90)
            {
                double now=wait.Elapsed.TotalSeconds;
                if(Devices.XInputMask()==0)
                {
                    if(emptySince<0)emptySince=now;
                    if(now-emptySince>=.5)return true;
                }
                else emptySince=-1;
                Thread.Sleep(35);
            }
            if(stopRequested)return false;
            throw new InvalidOperationException(L.T("No empty XInput slots. Disconnect all controllers and close other emulators, then retry."));
        }
        private bool PreparePlayerOne(VirtualXboxLink output)
        {
            if(!WaitForEmptySlots())return false;
            startupMessage=L.T("○  Reserving virtual Player 1…");
            output.Connect();
            if(!output.SupportsPlayerIndex)throw new InvalidOperationException(L.T("This SDK cannot verify the virtual player index."));
            Stopwatch wait=Stopwatch.StartNew();
            bool ready=false;
            while(!stopRequested&&wait.Elapsed.TotalSeconds<8)
            {
                int mask=Devices.XInputMask(),slot=output.PlayerIndex();
                if(mask==1&&slot==0){ready=true;break;}
                Thread.Sleep(35);
            }
            if(stopRequested)return false;
            if(!ready)throw new InvalidOperationException(L.T("Virtual Player 1 was not assigned. Leave all controllers disconnected, close other emulators and retry."));
            // Neutral report remains active while waiting. The user reconnects ONLY
            // the intended physical controller; ambiguous additions stop output.
            startupMessage=L.T("○  Player 1 reserved. Reconnect your physical controller now…");
            wait.Restart();
            int candidate=-1;
            double candidateSince=0;
            while(!stopRequested&&wait.Elapsed.TotalSeconds<90)
            {
                int mask=Devices.XInputMask(),slot=output.PlayerIndex();
                if((mask&1)==0||(slot>=0&&slot!=0))
                    throw new InvalidOperationException(L.T("Virtual Player 1 changed. Restart output."));
                int physical=PlayerOneSourceSlot(mask,slot);
                if(mask!=1&&NewSlot(1,mask)<0)
                    throw new InvalidOperationException(L.T("More than one physical controller appeared. Disconnect the others and retry."));
                if(physical<0){candidate=-1;}
                else
                {
                    if(physical!=candidate){candidate=physical;candidateSince=wait.Elapsed.TotalSeconds;}
                    if(wait.Elapsed.TotalSeconds-candidateSince>=.5)
                    {
                        source=new DeviceInfo{Id="X:"+physical,Name="Xbox / XInput  "+(physical+1),XInput=true,Index=(uint)physical};
                        return true;
                    }
                }
                Thread.Sleep(35);
            }
            if(stopRequested)return false;
            throw new InvalidOperationException(L.T("No physical XInput controller reconnected. Check HidHide Applications and retry."));
        }
        private void Run()
        {
            VirtualXboxLink output=null;
            bool timerResolution=false;
            try
            {
                InputFrame input;
                Profile active=profile;
                int before,target=-1;
                output=new VirtualXboxLink();
                if(playerOne)
                {
                    if(!PreparePlayerOne(output))return;
                    before=1<<(int)source.Index;
                    target=0;
                    if(Devices.XInputMask()!=(before|1)||output.PlayerIndex()!=0)
                        throw new InvalidOperationException(L.T("Virtual Player 1 changed. Restart output."));
                }
                else
                {
                    if(!Devices.Poll(source,active.Mapping,out input))throw new InvalidOperationException(L.T("The source controller disconnected."));
                    before=Devices.XInputMask();
                    if(source.PS==null&&(before&(1<<(int)source.Index))==0)throw new InvalidOperationException(L.T("Source slot disappeared."));
                    if(before==15)throw new InvalidOperationException(L.T("All four XInput slots are in use. Disconnect unused controllers."));
                    if(stopRequested)return;
                    output.Connect();
                    Stopwatch connectWait=Stopwatch.StartNew();
                    while(!stopRequested&&connectWait.Elapsed.TotalSeconds<3)
                    {
                        int mask=Devices.XInputMask();
                        if(source.PS==null&&(mask&(1<<(int)source.Index))==0)throw new InvalidOperationException(L.T("Physical source disappeared while attaching output."));
                        target=(mask&before)==before?NewSlot(before,mask):-1;
                        if(target>=0)break;
                        Thread.Sleep(35);
                    }
                    if(stopRequested)return;
                    if(target<0||(source.PS==null&&target==(int)source.Index))throw new InvalidOperationException(L.T("Cannot safely identify the new XInput slot. Close other controller emulators and retry."));
                }
                if(stopRequested)return;
                output.Listen(source);
                timerResolution=timeBeginPeriod(1)==0;
                StickFilter lf=new StickFilter(),rf=new StickFilter();
                Stopwatch clock=Stopwatch.StartNew();
                double last=0,next=0,rateStart=0,lastSlotCheck=0;
                int ticks=0,rate=0;
                live=true;
                while(!stopRequested)
                {
                    double now=clock.Elapsed.TotalSeconds;
                    if(now<next)
                    {
                        Thread.Sleep(Math.Max(1,(int)((next-now)*1000)));
                        continue;
                    }
                    // If the app is delayed, skip missed ticks rather than burst old reports.
                    next=now+Period;
                    double dt=last==0?Period:MathUtil.Clamp(now-last,.001,.1);last=now;
                    Profile updated=profile;
                    if(!Object.ReferenceEquals(active,updated))
                    {
                        active=updated;lf.Reset();rf.Reset();
                    }
                    if(!Devices.Poll(source,active.Mapping,out input))throw new InvalidOperationException(L.T("Physical controller disconnected. Output was stopped."));
                    if(now-lastSlotCheck>=.5)
                    {
                        lastSlotCheck=now;
                        int mask=Devices.XInputMask();
                        if(mask!=(before|(1<<target))||(playerOne&&output.PlayerIndex()!=0))
                            throw new InvalidOperationException(L.T("XInput device topology changed. Restart the output."));
                    }
                    Vec lo=lf.Update(input.Left,active.Left,dt),ro=rf.Update(input.Right,active.Right,dt);
                    output.Submit(VirtualReport.Create(input,lo,ro));
                    if(input.Stamp>0)HostMicros=(int)((Stopwatch.GetTimestamp()-input.Stamp)*1000000.0/Stopwatch.Frequency);
                    ticks++;
                    if(now-rateStart>=1){rate=(int)Math.Round(ticks/(now-rateStart));ticks=0;rateStart=now;}
                    snapshot=new OutputSnapshot(input,lo,ro,rate,target,source.PS==null?(int)source.Index:-1);
                }
            }
            catch(Exception ex){if(!stopRequested){busMissing=VirtualXboxLink.IsMissingBus(ex);error=VirtualXboxLink.Describe(ex);}}
            finally
            {
                live=false;
                if(output!=null)output.Dispose();
                if(timerResolution)timeEndPeriod(1);
                snapshot=null;
                finished=true;
            }
        }
    }
}
