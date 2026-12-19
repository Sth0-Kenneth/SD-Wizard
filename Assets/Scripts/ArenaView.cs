using System;

namespace Sunspire
{
    public class ArenaView : Canvas
    {
        const int Ink=0x101126, Paper=0xfff1ca, Gold=0xffcb69, Bronze=0xaa7040, Navy=0x202040,
            Blue=0x6bdfff, Red=0xff8471, Grey=0xb1b3d0, Dim=0x49476a;
        static readonly string[] Spells={"Bolt","Strike","Ward"};
        static readonly string[] Labels={"BOLT","STRIKE","WARD"};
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
                Text(left?"P1  /  AZURE":(g.choice==0?"P2  /  EMBER":"CPU  /  EMBER"),x,320,c,1,true,2);
            }
            Frame(259,171,250,156,Bronze,Ink);
            Frame(263,175,242,148,Dim,Navy);
            Text("CHOOSE A MODE",384,191,Gold,1,true,3);
            for(int i=0;i<2;i++)
            {
                int y=211+44*i;
                bool focus=g.choice==i;
                Frame(276,y,216,35,focus?Paper:Dim,focus?Gold:Ink);
                Text(i==0?"LOCAL DUEL":"VS CPU",384,y+11,focus?Ink:Grey,2);
                if(focus) { Diamond(294,y+17,4,Ink); Diamond(474,y+17,4,Ink); }
            }
            Text(g.choice==0?"TWO PLAYERS / ONE KEYBOARD":"ONE PLAYER / TRAINING",384,303,Paper);
            Frame(152,370,464,31,Dim,Ink);
            Text("UP / DOWN   SELECT       ENTER   PLAY       ESC   QUIT",384,382,Paper,1,true,2);
        }
        void Fighter(Wizard w,int i,bool flip)
        {
            int x=(int)w.pos.x,y=(int)w.pos.y;
            int c=i==0?Blue:Red;
            Ring(x,y+19,22,6,Ink,3); Ring(x,y+19,22,6,c,2);
            Image(i==0?"Blue":"Red",x,y-4,64,flip);
            if(w.shield>0)
            {
                Ring(x,y-4,31,32,Gold,2);
                Image("Ward",x,y-5,76);
            }
            Frame(x-11,y-48,23,13,Ink,Ink);
            Text("P"+(i+1),x,y-45,c);
            Diamond(x,y-33,3,c);
        }
        void Effects(Duel g)
        {
            foreach(Shot s in g.shots)
            {
                V aim=s.speed.Unit;
                for(int j=1;j<=4;j++)
                {
                    V p=s.pos-aim*(6*j);
                    Diamond((int)p.x,(int)p.y,5-j,j%2==0?Gold:0xff6241);
                }
                Image("Bolt",(int)s.pos.x,(int)s.pos.y,31);
            }
            foreach(Hit h in g.hits)
            {
                int x=(int)h.pos.x, y=(int)h.pos.y;
                if(h.time>24)
                {
                    Image(h.lightning?"Strike":"Burst",x,y-(h.lightning?34:0),h.lightning?99:72);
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
                Text(left?"P1  AZURE":(g.solo?"CPU  EMBER":"P2  EMBER"),x,8,color,1,false,2);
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
                    int bx=start+n*108, cd=w.cooldown[n];
                    Frame(bx,395,101,29,cd>0?Dim:color,Navy);
                    Image(Spells[n],bx+17,409,31);
                    Frame(bx+34,402,15,14,cd>0?Grey:color,Ink);
                    Text((left?"FGH":"JKL")[n].ToString(),bx+41,406,Paper);
                    Text(cd>0?((cd+5)/6*0.1).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture):Labels[n],
                         bx+74,406,cd>0?Grey:Paper);
                    Box(bx+4,421,93*(Duel.Recovery[n]-cd)/Duel.Recovery[n],2,color);
                }
            }
            Text("ESC",384,399,Gold); Text("PAUSE",384,413,Grey);
        }
        public void Draw(Duel g)
        {
            Array.Copy(art["Courtyard"].pixels,pixels,pixels.Length);
            foreach(V p in Duel.Columns) Image("Pillar",(int)p.x,(int)p.y-18);
            if(g.mode==ScreenMode.Title) { Menu(g); return; }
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
            HUD(g);
            switch(g.mode)
            {
                case ScreenMode.Countdown:
                    Band("READY   "+((g.remaining+44)/45),200,200);
                    Frame(244,244,280,30,Gold,Ink);
                    Text(g.solo?"WASD TO MOVE   /   AIM IS AUTOMATIC":"P1  WASD    /    P2  ARROWS    /    AUTO AIM",384,256,Paper);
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
                    Text("P1   WASD",277,167,Blue,1,true,2);
                    Text("P2   ARROWS",491,167,Red,1,true,2);
                    string[] tips={"14 DAMAGE   /   BLOCKED BY STONE","32 DAMAGE   /   DODGE THE RING","BLOCK ALL HITS FOR 0.87 SECONDS"};
                    for(int n=0;n<3;n++)
                    {
                        int y=199+n*29;
                        Image(Spells[n],214,y+3,29);
                        Text("FGH"[n].ToString(),240,y,Blue);
                        Text("JKL"[n].ToString(),259,y,Red);
                        Text(Labels[n],295,y,Gold);
                        Text(tips[n],341,y,Paper,1,false);
                    }
                    Text("AUTO AIM    /    HOLD A KEY TO REPEAT",384,285,Grey);
                    Text("ENTER   RESUME      M   MAIN MENU",384,320,Paper,1,true,2);
                    break;
                case ScreenMode.Result:
                    Darken();
                    Frame(207,135,354,162,Bronze,Ink);
                    Image("Portal",384,136,54);
                    Text((g.winner==0?"AZURE":"EMBER")+" WINS!",384,175,Gold,3);
                    Text(g.score[0]+"  -  "+g.score[1],384,211,Paper,2);
                    Text("ENTER   REMATCH",384,249,Paper,1,true,2);
                    Text("M   MAIN MENU",384,269,Grey,1,true,2);
                    break;
            }
        }
    }
}
