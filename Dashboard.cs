using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

namespace EdgeBridge {
    internal sealed class Dashboard : Form {
        static Color Hex(int rgb)=>Color.FromArgb(255,Color.FromArgb(rgb));
        static readonly Color bg=Hex(0x0e141e),panel=Hex(0x182230),tile=Hex(0x243345),
            label=Hex(0xadc1d6),white=Hex(0xf2f6fc),mint=Hex(0x59e0b7),sky=Hex(0x77baff),gold=Hex(0xffcb80);
        readonly Bridge bridge;
        readonly Timer refresh=new Timer(){Interval=32};
        readonly Button action=new Button();
        readonly float scale;
        Snapshot frame;
        bool installed;
        DateTime check;
        readonly Font regular=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel);
        readonly Font small=new Font("Segoe UI",12,FontStyle.Bold,GraphicsUnit.Pixel);
        readonly Font mid=new Font("Segoe UI",17,FontStyle.Bold,GraphicsUnit.Pixel);
        readonly Font title=new Font("Segoe UI",26,FontStyle.Bold,GraphicsUnit.Pixel);
        readonly StringFormat center=new StringFormat(){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
        readonly CheckBox watch=new CheckBox();
        readonly System.Threading.EventWaitHandle request=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,Watcher.Request);
        readonly GameSession game=new GameSession();
        readonly bool automatic;
        bool pending, attempted, gameManaged;
        DateTime poll;
        public Dashboard(bool auto){
            automatic=auto;
            if(auto){
                WindowState=FormWindowState.Minimized;
                game.Update(true,DateTime.UtcNow);
                pending=true;
            }
            AutoScaleMode=AutoScaleMode.None;
            Text="EdgeBridge";
            Icon=Icon.ExtractAssociatedIcon(typeof(Dashboard).Assembly.Location)??SystemIcons.Application;
            BackColor=bg;
            DoubleBuffered=true;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            StartPosition=FormStartPosition.CenterScreen;
            MaximizeBox=false;
            using(var g=CreateGraphics())scale=Math.Min(g.DpiX/96f,Math.Min((Screen.FromControl(this).WorkingArea.Height-70)/536f,(Screen.FromControl(this).WorkingArea.Width-20)/736f));
            ClientSize=new Size(S(736),S(536));
            watch.SetBounds(S(26),S(490),S(690),S(32));
            watch.Font=new Font("Segoe UI",S(14),FontStyle.Regular,GraphicsUnit.Pixel);
            watch.ForeColor=white;
            watch.Text="Start Xbox output with Silver Palace  ·  Run watcher at Windows sign-in";
            watch.Checked=Watcher.Enabled;
            watch.Click+=(s,e)=>{
                try { Watcher.SetEnabled(watch.Checked); }
                catch(Exception ex){watch.Checked=Watcher.Enabled;MessageBox.Show(this,ex.Message,"EdgeBridge");}
            };
            Controls.Add(watch);
            action.SetBounds(S(544),S(420),S(152),S(40));
            action.Font=new Font("Segoe UI",S(14),FontStyle.Bold,GraphicsUnit.Pixel);
            action.FlatStyle=FlatStyle.Flat; action.FlatAppearance.BorderSize=0;
            action.Cursor=Cursors.Hand;
            action.ForeColor=bg;
            action.AccessibleName="Start or stop Xbox output";
            Controls.Add(action);
            bridge=new Bridge();
            action.Click+=(s,e)=>{
                pending=false;
                gameManaged=false;
                if(bridge.Requested || frame.Output) bridge.Requested=false;
                else if(installed&&frame.Connected) bridge.Requested=true;
                else MessageBox.Show(this,installed?"Connect the controller with a USB data cable. If HidHide is enabled, make sure EdgeBridge can see the controller.":
                "USB preview works on its own. Xbox output needs ViGEmBus. Run EdgeBridge Setup to install the driver.\n\nViGEmBus is retired. Setup uses the final official release and requires administrator approval for the driver.","Xbox output",MessageBoxButtons.OK,MessageBoxIcon.Information);
                UpdateState();};
            refresh.Tick+=(s,e)=>UpdateState();
            UpdateState();refresh.Start();
        }
        int S(int x)=>(int)Math.Round(x*scale);
        void UpdateState(){
            var now=DateTime.UtcNow;
            if(now>=check){installed=Driver.Installed;watch.Checked=Watcher.Enabled;check=now.AddSeconds(3);}
            if(request.WaitOne(0) && !bridge.Requested){
                game.Update(true,now);
                pending=true;
                attempted=false;
            }
            if((automatic||pending) && now>=poll){
                poll=now.AddSeconds(1.5);
                game.Update(Watcher.InGame(),now);
                if(!game.Active){
                    if(automatic){BeginInvoke(new Action(Close));return;}
                    if(gameManaged)bridge.Requested=false;
                    pending=false;gameManaged=false;
                }
            }
            var next=bridge.Read();
            if(pending){
                if(!next.Connected)attempted=false;
                else if(installed&&!attempted&&!bridge.Requested){
                    attempted=true;gameManaged=true;bridge.Requested=true;
                } else if(automatic && (!installed||attempted&&!bridge.Requested&&next.Message!=null)){
                    WindowState=FormWindowState.Normal;
                    pending=false;
                }
            }
            bool changed=next.Connected!=frame.Connected||next.Rate!=frame.Rate||next.Output!=frame.Output||!next.Pad.Same(frame.Pad)||next.Message!=frame.Message;
            frame=next;
            bool on=frame.Output||bridge.Requested;
            string caption=on?"Stop output":installed&&frame.Connected?"Start Xbox":"Setup details";
            if(caption!=action.Text){action.Text=caption;action.BackColor=on?gold:installed&&frame.Connected?mint:sky;changed=true;}
            if(changed&&WindowState!=FormWindowState.Minimized) Invalidate();
        }
        protected override void Dispose(bool disposing){
            if(disposing && !IsDisposed){
                refresh.Dispose();bridge?.Dispose();request.Dispose();watch.Font.Dispose();
                title.Dispose();regular.Dispose();small.Dispose();mid.Dispose();center.Dispose();action.Font.Dispose();
            }
            base.Dispose(disposing);
        }
        static void Box(Graphics g,Color c,float x,float y,float w,float h,int r=10){
            if(w<=0||h<=0)return;
            float d=Math.Min(r*2,Math.Min(w,h));
            using(var path=new GraphicsPath())
            using(var brush=new SolidBrush(c)){
                path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
                path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);
                path.CloseFigure();g.FillPath(brush,path);
            }
        }
        void TextAt(Graphics g,string text,Font font,Color color,int x,int y,int width=0,int height=0){
            using(var brush=new SolidBrush(color)){
                if(width==0)g.DrawString(text,font,brush,x,y);
                else g.DrawString(text,font,brush,new RectangleF(x,y,width,height),center);
            }
        }
        void Stick(Graphics g,int cx,int cy,short x,short y,string name){
            using(var pen=new Pen(Hex(0x40536b),1.5f)){
                g.DrawEllipse(pen,cx-51,cy-51,102,102);
                g.DrawLine(pen,cx-51,cy,cx+51,cy);g.DrawLine(pen,cx,cy-51,cx,cy+51);
            }
            float dx=x/32768f,dy=y/32768f;
            float radius=43f/(float)Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
            using(var brush=new SolidBrush(frame.Connected?mint:label)) g.FillEllipse(brush,cx+dx*radius-7,cy-dy*radius-7,14,14);
            TextAt(g,name,small,label,cx-60,cy+56,120,22);
        }
        void Trigger(Graphics g,string tag,byte value,int y){
            TextAt(g,tag,small,white,40,y-5);
            Box(g,tile,70,y,196,9);
            Box(g,sky,70,y,196*value/255f,9);
            TextAt(g,Math.Round(value*100/255.0)+"%",small,label,270,y-7,48,22);
        }

        static readonly string[] keys={"A","B","X","Y","↑","↓","←","→","LB","RB","LS","RS","Back","Start","Guide"};
        static readonly int[] flags={4096,8192,16384,32768,1,2,4,8,256,512,64,128,32,16,1024};
        protected override void OnPaint(PaintEventArgs args){
            var g=args.Graphics;
            g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            var p=frame.Pad;
            g.DrawIcon(Icon,new Rectangle(22,22,34,34));
            TextAt(g,"EdgeBridge",title,white,64,19);
            TextAt(g,"DualSense Edge   /   USB",regular,label,226,29);
            string status=frame.Connected?"USB LIVE"+(frame.Rate>0?"   ·   "+frame.Rate+" Hz":""):"WAITING FOR USB";
            Box(g,tile,533,22,179,34,17);
            TextAt(g,status,small,frame.Connected?mint:gold,533,22,179,34);
            Box(g,panel,24,78,306,302);
            TextAt(g,"Analog input",mid,white,40,93);
            Stick(g,109,185,p.LX,p.LY,"LEFT STICK");
            Stick(g,245,185,p.RX,p.RY,"RIGHT STICK");
            Trigger(g,"LT",p.LT,298);Trigger(g,"RT",p.RT,338);
            Box(g,panel,346,78,366,302);
            TextAt(g,"Xbox button preview",mid,white,362,93);
            for(int i=0;i<keys.Length;i++){
                bool on=(p.Buttons&flags[i])!=0;
                int x=364+(i%4)*84,y=135+(i/4)*52;
                int width=i==14?160:76;
                Box(g,on?mint:tile,x,y,width,44,7);
                TextAt(g,keys[i],mid,on?bg:white,x,y,width,44);
            }
            TextAt(g,"Cross → A     Circle → B     Square → X     Triangle → Y",small,label,350,339,358,27);
            Box(g,panel,24,396,688,84);
            string mode=frame.Output?"Xbox 360 output active":bridge.Requested?"Starting Xbox output…":frame.Connected?"USB preview only":"Waiting for controller";
            TextAt(g,mode,mid,frame.Output?mint:white,40,410);
            string detail=frame.Message??(frame.Output?"Keep EdgeBridge open while you play.":installed?"Select Start Xbox to connect a virtual controller.":"Xbox output is off. ViGEmBus is not installed.");
            TextAt(g,detail,regular,label,40,440);
        }
    }
}
