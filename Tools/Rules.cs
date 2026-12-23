using System;
namespace Sunspire
{
    static class Rules
    {
        static void Assert(bool ok,string label) { if(!ok) throw new Exception("Failed: "+label); }
        internal static void Simulate(this Duel game,Keys input,Keys opponent,Pointer pointer=default(Pointer))
        {
            game.scriptedOpponent=opponent;
            try { game.Step(input,pointer); }
            finally { game.scriptedOpponent=null; }
        }
        static void Run(Duel game,int count,Keys a=Keys.None,Keys b=Keys.None)
        {
            for(int i=0;i<count;i++) game.Simulate(a,b);
        }
        static Duel Open()
        {
            Duel game=new Duel();
            game.StartPractice();
            Run(game,135);
            return game;
        }
        static Shot Impact(Spell kind,V position)
        {
            return new Shot{kind=(int)kind,owner=0,pos=position-new V(6,0),speed=new V(6,0),radius=8,damage=1,ttl=5};
        }
        static void SpellRules()
        {
            Duel game=Open();
            Wizard target=game.players[1];
            V start=target.pos;
            game.shots.Add(Impact(Spell.Fireball,start));
            Run(game,1);
            Assert((target.pos-start).Length==0,"fireball cannot push wizard");
            game.shots.Add(Impact(Spell.Shard,target.pos));
            game.shots.Add(Impact(Spell.Flame,target.pos));
            Run(game,1);
            Assert(target.life==97 && target.bleed==90 && target.burn==90,"status application");
            Run(game,90);
            Assert(target.life==88 && target.bleed==0 && target.burn==0,"status damage and expiry");
            target.shield=2;
            game.shots.Add(Impact(Spell.Shard,target.pos));
            Run(game,1);
            Assert(target.life==88 && target.bleed==0,"ward blocks bleed");
            game.shots.Add(Impact(Spell.Frost,target.pos));
            Run(game,1);
            Assert(target.slow==60,"frost slow");
            Run(game,60);
            Assert(target.slow==0,"slow ends");
            game.BeginGate(new[]{0,1,2},null);
            game.StepGate(new GateInput{confirm=true},new GateInput());
            Goblin enemy=game.gate.enemies[0];
            enemy.pos=new V(550,515);
            game.shots.Add(Impact(Spell.Fireball,enemy.pos));
            Run(game,10);
            Assert(enemy.pos.x>550 && enemy.pos.x<=564.01f,"knockback stops at pillar");
            game.shots.Add(Impact(Spell.Shard,enemy.pos));
            game.shots.Add(Impact(Spell.Flame,enemy.pos));
            game.shots.Add(Impact(Spell.Frost,enemy.pos));
            Run(game,1);
            Assert(enemy.bleed>0 && enemy.burn>0 && enemy.slow>0,"campaign effects");
            game.gate.enemies.Clear();
            Run(game,1);
            game.players[0].pos=game.portals[0];
            var pointer=new Pointer();
            Keys keys=Keys.None;
            Assert(game.SpellClick(380,310,ref pointer,ref keys) && pointer.slot==2,"mouse exchange slot");
            game.Step(keys,pointer);
            pointer.ClearEdges();
            Assert(game.SpellClick(500,350,ref pointer,ref keys) && keys==Keys.Ward,"mouse exchange option");
            game.Step(keys,pointer);
            Assert(game.players[0].spells[1]==5 && !game.Exchanging,"mouse exchange complete");
        }
        static void GateRules()
        {
            var yes=new GateInput{confirm=true};
            var idle=new GateInput();
            var g=new Duel();
            int saves=0;
            g.saveUnlock=delegate { saves++; };
            g.BeginGate(new[]{1,4,5},null);
            g.StepGate(yes,idle);
            Assert(g.players.Length==1 && g.gate.enemies.Count==3,"solo start");
            for(int t=0;t<12000 && g.mode!=ScreenMode.Clear && g.mode!=ScreenMode.Wipe;t++)
                g.StepGate(Editor.GateCheck.Drive(g),idle);
            Assert(g.mode==ScreenMode.Clear,"solo "+g.mode+" level "+g.chapter+" hp "+g.players[0].life+
                " enemies "+g.gate.enemies.Count+" tick "+g.ticks+" pos "+g.players[0].pos.x+","+g.players[0].pos.y+
                " dragon "+(g.gate.dragon==null?0:g.gate.dragon.body.life));
            Assert(saves==1 && g.unlocked && g.chapter==2,"unlock");
            g.StepGate(yes,idle);
            Assert(g.mode==ScreenMode.Rest && g.chapter==2,"boss replay");
            g.players[0].pos=g.gate.Exit;
            g.StepGate(idle,idle);
            Run(g,3600);
            Assert(g.mode==ScreenMode.Wipe,"solo defeat");
            g.StepGate(yes,idle);
            Assert(g.mode==ScreenMode.Rest && g.players[0].life==100 && !g.gate.fighting,"causeway retry");
            g.chapter=1;
            g.BeginGate(new[]{0,1,5},new[]{3,4,2});
            g.StepGate(yes,idle);
            Assert(g.mode==ScreenMode.Intro,"wait for partner");
            g.StepGate(idle,yes);
            Assert(g.gate.enemies.Count==4 && g.gate.enemies[0].life==38,"scaled wave");
            Wizard a=g.players[0],b=g.players[1];
            g.shots.Add(new Shot{owner=0,damage=14,pos=b.pos,ttl=20,radius=8});
            g.shots.Add(new Shot{owner=1,damage=11,pos=b.pos,ttl=20,radius=7});
            g.StepGate(idle,idle);
            Assert(b.life==100 && g.shots.Count==2,"allied shots pass");
            g.shots.Clear();
            g.shots.Add(new Shot{owner=2,pos=g.gate.pillars[0],ttl=20,radius=6});
            g.StepGate(idle,idle);
            Assert(g.shots.Count==0,"cover");
            g.shots.Add(new Shot{owner=2,pos=b.pos,ttl=20,radius=6,damage=100});
            g.StepGate(idle,idle);
            Assert(b.life==0 && g.gate.down[1]==600,"downed");
            g.gate.enemies.Clear();
            a.pos=b.pos;
            for(int i=0;i<119;i++) g.StepGate(idle,idle);
            Assert(b.life==0 && g.gate.rescue[1]==119,"rescue timing");
            g.StepGate(idle,idle);
            Assert(b.life==30 && g.gate.down[1]==0,"revive");
            a.pos=g.portals[0];
            g.StepGate(new GateInput(Keys.Bolt,new Pointer{slot=3},false),idle);
            Assert(a.spells[2]==2 && g.gate.swapped[0],"chosen swap");
            a.pos=g.gate.Exit;
            g.StepGate(yes,yes);
            Assert(g.gate.wave==1,"both players required");
            b.life=0; g.gate.down[1]=600;
            for(int i=0;i<600;i++) g.StepGate(idle,idle);
            Assert(b.life==30 && g.gate.wave==2 && g.gate.enemies.Count==6,"return after missed rescue");
            Assert(g.gate.Clamp(new V(100,640)).x>2048,"gate closed");
            a.life=20;a.pos=g.gate.heals[0];g.StepGate(idle,idle);
            Assert(a.life==55,"healing drop");
            g.gate.enemies.Clear();
            g.StepGate(idle,idle);
            a.pos=b.pos=g.gate.Exit;
            g.StepGate(idle,idle);
            Assert(g.chapter==2 && g.players[0].life==55 && g.players[0].spells[2]==2,"carry health and hand");
            g.StepGate(yes,yes);
            a=g.players[0]; b=g.players[1];
            a.pos=b.pos=g.gate.Exit;
            g.StepGate(idle,idle);
            Assert(g.gate.dragon.body.life==1100 && g.gate.Zoom>1,"LAN boss");
            Assert(g.gate.Clamp(new V(1024,150)).y>=805,"arena seal");
            Dragon dragon=g.gate.dragon;
            dragon.body.pos=new V(776,975);
            dragon.aim=new V(0,1);
            dragon.action=Attack.Breath;
            dragon.timer=61;
            a.pos=new V(776,1240);
            b.pos=new V(776,1060);
            g.StepGate(idle,idle);
            Assert(a.life==55 && b.life==20,"pillar blocks the sweep");
            dragon.action=Attack.Dive;
            dragon.landing=a.pos;
            dragon.timer=1;
            dragon.body.airborne=true;
            a.shield=10;
            g.StepGate(idle,idle);
            Assert(a.life==55 && !dragon.body.airborne && dragon.fireTime>0,"ward during dive");
            dragon.body.life=549;
            dragon.sequence=3;
            dragon.timer=1;
            g.StepGate(idle,idle);
            Assert(dragon.action==Attack.Meteors && dragon.marks.Count==6,"phase two meteors");
            dragon.timer=1;
            g.StepGate(idle,idle);
            Assert(dragon.action==Attack.Pursue,"meteor recovery");
            a.life=b.life=0;
            g.StepGate(idle,idle);
            Assert(g.mode==ScreenMode.Wipe,"party wipe");
            g.StepGate(yes,yes);
            Assert(g.players[0].life==100 && g.players[1].life==100 && g.gate.wave==1,"party retry");
        }
        public static void CheckOutput()
        {
            // Exercise waveOut without changing the system volume or making noise.
            using(var signaled=new System.Threading.ManualResetEvent(false)) {
                int calls=0;
                using(var device=new WaveOutput(block=>{
                    if(++calls>=10) signaled.Set();
                })) Assert(signaled.WaitOne(3000),"Windows audio output did not recycle buffers");
            }
        }
        static void SoundRules()
        {
            var g=new Duel{mode=ScreenMode.Settings};
            string saved="";
            g.saveControls=s=>saved=s;
            g.Step(g.MenuPointer(505,318,true));
            Assert(g.volume==50 && !g.muted,"SFX mouse level");
            g.Step(Keys.Right);
            Assert(g.volume==60,"SFX keyboard level");
            g.Step(g.MenuPointer(182,318,true));
            var restored=new Duel();
            restored.LoadControls(saved);
            Assert(restored.volume==60 && restored.muted,"SFX mute saved");
            restored.LoadControls("WASD123FGH|ja");
            Assert(restored.japanese && !restored.muted,"legacy preferences");
            foreach(Cue cue in Enum.GetValues(typeof(Cue))) {
                var client=new Duel{mode=ScreenMode.Settings};
                using(var audio=new BattleAudio(client,false)) {
                    short[] block=new short[8192];
                    client.Sound(cue);
                    audio.Mix(block);
                    Assert(Array.Exists(block,s=>Math.Abs((int)s)>500),"audible "+cue);
                    client.Step(client.MenuPointer(200,318,true));
                    audio.Mix(block);
                    Assert(!Array.Exists(block,s=>s!=0),"mute stops "+cue);
                }
            }
            for(int k=0;k<6;k++) {
                var match=Open();
                match.players[0].spells[0]=k;
                var heard=new System.Collections.Generic.List<Cue>();
                match.playSound=heard.Add;
                match.Simulate(0,0,new Pointer{aim=match.players[1].pos,down=true});
                Assert(heard.Count==1 && (int)heard[0]==k,"spell cast audio "+k);
                var remote=Open();
                heard.Clear();
                remote.playSound=heard.Add;
                remote.FrameSounds(match.players);
                remote.players=match.players;
                remote.FrameSounds(match.players);
                Assert(heard.Count==1 && (int)heard[0]==k,"network cast edge "+k);
            }
            var boss=new Duel{chapter=2};
            var played=new System.Collections.Generic.HashSet<Cue>();
            boss.playSound=cue=>played.Add(cue);
            boss.BeginGate(new[]{0,1,2},null);
            var idle=new GateInput();
            boss.StepGate(new GateInput{confirm=true},idle);
            boss.players[0].pos=boss.gate.Exit;
            boss.StepGate(idle,idle);
            var d=boss.gate.dragon;
            d.body.life=300;
            for(int i=0;i<4;i++) {
                d.action=Attack.Pursue; d.timer=1; d.sequence=i;
                boss.StepGate(idle,idle);
                if(d.action==Attack.Breath) d.timer=121;
                else d.timer=1;
                boss.StepGate(idle,idle);
            }
            d.body.life=0;
            boss.StepGate(idle,idle);
            foreach(Cue c in new[]{Cue.Roar,Cue.Volley,Cue.Breath,Cue.Dive,Cue.Land,Cue.Meteors,Cue.Defeat})
                Assert(played.Contains(c),"Ignis "+c);
        }
        public static void Check()
        {
            SoundRules();
            foreach(bool online in new[]{false,true}) {
                Duel menu=new Duel{networkAvailable=online};
                menu.Step(Keys.Up);
                Assert(menu.choice==menu.SettingsChoice,"wrap to settings");
                menu.Step(Keys.Down);
                Assert(menu.choice==0,"wrap to CPU");
                menu.Step(Keys.One);
                Assert(menu.mode==ScreenMode.Countdown && menu.solo,"CPU shortcut");
                menu=new Duel{networkAvailable=online};
                menu.Step(Keys.Two);
                Assert(online?menu.lobby:menu.mode==ScreenMode.Campaign,"second shortcut");
                menu=new Duel{networkAvailable=online};
                menu.Step(Keys.Three);
                Assert(!menu.lobby && menu.mode==(online?ScreenMode.Campaign:ScreenMode.Title),"third shortcut");
            }
            var mouse=new Duel{networkAvailable=true};
            mouse.MenuPointer(380,276,false);
            Assert(mouse.choice==2 && mouse.mode==ScreenMode.Title,"hover campaign");
            mouse.Step(mouse.MenuPointer(380,276,true));
            mouse.Step(0);
            mouse.Step(mouse.MenuPointer(220,170,true));
            Assert(mouse.mode==ScreenMode.Loadout && !mouse.gateLan,"click solo");
            mouse.Step(0);
            mouse.Step(mouse.MenuPointer(385,110,true));
            mouse.Step(mouse.MenuPointer(150,244,false));
            Assert(mouse.previewSpell==0 && mouse.loadout[1]==3,"preview spell");
            mouse.Step(mouse.MenuPointer(150,244,true));
            Assert(mouse.loadout[1]==0 && mouse.loadout[0]==3,"swap equipped spells");
            mouse.Step(mouse.MenuPointer(435,244,true));
            Assert(mouse.loadout[1]==3 && mouse.loadout[0]==0,"swap back");
            mouse.Step(mouse.MenuPointer(200,110,true));
            mouse.Step(mouse.MenuPointer(245,244,true));
            Assert(mouse.loadout[0]==1,"click spell");
            mouse.Step(mouse.MenuPointer(330,356,true));
            mouse.Step(0);
            mouse.Step(mouse.MenuPointer(250,350,true));
            mouse.Step(Keys.Back);
            mouse.Step(mouse.MenuPointer(300,125,true));
            mouse.Bind('I');
            Assert(mouse.mode==ScreenMode.Paused && mouse.Direction('I')==Keys.Up,"pause remap");
            mouse.Step(0);
            string settings=null;
            mouse.saveControls=delegate(string s) { settings=s; };
            for(int i=0;i<6;i++) {
                mouse.Step(mouse.MenuPointer(495,Duel.PauseRow(5+i)+8,true));
                Assert(mouse.binding==4+i,"spell button "+i);
                mouse.Bind("QERTYU"[i]);
                mouse.Step(0);
            }
            Assert(mouse.Slot('Q')==1 && mouse.Slot('E')==2 && mouse.Slot('R')==3 &&
                mouse.Direction('T')==Keys.Bolt && mouse.Direction('Y')==Keys.Strike && mouse.Direction('U')==Keys.Ward,"spell mapping");
            mouse.Step(mouse.MenuPointer(260,280,true));
            var restored=new Duel();
            restored.LoadControls(settings);
            Assert(restored.japanese && restored.controls==mouse.controls,"saved controls and language");
            restored.Step(restored.MenuPointer(650,25,true));
            Assert(!restored.japanese,"title language toggle");
            restored.Step(0);
            restored.Step(restored.MenuPointer(384,restored.TitleRow(restored.SettingsChoice)+12,true));
            Assert(restored.mode==ScreenMode.Settings,"open settings");
            restored.Step(0);
            restored.Step(restored.MenuPointer(250,280,true));
            Assert(restored.japanese && restored.mode==ScreenMode.Settings,"settings language");
            restored.Step(0);
            restored.Step(restored.MenuPointer(384,348,true));
            Assert(restored.mode==ScreenMode.Title && !restored.quit,"settings back");
            restored.binding=4; restored.Bind('T');
            Assert(restored.Slot('T')==1 && restored.Direction('Q')==Keys.Bolt,"swap duplicate bindings");
            mouse.Step(0);
            mouse.Step(mouse.MenuPointer(300,346,true));
            Assert(mouse.mode==ScreenMode.Title && mouse.gate==null,"exit campaign");
            foreach(int wave in new[]{1,2}) {
                var room=new Gate(null,null){wave=wave};
                foreach(V c in room.Obstacles) {
                    V pos=room.Clamp(c);
                    foreach(V other in room.Obstacles)
                        Assert((pos-other).Length>=Navigation.GateGap-.01f,"road obstacle");
                }
            }
            SpellRules();
            GateRules();
            Duel g=Open();
            foreach(Wizard p in g.players) Assert(new System.Collections.Generic.HashSet<int>(p.spells).Count==3,"random hand");
            Wizard a=g.players[0], b=g.players[1];
            a.pos.y=152;
            g.Simulate(0,0,new Pointer{destination=new V(630,152)});
            for(int i=0;i<240;i++) {
                g.Simulate(0,0);
                foreach(V c in Duel.Columns) Assert((a.pos-c).Length>=Navigation.DuelGap-.01f,"pillar path");
            }
            Assert((a.pos-new V(630,152)).Length<0.01,"arrival");
            g=Open(); a=g.players[0]; b=g.players[1];
            a.spells=new[]{0,1,4}; b.spells=new[]{0,2,5};
            Pointer cast=new Pointer{aim=b.pos,chargeKey=1};
            for(int i=0;i<90;i++) g.Simulate(0,0,cast);
            Assert(a.charge==72 && g.shots.Count==0,"charge cap");
            cast.chargeKey=0;
            g.Simulate(0,0,cast);
            Assert(g.shots[0].damage==42,"release");
            Run(g,80);
            Assert(b.life==58,"damage");
            cast.down=true; cast.slot=2;
            for(int i=0;i<25;i++) g.Simulate(0,0,cast);
            Assert(g.shots.Count==2 && g.shots[0].ttl==4,"spray");
            Run(g,40);
            Assert(g.shots.Count==0,"spray ends");
            g=Open();
            g.players[0].spells=new[]{0,2,4};
            g.players[1].spells=new[]{0,2,5};
            cast=new Pointer{slot=1,chargeKey=1,aim=g.players[1].pos};
            for(int i=0;i<6;i++) g.Simulate(0,0,cast);
            g.Simulate(0,0);
            Assert(g.shots.Count==0 && g.players[0].charge==0,"tap only selects");
            cast.chargeKey=0; cast.down=true;
            for(int i=0;i<36;i++) g.Simulate(0,0,cast);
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
            g.Simulate(0,0,new Pointer{slot=2});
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
            for(int i=0;i<1600;i++) g.Simulate(i%30==0?Keys.Bolt:Keys.None,Keys.None);
            Assert(g.mode==ScreenMode.Result && g.score[0]==2,"victory");
            Run(g,1,Keys.Enter);
            Assert(g.mode==ScreenMode.Countdown && g.score[0]==0,"rematch");
        }
    }
}
