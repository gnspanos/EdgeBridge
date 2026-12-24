using System;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
namespace EdgeBridge {
    static class Test {
        static void Check(bool condition,string message) {if(!condition) throw new Exception(message);}
        public static int Main(string[] args){
            var session=new GameSession();
            var t=DateTime.UtcNow;
            Check(!session.Update(false,t)&&!session.Active,"idle");
            Check(session.Update(true,t)&&session.Active,"game starts");
            Check(!session.Update(true,t.AddSeconds(2)),"duplicate launch");
            session.Update(false,t.AddSeconds(4));
            Check(!session.Update(true,t.AddSeconds(8))&&session.Active,"client handoff");
            session.Update(false,t.AddSeconds(10));
            session.Update(false,t.AddSeconds(23));
            Check(!session.Active&&session.Update(true,t.AddSeconds(24)),"exit and relaunch");
            Console.WriteLine("PASS: one start per game, handoff grace, exit and relaunch.");
            var b=new byte[64]; b[0]=1;b[1]=b[2]=b[3]=b[4]=128;b[8]=8;
            Check(Pad.Decode(b).Same(default(Pad)),"neutral");
            int[] hats={1,9,8,10,2,6,4,5,0};
            for(byte i=0;i<=8;i++){b[8]=i;Check(Pad.Decode(b).Buttons==hats[i],"hat "+i);}
            int[] masks={16384,4096,8192,32768,256,512,0,0,32,16,64,128,1024};
            for(int i=0;i<masks.Length;i++){
                byte[] sample=(byte[])b.Clone();
                sample[8+(i+4)/8]|=(byte)(1<<((i+4)%8));
                Check(Pad.Decode(sample).Buttons==masks[i],"button "+i);
            }
            b[1]=b[2]=0;b[3]=b[4]=255;b[5]=63;b[6]=255;b[8]=0x3f;b[9]=0xc3;
            var p=Pad.Decode(b);
            Check(p.LX==-32768&&p.LY==32767&&p.RX==32767&&p.RY==-32768&&p.LT==63&&p.RT==255&&p.Buttons==0x53c0,"combined");
            Console.WriteLine("PASS: neutral, all D-pad directions, face buttons, bumpers, menu, sticks, Guide, analog triggers and simultaneous presses.");
            if(args.Length==0) return 0;
            using(var stream=Usb.Open()){
                if(stream==null){Console.WriteLine("No visible USB Edge gamepad collection.");return 2;}
                int count=0, changes=0; ushort buttons=0; Pad prev=default(Pad);
                int seconds=int.Parse(args[0]);
                var clock=Stopwatch.StartNew();
                var limits=new int[]{32767,-32768,32767,-32768,32767,-32768,32767,-32768,0,0};
                Usb.Read(stream, data=>{
                    Pad current=Pad.Decode(data);
                    if(count>0&&!prev.Same(current))changes++;
                    int[] axes={current.LX,current.LY,current.RX,current.RY};
                    for(int i=0;i<4;i++){limits[i*2]=Math.Min(axes[i],limits[i*2]);limits[i*2+1]=Math.Max(axes[i],limits[i*2+1]);}
                    limits[8]=Math.Max(current.LT,limits[8]);limits[9]=Math.Max(current.RT,limits[9]);
                    prev=current;buttons|=current.Buttons;count++;
                    return clock.Elapsed.TotalSeconds<seconds;
                });
                Console.WriteLine("USB Edge PID 0DF2: {0} valid reports in {1} ms, {2} changes, buttons 0x{3:X4}",count,clock.ElapsedMilliseconds,changes,buttons);
                Console.WriteLine("LX LY RX RY ranges, LT RT peaks: "+string.Join(", ",limits));
                return count>=20?0:3;
            }
        }
    }
}
