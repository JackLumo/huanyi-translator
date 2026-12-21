using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HuanYi {
    // The clipboard owns each HGLOBAL after a successful SetClipboardData.
    // No reads of previously copied material are needed.
    internal sealed class ImageClipboard : IDisposable {
        const uint Dib=8,Movable=2;
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterClipboardFormat(string format);
        [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] static extern bool CloseClipboard();
        [DllImport("user32.dll")] static extern bool EmptyClipboard();
        [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint format,IntPtr data);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags,UIntPtr bytes);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr memory);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr memory);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr memory);

        [DllImport("user32.dll")] static extern IntPtr GetClipboardOwner();
        [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint format);
        readonly HwndSource host;
        readonly uint exclude=RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
        readonly uint png=RegisterClipboardFormat("PNG");
        readonly DeferredImage pending;
        internal ImageClipboard() {
            host=new HwndSource(new HwndSourceParameters("HuanYi.ImageCopy"){
                ParentWindow=new IntPtr(-3),WindowStyle=0,Width=0,Height=0
            });
            pending=new DeferredImage(Supply,delegate{Flush(host.Handle);});
            host.AddHook(Message);
        }
        static IntPtr Allocate(byte[] bytes) {
            var memory=GlobalAlloc(Movable,(UIntPtr)bytes.Length);
            if(memory==IntPtr.Zero)throw new OutOfMemoryException();
            IntPtr ptr=GlobalLock(memory);
            if(ptr==IntPtr.Zero){GlobalFree(memory);throw new OutOfMemoryException();}
            try {
                try{Marshal.Copy(bytes,0,ptr,bytes.Length);}
                finally{GlobalUnlock(memory);}
                return memory;
            }catch{GlobalFree(memory);throw;}
        }
        internal static byte[] EncodeDib(BitmapSource image) {
            int w=image.PixelWidth,h=image.PixelHeight;
            int stride=checked((w*3+3)&~3);
            int n=checked(stride*h);
            var bytes=new byte[checked(n+40)];
            using(var writer=new BinaryWriter(new MemoryStream(bytes))){
                writer.Write(40);writer.Write(w);writer.Write(h);
                writer.Write((ushort)1);writer.Write((ushort)24);
                writer.Write(0);writer.Write(n);
            }
            var rgb=new FormatConvertedBitmap(image,PixelFormats.Bgr24,null,0);
            rgb.CopyPixels(bytes,stride,40);
            var row=new byte[stride];
            for(int y=0;y<h/2;y++){
                int top=40+y*stride,bottom=40+(h-1-y)*stride;
                Buffer.BlockCopy(bytes,top,row,0,stride);
                Buffer.BlockCopy(bytes,bottom,bytes,top,stride);
                Buffer.BlockCopy(row,0,bytes,bottom,stride);
            }
            return bytes;
        }
        static bool Supply(uint format,byte[] bytes) {
            IntPtr handle=Allocate(bytes);
            if(SetClipboardData(format,handle)!=IntPtr.Zero)return true;
            GlobalFree(handle);return false;
        }
        // Advertise a fixed revision immediately. Its owner is independent of
        // the editor, so closing the editor does not invalidate the clipboard.
        internal bool Put(MarkupDocument snapshot) {
            if(exclude==0 || !OpenClipboard(host.Handle))return false;
            try {
                if(!EmptyClipboard())return false;
                pending.Clear();
                if(!Supply(exclude,new byte[4]))return false;
                if(png!=0)SetClipboardData(png,IntPtr.Zero);
                SetClipboardData(Dib,IntPtr.Zero);
                bool offerPng=png!=0 && IsClipboardFormatAvailable(png);
                bool offerDib=IsClipboardFormatAvailable(Dib);
                if(!offerPng && !offerDib)return false;
                pending.Set(snapshot,offerDib?Dib:0,offerPng?png:0);
                return true;
            }finally{CloseClipboard();}
        }
        IntPtr Message(IntPtr hwnd,int message,IntPtr arg,IntPtr data,ref bool handled) {
            if(message==0x305 && GetClipboardOwner()==hwnd) {
                // WM_RENDERFORMAT arrives with the clipboard already open.
                handled=pending.Render(unchecked((uint)arg.ToInt64()));
            }else if(message==0x306) {
                Flush(hwnd);
            }else if(message==0x307) {
                pending.Clear();
            }
            return IntPtr.Zero;
        }
        void Flush(IntPtr hwnd) {
            if(!pending.Active || GetClipboardOwner()!=hwnd || !OpenClipboard(hwnd))return;
            try{if(GetClipboardOwner()==hwnd)pending.Flush();}
            finally{CloseClipboard();}
        }
        public void Dispose() {
            Flush(host.Handle);
            host.Dispose();pending.Clear();
        }
        internal static byte[] EncodePng(BitmapSource image) {
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using(var stream=new MemoryStream()) {encoder.Save(stream);return stream.ToArray();}
        }
    }
}
