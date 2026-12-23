using System;
using System.Collections.Generic;

namespace Sunspire
{
    // Local and LAN use the same 60 Hz simulation. No local clock, cursor or RNG in shared state.
    public struct GateInput
    {
        public Keys keys;
        public Pointer pointer;
        public bool confirm;
        public GateInput(Keys keys,Pointer pointer,bool confirm)
        {
            this.keys=keys;
            this.pointer=pointer;
            this.confirm=confirm;
        }

        public static GateInput Decode(int[] values)
        {
            if(values==null || values.Length!=6 || values[0]<0 || values[0]>2047 ||
                values[1]<0 || values[1]>3 || values[2]<0 || values[2]>=768 ||
                values[3]<0 || values[3]>=432 || values[4]<0 || values[4]>=768 ||
                values[5]<0 || values[5]>=432) throw new FormatException();
            int m=values[0];
            return new GateInput((Keys)(m&127),new Pointer {
                slot=values[1],aim=new V(values[2],values[3]),destination=new V(values[4],values[5]),
                down=(m&128)!=0,chargeKey=(m>>8)&3
            },(m&1024)!=0);
        }
    }

    public sealed class Goblin
    {
        public V pos,aim,motion;
        public bool slinger,boss,airborne,alert;
        public int life,maximum,cooldown,windup,slow,hurt,bleed,burn;
        public V knockback;
        public Goblin(int x,int y,bool ranged,bool coop)
        {
            pos=new V(x,y);
            slinger=ranged;
            maximum=life=ranged?(coop?30:20):(coop?38:25);
            cooldown=ranged?54:15;
        }
    }

    public sealed class Gate
    {
        public static readonly V[] West={new V(610,515),new V(1030,762),new V(1450,460)};
        public static readonly V[] East={new V(2540,735),new V(2880,475),new V(3280,810),new V(3660,555)};
        public static readonly V[] Columns={new V(776,1178),new V(1272,1178),new V(776,1638),new V(1272,1638)};
        // Solid scenery baked into EastRoad. Only actual columns stop spells.
        static readonly V[] WestObjects=Join(West,new V(280,481),new V(1180,481),new V(1790,481),
            new V(772,410),new V(772,820),new V(1140,392),new V(1140,829));
        static readonly V[] EastObjects=Join(East,new V(2300,481),new V(3160,481),new V(3700,468),
            new V(2628,840),new V(3556,392),new V(3556,829),new V(3800,829));
        static V[] Join(V[] columns,params V[] scenery)
        {
            var all=new List<V>(columns);
            all.AddRange(scenery);
            return all.ToArray();
        }
        public V[] pillars=West;
        public V[] Obstacles { get { return sanctum?pillars:wave==1?WestObjects:EastObjects; } }
        public bool sanctum,fighting;
        public readonly List<V> heals=new List<V>();
        public Dragon dragon;
        public int elapsed;
        public V Exit { get { return sanctum?new V(1024,684):new V(wave==1?1976:3896,640); } }
        public bool AtExit(V p) { return (p-Exit).Length<=80; }
        public float Zoom { get { return fighting?1.25f:1; } }
        public V Camera(V p)
        {
            float w=768*Zoom,h=432*Zoom;
            if(fighting) {
                // Keep the wizard in the middle band and look slightly toward Ignis.
                V delta=dragon.focus-p;
                p.x+=Math.Max(-125,Math.Min(125,delta.x*.42f));
                p.y+=Math.Max(-98,Math.Min(98,delta.y*.5f))-18;
            }
            return new V((int)Math.Max(0,Math.Min((sanctum?2048:4096)-w,p.x-w/2)),
                         (int)Math.Max(0,Math.Min((sanctum?2304:1280)-h,p.y-h/2)));
        }
        public bool InRoom(V p)
        {
            if(sanctum) return p.x>=150 && p.x<=1898 && p.y>=704 && p.y<=2112;
            return p.x>=(wave==1?0:2080) && p.x<=(wave==1?2016:3936) && p.y>=290 && p.y<=980;
        }
        public V Clamp(V p,int gap=Navigation.GateGap)
        {
            if(!sanctum) {
                p.x=Math.Max(wave==1?80:2112,Math.Min(wave==1?1984:3904,p.x));
                p.y=Math.Max(359,Math.Min(882,p.y));
            } else if(!fighting) {
                p.x=Math.Max(870,Math.Min(1178,p.x));
                p.y=Math.Max(100,Math.Min(695,p.y));
            } else {
                int inset=gap-Navigation.GateGap;
                p.y=Math.Max(805+inset,Math.Min(1930-inset,p.y));
                float edge=Math.Max(230+inset,510+2*inset-Math.Min(p.y-805,2011-p.y));
                p.x=Math.Max(edge,Math.Min(2048-edge,p.x));
            }
            foreach(V c in Obstacles) {
                V d=p-c;
                if(d.Length>=gap) continue;
                p=c+d.Unit*gap;
                // Project along the boundary if a bush meets the edge of the road.
                if(!sanctum && (p.y<359 || p.y>882)) {
                    p.y=Math.Max(359,Math.Min(882,p.y));
                    p.x=c.x+(d.x<0?-1:1)*(float)Math.Sqrt(gap*gap-(p.y-c.y)*(p.y-c.y));
                }
            }
            return p;
        }
        public readonly List<Goblin> enemies=new List<Goblin>();
        public readonly int[] down=new int[2], rescue=new int[2];
        public readonly bool[] ready=new bool[2], swapped=new bool[2];
        public readonly int[][] hands;
        public int wave=1;
        public Gate(int[] first,int[] second) { hands=new[]{first,second}; }

