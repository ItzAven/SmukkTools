using System.Runtime.InteropServices;
using System.Drawing.Imaging;
using System.ComponentModel;

namespace SmukkSight;

// The reticle is an ordinary small, click-through layered window. All positions are physical pixels.
sealed class SightWindow : NativeWindow, IDisposable
{
    [StructLayout(LayoutKind.Sequential, Pack=1)]
    struct Blend { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr window,IntPtr dest,ref Point pos,ref Size size,IntPtr src,ref Point origin,uint key,ref Blend blend,uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window,int cmd);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr order,int x,int y,int w,int h,uint flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    byte[]? last;
    Size size;

    public void PaintFrame(byte[] data,int x,int y)
    {
        if(Handle==IntPtr.Zero)
        {
            // WS_POPUP, WS_EX_LAYERED | TRANSPARENT | TOOLWINDOW | NOACTIVATE | TOPMOST
            CreateHandle(new CreateParams {Style=unchecked((int)0x80000000),ExStyle=0x080800A8,Caption="Smukk Sight Overlay"});
        }
        if(!ReferenceEquals(last,data))
        {
            using var stream=new MemoryStream(data);
            using var picture=new Bitmap(stream);
            if (picture.Width>640 || picture.Height>640) throw new InvalidDataException();
            size=picture.Size;
            using var premultiplied=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(premultiplied)) g.DrawImageUnscaled(picture,0,0);
            var bmp=premultiplied.GetHbitmap(Color.FromArgb(0));
            var dc=CreateCompatibleDC(IntPtr.Zero);
            var old=SelectObject(dc,bmp);
            try
            {
                var pos=new Point(x-size.Width/2,y-size.Height/2);
                var src=Point.Empty;
                var blend=new Blend{Alpha=255,Format=1};
                if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref src,0,ref blend,2))
                    throw new Win32Exception();
                last=data;
            }
            finally {SelectObject(dc,old); DeleteObject(bmp); DeleteDC(dc);}
        }
        // SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW
        if(!SetWindowPos(Handle,new IntPtr(-1),x-size.Width/2,y-size.Height/2,0,0,0x51)) throw new Win32Exception();
    }
    public void Hide() {if (Handle!=IntPtr.Zero) ShowWindow(Handle,0);}
    public void Dispose() {if (Handle!=IntPtr.Zero) DestroyHandle();}
}
