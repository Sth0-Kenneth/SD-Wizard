using System;

namespace Sunspire
{
    public class ArenaView : Canvas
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
        void Menu(Duel g)
        {
            Darken();
            for(int i=0;i<48;i++)
            {
                int x=(i*347+39)%752+8,y=(i*89+31)%345+15;
                Star(x,y,i%4==0?4:1,i%3==0?Gold:Paper);
            }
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
                Text(left?"P1  /  AZURE":(g.choice==1?"CPU  /  EMBER":"P2  /  EMBER"),x,320,c,1,true,2);
            }
            Frame(259,150,250,202,Bronze,Ink);
            Frame(263,154,242,194,Dim,Navy);
            Text("CHOOSE A MODE",384,169,Gold,1,true,3);
            for(int i=0;i<(g.networkAvailable?3:2);i++)
            {
                int y=188+44*i;
                bool focus=g.choice==i;
                Frame(276,y,216,35,focus?Paper:Dim,focus?Gold:Ink);
                Text(i==0?"LOCAL DUEL":i==1?"VS CPU":"LAN / ONLINE",384,y+11,focus?Ink:Grey,2);
                if(focus) { Diamond(294,y+17,4,Ink); Diamond(474,y+17,4,Ink); }
            }
            Text(g.choice==0?"TWO PLAYERS / ONE KEYBOARD":g.choice==1?"ONE PLAYER / TRAINING":"TWO DEVICES / PHP SERVER",384,327,Paper);
            Frame(152,370,464,31,Dim,Ink);
            Text("UP / DOWN   SELECT       ENTER   PLAY       ESC   QUIT",384,382,Paper,1,true,2);
        }
        void Lobby(Duel g)
        {
            Darken();
            Frame(146,47,476,338,Gold,Ink);
            Image("Portal",384,49,62);
            Text("LAN / ONLINE",384,89,Gold,3);
            if(g.connecting)
            {
                Text(g.notice,384,153,Paper,2);
                if(g.code.Length>0)
                {
                    Text("ROOM CODE",384,203,Grey,1,true,3);
                    Text(g.code,384,228,Gold,4);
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
            Text(addr+(!g.editingCode&&!g.editingPass?"_":""),186,162,Paper,1,false);
            Text("ROOM / BLANK TO CREATE",178,202,Blue,1,false,2);
            Frame(176,217,188,33,g.editingCode?Gold:Dim,Navy);
            Text(g.code+(g.editingCode?"_":""),187,226,Paper,2,false);
            Text("PLAYER PASS / ONLINE",383,202,Blue,1,false,2);
            Frame(381,217,211,33,g.editingPass?Gold:Dim,Navy);
            Text(new string('-',g.pass.Length)+(g.editingPass?"_":""),391,226,Paper,2,false);
            Text(g.notice.Length>0?g.notice:"LAN  LEAVE PASS EMPTY    ONLINE  GET PASS AT /WIZARD.HTML",384,267,g.notice.Length>0?Red:Grey);
            Frame(262,291,244,37,Paper,Gold);
            Text(g.code.Length==0?"ENTER  CREATE ROOM":"ENTER  JOIN ROOM",384,303,Ink,2);
            Text("TAB  SWITCH FIELD    CTRL-A  CLEAR    ESC  BACK",384,350,Paper,1,true,2);
        }
        int clock, falling;
        static int Facing(V dir)
        {
            return ((int)Math.Round(Math.Atan2(-dir.x,dir.y)*4/Math.PI)+8)%8;
        }
        void Fighter(Wizard w,int i,bool flip)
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
            if(w.charge>0)
            {
                V orb=w.pos+w.castDir.Unit*30;
                Image(Fx(2,Math.Min(11,w.charge/5)),(int)orb.x,(int)orb.y,38+28*w.charge/Duel.FullCharge);
                Box(x-22,y+29,44,6,Ink);
                Box(x-20,y+31,40*w.charge/Duel.FullCharge,2,w.charge==Duel.FullCharge?Paper:Gold);
            }
            Frame(x-11,y-48,23,13,Ink,Ink);
            Text("P"+(i+1),x,y-45,c);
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
        void Flame(Duel g,int owner)
        {
            Wizard w=g.players[owner];
            Shot recent=null;
            int count=0;
            float reach=0;
            foreach(Shot s in g.shots)
            {
                if(s.owner!=owner || s.kind!=(int)Spell.Flame) continue;
                if(recent==null || recent.ttl<s.ttl) recent=s;
                reach=Math.Max(reach,(s.pos-w.pos).Length);
                count++;
            }
            if(recent==null) return;
            V axis=w.castTime==recent.ttl+10 ? w.castDir.Unit : recent.speed.Unit;
            // A pair of live pulses fills one stream. Let its tail travel out on release.
            float start=18+Math.Max(0,8-recent.ttl)*7;
            float end=count>1?110:Math.Min(110,reach+13);
            foreach(V pillar in Duel.Columns) end=FlameLimit(pillar-w.pos,axis,19,end);
            end=FlameLimit(g.players[1-owner].pos-w.pos,axis,10,end);
            foreach(Hit h in g.hits)
                if(h.label=="CLASH" && h.time>31) end=FlameLimit(h.pos-w.pos,axis,8,end);
            if(end<=start) return;
            V side=new V(-axis.y,axis.x);
            int phase=(clock/2+owner*11)%96;
            // Draw overlapping two-pixel strips so diagonals keep an unbroken white core.
            for(int i=(int)start;i<end;i++)
            {
                float t=(i-18)/92f;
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
                    int color=heat>.50f?0xfffef1:heat>.36f?0xfff5b0:heat>.23f?0xffd054:
                              heat>.12f?0xff902b:heat>.045f?0xfb5120:0xcc3324;
                    V p=center+side*j;
                    Box((int)p.x,(int)p.y,2,2,color);
                }
            }
            for(int k=0;k<16;k++)
            {
                int d=32+(phase*3+k*37)%78;
                if(d<start || d>=end) continue;
                float spread=(d-18)/92f;
                V p=w.pos+axis*d+side*((k%2==0?1:-1)*(4+spread*(10+k%7)+11*spread*spread))-new V(0,3+7*spread);
                Box((int)p.x,(int)p.y,k%3==0?3:2,2,k%3==0?0xffad37:0xffe78f);
            }
        }
        void Effects(Duel g)
        {
            Flame(g,0);
            Flame(g,1);
            foreach(Shot s in g.shots)
            {
                if(s.kind==(int)Spell.Flame) continue;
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
                int ty=y-73-(37-h.time)/2;
                if(ty<54) { x+=x<384?55:-55; ty=y-39; }
                Frame(x-h.label.Length*6-4,ty-4,8+h.label.Length*12,21,Ink,Ink);
                Text(h.label,x,ty,h.label[0]=='-'?Red:Gold,2);
            }
        }
        void HUD(Duel g)
        {
            Box(0,0,W,42,Ink); Box(0,42,W,2,Bronze); Box(0,44,W,1,Ink);
            Box(0,388,W,44,Ink); Box(0,387,W,1,Gold);
            Frame(331,3,106,45,Gold,Navy);
            Text("ROUND "+g.round,384,10,Gold,1,true,2);
            Text((60-g.ticks/60).ToString("00"),384,24,Paper,2);
            for(int i=0;i<2;i++)
            {
                bool left=i==0;
                int x=left?19:459;
                Wizard w=g.players[i];
                int color=left?Blue:Red;
                Text((left?"P1  AZURE":(g.solo?"CPU  EMBER":"P2  EMBER"))+(g.seat==i?"  / YOU":""),x,8,color,1,false,2);
                Text(w.life+" / 100",x+165,8,Paper);
                for(int n=0;n<2;n++)
                {
                    Diamond(x+255+22*n,11,7,Bronze);
                    Diamond(x+255+22*n,11,5,g.score[i]>n?Gold:Navy);
                }
                Frame(x,21,290,14,Dim,Navy);
                int width=284*w.life/100;
                if(width>0)
                {
                    Box(x+3,24,width,8,left?0x1a84d2:0xd64057);
                    Box(x+3,24,width,5,color);
                    Box(x+3,24,width,1,Paper);
                }
                for(int n=1;n<10;n++) Box(x+3+284*n/10,24,1,8,Ink);
                int start=left?9:435;
                for(int n=0;n<3;n++)
                {
                    int bx=start+n*108, cd=w.cooldown[n], kind=w.spells[n];
                    bool selected=n==w.selected;
                    Frame(bx,395,101,29,selected?Gold:cd>0?Dim:color,selected?0x453451:Navy);
                    if(selected) Diamond(bx+50,393,4,Gold);
                    Image(Spells[kind],bx+17,409,31);
                    Frame(bx+34,402,15,14,cd>0?Grey:color,Ink);
                    Text((g.seat>=0?(g.seat==i?"123":"---"):left?"123":g.solo?"---":"JKL")[n].ToString(),bx+41,406,Paper);
                    Text(cd>12?((cd+5)/6*0.1).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture):Labels[kind],
                         bx+74,406,cd>0?Grey:Paper);
                    Box(bx+4,421,93*(Duel.Recovery[kind]-cd)/Duel.Recovery[kind],2,color);
                }
            }
            Text("ESC",384,399,Gold); Text(g.seat>=0?"LEAVE":"PAUSE",384,413,Grey);
        }
        public void Draw(Duel g)
        {
            falling=g.mode==ScreenMode.Result?104:g.mode==ScreenMode.RoundOver?104-g.remaining:0;
            clock=g.ticks+falling+(g.mode==ScreenMode.Countdown?135-g.remaining:135);
            Array.Copy(art["Courtyard"].pixels,pixels,pixels.Length);
            foreach(V p in Duel.Columns) Image("Pillar",(int)p.x,(int)p.y-18);
            if(g.lobby) { Lobby(g); return; }
            if(g.mode==ScreenMode.Title) { Menu(g); return; }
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
            int first=g.players[0].pos.y<=g.players[1].pos.y?0:1;
            bool flip=g.players[0].pos.x>g.players[1].pos.x;
            Fighter(g.players[first],first,flip);
            Fighter(g.players[1-first],1-first,flip);
            if(g.mode!=ScreenMode.Result) Effects(g);
            if(g.mode==ScreenMode.Duel && g.cursor.x>0)
            {
                int x=(int)g.cursor.x,y=(int)g.cursor.y;
                Ring(x,y,8,8,Ink,2); Ring(x,y,8,8,Paper);
                for(int n=-1;n<=1;n+=2) { Box(x-1,y+10*n,3,2,Gold); Box(x+10*n,y-1,2,3,Gold); }
            }
            HUD(g);
            switch(g.mode)
            {
                case ScreenMode.Countdown:
                    Band("READY   "+((g.remaining+44)/45),200,200);
                    Frame(213,244,342,45,Gold,Ink);
                    Text("RIGHT MOVE   /   HOLD SLOT TO CHARGE   /   LEFT CAST",384,254,Paper);
                    Text(g.seat>=0?"YOU ARE P"+(g.seat+1)+"   /   HOLD SLOT FOR FIREBALL":g.solo?"TOUCH A PORTAL TO REROLL THE SELECTED SLOT":"P2   ARROWS TO MOVE   /   J K L CAST",384,271,Gold);
                    break;
                case ScreenMode.Duel:
                    if(g.ticks<33) Band("DUEL!",105,132);
                    break;
                case ScreenMode.RoundOver:
                    Band(g.winner<0?"DRAW":(g.winner==0?"AZURE":"EMBER")+" WINS ROUND",203);
                    break;
                case ScreenMode.Paused:
                    Darken();
                    Frame(176,81,416,270,Gold,Ink);
                    Text("PAUSED",384,104,Gold,3);
                    Text("FIRST TO TWO ROUNDS   /   60 SECONDS EACH",384,143,Paper,1,true,2);
                    Text("RIGHT CLICK MOVE    /    LEFT CLICK CAST",384,166,Blue);
                    Text("1 2 3 SELECT      P2 ARROWS AND J K L",384,186,Paper);
                    Text("FIREBALL   HOLD SLOT KEY THEN RELEASE",384,214,Gold);
                    Text("SHORT SPRAYS    HOLD LEFT CLICK",384,234,Gold);
                    Text("SHARD AND STRIKE    CLICK TO AIM",384,254,Paper);
                    Text("WARD    BLOCK INCOMING MAGIC",384,274,Paper);
                    Text("PORTAL    REROLL THE SELECTED SLOT",384,294,0xd5b0ff);
                    Text("ENTER   RESUME      M   MAIN MENU",384,320,Paper,1,true,2);
                    break;
                case ScreenMode.Result:
                    Darken();
                    Frame(207,135,354,162,Bronze,Ink);
                    Image("Portal",384,136,54);
                    Text((g.winner==0?"AZURE":"EMBER")+" WINS!",384,175,Gold,3);
                    Text(g.score[0]+"  -  "+g.score[1],384,211,Paper,2);
                    Text(g.voted?"WAITING FOR RIVAL":"ENTER   REMATCH",384,249,Paper,1,true,2);
                    Text("M   MAIN MENU",384,269,Grey,1,true,2);
                    break;
            }
        }
    }
}