        public V Target(V origin,Spell spell)
        {
            V target=origin+new V(100,0);
            float best=float.MaxValue;
            foreach(Goblin e in enemies)
            {
                float cost=(e.pos-origin).Length;
                if(spell!=Spell.Strike)
                    foreach(V p in pillars)
                        if(Navigation.SegmentDistance(origin,e.pos,p)<26) cost+=800;
                if(cost<best) { target=e.pos; best=cost; }
            }
            return target;
        }
    }

    public partial class Duel
    {
        public Gate gate;
        public bool gateLan,ember,unlocked;
        public int chapter=1;
        public Action saveUnlock;
        public int pickSlot,previewSpell=-1;
        public static int SlotX(int i) { return 109+190*i; }
        public static int SpellX(int i) { return 106+94*i; }
        void Equip(int kind)
        {
            int old=Array.IndexOf(loadout,kind);
            if(old>=0) loadout[old]=loadout[pickSlot];
            loadout[pickSlot]=kind;
        }
        public int[] loadout={0,3,5};
        public int Local { get { return seat<0?0:seat; } }
        public int Hero(int index) { return solo && ember?1:index; }

        void SetupGate(Keys press)
        {
            int dx=(press&Keys.Right)!=0?1:(press&Keys.Left)!=0?-1:0;
            int dy=(press&Keys.Down)!=0?1:(press&Keys.Up)!=0?-1:0;
            if(mode==ScreenMode.Campaign) {
                if(unlocked && (press&Keys.Two)!=0) chapter=2;
                if((press&Keys.One)!=0) chapter=1;
                if(networkAvailable && dy!=0) gateLan=!gateLan;
                if(!gateLan && dx!=0) ember=!ember;
                if((press&Keys.Back)!=0) LeaveGate();
                else if((press&Keys.Enter)!=0) { mode=ScreenMode.Loadout; pickSlot=0; previewSpell=-1; }
                return;
            }
            if(dx!=0 || dy!=0) previewSpell=-1;
            pickSlot=(pickSlot+dx+3)%3;
            if(dy!=0) {
                int k=loadout[pickSlot];
                do { k=(k+dy+6)%6; } while(Array.IndexOf(loadout,k)>=0);
                loadout[pickSlot]=k;
            }
            if((press&Keys.Back)!=0) mode=ScreenMode.Campaign;
            else if((press&Keys.Enter)!=0) {
                if(gateLan) {
                    lobby=true;
                    notice=code=pass="";
                    editingCode=editingPass=false;
                } else BeginGate(loadout,null);
            }
        }

        public void LeaveGate()
        {
            gate=null;
            onlineMenu=false; binding=-1;
            previous=Keys.Back|Keys.Enter;
            gateLan=false;
            chapter=1;
            mode=ScreenMode.Title;
        }

        public void BeginGate(int[] first,int[] second)
        {
            foreach(int[] hand in new[]{first,second}) {
                if(hand==null && first!=null) continue;
                if(hand==null || hand.Length!=3 || new HashSet<int>(hand).Count!=3 ||
                    Array.Exists(hand,k=>k<0 || k>5)) throw new FormatException();
            }
            gateLan=second!=null;
            solo=!gateLan;
            lobby=connecting=false;
            gate=new Gate(first,second);
            gate.sanctum=chapter==2;
            if(gate.sanctum) {
                gate.pillars=new V[0];
                gate.heals.Add(new V(938,270));
                gate.heals.Add(new V(1110,480));
            }
            players=new Wizard[solo?1:2];
            for(int i=0;i<players.Length;i++) {
                int offset=solo?0:i==0?-43:43;
                players[i]=new Wizard(176){pos=gate.sanctum?new V(1024+offset,146):new V(176,640+offset),
                    spells=(int[])gate.hands[i].Clone()};
            }
            shots.Clear(); storms.Clear(); hits.Clear(); portals.Clear();
            ticks=0;
            mode=ScreenMode.Intro;
        }

