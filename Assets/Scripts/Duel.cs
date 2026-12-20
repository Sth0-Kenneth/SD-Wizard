using System;
using System.Collections.Generic;

namespace Sunspire
{
    [Serializable] public struct V
    {
        public float x, y;
        public V(float x, float y) { this.x=x; this.y=y; }
        public static V operator +(V a,V b) { return new V(a.x+b.x,a.y+b.y); }
        public static V operator -(V a,V b) { return new V(a.x-b.x,a.y-b.y); }
        public static V operator *(V a,float k) { return new V(a.x*k,a.y*k); }
        public float Length { get { return (float)Math.Sqrt(x*x+y*y); } }
        public V Unit { get { float n=Length; return n>0 ? this*(1/n) : new V(1,0); } }
    }

    [Flags]
    public enum Keys
    {
        None=0, Left=1, Right=2, Up=4, Down=8, Bolt=16, Strike=32, Ward=64,
        Enter=128, Back=256, Menu=512, One=1024, Two=2048
    }
    public enum ScreenMode { Title, Countdown, Duel, Paused, RoundOver, Result }
    [Serializable] public class Wizard
    {
        public V pos, destination;
        [NonSerialized] public List<V> path=new List<V>();
        [NonSerialized] public bool held, autoAim;
        public int[] spells=new int[3];
        public int selected, charge, slow, castTime, hurtTime;
        public V motion, castDir;
        public int life=100, shield;
        public int[] cooldown = new int[3];
        public Wizard(float x) { pos=new V(x,232); }
    }
    [Serializable] public class Shot
    {
        public int owner, kind, damage, radius, ttl;
        public V pos, speed;
    }
    [Serializable] public class Storm
    {
        public int owner, wait=35;
        public V pos;
    }
    [Serializable] public class Hit
    {
        public V pos;
        public string label;
        public int time=37;
        public bool lightning;
    }

    // Coordinates are measured from the top left. One step is 1/60 second.
    public class Duel
    {
        public static readonly V[] Columns={new V(256,152),new V(512,152),new V(256,312),new V(512,312)};
        public static readonly int[] Recovery={28,7,9,25,180,264};
        public const int FullCharge=72;
        public readonly List<V> portals=new List<V>();
        public V cursor;
        readonly Random rng=new Random();
        int nextPortal;
        public const int Radius=50;
        public readonly List<Shot> shots=new List<Shot>();
        public readonly List<Storm> storms=new List<Storm>();
        public readonly List<Hit> hits=new List<Hit>();
        public Wizard[] players;
        public int[] score={0,0};
        public int ticks, round, remaining, winner, choice;
        public bool solo, quit;
        public bool networkAvailable, lobby, editingCode, connecting, voted;
        public int seat=-1;
        public bool editingPass;
        public string pass="";
        public string address="127.0.0.1:8787", code="", notice="";
        public ScreenMode mode;
        ScreenMode beforePause;
        Keys previous;

