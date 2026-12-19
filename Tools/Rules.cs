using System;
namespace Sunspire
{
    static class Rules
    {
        static void Assert(bool ok,string label) { if(!ok) throw new Exception("Failed: "+label); }
        static void Run(Duel game,int count,Keys a=Keys.None,Keys b=Keys.None)
        {
            for(int i=0;i<count;i++) game.Step(a,b);
        }
        static Duel Open()
        {
            Duel game=new Duel();
            game.Start(false);
            Run(game,135);
            return game;
        }
        public static void Check()
        {
            Duel g=Open();
            foreach(Wizard p in g.players) Assert(new System.Collections.Generic.HashSet<int>(p.spells).Count==3,"random hand");
            Wizard a=g.players[0], b=g.players[1];
            a.pos.y=152;
            g.Step(0,0,new Pointer{destination=new V(630,152)});
            for(int i=0;i<240;i++) {
                g.Step(0,0);
                foreach(V c in Duel.Columns) Assert((a.pos-c).Length>=34.99f,"pillar path");
            }
            Assert((a.pos-new V(630,152)).Length<0.01,"arrival");
            g=Open(); a=g.players[0]; b=g.players[1];
            a.spells=new[]{0,1,4}; b.spells=new[]{0,2,5};
            Pointer cast=new Pointer{aim=b.pos,chargeKey=1};
            for(int i=0;i<90;i++) g.Step(0,0,cast);
            Assert(a.charge==72 && g.shots.Count==0,"charge cap");
            cast.chargeKey=0;
            g.Step(0,0,cast);
            Assert(g.shots[0].damage==42,"release");
            Run(g,80);
            Assert(b.life==58,"damage");
            cast.down=true; cast.slot=2;
            for(int i=0;i<25;i++) g.Step(0,0,cast);
            Assert(g.shots.Count==2 && g.shots[0].ttl==4,"spray");
            Run(g,40);
            Assert(g.shots.Count==0,"spray ends");
            g=Open();
            g.players[0].spells=new[]{0,2,4};
            g.players[1].spells=new[]{0,2,5};
            cast=new Pointer{slot=1,chargeKey=1,aim=g.players[1].pos};
            for(int i=0;i<6;i++) g.Step(0,0,cast);
            g.Step(0,0);
            Assert(g.shots.Count==0 && g.players[0].charge==0,"tap only selects");
            cast.chargeKey=0; cast.down=true;
            for(int i=0;i<36;i++) g.Step(0,0,cast);
            Assert(g.shots.Count==1 && g.shots[0].damage==14 && g.players[0].charge==0,"mouse shot");
            g=Open();
            g.players[0].spells=new[]{0,2,4};
            g.players[1].spells=new[]{0,2,5};
            Run(g,20,Keys.Bolt,Keys.Bolt);
            Run(g,35);
            Assert(g.shots.Count==0 && g.hits[0].label=="CLASH","spell collision");
            Run(g,35,Keys.Ward,Keys.Ward);
            Assert(g.players[1].life==100 && g.hits.Exists(h=>h.label=="BLOCK"),"ward");
            Run(g,1500);
            Assert(g.portals.Count==3,"maximum portals");
            a=g.players[0];
            a.pos=g.portals[0];
            g.Step(0,0,new Pointer{slot=2});
            Assert(g.portals.Count==2 && a.spells[0]==0 && a.spells[2]==4 &&
                a.spells[1]!=2 && a.spells[1]!=0 && a.spells[1]!=4,"reroll selected");
            Run(g,500);
            Assert(g.portals.Count==3,"portal respawn");
            int ticks=g.ticks;
            Run(g,1,Keys.Back); Run(g,50);
            Assert(g.mode==ScreenMode.Paused && g.ticks==ticks,"pause");
            Run(g,1,Keys.Enter); Run(g,3600-g.ticks+104);
            Assert(g.round==2 && g.score[0]==0 && g.score[1]==0,"timed draw");
            g=Open(); g.players[0].spells=new[]{3,1,4};
            for(int i=0;i<1600;i++) g.Step(i%30==0?Keys.Bolt:Keys.None,Keys.None);
            Assert(g.mode==ScreenMode.Result && g.score[0]==2,"victory");
            Run(g,1,Keys.Enter);
            Assert(g.mode==ScreenMode.Countdown && g.score[0]==0,"rematch");
        }
    }
}
