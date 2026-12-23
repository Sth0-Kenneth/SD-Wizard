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
        readonly NetworkMatch network;
        readonly Bitmap frame=new Bitmap(Canvas.W,Canvas.H,PixelFormat.Format32bppArgb);
        readonly Timer loop=new Timer();
        readonly Stopwatch clock=new Stopwatch();
        Keys held,taps;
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
        void LoadControls()
        {
            string folder=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Sunspire");
            string file=System.IO.Path.Combine(folder,"MovementKeys.txt");
            try {
                if(System.IO.File.Exists(file)) {
                    duel.LoadControls(System.IO.File.ReadAllText(file));
                }
            } catch(System.IO.IOException) {} catch(UnauthorizedAccessException) {}
            duel.saveControls=delegate(string map) {
                try {
                    System.IO.Directory.CreateDirectory(folder);
                    System.IO.File.WriteAllText(file,map);
                } catch(System.IO.IOException) {} catch(UnauthorizedAccessException) {}
            };
        }
        Desktop()
        {
            network=new NetworkMatch(duel);
            FormClosed+=(s,e)=>network.Dispose();
            Text="SD wizard  |  The Shattered Courtyard";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition=FormStartPosition.CenterScreen;
            DoubleBuffered=true;
            MinimumSize=new Size(640,390);
            Rectangle work=Screen.PrimaryScreen.WorkingArea;
            int units=Math.Min(96,Math.Min((work.Width-32)/16,(work.Height-70)/9));
            ClientSize=new Size(16*units,9*units);
            loop.Interval=8;
            loop.Tick+=(s,e)=>Advance();
            Deactivate+=(s,e)=>{held=taps=Keys.None; casting=false; pointer=new Pointer(); if(!network.Active) duel.Pause();};
            Shown+=(s,e)=>{clock.Start(); loop.Start();};
        }
        Pointer pointer;
        bool casting,inside;
        V mouseCanvas;
        void Aim(MouseEventArgs e)
        {
            int w=Math.Min(ClientSize.Width,ClientSize.Height*16/9), h=w*9/16;
            if(w<=0 || h<=0) return;
            pointer.aim=new V((e.X-(ClientSize.Width-w)/2)*768f/w,(e.Y-(ClientSize.Height-h)/2)*432f/h);
            mouseCanvas=pointer.aim;
            if(duel.HasMenu) {
                inside=pointer.aim.x>=0 && pointer.aim.x<768 && pointer.aim.y>=0 && pointer.aim.y<432;
                return;
            }
            inside=pointer.aim.x>=0 && pointer.aim.x<768 && pointer.aim.y>=44 && pointer.aim.y<387;
            pointer.aim=new V(Math.Max(1,Math.Min(767,pointer.aim.x)),Math.Max(44,Math.Min(386,pointer.aim.y)));
            duel.cursor=inside?pointer.aim:new V();
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            Aim(e);
            if(inside && duel.HasMenu) duel.MenuPointer(pointer.aim.x,pointer.aim.y,false);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            Aim(e);
            if(e.Button==MouseButtons.Left && !duel.HasMenu && duel.SpellClick(mouseCanvas.x,mouseCanvas.y,ref pointer,ref taps)) return;
            if(!inside) return;
            if(duel.HasMenu) {
                if(e.Button==MouseButtons.Left) {
                    Keys action=duel.MenuPointer(pointer.aim.x,pointer.aim.y,true);
                    if(duel.lobby && action==Keys.Enter) network.Connect();
                    else taps|=action;
                }
                return;
            }
            if(e.Button==MouseButtons.Right) pointer.destination=pointer.aim;
            if(e.Button==MouseButtons.Left) casting=pointer.down=true;
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            Aim(e);
            if(e.Button==MouseButtons.Left) casting=false;
        }
        void Advance()
        {
            double now=clock.Elapsed.TotalSeconds;
            acc+=Math.Min(.1,now-last); last=now;
            if(acc<1.0/60) return;
            while(acc>=1.0/60)
            {
                if(network.Active) {
                    network.Update(held|taps,pointer);
                    acc=1.0/60;
                } else duel.Step(held|taps,pointer);
                pointer.ClearEdges(); pointer.down=casting;
                taps=Keys.None;
                acc-=1.0/60;
            }
            if(duel.quit) Close();
            else Invalidate();
        }
        protected override bool IsInputKey(Input key) { return true; }
        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if(duel.lobby && !duel.connecting) network.Type(e.KeyChar.ToString(),false);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if(duel.lobby && e.KeyCode!=Input.Escape) {
                if(!duel.connecting) {
                    if(e.KeyCode==Input.Tab || e.KeyCode==Input.Down || e.KeyCode==Input.Up) network.CycleField(e.KeyCode==Input.Up);
                    if(e.KeyCode==Input.Delete || (e.Control && e.KeyCode==Input.A)) network.Type("",true);
                    if(e.Control && e.KeyCode==Input.V && Clipboard.ContainsText()) network.Type(Clipboard.GetText(),true);
                    if(e.KeyCode==Input.Enter) network.Connect();
                }
                return;
            }
            if(duel.binding>=0 && e.KeyCode!=Input.Escape) {
                if((e.KeyCode>=Input.A && e.KeyCode<=Input.Z) || (e.KeyCode>=Input.D0 && e.KeyCode<=Input.D9)) duel.Bind((char)e.KeyCode);
                return;
            }
            HandleKey(e.KeyCode,true);
        }
        protected override void OnKeyUp(KeyEventArgs e) { HandleKey(e.KeyCode,false); }
        void HandleKey(Input k,bool down)
        {
            if(k==Input.F11 && !down)
            {
                if(!full) { normal=Bounds; WindowState=FormWindowState.Normal; FormBorderStyle=FormBorderStyle.None; Bounds=Screen.FromControl(this).Bounds; }
                else { FormBorderStyle=FormBorderStyle.Sizable; Bounds=normal; }
                full=!full;
            }
            int slot=duel.Slot((char)k);
            if(slot!=0) {
                if(down && !duel.HasMenu) pointer.chargeKey=pointer.slot=slot;
                else if(pointer.chargeKey==slot) pointer.chargeKey=0;
            }
            Keys p=duel.Direction((char)k);
            if(duel.HasMenu && k>=Input.D0 && k<=Input.D9) p=Keys.None;
            switch(k)
            {
                case Input.Up:p=Keys.Up;break; case Input.Down:p=Keys.Down;break;
                case Input.Left:p=Keys.Left;break; case Input.Right:p=Keys.Right;break;
                case Input.Enter:p=Keys.Enter;break; case Input.Escape:p=Keys.Back;break;
                case Input.M:p=Keys.Menu;break; case Input.D1:p|=Keys.One;break; case Input.D2:p|=Keys.Two;break; case Input.D3:p|=Keys.Three;break;
            }
            if(down) { taps|=p; held|=p; }
            else { held&=~p; }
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
        void CheckGate()
        {
            duel.networkAvailable=true;
            duel.mode=ScreenMode.Title;
            duel.choice=duel.CampaignChoice;
            SaveFrame("GateTitle");
            duel.japanese=true;
            duel.Step(0);
            duel.Step(Keys.Enter);
            SaveFrame("GateMenu");
            duel.Step(0);
            duel.Step(Keys.Right);
            duel.Step(Keys.Enter);
            SaveFrame("GatePick");
            duel.japanese=false;
            SaveFrame("SpellSelect");
            duel.japanese=true;
            duel.Step(0);
            duel.Step(Keys.Enter);
            SaveFrame("GateIntro");
            duel.Step(0);
            duel.Step(Keys.Enter);
            for(int i=0;i<125;i++) duel.Step(0);
            SaveFrame("GateSolo");
            duel.japanese=false;
            duel.BeginGate(new[]{0,3,5},new[]{3,2,1});
            duel.seat=0;
            var yes=new GateInput{confirm=true};
            var idle=new GateInput();
            duel.StepGate(yes,yes);
            for(int i=0;i<142;i++) duel.StepGate(idle,idle);
            duel.cursor=new V(510,219);
            SaveFrame("GateLAN");
            duel.players[0].life=0;
            duel.gate.down[0]=540;
            SaveFrame("GateRescue");
            duel.gate.enemies.Clear();
            duel.players[1].pos=new V(1730,640);
            duel.seat=1;
            duel.StepGate(idle,idle);
            SaveFrame("GateRest");
            duel.japanese=true;
            SaveFrame("ExchangeJA");
            duel.japanese=false;
            duel.chapter=2;
            duel.BeginGate(new[]{1,4,5},new[]{3,4,5});
            duel.StepGate(yes,yes);
            SaveFrame("Causeway");
            duel.players[0].pos=duel.players[1].pos=duel.gate.Exit;
            duel.StepGate(idle,idle);
            for(int t=0;t<620;t++) {
                foreach(var w in duel.players) w.shield=120;
                duel.StepGate(idle,idle);
                if(t==94) SaveFrame("Ignis");
                if(t==274) SaveFrame("Sweep");
                if(t==390) duel.gate.dragon.body.life=420;
                if(duel.gate.dragon.action==Attack.Meteors && duel.gate.dragon.timer==48) SaveFrame("Meteors");
            }
            duel.seat=-1;
            duel.networkAvailable=duel.ember=false;
            duel.LeaveGate();
        }
        void Check()
        {
            SaveFrame("Menu");
            HandleKey(Input.L,true);
            if((taps&Keys.Language)!=0) throw new Exception("Legacy language shortcut");
            HandleKey(Input.L,false);
            int width=Math.Min(ClientSize.Width,ClientSize.Height*16/9);
            int height=width*9/16;
            OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,(ClientSize.Width-width)/2+width*680/768,
                (ClientSize.Height-height)/2+height*25/432,0));
            duel.Step(taps);
            taps=Keys.None;
            if(!duel.japanese) throw new Exception("Title language click");
            SaveFrame("TitleJA");
            duel.Step(0);
            duel.Step(duel.MenuPointer(384,310,true));
            SaveFrame("SettingsJA");
            duel.japanese=false;
            duel.MenuPointer(426,318,false);
            SaveFrame("AudioSettings");
            duel.Step(Keys.Back);
            duel.choice=0;
            duel.Step(0);
            duel.japanese=false;
            using(var capture=new Bitmap(ClientSize.Width,ClientSize.Height))
            {
                CreateControl();
                DrawToBitmap(capture,ClientRectangle);
                capture.Save("Logs/Window.png",ImageFormat.Png);
            }
            HandleKey(Input.Enter,true); duel.Step(held); HandleKey(Input.Enter,false);
            if(duel.mode!=ScreenMode.Countdown || !duel.solo) throw new Exception("CPU menu");
            SaveFrame("Ready");
            duel.seat=1; duel.solo=false;
            SaveFrame("DuelGuest");
            for(int seat=0;seat<2;seat++) {
                duel.seat=seat;
                view.Draw(duel);
                var before=(int[])view.pixels.Clone();
                Wizard rival=duel.players[1-seat];
                rival.life=17; rival.cooldown[0]=20; duel.score[1-seat]=1;
                view.Draw(duel);
                for(int i=0;i<before.Length;i++)
                    if(before[i]!=view.pixels[i]) throw new Exception("Opponent HUD visible");
                rival.life=100; rival.cooldown[0]=0; duel.score[1-seat]=0;
            }
            duel.binding=5; duel.Bind('Q');
            HandleKey(Input.Q,true);
            if(pointer.slot!=2 || pointer.chargeKey!=2) throw new Exception("Spell key");
            HandleKey(Input.Q,false);
            if(pointer.chargeKey!=0) throw new Exception("Spell release");
            duel.controls=Duel.Defaults;
            pointer=new Pointer();
            duel.seat=-1; duel.solo=true;
            duel.Step(Keys.Back);
            SaveFrame("PauseControls");
            duel.japanese=true;
            SaveFrame("ControlsJA");
            duel.japanese=false;
            duel.Step(Keys.Enter);
            for(int i=0;i<135;i++) duel.Step(held);
            HandleKey(Input.Right,true);
            for(int i=0;i<39;i++) duel.Simulate(held,Keys.None);
            if(duel.players[0].pos.x<250) throw new Exception("Movement");
            HandleKey(Input.Right,false);
            duel.players[0].spells=new[]{0,1,2};
            duel.players[1].spells=new[]{3,4,5};
            for(int i=0;i<72;i++) duel.Simulate(Keys.None,Keys.None,new Pointer{aim=new V(508,232),chargeKey=1});
            duel.portals.Add(new V(168,140));
            duel.portals.Add(new V(597,315));
            duel.cursor=new V(489,214);
            duel.Simulate(Keys.None,Keys.Strike,new Pointer{aim=new V(508,232)});
            for(int i=0;i<15;i++) duel.Simulate(Keys.None,Keys.None);
            SaveFrame("Duel");
            duel.Pause();
            SaveFrame("Pause");
            Rules.Check();
            CheckGate();
            duel.StartPractice();
            for(int i=0;i<135;i++) duel.Simulate(0,0);
            duel.players[0].spells=new[]{0,1,2};
            duel.players[1].spells=new[]{3,4,5};
            duel.portals.Add(new V(170,139));
            duel.portals.Add(new V(579,313));
            duel.cursor=duel.players[1].pos;
            for(int i=0;i<220;i++)
            {
                var input=new Pointer{aim=duel.cursor,slot=i==150?2:0,
                    chargeKey=i>=39 && i<112?1:0,down=i>=150};
                if(i==0) input.destination=new V(489,232);
                duel.Simulate(0,i==165?Keys.Strike:0,input);
                if(i%4==0) SaveFrame("Motion"+(i/4).ToString("00"));
            }
            duel.StartPractice();
            for(int i=0;i<135;i++) duel.Simulate(0,0);
            duel.players[0].spells=new[]{1,2,0};
            duel.players[0].pos=new V(470,232);
            for(int i=0;i<96;i++)
            {
                V aim=new V(300,232+(float)Math.Sin(i*.08)*42);
                duel.Simulate(0,0,new Pointer{aim=aim,down=i>=6 && i<80});
                if(i%3==0) SaveFrame("Flame"+(i/3).ToString("00"));
            }
            duel.StartPractice();
            for(int i=0;i<135;i++) duel.Simulate(0,0);
            duel.players[0].spells=new[]{2,1,3};
            duel.players[0].pos=new V(300,232);
            using(var sheet=new Bitmap(4*200,3*96))
            using(var graphics=Graphics.FromImage(sheet)) {
                for(int i=0;i<48;i++) {
                    duel.Simulate(0,0,new Pointer{aim=new V(500,232),down=i<34});
                    if(i==21) SaveFrame("FrostSpray");
                    if(i%4!=0) continue;
                    Render();
                    int x=i/4%4*200,y=i/16*96;
                    graphics.DrawImage(frame,new Rectangle(x,y,200,96),255,184,200,96,GraphicsUnit.Pixel);
                    graphics.DrawString("T"+i,Font,Brushes.White,x,y);
                }
                sheet.Save("Logs/FrostFrames.png",ImageFormat.Png);
            }
        }
        [STAThread] static int Main(string[] args)
        {
            bool test=args.Length==1 && args[0]=="--check";
            try
            {
                Application.EnableVisualStyles();
                using(Desktop host=new Desktop())
                {
                    if(args.Length==1 && args[0]=="--gate-lan") Editor.GateCheck.Run();
                    else if(args.Length==1 && args[0]=="--check-audio") Rules.CheckOutput();
                    else if(test) host.Check();
                    else {
                        host.LoadControls();
                        using(var audio=new BattleAudio(host.duel)) Application.Run(host);
                    }
                }
                return 0;
            }
            catch(Exception e)
            {
                if(args.Length==0) MessageBox.Show(e.Message);
                else System.IO.File.WriteAllText("Logs/Failure.txt",e.ToString());
                return 1;
            }
        }
    }
}