        public Duel() { ResetRound(); mode=ScreenMode.Title; }
        void ResetRound()
        {
            Wizard[] old=players;
            players=new Wizard[]{new Wizard(155),new Wizard(613)};
            for(int i=0;i<2;i++)
            {
                if(old!=null && round>1) players[i].spells=old[i].spells;
                else
                {
                    var pool=new List<int>{0,1,2,3,4,5};
                    for(int n=0;n<3;n++) {
                        int pick=rng.Next(pool.Count);
                        players[i].spells[n]=pool[pick];
                        pool.RemoveAt(pick);
                    }
                }
            }
            portals.Clear(); nextPortal=rng.Next(180,361);
            shots.Clear(); storms.Clear(); hits.Clear();
            mode=ScreenMode.Countdown;
            remaining=135;
            ticks=0;
            winner=-1;
        }
        public void Start(bool practice)
        {
            solo=practice;
            score[0]=score[1]=0;
            round=1;
            ResetRound();
        }
        public void Pause()
        {
            if(mode!=ScreenMode.Duel && mode!=ScreenMode.Countdown) return;
            beforePause=mode;
            mode=ScreenMode.Paused;
        }
        public void Step(Keys first,Keys second) { Step(first,second,new Pointer()); }
        public void Step(Keys first,Keys second,Pointer pointer)
        {
            Keys nav=first|second;
            Keys press=nav & ~previous;
            previous=nav;
            bool back=(press&Keys.Back)!=0, enter=(press&Keys.Enter)!=0;
            if(mode==ScreenMode.Title)
            {
                int options=networkAvailable?3:2;
                if((press&Keys.Down)!=0) choice=(choice+1)%options;
                if((press&Keys.Up)!=0) choice=(choice+options-1)%options;
                if((press&Keys.One)!=0) { choice=0; enter=true; }
                if((press&Keys.Two)!=0) { choice=1; enter=true; }
                if(enter && choice==2) lobby=true;
                else if(enter) Start(choice==1);
                else if(back) quit=true;
                return;
            }
            if(mode==ScreenMode.Paused || mode==ScreenMode.Result)
            {
                if((press&Keys.Menu)!=0 || (mode==ScreenMode.Result && back)) mode=ScreenMode.Title;
                else if(enter || back)
                {
                    if(mode==ScreenMode.Result) Start(solo);
                    else mode=beforePause;
                }
                return;
            }
            if(back) { Pause(); return; }
            if(mode==ScreenMode.Countdown)
            {
                if(pointer.slot>0) players[0].selected=pointer.slot-1;
                if(--remaining==0) mode=ScreenMode.Duel;
                return;
            }
            if(mode==ScreenMode.RoundOver)
            {
                if(--remaining<=0)
                {
                    if(score[0]==2 || score[1]==2) mode=ScreenMode.Result;
                    else { round++; ResetRound(); }
                }
                return;
            }
            ticks++;
            if(solo) second=BotInput();
            if(pointer.destination.x>0) Navigation.Plot(players[0],pointer.destination);
            Move(players[0],first);
            Move(players[1],second);
            V delta=players[1].pos-players[0].pos;
            if(delta.Length<35)
            {
                V push=delta.Unit*((35-delta.Length)/2);
                players[0].pos=Legal(players[0].pos-push);
                players[1].pos=Legal(players[1].pos+push);
            }
            Cast(0,first,pointer);
            Cast(1,second,new Pointer());
            UpdatePortals();
            for(int i=hits.Count-1;i>=0;i--) if(--hits[i].time==0) hits.RemoveAt(i);
            ResolveShots();
            ResolveStorms();
            if(players[0].life==0 || players[1].life==0 || ticks>=60*60)
            {
                if(players[0].life!=players[1].life)
                {
                    winner=players[0].life>players[1].life ? 0 : 1;
                    score[winner]++;
                }
                shots.Clear();
                storms.Clear();
                remaining=104;
                mode=ScreenMode.RoundOver;
            }
        }
        static V Legal(V p) { return Navigation.Legal(p); }
        static void Move(Wizard w,Keys input)
        {
            V previousPos=w.pos;
            if(w.castTime>0) w.castTime--;
            if(w.hurtTime>0) w.hurtTime--;
            if(w.shield>0) w.shield--;
            for(int i=0;i<3;i++) if(w.cooldown[i]>0) w.cooldown[i]--;
            V v=new V(((input&Keys.Right)!=0 ? 1:0)-((input&Keys.Left)!=0 ? 1:0),
                      ((input&Keys.Down)!=0 ? 1:0)-((input&Keys.Up)!=0 ? 1:0));
            float speed=w.slow>0?1.7f:2.6f;
            if(w.slow>0) w.slow--;
            if(v.Length>0) { w.path.Clear(); w.pos=Legal(w.pos+v.Unit*speed); }
            else if(w.path.Count>0)
            {
                V delta=w.path[0]-w.pos;
                w.pos=Legal(w.pos+delta.Unit*Math.Min(speed,delta.Length));
                if(delta.Length<=speed) w.path.RemoveAt(0);
            }
            w.motion=w.pos-previousPos;
            w.destination=w.path.Count==0?new V():w.path[w.path.Count-1];
        }
        void Cast(int id,Keys keys,Pointer pointer)
        {
            Wizard w=players[id];
            int shortcut=(keys&Keys.Bolt)!=0?1:(keys&Keys.Strike)!=0?2:(keys&Keys.Ward)!=0?3:0;
            int select=shortcut>0?shortcut:pointer.slot;
            if(select>0 && select!=w.selected+1) { w.selected=select-1; w.held=false; w.charge=0; }
            int slot=w.selected;
            Spell kind=(Spell)w.spells[slot];
            if(shortcut!=0 || pointer.down || pointer.chargeKey!=0) w.autoAim=shortcut!=0;
            V target=w.autoAim || id==1 || pointer.aim.x==0?players[1-id].pos:pointer.aim;
            bool down=pointer.down || shortcut>0;
            bool tap=down && !w.held;
            w.held=down;
            if(w.cooldown[slot]>0) return;
            int charge=0;
            if(kind==Spell.Fireball)
            {
                if(shortcut>0 || pointer.chargeKey==slot+1)
                {
                    w.castDir=target-w.pos;
                    w.charge=Math.Min(FullCharge,w.charge+1);
                    return;
                }
                charge=w.charge;
                w.charge=0;
                // A quick number tap only selects. Mouse clicks launch a basic shot.
                if(!tap && (charge==0 || (charge<12 && !w.autoAim))) return;
            }
            else if(!down || (!tap && kind!=Spell.Flame && kind!=Spell.Frost)) return;
            w.castTime=24; w.castDir=target-w.pos;
            w.cooldown[slot]=Recovery[(int)kind];
            if(kind==Spell.Ward) { w.shield=52; return; }
            if(kind==Spell.Strike) { storms.Add(new Storm{owner=id,pos=target}); return; }
            V dir=(target-w.pos).Unit;
            int damage=14+28*charge/FullCharge, radius=8+8*charge/FullCharge, ttl=110;
            float speed=6.8f;
            if(kind==Spell.Shard) { damage=11; radius=7; speed=9; }
            if(kind==Spell.Flame || kind==Spell.Frost)
            {
                bool fire=kind==Spell.Flame;
                float spread=((ticks/Recovery[(int)kind])%3-1)*0.045f;
                dir=(dir+new V(-dir.y,dir.x)*spread).Unit;
                damage=fire?4:3; radius=9; speed=7; ttl=fire?15:17;
            }
            shots.Add(new Shot{owner=id,kind=(int)kind,pos=w.pos+dir*12,speed=dir*speed,
                               damage=damage,radius=radius,ttl=ttl});
        }
        void UpdatePortals()
        {
            if(ticks>=nextPortal && portals.Count<3)
            {
                nextPortal=ticks+rng.Next(270,481);
                for(int n=0;n<32;n++)
                {
                    V p=new V(rng.Next(100,669),rng.Next(119,335));
                    bool ok=true;
                    foreach(V c in Columns) if((p-c).Length<64) ok=false;
                    foreach(V c in portals) if((p-c).Length<84) ok=false;
                    foreach(Wizard w in players) if((w.pos-p).Length<70) ok=false;
                    if(ok) { portals.Add(p); break; }
                }
            }
            for(int i=portals.Count-1;i>=0;i--)
            {
                foreach(Wizard w in players)
                {
                    if((w.pos-portals[i]).Length>27) continue;
                    var pool=new List<int>{0,1,2,3,4,5};
                    foreach(int k in w.spells) pool.Remove(k);
                    w.spells[w.selected]=pool[rng.Next(pool.Count)];
                    w.charge=0; w.cooldown[w.selected]=0;
                    hits.Add(new Hit{pos=w.pos,label="REROLL"});
                    portals.RemoveAt(i);
                    break;
                }
            }
        }
        void Damage(int victim,int amount,V source,bool lightning)
        {
            Wizard w=players[victim];
            bool block=w.shield>0;
            hits.Add(new Hit{pos=w.pos,label=block ? "BLOCK" : "-"+amount,lightning=lightning});
            if(block) return;
            w.hurtTime=18;
            w.life=Math.Max(0,w.life-amount);
            w.pos=Legal(w.pos+(w.pos-source).Unit*(lightning?15:9));
        }
        void ResolveShots()
        {
            // Advance both sides before resolving hits. Sweep relative motion for crossing spells.
            foreach(Shot s in shots)
            {
                s.pos+=s.speed;
                if(--s.ttl<=0 || s.pos.x<52 || s.pos.x>716 || s.pos.y<73 || s.pos.y>380) { s.ttl=0; continue; }
                foreach(V c in Columns)
                    if((s.pos-c).Length<=18+s.radius)
                    { hits.Add(new Hit{pos=s.pos,label=""}); s.ttl=0; break; }
            }
            for(int i=0;i<shots.Count;i++)
            {
                Shot a=shots[i];
                if(a.ttl==0) continue;
                for(int j=i+1;j<shots.Count;j++)
                {
                    Shot b=shots[j];
                    if(b.ttl==0 || a.owner==b.owner) continue;
                    V d=a.pos-b.pos;
                    if(Navigation.SegmentDistance(d-a.speed+b.speed,d,new V())>a.radius+b.radius) continue;
                    hits.Add(new Hit{pos=(a.pos+b.pos)*0.5f,label="CLASH"});
                    a.ttl=b.ttl=0;
                    break;
                }
            }
            foreach(Shot s in shots)
            {
                if(s.ttl==0) continue;
                foreach(Storm storm in storms)
                    if(storm.wait==1 && s.owner!=storm.owner && (s.pos-storm.pos).Length<=Radius+s.radius)
                    { s.ttl=0; hits.Add(new Hit{pos=s.pos,label="CLASH"}); break; }
                Wizard victim=players[1-s.owner];
                if(s.ttl>0 && (s.pos-victim.pos).Length<16+s.radius)
                {
                    if(s.kind==(int)Spell.Frost && victim.shield==0) victim.slow=30;
                    Damage(1-s.owner,s.damage,s.pos,false);
                    s.ttl=0;
                }
            }
            shots.RemoveAll(s=>s.ttl==0);
        }
        void ResolveStorms()
        {
            if(storms.Count==2 && storms[0].wait==1 && storms[1].wait==1 &&
               storms[0].owner!=storms[1].owner && (storms[0].pos-storms[1].pos).Length<=2*Radius)
            {
                hits.Add(new Hit{pos=(storms[0].pos+storms[1].pos)*0.5f,label="CLASH"});
                storms.Clear();
                return;
            }
            for(int i=storms.Count-1;i>=0;i--)
            {
                Storm s=storms[i];
                if(--s.wait>0) continue;
                if((s.pos-players[1-s.owner].pos).Length<=Radius)
                    Damage(1-s.owner,32,s.pos,true);
                else hits.Add(new Hit{pos=s.pos,label="MISS",lightning=true});
                storms.RemoveAt(i);
            }
        }
        Keys BotInput()
        {
            V self=players[1].pos, enemy=players[0].pos;
            V goal=enemy+new V(enemy.x>460?-187:187,(float)Math.Sin(ticks*0.031)*97);
            V d=goal-self;
            Keys k=Keys.None;
            Wizard cpu=players[1];
            int cycle=ticks/75%3;
            for(int i=0;i<3;i++)
            {
                Spell spell=(Spell)cpu.spells[i];
                if(spell==Spell.Ward && cpu.cooldown[i]==0)
                    foreach(Shot shot in shots)
                        if(shot.owner==0 && (shot.pos-self).Length<80) return (Keys)(16<<i);
            }
            if(cpu.spells[cycle]==(int)Spell.Ward) cycle=(cycle+1)%3;
            int phase=ticks%75;
            if(phase<39 || phase==52) k|=(Keys)(16<<cycle);
            foreach(Storm storm in storms)
                if(storm.owner==0 && storm.wait<27 && (storm.pos-self).Length<60)
                    d=new V(self.x>550?-80:80, self.y>220?-80:80);
            if(ticks%90>68) return k;
            if(Math.Abs(d.x)>9) k|=d.x>0?Keys.Right:Keys.Left;
            if(Math.Abs(d.y)>9) k|=d.y>0?Keys.Down:Keys.Up;
            return k;
        }
    }
}
