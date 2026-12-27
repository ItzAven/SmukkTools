using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Smukk.ControllerX
{
    // Requests an opaque, app-owned appearance using supported per-window DWM APIs.
    // No registry writes, theme changes for other apps, or interaction with Windhawk.
    internal static class WindowStyle
    {
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
        [StructLayout(LayoutKind.Sequential)] private struct FrameMargins {public int Left,Right,Top,Bottom;}
        [StructLayout(LayoutKind.Sequential)] private struct BlurBehind { public uint Flags;[MarshalAs(UnmanagedType.Bool)]public bool Enabled;public IntPtr Region;[MarshalAs(UnmanagedType.Bool)]public bool Transition; }
        [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd,ref FrameMargins margins);
        [DllImport("dwmapi.dll")] private static extern int DwmEnableBlurBehindWindow(IntPtr hwnd,ref BlurBehind blur);
        private static int ColorRef(Color c){return c.R|(c.G<<8)|(c.B<<16);}
        private static void Set(IntPtr handle,int attr,int value){DwmSetWindowAttribute(handle,attr,ref value,4);}
        public static void Apply(Form form,bool solid)
        {
            if(form.IsDisposed)return;
            form.Opacity=1;form.TransparencyKey=Color.Empty;form.BackColor=Theme.Bg;
            try
            {
                IntPtr hwnd=form.Handle;Set(hwnd,20,1); // immersive dark title bar
                Set(hwnd,38,solid?1:0); // keep system backdrop off in solid mode
                if(solid)
                {
                    FrameMargins margins=new FrameMargins();DwmExtendFrameIntoClientArea(hwnd,ref margins);
                    BlurBehind blur=new BlurBehind{Flags=1,Enabled=false};DwmEnableBlurBehindWindow(hwnd,ref blur);
                    Set(hwnd,34,ColorRef(Theme.Line));Set(hwnd,35,ColorRef(Theme.Bg));Set(hwnd,36,ColorRef(Theme.Text));
                }
                else
                {
                    Set(hwnd,34,-1);Set(hwnd,35,-1);Set(hwnd,36,-1);
                }
            }
            catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
            form.Invalidate(true);
        }
    }
}
