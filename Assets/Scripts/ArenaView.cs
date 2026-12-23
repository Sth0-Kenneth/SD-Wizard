using System;

namespace Sunspire
{
    public partial class ArenaView : Canvas
    {
        const int Ink=0x101126, Paper=0xfff1ca, Gold=0xffcb69, Bronze=0xaa7040, Navy=0x202040,
            Blue=0x6bdfff, Red=0xff8471, Grey=0xb1b3d0, Dim=0x49476a;
        static readonly string[] Spells={"Bolt","Flame","Frost","Shard","Strike","Ward"};
        static readonly string[] Labels={"FIREBALL","FLAME","FROST","SHARD","STRIKE","WARD"};
        public ArenaView(Func<string,Art> load):base(load) {}
        void Frame(int x,int y,int w,int h,int line,int fill)
        {
            Box(x+3,y-1,w-6,h+4,Ink); Box(x-1,y+3,w+2,h-4,Ink);
            Box(x+2,y,w-4,h,line); Box(x,y+2,w,h-4,line);
            Box(x+3,y+1,w-6,h-2,fill); Box(x+1,y+3,w-2,h-6,fill);
        }
        void ControlGuide(int x,int y,int width,int height)
        {
            Frame(x,y,width,height,Bronze,Ink);
            Box(333,y-5,102,12,Ink);
            Text("CONTROLS",384,y-3,Gold,1,true,2);
        }
        void Star(int x,int y,int r,int c)
        {
            Box(x-r,y,r*2+1,1,c); Box(x,y-r,1,r*2+1,c);
            Diamond(x,y,r/2,c); Box(x,y,1,1,Paper);
        }
        void Band(string s,int y,int width=268)
        {
            Frame(384-width/2,y-14,width,42,Gold,Ink);
            Text(s,384,y,Paper,2);
            Star(384-width/2+13,y+6,6,Gold);
            Star(384+width/2-13,y+6,6,Gold);
        }
        static string LanguageButton(Duel g) { return g.japanese?"言語  /  ENGLISH":"LANGUAGE  /  日本語"; }
        void Menu(Duel g)
        {
            Darken();
            for(int i=0;i<48;i++)
            {
                int x=(i*347+39)%752+8,y=(i*89+31)%345+15;
                Star(x,y,i%4==0?4:1,i%3==0?Gold:Paper);
            }
            Frame(603,12,153,29,Gold,Navy);
            Text(LanguageButton(g),679,23,Paper,1,true,2);
            Image("Title",384,82);
            Star(164,75,12,Gold); Star(604,75,12,Gold);
            for(int s=-1;s<=1;s+=2)
            {
                Box(384+s*138-51,127,102,1,Gold);
                Diamond(384+s*190,127,3,Gold);
                Diamond(384+s*87,127,2,Gold);
            }
            Text("SUNSPIRE ARENA",384,123,Paper,1,true,5);
            for(int i=0;i<2;i++)
            {
                bool left=i==0;
                int x=left?156:612, c=left?Blue:Red;
                Ring(x,283,61,18,Ink,3); Ring(x,283,61,18,c,2);
                Ring(x,283,49,13,c);
                for(int j=-1;j<=1;j+=2) Star(x+61*j,283,6,Paper);
                Image(left?"Blue":"Red",x,231,128);
                Frame(x-68,311,136,25,c,Ink);
                Text(left?"P1  /  AZURE":(g.choice==0?"CPU  /  EMBER":"P2  /  EMBER"),x,320,c,1,true,2);
            }
            Frame(259,144,250,218,Bronze,Ink);
            Frame(263,148,242,210,Dim,Navy);
            Text("MAIN MENU",384,161,Gold,1,true,3);
            for(int i=0;i<=g.SettingsChoice;i++)
            {
                int y=g.TitleRow(i);
                bool focus=g.choice==i;
                Frame(276,y,216,31,focus?Paper:Dim,focus?Gold:Ink);
                Text(i==g.SettingsChoice?"SETTINGS":i==0?"VS CPU":i==g.CampaignChoice?"CAMPAIGN":"LAN / ONLINE",384,y+9,focus?Ink:Grey,2);
                if(focus) { Diamond(294,y+17,4,Ink); Diamond(474,y+17,4,Ink); }
            }
            Text(g.choice==g.SettingsChoice?"CONTROLS / SOUND / LANGUAGE":g.choice==0?"ONE PLAYER / TRAINING":g.choice==g.CampaignChoice?"THE SHATTERED COURTYARD":"TWO DEVICES / PHP SERVER",384,340,Paper);
            ControlGuide(97,374,574,52);
            Text("CLICK OR ENTER TO CONFIRM    /    ARROWS TO SELECT    /    ESC TO QUIT",384,386,Paper);
            Text(g.controls.Substring(0,4)+" "+Tr("MOVE")+"     "+g.controls.Substring(4,3)+" "+Tr("SPELLS")+"     "+
                g.controls.Substring(7,3)+" "+Tr("AUTO AIM")+"     "+Tr("LEFT CLICK TO CAST"),384,406,Blue);
        }
        void Lobby(Duel g)
        {
            Darken();
            Frame(146,47,476,338,Gold,Ink);
            Image("Portal",384,49,62);
            Text(g.gateLan?"CAMPAIGN / LAN":"LAN / ONLINE",384,89,Gold,3);
            if(g.connecting)
            {
                Text(g.notice,384,153,Paper,2);
                if(g.code.Length>0)
                {
                    Text("ROOM CODE",384,203,Grey,1,true,3);
                    Text(g.code,384,228,Gold,4,true,1,true);
                }
                bool local=g.address.Contains("127.0.0.1") || g.address.ToLowerInvariant().Contains("localhost");
                Text(local?"GIVE YOUR GUEST THIS CODE AND THE LAN ADDRESS":"SHARE THE SERVER ADDRESS AND ROOM CODE",384,283,Paper);
                Text(local?"SEE THE PHP SERVER WINDOW FOR YOUR LAN ADDRESS":g.address.ToUpperInvariant(),384,309,Blue);
                Text("ESC   CANCEL",384,353,Grey);
                return;
            }
            Text("SERVER ADDRESS",178,134,Blue,1,false,2);
            Frame(176,149,416,33,g.editingCode||g.editingPass?Dim:Gold,Navy);
            string addr=g.address.ToUpperInvariant();
            if(addr.Length>64) addr=addr.Substring(addr.Length-64);
            Text(addr+(!g.editingCode&&!g.editingPass?"_":""),186,162,Paper,1,false,1,true);
            Text("ROOM / BLANK TO CREATE",178,202,Blue,1,false,2);
            Frame(176,217,188,33,g.editingCode?Gold:Dim,Navy);
            Text(g.code+(g.editingCode?"_":""),187,226,Paper,2,false,1,true);
            if(g.gateLan) {
                Text("TWO PCS / SAME NETWORK",469,208,Gold);
                Text("HOST  AZURE    GUEST  EMBER",469,232,Grey);
            } else {
                Text("PLAYER PASS / ONLINE",383,202,Blue,1,false,2);
                Frame(381,217,211,33,g.editingPass?Gold:Dim,Navy);
            Text(new string('-',g.pass.Length)+(g.editingPass?"_":""),391,226,Paper,2,false);
            }
            Text(g.notice.Length>0?g.notice:g.gateLan?"START LAN.CMD ON THE HOST PC FIRST":"LAN  LEAVE PASS EMPTY    ONLINE  GET PASS AT /WIZARD.HTML",384,267,g.notice.Length>0?Red:Grey);
            Frame(262,291,244,37,Paper,Gold);
            Text(g.code.Length==0?"ENTER  CREATE ROOM":"ENTER  JOIN ROOM",384,303,Ink,2);
            Text("TAB  SWITCH FIELD    CTRL-A  CLEAR    ESC  BACK",384,350,Paper,1,true,2);
        }
        int clock, falling, localSeat;
        bool hideOpponent;
        static int Facing(V dir)
        {
            return ((int)Math.Round(Math.Atan2(-dir.x,dir.y)*4/Math.PI)+8)%8;
        }
        void Fighter(Wizard w,int i,bool flip,int player=-1)
        {
            int x=(int)w.pos.x,y=(int)w.pos.y;
            int c=i==0?Blue:Red;
            Ring(x,y+19,22,6,Ink,3); Ring(x,y+19,22,6,c,2);
            bool moving=w.motion.Length>.01f;
            int facing=moving?Facing(w.motion):((i==0)!=flip?7:1);
            string action=moving?"run":"idle";
            int frame=moving?clock*8/36%8:clock/18%8;
            if(w.castTime>0 || w.charge>0)
            {
                facing=Facing(w.castDir);
                action="cast";
                frame=w.charge>0?Math.Min(3,w.charge/5):4+(24-w.castTime)/6;
            }
            if(w.hurtTime>0) { action="hurt"; frame=(18-w.hurtTime)*8/18; }
            if(w.life<=0) { action="death"; frame=Math.Min(7,falling/9); }
            Image((i==0?"Blue":"Red")+action+"-"+facing+"-"+frame,x,y-4);
            if(w.shield>0)
            {
                Ring(x,y-4,31,32,Gold,2);
                Image(Fx(13,clock/4%16),x,y-5,76);
            }
            if(w.slow>0) Ring(x,y+19,25,8,Blue,2);
            if(w.charge>0 && (!hideOpponent || i==localSeat))
            {
                V orb=w.pos+w.castDir.Unit*30;
                Image(Fx(2,Math.Min(11,w.charge/5)),(int)orb.x,(int)orb.y,38+28*w.charge/Duel.FullCharge);
                Box(x-22,y+29,44,6,Ink);
                Box(x-20,y+31,40*w.charge/Duel.FullCharge,2,w.charge==Duel.FullCharge?Paper:Gold);
            }
            if(w.life>0) StatusParticles(x,y,w.bleed,w.burn,w.slow,21);
            if(hideOpponent && i!=localSeat) return;
            Frame(x-11,y-48,23,13,Ink,Ink);
            Text("P"+((player<0?i:player)+1),x,y-45,c);
            Diamond(x,y-33,3,c);
        }
        // Distance along the jet to the near side of a circular obstacle.
        static float FlameLimit(V delta,V axis,float radius,float limit)
        {
            float along=delta.x*axis.x+delta.y*axis.y;
            float across=delta.x*axis.y-delta.y*axis.x;
            if(along<=0 || Math.Abs(across)>=radius) return limit;
            return Math.Min(limit,along-(float)Math.Sqrt(radius*radius-across*across));
        }
        static readonly int[] FireRamp={0xcc3324,0xfb5120,0xff902b,0xffd054,0xfff5b0,0xfffef1};
        static readonly int[] IceRamp={0x23399d,0x245ff0,0x209aff,0x43d9ff,0xa3faff,0xf5ffff};
        void Spray(Duel g,int owner,Spell kind)
        {
            Wizard w=g.players[owner];
            Shot recent=null;
            int count=0;
            float reach=0;
            foreach(Shot s in g.shots)
            {
                if(s.owner!=owner || s.kind!=(int)kind) continue;
                if(recent==null || recent.ttl<s.ttl) recent=s;
                reach=Math.Max(reach,(s.pos-w.pos).Length);
                count++;
            }
            if(recent==null) return;
            bool ice=kind==Spell.Frost;
            int[] ramp=ice?IceRamp:FireRamp;
            int range=ice?124:110;
            V axis=w.castTime==recent.ttl+(ice?8:10) ? w.castDir.Unit : recent.speed.Unit;
            // A pair of live pulses fills one stream. Let its tail travel out on release.
            float start=18+Math.Max(0,8-recent.ttl)*7;
            float end=count>1?range:Math.Min(range,reach+13);
            foreach(V pillar in g.gate==null?Duel.Columns:g.gate.pillars) end=FlameLimit(pillar-w.pos,axis,19,end);
            if(g.gate==null) end=FlameLimit(g.players[1-owner].pos-w.pos,axis,10,end);
            else foreach(Goblin e in g.gate.enemies) end=FlameLimit(e.pos-w.pos,axis,10,end);
            foreach(Hit h in g.hits)
                if(h.label=="CLASH" && h.time>31) end=FlameLimit(h.pos-w.pos,axis,8,end);
            if(end<=start) return;
            V side=new V(-axis.y,axis.x);
            int phase=(clock/2+owner*11)%96;
            // Draw overlapping two-pixel strips so diagonals keep an unbroken white core.
            for(int i=(int)start;i<end;i++)
            {
                float t=(i-18)/(range-18f);
                double wave=i*.18-phase*Math.PI/3;
                float bend=t*(float)(2.3*Math.Sin(wave*.5)+1.4*Math.Sin(wave));
                float width=2+8*t+14*t*t;
                float cap=Math.Min(1,Math.Min((end-i)/(width*.72f),(i-start+2)/5));
                float radius=width*(float)Math.Sqrt(cap);
                V center=w.pos+axis*i+side*bend-new V(0,3+5*t*t);
                float ripple=(float)Math.Sin(wave);
                for(int j=-(int)(radius*1.4f);j<=radius*1.4f;j++)
                {
                    float edge=Math.Abs(j)/Math.Max(1,radius);
                    float noise=(float)Math.Sin(wave+j*.34)*.15f+
                                (float)Math.Sin(i*.49+j*.75-phase*Math.PI/2)*.09f;
                    float heat=1-edge+noise*(.25f+t)+ripple*.06f;
                    if(heat<0) continue;
                    int color=ramp[heat>.50f?5:heat>.36f?4:heat>.23f?3:heat>.12f?2:heat>.045f?1:0];
                    V p=center+side*j;
                    Box((int)p.x,(int)p.y,2,2,color);
                }
            }
            for(int k=0;k<16;k++)
            {
                int d=32+(phase*3+k*37)%(range-32);
                if(d<start || d>=end) continue;
                float spread=(d-18)/(range-18f);
                V p=w.pos+axis*d+side*((k%2==0?1:-1)*(4+spread*(10+k%7)+11*spread*spread))-new V(0,3+7*spread);
                Box((int)p.x,(int)p.y,k%3==0?3:2,2,k%3==0?ramp[2]:ramp[4]);
            }
        }
        void StatusParticles(int x,int y,int bleed,int burn,int slow,int radius)
        {
            if(burn>0) for(int i=0;i<6;i++) {
                int age=(clock+i*7)%24;
                int u=x+(i*17%(radius*2))-radius+age%3,v=y+radius/2-age;
                Diamond(u,v,age<12?4:2,age<16?0xe74c20:0xff9933);
                Box(u-1,v,3,3,0xffe374);
            }
            if(bleed>0) for(int i=0;i<3;i++) {
                int age=(clock+i*9)%27;
                int u=x+(i-1)*radius/2,v=y-12+age*age/20;
                Diamond(u,v,4,0x690f36);
                Box(u-1,v-4,3,6,0xf03455);
                Box(u,v-1,1,2,0xffad99);
            }
            if(slow>0) for(int i=0;i<3;i++) {
                int age=(clock+i*12)%36;
                Star(x+(i-1)*radius,y+radius/2-age,age<22?4:2,IceRamp[3]);
            }
        }
        void Effects(Duel g)
        {
            for(int i=0;i<g.players.Length;i++) {
                Spray(g,i,Spell.Flame);
                Spray(g,i,Spell.Frost);
            }
            foreach(Shot s in g.shots)
            {
                if(s.owner==2 && s.kind!=0) {
                    int x=(int)s.pos.x,y=(int)s.pos.y;
                    Diamond(x,y,9,Ink); Diamond(x,y,7,Red); Diamond(x,y,5,Dim); Diamond(x-1,y-2,3,Paper);
                    continue;
                }
                if(s.kind==(int)Spell.Flame || s.kind==(int)Spell.Frost) continue;
                V aim=s.speed.Unit;
                bool hot=s.kind<=1;
                for(int j=1;j<=4;j++)
                {
                    V p=s.pos-aim*(5*j);
                    Diamond((int)p.x,(int)p.y,5-j,hot?(j%2==0?Gold:0xff6241):(j%2==0?Blue:Paper));
                }
                if(s.kind==0) Image(Fx(2,8+clock/3%4),(int)s.pos.x,(int)s.pos.y,s.radius*4);
                else if(s.kind==3) Directed(Fx(9,5+clock/3%5),s.pos,s.speed,50);
                else Directed(Fx(10,(clock/3+s.ttl)%16),s.pos,s.speed,42);
            }
            foreach(Hit h in g.hits)
            {
                int x=(int)h.pos.x, y=(int)h.pos.y;
                if(h.time>24)
                {
                    int age=37-h.time;
                    Image(h.label=="REROLL"?Fx(15,age):h.lightning?Fx(11,2+age):Fx(2,10+age*5/12),x,y-(h.lightning?34:0),h.lightning?99:72);
                    for(int j=0;j<8;j++) Star(x+(int)(Math.Cos(j*Math.PI/4)*32),y+(int)(Math.Sin(j*Math.PI/4)*32),4,Gold);
                }
                if(h.label.Length==0) continue;
                if(hideOpponent && (h.pos-g.players[1-localSeat].pos).Length<(h.pos-g.players[localSeat].pos).Length) continue;
                int ty=y-73-(37-h.time)/2;
                if(ScreenY(ty)<54) { x+=x<384?55:-55; ty=y-39; }
                Frame(x-h.label.Length*6-4,ty-4,8+h.label.Length*12,21,Ink,Ink);
                Text(h.label,x,ty,h.label[0]=='-'?Red:Gold,2);
            }
        }
        void HUD(Duel g)
        {
            Frame(328,5,112,43,Gold,Navy);
            if(g.gate!=null) {
                Text(g.chapter==2?"SANCTUM":"OUTER GATE",384,12,Gold,1,true,2);
                Text(g.chapter==2?(g.gate.fighting?"IGNIS":"SOUTH"):g.mode==ScreenMode.Rest?"EAST":Tr("WAVE ")+g.gate.wave,384,25,Paper,2);
                if(g.solo) {
                    Frame(516,7,244,38,Bronze,Ink);
                    Text("THE SHATTERED COURTYARD",638,13,Gold,1,true,2);
                    Text(g.chapter==2?"SEAL THE RIFT":g.mode==ScreenMode.Intro?"THE FIRST SHARD":g.gate.enemies.Count==1?"1 GOBLIN LEFT":g.gate.enemies.Count+Tr(" GOBLINS LEFT"),638,30,Paper);
                }
            } else {
                Text(Tr("ROUND ")+g.round,384,12,Gold,1,true,2);
                Text((60-g.ticks/60).ToString("00"),384,25,Paper,2);
            }
            CharacterPanel(g,g.Local,6);
            if(g.players.Length>1 && !hideOpponent) CharacterPanel(g,1-g.Local,478);
            Frame(328,405,112,21,Dim,Ink);
            Text(g.seat>=0?"ESC  MENU":"ESC  PAUSE",384,412,Paper,1,true,2);
        }

