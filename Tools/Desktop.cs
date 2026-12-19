using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;
using Input=System.Windows.Forms.Keys;

namespace Sunspire
{
    // Portable Windows host for testing without an active Unity Editor.
    sealed class Desktop : Form
    {
        readonly ArenaView view=new ArenaView(LoadArt);
        readonly Duel duel=new Duel();
        readonly Bitmap frame=new Bitmap(Canvas.W,Canvas.H,PixelFormat.Format32bppArgb);
        readonly Timer loop=new Timer();
        readonly Stopwatch clock=new Stopwatch();
        Keys a,b, tapsA,tapsB;
        double last,acc;
        bool full;
        Rectangle normal;
        static Art LoadArt(string name)
        {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using(var bmp=new Bitmap(stream))
            {
                int[] data=new int[bmp.Width*bmp.Height];
                var bits=bmp.LockBits(new Rectangle(0,0,bmp.Width,bmp.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                Marshal.Copy(bits.Scan0,data,0,data.Length);
                bmp.UnlockBits(bits);
                return new Art(bmp.Width,bmp.Height,data);
            }
        }
        Desktop()
        {
            Text="SD wizard  |  Sunspire Arena";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition=FormStartPosition.CenterScreen;
            DoubleBuffered=true;
            MinimumSize=new Size(640,390);
            Rectangle work=Screen.PrimaryScreen.WorkingArea;
            int units=Math.Min(96,Math.Min((work.Width-32)/16,(work.Height-70)/9));
            ClientSize=new Size(16*units,9*units);
            loop.Interval=8;
            loop.Tick+=(s,e)=>Advance();
            Deactivate+=(s,e)=>{a=b=tapsA=tapsB=Keys.None; duel.Pause();};
            Shown+=(s,e)=>{clock.Start(); loop.Start();};
        }
        void Advance()
        {
            double now=clock.Elapsed.TotalSeconds;
            acc+=Math.Min(.1,now-last); last=now;
            if(acc<1.0/60) return;
            while(acc>=1.0/60)
            {
                duel.Step(a|tapsA,b|tapsB);
                tapsA=tapsB=Keys.None;
                acc-=1.0/60;
            }
            if(duel.quit) Close();
            else Invalidate();
        }
        protected override bool IsInputKey(Input key) { return true; }
        protected override void OnKeyDown(KeyEventArgs e) { HandleKey(e.KeyCode,true); }
        protected override void OnKeyUp(KeyEventArgs e) { HandleKey(e.KeyCode,false); }
        void HandleKey(Input k,bool down)
        {
            if(k==Input.F11 && !down)
            {
                if(!full) { normal=Bounds; WindowState=FormWindowState.Normal; FormBorderStyle=FormBorderStyle.None; Bounds=Screen.FromControl(this).Bounds; }
                else { FormBorderStyle=FormBorderStyle.Sizable; Bounds=normal; }
                full=!full;
            }
            Keys p=Keys.None,q=Keys.None;
            switch(k)
            {
                case Input.W:p=Keys.Up;break; case Input.S:p=Keys.Down;break;
                case Input.A:p=Keys.Left;break; case Input.D:p=Keys.Right;break;
                case Input.F:p=Keys.Bolt;break; case Input.G:p=Keys.Strike;break; case Input.H:p=Keys.Ward;break;
                case Input.Up:q=Keys.Up;break; case Input.Down:q=Keys.Down;break;
                case Input.Left:q=Keys.Left;break; case Input.Right:q=Keys.Right;break;
                case Input.J:case Input.NumPad1:q=Keys.Bolt;break;
                case Input.K:case Input.NumPad2:q=Keys.Strike;break;
                case Input.L:case Input.NumPad3:q=Keys.Ward;break;
                case Input.Enter:p=Keys.Enter;break; case Input.Escape:p=Keys.Back;break;
                case Input.M:p=Keys.Menu;break; case Input.D1:p=Keys.One;break; case Input.D2:p=Keys.Two;break;
            }
            if(down) { tapsA|=p; tapsB|=q; a|=p;b|=q; }
            else { a&=~p; b&=~q; }
        }
        void Render()
        {
            view.Draw(duel);
            var bits=frame.LockBits(new Rectangle(0,0,Canvas.W,Canvas.H),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(view.pixels,0,bits.Scan0,view.pixels.Length);
            frame.UnlockBits(bits);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Render();
            var g=e.Graphics;
            g.Clear(Color.FromArgb(12,11,28));
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            int w=Math.Min(ClientSize.Width,ClientSize.Height*16/9),h=w*9/16;
            g.DrawImage(frame,new Rectangle((ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h));
        }
        void SaveFrame(string name)
        {
            Render();
            frame.Save("Logs/"+name+".png",ImageFormat.Png);
        }
        void Check()
        {
            SaveFrame("Menu");
            using(var capture=new Bitmap(ClientSize.Width,ClientSize.Height))
            {
                CreateControl();
                DrawToBitmap(capture,ClientRectangle);
                capture.Save("Logs/Window.png",ImageFormat.Png);
            }
            HandleKey(Input.Enter,true); duel.Step(a,b); HandleKey(Input.Enter,false);
            if(duel.mode!=ScreenMode.Countdown || duel.solo) throw new Exception("Local menu");
            SaveFrame("Ready");
            for(int i=0;i<135;i++) duel.Step(a,b);
            HandleKey(Input.D,true); HandleKey(Input.Left,true);
            for(int i=0;i<39;i++) duel.Step(a,b);
            if(duel.players[0].pos.x<250 || duel.players[1].pos.x>518) throw new Exception("Movement");
            HandleKey(Input.D,false); HandleKey(Input.Left,false);
            HandleKey(Input.F,true); HandleKey(Input.J,true);
            for(int i=0;i<41;i++) duel.Step(a,b);
            if(duel.players[0].life!=86 || duel.players[1].life!=86) throw new Exception("Duel");
            SaveFrame("Impact");
            HandleKey(Input.K,true); HandleKey(Input.L,true);
            for(int i=0;i<11;i++) duel.Step(a,b);
            SaveFrame("Duel");
            duel.Pause();
            SaveFrame("Pause");
            duel.Start(false);
            for(int i=0;i<1450;i++) duel.Step(Keys.Strike|Keys.Bolt, Keys.None);
            SaveFrame("Result");
            Rules.Check();
        }
        [STAThread] static int Main(string[] args)
        {
            bool test=args.Length==1 && args[0]=="--check";
            try
            {
                Application.EnableVisualStyles();
                using(Desktop host=new Desktop())
                {
                    if(test) host.Check();
                    else Application.Run(host);
                }
                return 0;
            }
            catch(Exception e)
            {
                if(!test) MessageBox.Show(e.Message);
                else System.IO.File.WriteAllText("Logs/Failure.txt",e.ToString());
                return 1;
            }
        }
    }
}
