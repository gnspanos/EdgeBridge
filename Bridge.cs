using System;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.ComponentModel;

namespace EdgeBridge {
    internal struct Snapshot {
        public Pad Pad;
        public bool Connected, Output;
        public int Rate;
        public long Count;
        public string Message;
    }
    internal sealed class Bridge : IDisposable {
        readonly object gate=new object();
        readonly ManualResetEvent quit=new ManualResetEvent(false);
        readonly Thread worker;
        volatile bool requested;
        volatile bool stopping;
        IOutput sink;
        Snapshot state;
        Pad last;
        string error;
        public Snapshot Read(){lock(gate) return state;}
        public bool Requested { get=>requested; set=>requested=value; }
        public Bridge(){
            worker=new Thread(Run){IsBackground=true,Name="Edge USB"};
            worker.Start();
        }
        void Release(){
            requested=false;
            if(sink!=null){sink.Dispose();sink=null;}
        }
        void Forward(Pad p) {
            try {
                if(!requested){if(sink!=null) Release();return;}
                if(sink==null) {
                    error=null;
                    if(!Driver.Installed) throw new InvalidOperationException("Driver missing");
                    sink=Driver.Connect();
                    last=default(Pad);
                }
                if(!p.Same(last)){sink.Send(p);last=p;}
            } catch(Exception ex){
                Release();
                error="Could not start or update Xbox output ("+ex.GetBaseException().GetType().Name+").";
            }
        }
        void Run(){
            while(!stopping){
                string message="Plug in your Edge with a USB data cable.";
                try {
                    using(var stream=Usb.Open()){
                        if(stream!=null){
                            var clock=Stopwatch.StartNew();
                            long count=0,previous=0;
                            int rate=0;
                            error=null;
                            Usb.Read(stream,bytes=>{
                                if(stopping) return false;
                                var p=Pad.Decode(bytes);
                                Forward(p);
                                count++;
                                if(clock.ElapsedMilliseconds>=1000) {
                                    rate=(int)Math.Round((count-previous)/clock.Elapsed.TotalSeconds);
                                    previous=count;
                                    clock.Restart();
                                }
                                lock(gate) state=new Snapshot{Pad=p,Count=count,Rate=rate,Connected=true,
                                    Output=sink!=null,Message=error};
                                return true;
                            });
                        }
                    }
                } catch(Win32Exception e){
                    message="USB access failed ("+e.NativeErrorCode+"). Check HidHide or close other controller apps.";
                } catch(IOException){
                    message="USB signal lost. Reconnecting…";
                } catch(Exception e){
                    message="USB read failed ("+e.GetType().Name+"). Retrying…";
                } finally {
                    Release();
                    lock(gate) state=new Snapshot{Message=message};
                }
                if(quit.WaitOne(850)) break;
            }
        }
        public void Dispose(){
            stopping=true;
            quit.Set();
            if(worker.Join(1800)) quit.Dispose();
        }
    }
}