        void Wave(int number)
        {
            gate.wave=number;
            portals.Clear();
            mode=gate.sanctum?ScreenMode.Rest:ScreenMode.Duel;
            ticks=0;
            Array.Clear(gate.ready,0,2);
            if(gate.sanctum) return;
            gate.pillars=number==1?Gate.West:Gate.East;
            var pack=gate.enemies;
            int dx=number==1?0:1984;
            pack.Add(new Goblin(dx+610,640,false,!solo));
            pack.Add(new Goblin(dx+942,486,false,!solo));
            pack.Add(new Goblin(dx+1250,726,true,!solo));
            if(number==2) {
                pack.Add(new Goblin(3360,420,false,!solo));
                pack.Add(new Goblin(3600,810,true,!solo));
                gate.heals.Add(new V(2310,640));
            }
            if(!solo) pack.Add(new Goblin(dx+820,827,false,true));
        }

        void CrossGate()
        {
            if(!gate.sanctum && gate.wave==2) {
                Wizard[] party=players;
                chapter=2;
                BeginGate(party[0].spells,solo?null:party[1].spells);
                for(int i=0;i<players.Length;i++) players[i].life=party[i].life==0?30:party[i].life;
                if(!unlocked) {
                    unlocked=true;
                    if(saveUnlock!=null) saveUnlock();
                }
                return;
            }
            for(int i=0;i<players.Length;i++) {
                Wizard w=players[i];
                if(w.life==0) w.life=30;
                gate.down[i]=gate.rescue[i]=0;
                int side=solo?0:i==0?-43:43;
                w.pos=gate.sanctum?new V(1024+side,954):new V(2150,640+side);
                w.path.Clear();
                w.destination=w.motion=new V();
            }
            if(!gate.sanctum) { Wave(2); return; }
            gate.heals.Clear();
            gate.fighting=true;
            gate.pillars=Gate.Columns;
            gate.dragon=new Dragon(!solo);
            Sound(Cue.Roar);
            gate.enemies.Add(gate.dragon.body);
            mode=ScreenMode.Duel;
            ticks=0;
        }

        public static int[] Alternatives(Wizard w)
        {
            var list=new List<int>();
            for(int i=0;i<6;i++) if(Array.IndexOf(w.spells,i)<0) list.Add(i);
            return list.ToArray();
        }
        public bool AtPortal(int i)
        {
            return portals.Count>0 && !gate.swapped[i] && (players[i].pos-portals[0]).Length<=40;
        }

        public static int ExchangeX(int slot) { return 196+128*slot; }
        public static int ExchangeY(int row) { return 292+46*row; }
        public bool Exchanging { get { return mode==ScreenMode.Rest && gate!=null && players[Local].life>0 && AtPortal(Local); } }

        // Mouse and keyboard share the same slot and action messages over LAN.
        public bool SpellClick(float x,float y,ref Pointer pointer,ref Keys keys)
        {
            if(HasMenu || mode==ScreenMode.RoundOver) return false;
            for(int i=0;i<3;i++) {
                if(y>=30 && y<67 && x>=72+75*i && x<136+75*i) {
                    pointer.slot=i+1;
                    return true;
                }
            }
            if(!Exchanging) return false;
            for(int i=0;i<3;i++) {
                if(x<ExchangeX(i) || x>=ExchangeX(i)+120) continue;
                if(y>=ExchangeY(0) && y<ExchangeY(0)+40) pointer.slot=i+1;
                else if(y>=ExchangeY(1) && y<ExchangeY(1)+40) keys|=i==0?Keys.Bolt:i==1?Keys.Strike:Keys.Ward;
            }
            return true;
        }

        void Rest(int i,GateInput input)
        {
            Wizard w=players[i];
            if(w.life<=0 || gate.ready[i]) return;
            if(input.pointer.slot>0) w.selected=input.pointer.slot-1;
            if(AtPortal(i)) {
                int option=(input.keys&Keys.Bolt)!=0?0:(input.keys&Keys.Strike)!=0?1:(input.keys&Keys.Ward)!=0?2:-1;
                if(option>=0) {
                    w.spells[w.selected]=Alternatives(w)[option];
                    gate.swapped[i]=true;
                    hits.Add(new Hit{pos=w.pos,label="REROLL"});
                }
            }
        }

