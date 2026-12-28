using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.IO;
using System.Security.Cryptography;

namespace Smukk.ControllerX {
 internal class Timing {
    readonly Queue<double> q=new Queue<double>();
    long last;
    internal void Hit(long stamp){
      lock(q){
        double ms=1000.0*(stamp-last)/Stopwatch.Frequency;
        if(last!=0 && ms>0 && ms<1000){q.Enqueue(ms);if(q.Count>256)q.Dequeue();}
        else q.Clear();
        last=stamp;
      }
    }
    internal double[] Read(){
      lock(q){return (Stopwatch.GetTimestamp()-last)>Stopwatch.Frequency?new double[0]:q.ToArray();}
    }
 }
 internal sealed class Sony {
    [StructLayout(LayoutKind.Sequential)]
    struct Info {
      public IntPtr path;public ushort vid,pid;public IntPtr serial;public ushort release;
      public IntPtr maker,product;public ushort page,usage;public int number,cls,sub,proto,bus;public IntPtr next;
    }
    const string Lib="SDL3.dll";
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(Lib)] static extern int SDL_hid_init();
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(Lib)] static extern IntPtr SDL_hid_enumerate(ushort vid,ushort pid);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(Lib)] static extern void SDL_hid_free_enumeration(IntPtr list);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(Lib)] static extern IntPtr SDL_hid_open_path(string path);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(Lib)] static extern int SDL_hid_read_timeout(IntPtr h,[Out]byte[] b,UIntPtr size,int timeout);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(Lib)] static extern int SDL_hid_get_feature_report(IntPtr h,[In,Out]byte[] b,UIntPtr size);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(Lib)] static extern int SDL_hid_write(IntPtr h,byte[] b,UIntPtr size);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)] [DllImport(Lib)] static extern void SDL_hid_close(IntPtr h);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true,SetLastError=true)]
    static extern IntPtr LoadLibraryExW(string path,IntPtr file,uint flags);
    static bool? ready;
    static readonly Dictionary<string,Sony> pads=new Dictionary<string,Sony>();
    internal static string Error="";
    static bool Ready(){
      if(ready.HasValue)return ready.Value;
      ready=false;
      try{
        string p=OfflineFiles.NativePath;
        using(var s=File.OpenRead(p)){
          OfflineFiles.Verify(Lib,s);
          // Keep the verified DLL loaded for the lifetime of the HID worker threads.
          if(LoadLibraryExW(p,IntPtr.Zero,0x800)==IntPtr.Zero)
              throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
          ready=SDL_hid_init()==0;
        }
      }catch{Error="SDL3.dll · x64";}
      return ready.Value;
    }
    internal static string Model(int p){
      switch(p){case 0x5c4:return "DualShock 4 v1";case 0x9cc:return "DualShock 4 v2";case 0xce6:return "DualSense";case 0xdf2:return "DualSense Edge";default:return null;}
    }
    internal static void Scan(List<DeviceInfo> list){
      if(!Ready())return;
      try{
        var seen=new HashSet<string>();
        IntPtr head=SDL_hid_enumerate(0x54c,0);
        try{
          for(IntPtr it=head;it!=IntPtr.Zero;){
            Info i=(Info)Marshal.PtrToStructure(it,typeof(Info));it=i.next;
            string name=Model(i.pid);
            if(name==null || i.vid!=0x54c || i.page!=1 || i.usage!=5)continue;
            string path=Marshal.PtrToStringAnsi(i.path);
            if(String.IsNullOrEmpty(path)||!seen.Add(path))continue;
            Sony ps;
            if(!pads.TryGetValue(path,out ps)||ps.dead){
              ps=new Sony();ps.path=path;ps.five=i.pid==0xce6||i.pid==0xdf2;
              ps.bt=i.bus==2||path.IndexOf("bth",StringComparison.OrdinalIgnoreCase)>=0;
              string serial=Marshal.PtrToStringUni(i.serial);
              string id;
              using(var sha=SHA256.Create())id=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(String.IsNullOrWhiteSpace(serial)?path:serial))).Substring(0,23);
              ps.device=new DeviceInfo{Id="PS:"+i.pid+":"+id+":"+i.bus,Name=name+"  ·  "+(ps.bt?"BT":"USB"),XInput=true,PS=ps};
              pads[path]=ps;ps.worker=new Thread(ps.Loop){IsBackground=true};ps.worker.Start();
            }
            list.Add(ps.device);
          }
        }finally{if(head!=IntPtr.Zero)SDL_hid_free_enumeration(head);}
        foreach(var k in new List<string>(pads.Keys))if(!seen.Contains(k)){pads[k].stop=true;pads.Remove(k);}
      }catch{Error="HID";}
    }
    internal static void Shutdown(){
      foreach(var p in pads.Values)p.stop=true;
      foreach(var p in pads.Values)p.worker.Join(250);
      pads.Clear();
    }
    internal readonly Timing Time=new Timing();
    string path;DeviceInfo device;Thread worker;bool five;
    volatile bool bt,dead,stop;
    volatile InputFrame frame;
    internal volatile int Battery=-1;
    internal volatile bool OutputError; internal volatile bool FeedbackReady;
    long received,until;int demand;
    public InputFrame Read(){
      var f=frame;
      if(dead||stop||Stopwatch.GetTimestamp()-Interlocked.Read(ref received)>Stopwatch.Frequency/3)return null;
      return f;
    }
    internal void Vibrate(int low,int high,int ms){
      Interlocked.Exchange(ref until,Stopwatch.GetTimestamp()+Stopwatch.Frequency*ms/1000);
      Interlocked.Exchange(ref demand,(low<<8)|high);
    }
    internal static uint Crc(byte header,byte[] data,int len){
      uint v=0xffffffff;
      for(int i=-1;i<len;i++){v^=i<0?header:data[i];for(int j=0;j<8;j++)v=(v>>1)^((v&1)==0?0u:0xedb88320u);}
      return ~v;
    }
    internal static byte[] Packet(bool five,bool bt,int low,int high){
      byte[] p=new byte[bt?78:five?48:32];
      if(five){
        p[0]=(byte)(bt?49:2);if(bt)p[2]=16;
        int offset=bt?3:1;p[offset]=3;p[offset+2]=(byte)(high/2);p[offset+3]=(byte)(low/2);
      }else{
        p[0]=(byte)(bt?17:5);if(bt)p[1]=0xc4;
        p[bt?3:1]=1;p[bt?6:4]=(byte)high;p[bt?7:5]=(byte)low;
      }
      if(bt)BitConverter.GetBytes(Crc(0xa2,p,74)).CopyTo(p,74);
      return p;
    }
    void Send(IntPtr h,int power){
      byte[] p=Packet(five,bt,power>>8,power&255);
      OutputError=SDL_hid_write(h,p,(UIntPtr)p.Length)!=p.Length;
    }
    void Loop(){
      IntPtr h=IntPtr.Zero;int sent=0;
      try{
        h=SDL_hid_open_path(path);if(h==IntPtr.Zero){Error="HID · access";return;}
        if(bt){
          byte[] feature=new byte[41];feature[0]=5;
          SDL_hid_get_feature_report(h,feature,(UIntPtr)feature.Length);
          if(five)Send(h,0);
        }
        byte[] b=new byte[128];
        while(!stop){
          int n=SDL_hid_read_timeout(h,b,(UIntPtr)b.Length,12);
          long stamp=Stopwatch.GetTimestamp();if(n<0)break;
          if(n>0){
            int power;InputFrame f=Parse(five,b,n,out power);
            if(f!=null){
              if(b[0]!=1||n==78)bt=true;
              Battery=power;Time.Hit(stamp);f.Stamp=stamp;Interlocked.Exchange(ref received,stamp);frame=f;
            }
          }
          int requested=stamp<Interlocked.Read(ref until)?Interlocked.CompareExchange(ref demand,0,0):0;
          if(requested!=sent){Send(h,requested);sent=requested;}
        }
      }catch{Error="HID · I/O";}
      finally{
        frame=null;
        if(h!=IntPtr.Zero){try{if(sent!=0)Send(h,0);}finally{SDL_hid_close(h);}}
        dead=true;
      }
    }
    static double Axis(int x){return x>=128?(x-128)/127.0:(x-128)/128.0;}
    static readonly uint[] Hat={1,9,8,10,2,6,4,5,0};
    internal static InputFrame Parse(bool five,byte[] b,int n,out int power){
      power=-1;
      if(b==null||n<10||n>b.Length)return null;
      bool extended=b[0]!=1;
      if(extended && (n<78||(five?b[0]!=49:b[0]!=17)||Crc(0xa1,b,74)!=BitConverter.ToUInt32(b,74)))return null;
      int start=extended?(five?2:3):1;
      bool dual=five && (extended||n==64);
      int k=start+(dual?7:4),tr=start+(dual?4:7);
      int a=b[k],c=b[k+1],hat=a&15;
      if(hat>8)return null;
      uint buttons=Hat[hat];
      if((a&16)!=0)buttons|=0x4000;if((a&32)!=0)buttons|=0x1000;
      if((a&64)!=0)buttons|=0x2000;if((a&128)!=0)buttons|=0x8000;
      buttons|=(uint)(((c&3)<<8)|((c&16)<<1)|((c&32)>>1)|(c&192));
      if(n==64||extended){
        int raw=b[start+(five?52:29)];
        if(!five||(raw>>4)<=2)power=Math.Min(100,(raw&15)*10);
      }
      return new InputFrame{XInput=true,Sony=true,Left=new Vec(Axis(b[start]),-Axis(b[start+1])),
        Right=new Vec(Axis(b[start+2]),-Axis(b[start+3])),LT=b[tr]/255.0,RT=b[tr+1]/255.0,Buttons=buttons};
    }
 }
}
