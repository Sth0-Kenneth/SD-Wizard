using System;
using System.Collections.Generic;

namespace Sunspire
{
    public struct V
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
    public class Wizard
    {
        public V pos;
        public int life=100, shield;
        public int[] cooldown = new int[3];
        public Wizard(float x) { pos=new V(x,232); }
    }
    public class Shot
    {
        public int owner;
        public V pos, speed;
    }
    public class Storm
    {
        public int owner, wait=35;
        public V pos;
    }
    public class Hit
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
        public static readonly int[] Recovery={32,180,264};
        public const int Radius=50;
        public readonly List<Shot> shots=new List<Shot>();
        public readonly List<Storm> storms=new List<Storm>();
        public readonly List<Hit> hits=new List<Hit>();
        public Wizard[] players;
        public int[] score={0,0};
        public int ticks, round, remaining, winner, choice;
        public bool solo, quit;
        public ScreenMode mode;
        ScreenMode beforePause;
        Keys previous;

        public Duel() { ResetRound(); mode=ScreenMode.Title; }
        void ResetRound()
        {
            players=new Wizard[]{new Wizard(155),new Wizard(613)};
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
        public void Step(Keys first,Keys second)
        {
            Keys nav=first|second;
            Keys press=nav & ~previous;
            previous=nav;
            bool back=(press&Keys.Back)!=0, enter=(press&Keys.Enter)!=0;
            if(mode==ScreenMode.Title)
            {
                if((press&(Keys.Down|Keys.Up))!=0) choice=1-choice;
                if((press&Keys.One)!=0) { choice=0; enter=true; }
                if((press&Keys.Two)!=0) { choice=1; enter=true; }
                if(enter) Start(choice==1);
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
            Move(players[0],first);
            Move(players[1],second);
            V delta=players[1].pos-players[0].pos;
            if(delta.Length<35)
            {
                V push=delta.Unit*((35-delta.Length)/2);
                players[0].pos=Legal(players[0].pos-push);
                players[1].pos=Legal(players[1].pos+push);
            }
            Cast(0,first);
            Cast(1,second);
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
        static V Legal(V p)
        {
            foreach(V c in Columns)
                if((p-c).Length<35) p=c+(p-c).Unit*35;
            return new V(Math.Max(80,Math.Min(688,p.x)),Math.Max(106,Math.Min(351,p.y)));
        }
        static void Move(Wizard w,Keys input)
        {
            if(w.shield>0) w.shield--;
            for(int i=0;i<3;i++) if(w.cooldown[i]>0) w.cooldown[i]--;
            V v=new V(((input&Keys.Right)!=0 ? 1:0)-((input&Keys.Left)!=0 ? 1:0),
                      ((input&Keys.Down)!=0 ? 1:0)-((input&Keys.Up)!=0 ? 1:0));
            if(v.Length>0) w.pos=Legal(w.pos+v.Unit*2.6f);
        }
        void Cast(int id,Keys keys)
        {
            Wizard w=players[id];
            V target=players[1-id].pos;
            if((keys&Keys.Ward)!=0 && w.cooldown[2]==0)
            {
                w.shield=52;
                w.cooldown[2]=Recovery[2];
            }
            if((keys&Keys.Strike)!=0 && w.cooldown[1]==0)
            {
                storms.Add(new Storm{owner=id,pos=target});
                w.cooldown[1]=Recovery[1];
            }
            if((keys&Keys.Bolt)!=0 && w.cooldown[0]==0)
            {
                V aim=(target-w.pos).Unit;
                shots.Add(new Shot{owner=id,pos=w.pos+aim*14,speed=aim*6.8f});
                w.cooldown[0]=Recovery[0];
            }
        }
        void Damage(int victim,int amount,V source,bool lightning)
        {
            Wizard w=players[victim];
            bool block=w.shield>0;
            hits.Add(new Hit{pos=w.pos,label=block ? "BLOCK" : "-"+amount,lightning=lightning});
            if(block) return;
            w.life=Math.Max(0,w.life-amount);
            w.pos=Legal(w.pos+(w.pos-source).Unit*(lightning?15:9));
        }
        void ResolveShots()
        {
            for(int i=shots.Count-1;i>=0;i--)
            {
                Shot s=shots[i]; s.pos+=s.speed;
                bool remove=s.pos.x<52 || s.pos.x>716 || s.pos.y<73 || s.pos.y>380;
                foreach(V c in Columns)
                    if((s.pos-c).Length<=26)
                    {
                        hits.Add(new Hit{pos=s.pos,label=""});
                        remove=true; break;
                    }
                if(!remove && (s.pos-players[1-s.owner].pos).Length<24)
                {
                    Damage(1-s.owner,14,s.pos,false); remove=true;
                }
                if(remove) shots.RemoveAt(i);
            }
        }
        void ResolveStorms()
        {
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
            if(ticks%55<5) k|=Keys.Bolt;
            if(ticks%224==88) k|=Keys.Strike;
            foreach(Shot shot in shots)
                if(shot.owner==0 && (shot.pos-self).Length<84 && ticks%145<97) k|=Keys.Ward;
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