        public void StepGate(GateInput a,GateInput b)
        {
            if(mode==ScreenMode.Intro || mode==ScreenMode.Clear || mode==ScreenMode.Wipe) {
                if(a.confirm) gate.ready[0]=true;
                if(b.confirm) gate.ready[1]=true;
                if(gate.ready[0] && (solo || gate.ready[1])) {
                    if(mode!=ScreenMode.Intro) BeginGate(gate.hands[0],gate.hands[1]);
                    Wave(1);
                }
                return;
            }
            ticks++;
            gate.elapsed++;
            for(int j=hits.Count-1;j>=0;j--) if(--hits[j].time<=0) hits.RemoveAt(j);
            for(int i=0;i<players.Length;i++) {
                Wizard w=players[i];
                if(w.life<=0) continue;
                GateInput input=i==0?a:b;
                V origin=gate.Camera(w.pos);
                if(input.pointer.aim.x>0) input.pointer.aim=origin+input.pointer.aim*gate.Zoom;
                if(input.pointer.destination.x>0) Navigation.Plot(w,origin+input.pointer.destination*gate.Zoom,gate.pillars,gate);
                Move(w,input.keys);
                for(int h=gate.heals.Count-1;h>=0;h--) {
                    if(w.life==100 || (w.pos-gate.heals[h]).Length>36) continue;
                    int gain=Math.Min(35,100-w.life);
                    w.life+=gain;
                    hits.Add(new Hit{pos=w.pos,label="+"+gain});
                    gate.heals.RemoveAt(h);
                }
                if(mode==ScreenMode.Rest) Rest(i,input);
                else Cast(i,input.keys,input.pointer);
            }
            if(!solo) Revive();
            if(mode==ScreenMode.Rest) {
                bool proceed=true;
                for(int i=0;i<players.Length;i++)
                    if(players[i].life>0?!gate.AtExit(players[i].pos):gate.down[i]>0) proceed=false;
                if(proceed) CrossGate();
                return;
            }
            ResolveShots();
            ResolveStorms();
            gate.enemies.RemoveAll(e=>e.life<=0);
            foreach(Goblin e in gate.enemies) {
                if(e.boss) ActDragon(gate.dragon);
                else Act(e);
            }
            if(Array.TrueForAll(players,w=>w.life==0)) FinishWave(ScreenMode.Wipe);
            else if(gate.enemies.Count==0) {
                if(gate.sanctum) Sound(Cue.Defeat);
                FinishWave(gate.sanctum?ScreenMode.Clear:ScreenMode.Rest);
                if(!gate.sanctum && gate.wave==1) portals.Add(new V(1730,640));
                ticks=0;
            }
        }

        void FinishWave(ScreenMode next)
        {
            shots.Clear(); storms.Clear();
            mode=next;
            Array.Clear(gate.ready,0,2);
            foreach(Wizard w in players) {
                w.held=false;
                w.castTime=w.charge=w.hurtTime=0;
                w.motion=w.destination=new V();
                w.path.Clear();
                Array.Clear(w.cooldown,0,3);
            }
        }
        void Revive()
        {
            for(int i=0;i<2;i++) {
                Wizard w=players[i],mate=players[1-i];
                if(w.life>0 || gate.down[i]<=0 || mate.life<=0) continue;
                gate.rescue[i]=(w.pos-mate.pos).Length<=52?gate.rescue[i]+1:0;
                if(gate.rescue[i]>=120) {
                    w.life=30;
                    w.shield=60;
                    gate.down[i]=gate.rescue[i]=0;
                    hits.Add(new Hit{pos=w.pos,label="REVIVE"});
                } else if(--gate.down[i]==0) gate.rescue[i]=0;
            }
        }
        void HurtWizard(int i,int damage,V source)
        {
            Wizard w=players[i];
            if(w.shield==0 && w.hurtTime>0) return;
            Damage(i,damage,source,false);
            if(w.life>0) return;
            w.charge=w.castTime=w.shield=0;
            w.held=false;
            w.path.Clear();
            w.motion=w.destination=new V();
            if(!solo) gate.down[i]=600;
        }

