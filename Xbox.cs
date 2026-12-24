using System;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;

namespace EdgeBridge {
    internal interface IOutput : IDisposable { void Send(Pad p); }
    internal static class Driver {
        internal static bool Installed {
            get {
                try {
                    using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\ViGEmBus"))
                        return key!=null;
                } catch {return false;}
            }
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static IOutput Connect() => new Xbox();
    }
    internal sealed class Xbox : IOutput {
        ViGEmClient client;
        IXbox360Controller target;
        bool attached;
        public Xbox(){
            try {
                client=new ViGEmClient();
                target=client.CreateXbox360Controller();
                target.AutoSubmitReport=false;
                target.Connect();
                attached=true;
                Send(default(Pad));
            } catch {Dispose(); throw;}
        }
        public void Send(Pad p){
            target.SetButtonsFull(p.Buttons);
            target.LeftThumbX=p.LX; target.LeftThumbY=p.LY;
            target.RightThumbX=p.RX; target.RightThumbY=p.RY;
            target.LeftTrigger=p.LT; target.RightTrigger=p.RT;
            target.SubmitReport();
        }
        public void Dispose(){
            if(attached) {
                try {Send(default(Pad));} catch {}
                try {target.Disconnect();} catch {}
                attached=false;
            }
            if(client!=null) {try {client.Dispose();} catch {} client=null;}
        }
    }
}
