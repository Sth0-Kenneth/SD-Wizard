using System;

namespace Sunspire
{
    public partial class ArenaView
    {
        const int Violet=0xc99aff, Mint=0x8df6bf;
        static readonly string[] Tips={
            "HOLD TO CHARGE. FIREBALL KNOCKS GOBLINS BACK.",
            "HOLD LEFT CLICK TO BURN ENEMIES OVER TIME.",
            "HOLD LEFT CLICK TO SLOW ENEMIES FOR ONE SECOND.",
            "SHARDS CAUSE BLEEDING AND INTERCEPT ROCKS.",
            "CALL LIGHTNING ON A GROUP BEHIND COVER.",
            "BLOCK ATTACKS FOR A LITTLE UNDER A SECOND."
        };
        void GateMenu(Duel g)
        {
            Darken();
            if(g.mode==ScreenMode.Loadout) { SpellMenu(g); return; }
            Frame(108,47,552,338,Bronze,Ink);
            Frame(112,51,544,330,Dim,Navy);
            Star(146,85,8,Gold); Star(622,85,8,Gold);
            Text("THE SHATTERED COURTYARD",384,75,Gold,2,true,3);
            Text(g.chapter==1?"01    /    THE OUTER GATE":"02    /    THE SHATTERED SANCTUM",384,107,Paper,1,true,3);
            if(g.mode==ScreenMode.Campaign) {
                for(int i=0;i<(g.networkAvailable?2:1);i++) {
                    bool focus=(i==1)==g.gateLan;
                    Frame(156,151+i*57,226,45,focus?Paper:Dim,focus?Gold:Ink);
                    Text(i==0?"SOLO":"LAN CO-OP",269,166+i*57,focus?Ink:Grey,2);
                }
                if(g.gateLan) {
                    Image("Blue",470,197,96); Image("Red",560,197,96);
                    Text("TWO PCS / ONE NETWORK",515,260,Paper);
                } else {
                    Image(g.ember?"Red":"Blue",515,191,128);
                    Text(g.ember?"EMBER":"AZURE",515,258,g.ember?Red:Blue,2);
                }
                ControlGuide(130,286,508,86);
                Text(g.gateLan?"HOST CHOOSES LEVEL    /    GUEST PLAYS EMBER":"CLICK WIZARD OR USE LEFT / RIGHT",384,304,Gold,1,true,2);
                Text(g.unlocked?"1   OUTER GATE      2   SANCTUM":"SANCTUM LOCKED    /    CLEAR THE OUTER GATE",384,326,g.unlocked?Mint:Grey,1,true,2);
                Text("UP / DOWN   MODE       ENTER   SPELLS       ESC   BACK",384,353,Paper,1,true,2);
            }
        }

        void SpellMenu(Duel g)
        {
            Frame(78,19,612,393,Bronze,Ink);
            Frame(82,23,604,385,Dim,Navy);
            Star(160,50,8,Gold); Star(608,50,8,Gold);
            Text("CHOOSE THREE SPELLS",384,43,Gold,2,true,2);
            for(int i=0;i<3;i++) {
                int x=Duel.SlotX(i),k=g.loadout[i];
                bool focus=g.pickSlot==i;
                Frame(x,76,170,103,focus?Gold:Dim,focus?0x332641:Ink);
                Text("SLOT "+(i+1),x+85,85,focus?Gold:Grey,1,true,2);
                Frame(x+144,82,19,18,focus?Gold:Dim,Navy);
                Text(g.controls[4+i].ToString(),x+153,88,Paper);
                Image(Spells[k],x+85,122,57);
                Text(Labels[k],x+85,153,focus?Gold:Paper,2);
            }
            int preview=g.previewSpell>=0?g.previewSpell:g.loadout[g.pickSlot];
            Text(Tips[preview],384,193,Paper,1,true,2);
            for(int k=0;k<Spells.Length;k++) {
                int x=Duel.SpellX(k),slot=Array.IndexOf(g.loadout,k);
                bool hover=g.previewSpell==k;
                Frame(x,215,86,75,hover?Paper:slot>=0?Blue:Dim,hover?0x453451:Ink);
                Image(Spells[k],x+43,244,49);
                Text(Labels[k],x+43,273,hover?Gold:Paper);
                if(slot>=0) {
                    Frame(x+4,219,15,15,Blue,Navy);
                    Text((slot+1).ToString(),x+11,223,Blue);
                }
            }
            ControlGuide(105,306,558,88);
            Text("CLICK A SLOT THEN A SPELL    /    EQUIPPED SPELLS SWAP",384,319,Paper,1,true,2);
            Text("LEFT / RIGHT   SLOT       UP / DOWN   SPELL",384,338,Grey,1,true,2);
            Frame(187,355,204,29,Paper,Gold);
            Text(g.gateLan?"ENTER  LAN LOBBY":"ENTER  START",289,366,Ink,1,true,2);
            Frame(405,355,176,29,Dim,Navy);
            Text("ESC  BACK",493,366,Paper,1,true,2);
        }

