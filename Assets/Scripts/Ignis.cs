using System;
using System.Collections.Generic;

namespace Sunspire
{
    public enum Attack { Pursue, Volley, Breath, Dive, Meteors }
    public sealed class Dragon
    {
        public readonly Goblin body;
        public Attack action;
        public int timer=80, sequence, fireTime;
        public V aim, landing, fire, focus;
        public int spread;
        public bool facingUp;
        public readonly List<V> marks=new List<V>();
        public bool Rage { get { return body.life*2<body.maximum; } }
        public Dragon(bool coop)
        {
            body=new Goblin(1024,1260,false,coop){boss=true};
            focus=body.pos;
            body.life=body.maximum=coop?1100:750;
        }
        public static V Turn(V v,double angle)
        {
            float c=(float)Math.Cos(angle),s=(float)Math.Sin(angle);
            return new V(c*v.x-s*v.y,s*v.x+c*v.y);
        }
        public V Beam { get { return Turn(aim,Math.PI/3*(1-2*Math.Min(120,timer)/120.0)); } }
        public V BeamEnd(V dir)
        {
            float end=690;
            foreach(V p in Gate.Columns) {
                V delta=p-body.pos;
                float along=delta.x*dir.x+delta.y*dir.y;
                if(along>0 && Math.Abs(delta.x*dir.y-delta.y*dir.x)<33) end=Math.Min(end,along);
            }
            return body.pos+dir*end;
        }
    }
    public partial class Duel
    {
        void Blast(V center,int radius,int damage)
        {
            hits.Add(new Hit{pos=center,label=""});
            for(int i=0;i<players.Length;i++) {
                Wizard w=players[i];
                if(w.life<=0 || (w.pos-center).Length>radius) continue;
                HurtWizard(i,damage,center);
                if(damage==35 && w.shield==0) w.pos=Legal(w.pos+(w.pos-center).Unit*38);
            }
        }
        void ActDragon(Dragon d)
        {
            Goblin body=d.body;
            d.focus+=(body.pos-d.focus)*.08f;
            if(body.hurt>0) body.hurt--;
            if(body.slow>0) body.slow--;
            if(d.fireTime>0 && --d.fireTime%30==0) {
                for(int i=0;i<players.Length;i++)
                    if(players[i].life>0 && Math.Abs((players[i].pos-d.fire).Length-86)<17)
                        HurtWizard(i,8,d.fire);
            }
            int id=solo?0:d.sequence%2;
            if(players[id].life<=0) id=1-id;
            if(id>=players.Length || players[id].life<=0) return;
            V goal=players[id].pos;
            V delta=goal-body.pos;
            d.timer--;
            if(d.action==Attack.Pursue) {
                if(Math.Abs(delta.y)>16) d.facingUp=delta.y<0;
                if(delta.Length>174) body.pos=gate.Clamp(body.pos+delta.Unit*(body.slow>0?1.2f:d.Rage?2.8f:2.25f),92);
                if(d.timer>0 || delta.Length>365) return;
                d.aim=delta.Unit;
                d.action=(Attack)(1+d.sequence%(d.Rage?4:3));
                d.sequence++;
                switch(d.action) {
                    case Attack.Volley: Sound(Cue.Volley); d.spread=solo&&!d.Rage?1:2; d.timer=36; break;
                    case Attack.Breath: d.timer=180; break;
                    case Attack.Dive:
                        Sound(Cue.Dive);
                        body.airborne=true; d.landing=gate.Clamp(goal,92); d.timer=72; break;
                    case Attack.Meteors:
                        Sound(Cue.Meteors);
                        d.timer=78;
                        d.marks.Clear();
                        foreach(Wizard w in players) if(w.life>0) d.marks.Add(w.pos);
                        for(int j=0;d.marks.Count<(solo?4:6);j++)
                            d.marks.Add(Legal(goal+Dragon.Turn(new V(158,0),j*1.57+d.sequence*.68)));
                        break;
                }
                return;
            }
            if(d.action==Attack.Breath && d.timer<=120 && d.timer%10==0) {
                if(d.timer==120) Sound(Cue.Breath);
                V end=d.BeamEnd(d.Beam);
                for(int i=0;i<players.Length;i++)
                    if(players[i].life>0 && Navigation.SegmentDistance(body.pos,end,players[i].pos)<29
                        && !Covered(body.pos,players[i].pos,32)) HurtWizard(i,10,body.pos);
            }
            if(d.timer>0) return;
            if(d.action==Attack.Volley) {
                int count=d.spread;
                for(int i=-count;i<=count;i++) {
                    V dir=Dragon.Turn(d.aim,i*.24);
                    shots.Add(new Shot{owner=2,kind=0,pos=body.pos+dir*25,speed=dir*3.65f,
                        ttl=215,radius=10,damage=16});
                }
            } else if(d.action==Attack.Dive) {
                Sound(Cue.Land);
                body.airborne=false;
                body.pos=d.fire=d.landing;
                d.fireTime=124;
                Blast(body.pos,90,35);
            } else if(d.action==Attack.Meteors) {
                foreach(V p in d.marks) Blast(p,58,28);
            }
            d.action=Attack.Pursue;
            d.timer=d.Rage?47:74;
        }
    }
}
