using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;

[assembly: AssemblyTitle("EdgeBridge")]
[assembly: AssemblyDescription("USB DualSense Edge to Xbox 360")]
[assembly: AssemblyVersion("1.1.1.0")]
[assembly: AssemblyProduct("EdgeBridge")]
[assembly: AssemblyCopyright("Copyright 2026 gnspanos")]
namespace EdgeBridge {
    internal static class Program {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        static Assembly client;
        internal static Assembly Library(object sender, ResolveEventArgs args){
            if(new AssemblyName(args.Name).Name!="Nefarius.ViGEm.Client") return null;
            if(client!=null) return client;
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Client.dll"))
            using(var memory=new MemoryStream()){
                input.CopyTo(memory);
                return client=Assembly.Load(memory.ToArray());
            }
        }
        [STAThread] static void Main(string[] args){
            SetProcessDPIAware();
            AppDomain.CurrentDomain.AssemblyResolve+=Library;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string option=args.Length==1?args[0]:"";
            if(option=="--watch"){Watcher.Run();return;}
            bool auto=option=="--auto";
            bool first;
            using(var mutex=new Mutex(true,@"Local\EdgeBridge.USB.9D5982",out first)){
                if(!first){
                    if(auto){
                        EventWaitHandle existing;
                        if(EventWaitHandle.TryOpenExisting(Watcher.Request, out existing))
                            using(existing) existing.Set();
                    } else MessageBox.Show("EdgeBridge is already open. Check your taskbar.","EdgeBridge");
                    return;
                }
                using(var screen=new Dashboard(auto)) Application.Run(screen);
            }
        }
    }
}