        void DrawGoblin(Goblin e)
        {
            int x=(int)e.pos.x,y=(int)e.pos.y;
            bool left=e.windup>0?e.aim.x<x:e.motion.x<=0;
            if(e.windup>0) {
                V dir=(e.aim-e.pos).Unit;
                for(int i=10;i<(e.slinger?(e.aim-e.pos).Length:57);i+=8) {
                    V dot=e.pos+dir*i;
                    Diamond((int)dot.x,(int)dot.y,3,Ink);
                    Diamond((int)dot.x,(int)dot.y,2,Red);
                }
                if(e.slinger) Ring((int)e.aim.x,(int)e.aim.y,17,10,Red,2);
                else Ring(x,y,52,52,Red);
                Frame(x-6,y-48,13,13,Ink,Red);
                Text("!",x,y-45,Ink);
            }
            Ring(x,y+13,15,4,e.slow>0?Blue:Ink,2);
            int bob=e.motion.Length>.1f?clock/7%2:0;
            Image(e.slinger?"Slinger":"Raider",x,y-4-bob*2+(e.windup>0?3:0),44,left);
            StatusParticles(x,y,e.bleed,e.burn,e.slow,16);
            Frame(x-16,y-31,32,6,Ink,Navy);
            Box(x-14,y-29,28*e.life/e.maximum,2,e.hurt>0?Paper:e.slow>0?Blue:Red);
        }

        // Sort a separate draw list by ground contact, keeping simulation order intact.
        struct Layer { public float y; public int id; public V column; }
        readonly System.Collections.Generic.List<Layer> layers=new System.Collections.Generic.List<Layer>();
        void DrawActors(Duel g)
        {
            Gate gate=g.gate;
            layers.Clear();
            foreach(V p in gate==null?Duel.Columns:gate.pillars)
                layers.Add(new Layer{y=p.y,id=-1,column=p});
            if(gate!=null) for(int i=0;i<gate.enemies.Count;i++)
                layers.Add(new Layer{y=gate.enemies[i].pos.y,id=i+2});
            for(int i=0;i<g.players.Length;i++) layers.Add(new Layer{y=g.players[i].pos.y,id=i});
            layers.Sort((a,b)=>a.y==b.y?a.id.CompareTo(b.id):a.y.CompareTo(b.y));
            foreach(Layer layer in layers) {
                int i=layer.id;
                if(i<0) {
                    V p=layer.column;
                    if(gate!=null) Ring((int)p.x,(int)p.y+14,28,9,Ink,4);
                    Image("Pillar",(int)p.x,(int)p.y-(gate==null?18:24),gate==null?0:64);
                    continue;
                }
                if(i>=2) {
                    Goblin e=gate.enemies[i-2];
                    if(e.boss) DrawDragon(gate.dragon);
                    else DrawGoblin(e);
                    continue;
                }
                Wizard w=g.players[i];
                if(gate==null) {
                    Fighter(w,i,g.players[0].pos.x>g.players[1].pos.x);
                    continue;
                }
                falling=600-gate.down[i];
                Fighter(w,g.Hero(i),g.Hero(i)==1,i);
                int x=(int)w.pos.x,y=(int)w.pos.y;
                if(w.life>0) continue;
                if(gate.down[i]>0) {
                    Ring(x,y,52,52,Mint,2);
                    if(gate.rescue[i]>0) Image(Fx(14,clock/4%16),x,y,80);
                    Frame(x-45,y-60,90,24,Gold,Ink);
                    Text(Tr("REVIVE ")+((gate.down[i]+59)/60)+" S",x,y-55,Mint);
                    Box(x-40,y-43,80*gate.rescue[i]/120,3,Mint);
                } else {
                    Frame(x-50,y-53,100,18,Dim,Ink);
                    Text("BACK AT GATE",x,y-48,Grey);
                }
            }
        }

