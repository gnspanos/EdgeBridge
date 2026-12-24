using System;
namespace EdgeBridge {
    internal struct Pad {
        public short LX,LY,RX,RY;
        public byte LT,RT;
        public ushort Buttons;
        static readonly ushort[] Hat={1,9,8,10,2,6,4,5,0,0,0,0,0,0,0,0};
        static short Axis(byte raw, bool invert){
            int d=raw-128;
            if(Math.Abs(d)<=4) return 0;
            double unit=(d>0?(d-4)/123.0:(d+4)/124.0)*(invert?-1:1);
            return (short)Math.Round(unit*(unit<0?32768:32767));
        }
        internal static Pad Decode(byte[] b){
            if(b==null || b.Length!=64 || b[0]!=1) throw new ArgumentException("Expected a wired Edge report.");
            int f=b[8],s=b[9],mask=Hat[f&15];
            if((f&32)!=0) mask|=0x1000; // cross
            if((f&64)!=0) mask|=0x2000; // circle
            if((f&16)!=0) mask|=0x4000; // square
            if((f&128)!=0) mask|=0x8000; // triangle
            mask|=(s&3)<<8; // shoulders
            if((s&16)!=0) mask|=32; // Create / Back
            if((s&32)!=0) mask|=16; // Options / Start
            mask|=s&192; // stick clicks
            if((b[10]&1)!=0) mask|=1024; // PS / Guide
            return new Pad {LX=Axis(b[1],false),LY=Axis(b[2],true),RX=Axis(b[3],false),RY=Axis(b[4],true),
                LT=b[5],RT=b[6],Buttons=(ushort)mask};
        }
        internal bool Same(Pad p) => LX==p.LX && LY==p.LY && RX==p.RX && RY==p.RY && LT==p.LT && RT==p.RT && Buttons==p.Buttons;
    }
}