        void CharacterPanel(Duel g,int i,int x)
        {
            Wizard w=g.players[i];
            bool local=i==g.Local, blue=g.gate==null?i==0:g.Hero(i)==0;
            int color=blue?Blue:Red;
            int cx=x+32,cy=36;
            Art portrait=art[blue?"Blue":"Red"];
            for(int dy=-32;dy<=32;dy++) for(int dx=-32;dx<=32;dx++) {
                int d=dx*dx+dy*dy;
                if(d>1024) continue;
                int c=d>900?Ink:d>784?color:Navy;
                if(d<=784) {
                    int u=(dx+40)*portrait.w/80,v=(dy+33)*portrait.h/80;
                    int pixel=portrait.pixels[v*portrait.w+u];
                    if(pixel<0) c=pixel;
                }
                Box(cx+dx,cy+dy,1,1,c);
            }
            int bar=x+66;
            Frame(bar,6,214,20,color,Ink);
            int width=208*Math.Max(0,w.life)/100;
            Box(bar+3,9,width,14,blue?0x175787:0x93273b);
            Box(bar+3,9,width,2,color);
            Text(blue?"AZURE":"EMBER",bar+8,13,Paper,1,false);
            Text("HP "+w.life+" / 100",bar+116,13,Paper);
            if(g.gate==null) for(int n=0;n<2;n++) {
                Diamond(bar+188+14*n,16,5,Ink);
                Diamond(bar+188+14*n,16,4,g.score[i]>n?Gold:Dim);
            }
            for(int n=0;n<3;n++) {
                int bx=bar+n*75,cd=w.cooldown[n],kind=w.spells[n];
                bool selected=n==w.selected;
                Frame(bx,30,64,37,selected?Gold:cd>0?Dim:color,selected?0x453451:Navy);
                Image(Spells[kind],bx+(local || cd>0?19:32),48,33);
                if(local) Text(g.controls[4+n].ToString(),bx+48,36,selected?Gold:Paper,2);
                if(cd>0) Text(((cd+5)/6*0.1).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture),bx+48,54,Grey);
                else if(local) Text(g.controls[7+n].ToString(),bx+48,54,Grey);
                Box(bx+3,63,58*(Duel.Recovery[kind]-cd)/Duel.Recovery[kind],2,selected?Gold:color);
            }
        }
        public void Draw(Duel g)
        {
            localSeat=g.Local;
            hideOpponent=g.gate==null && g.seat>=0;
            japanese=g.japanese;
            DrawScene(g);
            if(g.onlineMenu) PauseMenu(g);
        }
        void DrawScene(Duel g)
        {
            falling=g.mode==ScreenMode.Result?104:g.mode==ScreenMode.RoundOver?104-g.remaining:0;
            clock=g.ticks+falling+(g.mode==ScreenMode.Countdown?135-g.remaining:135);
            if(g.gate==null || g.lobby) Array.Copy(art["Courtyard"].pixels,pixels,pixels.Length);
            if(g.gate!=null && !g.lobby) { DrawGate(g); return; }
            if(!g.lobby && (g.mode==ScreenMode.Campaign || g.mode==ScreenMode.Loadout)) { GateMenu(g); return; }
            if(g.lobby || g.mode==ScreenMode.Title) foreach(V p in Duel.Columns) Image("Pillar",(int)p.x,(int)p.y-18);
            if(g.lobby) { Lobby(g); return; }
            if(g.mode==ScreenMode.Title) { Menu(g); return; }
            if(g.mode==ScreenMode.Settings) { PauseMenu(g); return; }
            foreach(V p in g.portals)
            {
                int x=(int)p.x,y=(int)p.y;
                Ring(x,y,27,27,Ink,3); Ring(x,y,27,27,0xb38aff,2);
                Image(Fx(15,clock/5%16),x,y,55);
                Star(x+21,y-19,5,Paper);
                Frame(x-21,y+22,43,12,0xb38aff,Ink);
                Text("REROLL",x,y+25,Paper);
            }
            Wizard local=g.players[g.seat<0?0:g.seat];
            if(local.destination.x>0)
            {
                int x=(int)local.destination.x,y=(int)local.destination.y;
                Ring(x,y,10,6,Ink,3); Ring(x,y,10,6,Gold,2); Diamond(x,y,3,Paper);
            }
            foreach(Storm s in g.storms)
            {
                int x=(int)s.pos.x,y=(int)s.pos.y;
                Ring(x,y,Duel.Radius,Duel.Radius,Ink,4);
                Ring(x,y,Duel.Radius,Duel.Radius,Red,2);
                int r=Duel.Radius*s.wait/35;
                Ring(x,y,r,r,Gold,2);
                Star(x,y,9,Paper);
            }
            DrawActors(g);
            if(g.mode!=ScreenMode.Result) Effects(g);
            DrawCursor(g);
            HUD(g);
            DuelOverlay(g);
        }
        void DrawCursor(Duel g)
        {
            if((g.mode==ScreenMode.Duel || g.mode==ScreenMode.Rest) && g.cursor.x>0)
            {
                int x=(int)g.cursor.x,y=(int)g.cursor.y;
                Ring(x,y,8,8,Ink,2); Ring(x,y,8,8,Paper);
                for(int n=-1;n<=1;n+=2) { Box(x-1,y+10*n,3,2,Gold); Box(x+10*n,y-1,2,3,Gold); }
            }
        }
        static readonly string[] ControlNames={"UP","LEFT","DOWN","RIGHT","SLOT 1","SLOT 2","SLOT 3","AUTO AIM 1","AUTO AIM 2","AUTO AIM 3"};
        void PauseMenu(Duel g)
        {
            Darken();
            Frame(126,28,516,386,Gold,Ink);
            bool settings=g.mode==ScreenMode.Settings;
            if(settings) Text("CONTROLS / SOUND / LANGUAGE",384,86,Blue,1,true,2);
            Text(settings?"SETTINGS":g.onlineMenu?"MATCH CONTINUES":"PAUSED",384,42,Gold,3);
            for(int i=g.FirstControl;i<=Duel.BackRow;i++) {
                int y=Duel.PauseRow(i),x=Duel.PauseX(i),width=Duel.PauseWidth(i);
                bool focus=i==g.pauseChoice;
                int color=focus?Ink:Paper;
                Frame(x,y,width,26,focus?Paper:Dim,focus?Gold:Navy);
                if(i==Duel.AudioRow) {
                    Text(g.muted || g.volume==0?"SFX OFF":"SFX ON",x+60,y+10,color,1,true,2);
                    Text(g.volume+" / 100",x+181,y+10,color);
                    Frame(389,y,233,26,focus?Paper:Dim,Ink);
                    for(int j=0;j<10;j++) Box(396+22*j,y+6,19,14,!g.muted && g.volume>j*10?Blue:Dim);
                }
                else if(i==0 || i==Duel.BackRow) Text(settings?"BACK":i==0?"RESUME":"EXIT TO MAIN MENU",384,y+6,color,2);
                else if(i==11) Text(LanguageButton(g),x+width/2,y+10,color,1,true,2);
                else {
                    int k=Duel.ControlIndex(i);
                    Text(ControlNames[k],x+12,y+6,color,2,false);
                    Text(g.binding==k?"PRESS KEY":g.controls[k].ToString(),x+width-43,y+(g.binding==k?10:6),color,g.binding==k?1:2);
                }
            }
            Text("ARROW KEYS ALSO MOVE",262,251,Grey);
            Text(g.pauseChoice==Duel.AudioRow?"LEFT / RIGHT  VOLUME      ENTER  MUTE":g.binding>=0?"A-Z OR 0-9 EXCEPT M    /    ESC CANCEL":"SELECT A KEY TO REMAP    /    DUPLICATES SWAP",384,376,Blue);
            Text(settings?"ESC  BACK":"ESC  RESUME     M  MAIN MENU     LEFT CLICK  CAST",384,396,Grey);
        }
        void DuelOverlay(Duel g)
        {
            switch(g.mode)
            {
                case ScreenMode.Countdown:
                    Band(Tr("READY   ")+((g.remaining+44)/45),200,200);
                    Frame(213,244,342,45,Gold,Ink);
                    Text("RIGHT MOVE   /   HOLD SLOT TO CHARGE   /   LEFT CAST",384,254,Paper);
                    Text(g.seat>=0?Tr("YOU ARE P")+(g.seat+1)+Tr("   /   HOLD SLOT FOR FIREBALL"):"TOUCH A PORTAL TO REROLL THE SELECTED SLOT",384,271,Gold);
                    break;
                case ScreenMode.Duel:
                    if(g.ticks<33) Band("DUEL!",105,132);
                    break;
                case ScreenMode.RoundOver:
                    Band(g.winner<0?"DRAW":hideOpponent?(g.winner==g.Local?"ROUND WON":"ROUND LOST"):Tr(g.winner==0?"AZURE":"EMBER")+Tr(" WINS ROUND"),203);
                    break;
                case ScreenMode.Paused:
                    PauseMenu(g);
                    break;
                case ScreenMode.Result:
                    Darken();
                    Frame(207,135,354,162,Bronze,Ink);
                    Image("Portal",384,136,54);
                    Text(hideOpponent?(g.winner==g.Local?"VICTORY":"DEFEAT"):Tr(g.winner==0?"AZURE":"EMBER")+Tr(" WINS!"),384,175,Gold,3);
                    Text(hideOpponent?Tr("WINS ")+g.score[g.Local]:g.score[0]+"  -  "+g.score[1],384,211,Paper,2);
                    Text(g.voted?"WAITING FOR RIVAL":"ENTER   REMATCH",384,249,Paper,1,true,2);
                    Text("M   MAIN MENU",384,269,Grey,1,true,2);
                    break;
            }
        }
    }
}
