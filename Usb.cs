using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace EdgeBridge {
    // Shared, read-only access to the wired gamepad collection (not audio or Bluetooth).
    internal static class Usb {
        [StructLayout(LayoutKind.Sequential)]
        struct InterfaceData { public int Size; public Guid Type; public int Flags; public IntPtr Reserved; }
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid id);
        [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr data);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr data,[Out] ushort[] caps);
        [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern IntPtr SetupDiGetClassDevs(ref Guid id,string name, IntPtr parent, int flags);
        [DllImport("setupapi.dll",SetLastError=true)]
        static extern bool SetupDiEnumDeviceInterfaces(IntPtr list,IntPtr device,ref Guid id,int index,ref InterfaceData item);
        [DllImport("setupapi.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr list,ref InterfaceData item,IntPtr buf,int bytes,out int need,IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr list);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr sa,uint mode,uint flags,IntPtr template);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool CancelIoEx(SafeFileHandle file, IntPtr request);

        internal static FileStream Open() {
            Guid id;
            HidD_GetHidGuid(out id);
            IntPtr list=SetupDiGetClassDevs(ref id,null,IntPtr.Zero,18);
            if(list==new IntPtr(-1)) throw new Win32Exception();
            int error=0;
            try {
                var item = new InterfaceData {Size=Marshal.SizeOf(typeof(InterfaceData))};
                for(int n=0;SetupDiEnumDeviceInterfaces(list,IntPtr.Zero,ref id,n,ref item);n++){
                    int size;
                    SetupDiGetDeviceInterfaceDetail(list,ref item,IntPtr.Zero,0,out size,IntPtr.Zero);
                    if(size<8 || size>65536) continue;
                    string path;
                    IntPtr buf=Marshal.AllocHGlobal(size);
                    try {
                        Marshal.WriteInt32(buf,IntPtr.Size==8?8:6);
                        if(!SetupDiGetDeviceInterfaceDetail(list,ref item,buf,size,out size,IntPtr.Zero)) continue;
                        path=Marshal.PtrToStringUni(IntPtr.Add(buf,4));
                    } finally { Marshal.FreeHGlobal(buf); }
                    if(path.IndexOf(@"hid#vid_054c&pid_0df2&mi_03",StringComparison.OrdinalIgnoreCase)<0) continue;
                    var handle=CreateFile(path,0x80000000,3,IntPtr.Zero,3,0x40000000,IntPtr.Zero);
                    if(handle.IsInvalid){error=Marshal.GetLastWin32Error();handle.Dispose();continue;}
                    bool opened=false;
                    try {
                        IntPtr pp;
                        if(!HidD_GetPreparsedData(handle,out pp)) continue;
                        var caps=new ushort[32];
                        try { if(HidP_GetCaps(pp,caps)!=0x110000) continue; }
                        finally {HidD_FreePreparsedData(pp);}
                        if(caps[0]!=5 || caps[1]!=1 || caps[2]!=64) continue;
                        var stream = new FileStream(handle,FileAccess.Read,64,true);
                        opened=true;
                        return stream;
                    } finally { if(!opened) handle.Dispose(); }
                }
                if(error!=0) throw new Win32Exception(error);
                return null;
            } finally { SetupDiDestroyDeviceInfoList(list); }
        }
        internal static void Read(FileStream device, Func<byte[],bool> receive) {
            var packet=new byte[64];
            var handle=device.SafeFileHandle;
            while(true){
                var read=device.BeginRead(packet,0,packet.Length,null,null);
                if(!read.IsCompleted && !read.AsyncWaitHandle.WaitOne(500)){
                    CancelIoEx(handle,IntPtr.Zero);
                    try {device.EndRead(read);} catch(IOException){}
                    throw new IOException("USB input timed out.");
                }
                // FileStream.EndRead owns the async wait handle on .NET Framework.
                if(device.EndRead(read)!=64 || packet[0]!=1) throw new IOException("Unexpected USB report.");
                if(!receive(packet)) return;
            }
        }
    }
}