        void HitGoblin(Goblin e,int amount,bool lightning)
        {
            if(e.life<=0) return;
            e.life-=amount;
            e.hurt=9;
            hits.Add(new Hit{pos=e.pos,label="-"+amount,lightning=lightning});
        }
        void GateImpact(Shot s)
        {
            if(s.ttl<=0) return;
            if(s.owner==2) {
                for(int i=0;i<players.Length;i++)
                    if(players[i].life>0 && (s.pos-players[i].pos).Length<16+s.radius) {
                        HurtWizard(i,s.damage,s.pos);
                        s.ttl=0;
                        return;
                    }
            } else foreach(Goblin e in gate.enemies)
                if(e.life>0 && !e.airborne && (s.pos-e.pos).Length<(e.boss?64:14)+s.radius) {
                    HitGoblin(e,s.damage,false);
                    ApplyEffect((Spell)s.kind,ref e.bleed,ref e.burn,ref e.slow);
                    if(!e.boss && s.kind==(int)Spell.Fireball && s.speed.Length>0) {
                        e.knockback=s.speed.Unit*(6+Math.Max(0,s.radius-8)*.5f);
                        e.windup=0;
                        e.cooldown=Math.Max(e.cooldown,18);
                    }
                    s.ttl=0;
                    return;
                }
        }
        bool Covered(V a,V b,float radius=25)
        {
            foreach(V p in gate.pillars) if(Navigation.SegmentDistance(a,b,p)<radius) return true;
            return false;
        }
        void Act(Goblin e)
        {
            int target=-1;
            float distance=float.MaxValue;
            for(int i=0;i<players.Length;i++) {
                float d=(players[i].pos-e.pos).Length;
                if(players[i].life>0 && d<distance) { distance=d; target=i; }
            }
            if(target<0) return;
            if(distance<480 || e.life<e.maximum) e.alert=true;
            if(!e.alert) return;
            V goal=players[target].pos;
            e.motion=new V();
            if(e.hurt>0) e.hurt--;
            if(e.slow>0) e.slow--;
            if(e.cooldown>0) e.cooldown--;
            if(e.knockback.Length>.25f) {
                e.motion=Legal(e.pos+e.knockback)-e.pos;
                e.pos+=e.motion;
                e.knockback=e.knockback*.85f;
                return;
            }
            if(e.windup>0) {
                if(--e.windup>0) return;
                V dir=(e.aim-e.pos).Unit;
                if(e.slinger) {
                    shots.Add(new Shot{owner=2,kind=6,damage=10,radius=6,ttl=190,pos=e.pos,speed=dir*3.2f});
                    e.cooldown=91;
                } else {
                    V start=e.pos;
                    e.pos=Legal(start+dir*22);
                    for(int i=0;i<players.Length;i++)
                        if(players[i].life>0 && Navigation.SegmentDistance(start,start+dir*38,players[i].pos)<=24 &&
                            !Covered(start,players[i].pos)) HurtWizard(i,8,start);
                    e.cooldown=53;
                }
                return;
            }
            bool blocked=Covered(e.pos,goal);
            if(e.cooldown==0 && !blocked && distance<=(e.slinger?302:51)) {
                e.windup=e.slinger?33:18;
                e.aim=goal;
                return;
            }
            V direction=(goal-e.pos).Unit;
            // Duck behind nearby cover between throws when a wizard is casting at us.
            Wizard focus=players[target];
            V facing=focus.castDir.Unit;
            bool threatened=focus.castTime>0 || focus.charge>0;
            bool hiding=false;
            if(e.slinger && e.cooldown>24 && threatened &&
                facing.x*direction.x+facing.y*direction.y<-.8f) {
                foreach(V p in gate.pillars) {
                    V shelter=p+(p-goal).Unit*50;
                    if((shelter-e.pos).Length>145) continue;
                    direction=(shelter-e.pos).Length<3?new V():(shelter-e.pos).Unit;
                    hiding=true;
                    break;
                }
            }
            if(!hiding && Array.Exists(gate.Obstacles,p=>Navigation.SegmentDistance(e.pos,goal,p)<Navigation.GateGap)) {
                // Move toward a visible tangent rather than pushing against the pillar.
                foreach(V p in gate.Obstacles) {
                    if(Navigation.SegmentDistance(e.pos,goal,p)>=Navigation.GateGap) continue;
                    V side=new V(-direction.y,direction.x);
                    V delta=e.pos-p;
                    float sign=delta.x*side.x+delta.y*side.y>=0?1:-1;
                    direction=(p+side*(sign*59)-e.pos).Unit;
                    if(delta.Length<49) direction=side*sign;
                    break;
                }
            } else if(!hiding && e.slinger && distance<168) direction=direction*(-1);
            else if(!hiding && (e.slinger ? distance<277 : distance<34)) direction=new V();
            V diff=direction*(e.slow>0?.34f:e.slinger?1.05f:1.68f);
            foreach(Goblin other in gate.enemies) {
                V away=e.pos-other.pos;
                if(other!=e && away.Length<32) diff+=away.Unit*.85f;
            }
            e.motion=Legal(e.pos+diff)-e.pos;
            e.pos+=e.motion;
        }
    }
}
