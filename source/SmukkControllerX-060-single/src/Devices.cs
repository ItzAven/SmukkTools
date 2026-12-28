using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Smukk.ControllerX
{
    public sealed class DeviceInfo
    {
        public string Id, Name; internal Sony PS;
        public bool XInput;
        public uint Index;
        public override string ToString() { return Name; }
    }

    public sealed class InputFrame
    {
        public Vec Left, Right; public bool Sony; public long Stamp;
        public double LT, RT;
        public uint Buttons;
        public bool XInput;
        public uint Pov = 65535;
        public double[] Axes = new double[6];
        public int AxisMask;
    }

    public static class Devices
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct XGamepad
        {
            public ushort Buttons;
            public byte LT, RT;
            public short LX, LY, RX, RY;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct XState
        {
            public uint Packet;
            public XGamepad Pad;
        }
        [DllImport("xinput1_4.dll", EntryPoint="XInputGetState")]
        private static extern uint Get14(uint i, out XState s);
        [DllImport("xinput1_3.dll", EntryPoint="XInputGetState")]
        private static extern uint Get13(uint i, out XState s);
        [DllImport("xinput9_1_0.dll", EntryPoint="XInputGetState")]
        private static extern uint Get91(uint i, out XState s);

        [StructLayout(LayoutKind.Sequential)]
        private struct JoyInfoEx
        {
            public uint Size, Flags, X, Y, Z, R, U, V, Buttons, ButtonNumber, Pov, Reserved1, Reserved2;
        }
        [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
        private struct JoyCaps
        {
            public ushort Mid, Pid;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst=32)] public string Name;
            public uint Xmin, Xmax, Ymin, Ymax, Zmin, Zmax, Buttons, PeriodMin, PeriodMax;
            public uint Rmin, Rmax, Umin, Umax, Vmin, Vmax, Caps, MaxAxes, NumAxes, MaxButtons;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst=32)] public string RegKey;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst=260)] public string Oem;
        }

        [DllImport("winmm.dll")] private static extern uint joyGetNumDevs();
        [DllImport("winmm.dll")] private static extern uint joyGetPosEx(uint id, ref JoyInfoEx info);
        [DllImport("winmm.dll", CharSet=CharSet.Unicode, ExactSpelling=true, EntryPoint="joyGetDevCapsW")]
        private static extern uint joyGetDevCapsW(UIntPtr id, out JoyCaps caps, uint size);

        private static int xApi = 0; // 0 unknown; -1 no compatible dll
        private static uint ReadX(uint i, out XState s)
        {
            s = new XState();
            if (xApi == -1) return 1167;
            if (xApi == 0)
            {
                try { uint r = Get14(i,out s); xApi=14; return r; } catch (DllNotFoundException) {} catch (EntryPointNotFoundException) {}
                try { uint r = Get13(i,out s); xApi=13; return r; } catch (DllNotFoundException) {} catch (EntryPointNotFoundException) {}
                try { uint r = Get91(i,out s); xApi=91; return r; } catch (DllNotFoundException) {} catch (EntryPointNotFoundException) {}
                xApi=-1; return 1167;
            }
            if (xApi==14) return Get14(i,out s);
            if (xApi==13) return Get13(i,out s);
            return Get91(i,out s);
        }

        private static bool ReadJoy(uint i, out JoyInfoEx info, out JoyCaps caps)
        {
            info = new JoyInfoEx { Size=(uint)Marshal.SizeOf(typeof(JoyInfoEx)), Flags=0xFF };
            caps = new JoyCaps();
            return joyGetPosEx(i,ref info)==0 && joyGetDevCapsW(new UIntPtr(i),out caps,(uint)Marshal.SizeOf(typeof(JoyCaps)))==0;
        }
        public static int XInputMask()
        {
            int mask=0;
            for(uint i=0;i<4;i++){XState x;if(ReadX(i,out x)==0)mask|=1<<(int)i;}
            return mask;
        }
        public static List<DeviceInfo> Enumerate()
        {
            List<DeviceInfo> list = new List<DeviceInfo>(); Sony.Scan(list);
            for(uint i=0;i<4;i++)
            {
                XState s;
                if(ReadX(i,out s)==0) list.Add(new DeviceInfo{Id="X:"+i,Name="Xbox / XInput  "+(i+1),XInput=true,Index=i});
            }
            uint count=Math.Min(joyGetNumDevs(), 16u);
            for(uint i=0;i<count;i++)
            {
                JoyInfoEx info; JoyCaps c;
                if(ReadJoy(i,out info,out c))
                {
                    string name=String.IsNullOrWhiteSpace(c.Name)?L.T("Windows joystick"):c.Name.Trim();
                    list.Add(new DeviceInfo{Id="J:"+i+":"+c.Mid+":"+c.Pid,Name=name+L.T("  (Joystick ")+(i+1)+")",XInput=false,Index=i});
                }
            }
            return list;
        }
        private static double Signed(short n) { return n<0?n/32768.0:n/32767.0; }
        private static double Axis(uint n,uint min,uint max)
        {
            if(max<=min) return 0;
            return MathUtil.Clamp(2.0*((double)n-min)/(max-min)-1,-1,1);
        }
        private static double GetAxis(InputFrame f,int i)
        {
            return i>=0 && i<6 && (f.AxisMask & (1<<i))!=0 ? f.Axes[i] : 0;
        }
        public static bool Poll(DeviceInfo d, AxisMapping m, out InputFrame f)
        {
            f=null;
            if(d==null) return false;
            if(d.PS!=null){f=d.PS.Read();return f!=null;}
            if(d.XInput)
            {
                XState s;
                if(ReadX(d.Index,out s)!=0) return false;
                f=new InputFrame{XInput=true,Left=new Vec(Signed(s.Pad.LX),Signed(s.Pad.LY)),
                    Right=new Vec(Signed(s.Pad.RX),Signed(s.Pad.RY)), LT=s.Pad.LT/255.0, RT=s.Pad.RT/255.0,
                    Stamp=System.Diagnostics.Stopwatch.GetTimestamp(), Buttons=s.Pad.Buttons};
                return true;
            }
            JoyInfoEx j; JoyCaps c;
            if(!ReadJoy(d.Index,out j,out c)) return false;
            f=new InputFrame { Stamp=System.Diagnostics.Stopwatch.GetTimestamp(), Buttons=j.Buttons, Pov=(c.Caps & 0x10)!=0?j.Pov:65535, AxisMask=3 };
            f.Axes[0]=Axis(j.X,c.Xmin,c.Xmax);
            f.Axes[1]=Axis(j.Y,c.Ymin,c.Ymax);
            if((c.Caps&1)!=0) { f.AxisMask|=4; f.Axes[2]=Axis(j.Z,c.Zmin,c.Zmax); }
            if((c.Caps&2)!=0) { f.AxisMask|=8; f.Axes[3]=Axis(j.R,c.Rmin,c.Rmax); }
            if((c.Caps&4)!=0) { f.AxisMask|=16; f.Axes[4]=Axis(j.U,c.Umin,c.Umax); }
            if((c.Caps&8)!=0) { f.AxisMask|=32; f.Axes[5]=Axis(j.V,c.Vmin,c.Vmax); }
            f.Left=new Vec(GetAxis(f,m.LX),GetAxis(f,m.LY)*(m.ReverseLY?-1:1));
            f.Right=new Vec(GetAxis(f,m.RX),GetAxis(f,m.RY)*(m.ReverseRY?-1:1));
            return true;
        }
    }
}