        void DrawGate(Duel g)
        {
            Gate gate=g.gate;
            Wizard local=g.players[g.Local];
            zoom=gate.Zoom;
            origin=gate.Camera(local.pos);
            Art map=art[gate.sanctum?"Sanctum":"EastRoad"];
            for(int y=0;y<H;y++) {
                int src=((int)origin.y+(int)(y*zoom))*map.w+(int)origin.x;
                if(zoom==1) Array.Copy(map.pixels,src,pixels,y*W,W);
                else for(int x=0;x<W;x++) pixels[y*W+x]=map.pixels[src+(int)(x*zoom)];
            }
            foreach(V p in gate.heals) {
                int x=(int)p.x,y=(int)p.y;
                Diamond(x,y,23,Ink); Diamond(x,y,20,Mint); Diamond(x,y,16,0x11745a);
                Box(x-10,y-3,21,7,Paper); Box(x-3,y-10,7,21,Paper);
            }
            if(!gate.sanctum) {
                if(gate.wave==2 || g.mode!=ScreenMode.Rest) Barrier(2048,512,false);
                if(gate.wave==1 || g.mode!=ScreenMode.Rest) Barrier(3968,512,false);
            } else if(gate.fighting) Barrier(832,713,true);
            if(g.mode==ScreenMode.Rest) {
                int x=(int)gate.Exit.x,y=(int)gate.Exit.y;
                Ring(x,y,80,80,Ink,4); Ring(x,y,80,80,Gold,2);
                Star(x,y,16,Gold);
                Frame(x-30,y-53,60,16,Gold,Ink);
                Text(gate.sanctum?"IGNIS":gate.wave==1?"CROSS":japanese?"FRAGMENT":"SHARD",x,y-48,Gold);
            }
            if(g.portals.Count>0) {
                Ring(1730,640,40,40,Violet,2);
                Image(Fx(15,clock/5%16),1730,640,79);
            }
            foreach(Storm s in g.storms) {
                Ring((int)s.pos.x,(int)s.pos.y,Duel.Radius,Duel.Radius,Ink,4);
                Ring((int)s.pos.x,(int)s.pos.y,Duel.Radius,Duel.Radius,Gold,2);
                int r=Duel.Radius*s.wait/35;
                Ring((int)s.pos.x,(int)s.pos.y,r,r,Paper,2);
            }
            DrawActors(g);
            Effects(g);
            if(local.destination.x>0) Ring((int)local.destination.x,(int)local.destination.y,10,6,Gold,2);
            if(!g.solo) {
                Wizard ally=g.players[1-g.Local];
                Marker(ally.pos,ally.life>0?"ALLY":gate.down[1-g.Local]>0?"REVIVE":japanese?"FALLEN":"DOWN",Mint);
            }
            if(g.mode==ScreenMode.Duel && gate.enemies.Count>0)
                Marker(gate.Target(local.pos,Spell.Strike),gate.fighting?"IGNIS":"FOE",Red);
            if(g.mode==ScreenMode.Rest) Marker(gate.Exit,gate.sanctum?"SOUTH":"EAST",Gold);
            zoom=1;origin=new V();
            HUD(g);
            if(!g.Exchanging) DrawCursor(g);
            if(gate.fighting && g.mode==ScreenMode.Duel) BossBar(gate.dragon);
            if(!g.solo && gate.down[1-g.Local]>0) {
                Frame(254,99,260,18,Mint,Ink);
                Text(Tr("REVIVE PARTNER    /    ")+((gate.down[1-g.Local]+59)/60)+" S",384,105,Mint);
            }
            bool ready=gate.ready[g.Local];
            if(g.mode==ScreenMode.Duel) {
                if(!gate.sanctum && g.ticks<170) {
                    Frame(199,354,370,24,Dim,Ink);
                    Text(gate.wave==1?"USE PILLARS TO BLOCK ROCKS    /    DODGE RED ATTACKS":"LAST WAVE   /   DEFEAT THE GOBLINS TO BREAK THE SEAL",384,363,Paper);
                }
                return;
            }
            if(g.mode==ScreenMode.Rest) {
                if(g.Exchanging) {
                    Frame(80,263,608,136,Violet,Ink);
                    Text("CLICK A SLOT THEN A REPLACEMENT    /    WALK AWAY TO SKIP",384,275,Paper,1,true,2);
                    Text("REPLACE",138,308,Gold);
                    Text("WITH",138,354,Mint);
                    int[] options=Duel.Alternatives(local);
                    for(int row=0;row<2;row++) for(int i=0;i<3;i++) {
                        int x=Duel.ExchangeX(i),y=Duel.ExchangeY(row);
                        int kind=row==0?local.spells[i]:options[i];
                        bool selected=row==0 && local.selected==i;
                        bool hover=g.cursor.x>=x && g.cursor.x<x+120 && g.cursor.y>=y && g.cursor.y<y+40;
                        Frame(x,y,120,40,hover?Paper:selected?Gold:row==1?Mint:Dim,selected?0x453451:Navy);
                        Image(Spells[kind],x+22,y+20,39);
                        Text(Labels[kind],x+77,y+9,selected?Gold:Paper);
                        Text(g.controls[(row==0?4:7)+i].ToString(),x+77,y+25,row==0?Gold:Mint);
                    }
                } else {
                    string task=gate.sanctum?"FOLLOW THE CAUSEWAY SOUTH TO IGNIS":gate.wave==1?
                        (gate.swapped[g.Local]?"SPELL SWAPPED    /    GO EAST":"GO EAST    /    OPTIONAL SPELL SWAP AT THE PORTAL"):
                        "RECOVER THE SHARD AT THE EAST EXIT";
                    if(!g.solo && gate.AtExit(local.pos)) task=gate.down[1-g.Local]>0?"RESCUE YOUR PARTNER OR WAIT FOR THE TIMER":"WAITING FOR PARTNER AT THE GATE";
                    if(local.life==0) task="YOUR PARTNER CAN BRING YOU THROUGH THE GATE";
                    Frame(183,354,402,24,Gold,Ink);
                    Text(task,384,362,Paper);
                }
                return;
            }
            if(g.mode==ScreenMode.Paused) {
                PauseMenu(g);
                return;
            }
            bool intro=g.mode==ScreenMode.Intro,won=g.mode==ScreenMode.Clear;
            int color=won?Mint:intro?Gold:Red;
            Frame(80,247,608,127,color,Ink);
            Frame(88,255,99,111,Dim,Navy);
            if(won) {
                Diamond(138,310,31,Bronze); Diamond(138,310,27,Gold);
                Diamond(138,310,22,0x1c7e91); Diamond(138,310,15,Mint); Star(138,310,12,Paper);
            } else Image(g.Hero(0)==1?"Red":"Blue",138,310,96);
            Text(intro?(gate.sanctum?"THE SHATTERED SANCTUM":"THE OUTER GATE"):won?"THE RIFT IS SEALED":"PARTY FALLEN",206,268,color,2,false);
            Text(intro?(gate.sanctum?"THE SHARD IS HOT. IGNIS IS CLOSE.":"OUR DUEL SHATTERED THE WARDSTONE!"):
                won?"IGNIS FALLS. THE WARDSTONE BURNS BLUE.":"THE RIFT STILL BURNS.",206,301,Paper,1,false,2);
            Text(intro?(gate.sanctum?"CROSS THE CAUSEWAY AND USE THE PILLARS TO BLOCK HIS FIRE.":
                g.solo?"GET THE SHARD BACK FROM THE GOBLINS.":"AZURE   /   EMBER! TRUCE UNTIL WE SEAL THAT RIFT."):
                won?(g.solo?"THE ACADEMY IS SAFE.":"EMBER   /   LET US CALL THAT DUEL A DRAW."):"RETRY FROM THE START OF THIS LEVEL WITH FULL HP.",206,319,Grey,1,false);
            Text(ready?"WAITING FOR PARTNER":intro?"ENTER   CONTINUE      ESC   LEAVE":
                won?"ENTER   REPLAY BOSS      ESC   LEAVE":"ENTER   RETRY LEVEL      ESC   LEAVE",206,348,color,1,false,2);
        }
    }
}
