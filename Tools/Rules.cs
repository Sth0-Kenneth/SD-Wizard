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
            Run(g,35,Keys.Strike,Keys.Ward);
            Assert(g.players[1].life==100 && g.hits[0].label=="BLOCK","ward");
            Run(g,35,Keys.None,Keys.Strike);
            Assert(g.players[0].life==68,"lightning");
            Run(g,1,Keys.Back);
            int tick=g.ticks;
            Run(g,100,Keys.Left);
            Assert(g.mode==ScreenMode.Paused && tick==g.ticks,"pause");
            Run(g,1,Keys.Enter);
            Assert(g.mode==ScreenMode.Duel,"resume");
            g=Open();
            Run(g,35,Keys.Strike,Keys.Down);
            Assert(g.players[1].life==100 && g.hits[0].label=="MISS","dodge");
            g=Open();
            g.players[0].pos.y=g.players[1].pos.y=152;
            Run(g,100,Keys.Bolt);
            Assert(g.players[1].life==100 && g.shots.Count<=1,"cover");
            Run(g,80,Keys.Right);
            Assert(g.players[0].pos.x<=221,"solid pillar");
            g=Open();
            Run(g,180,Keys.Left,Keys.Right);
            Assert(g.players[0].pos.x==80 && g.players[1].pos.x==688,"bounds");
            g=Open();
            Run(g,440,Keys.Bolt,Keys.Bolt);
            Assert(g.score[0]==0 && g.score[1]==0 && g.round==2,"draw");
            g=Open();
            Run(g,3600);
            Assert(g.mode==ScreenMode.RoundOver && g.winner==-1,"time limit");
            g=Open();
            Run(g,1300,Keys.Bolt|Keys.Strike);
            Assert(g.mode==ScreenMode.Result && g.score[0]==2,"match");
            Run(g,1,Keys.Enter);
            Assert(g.mode==ScreenMode.Countdown && g.score[0]==0 && g.players[0].life==100,"rematch");
            Run(g,1,Keys.Back); Run(g,1,Keys.Menu);
            Assert(g.mode==ScreenMode.Title,"main menu");
            Run(g,1,Keys.Two); Run(g,425);
            Assert(g.solo && g.players[0].life<100,"practice opponent");
        }
    }
}
