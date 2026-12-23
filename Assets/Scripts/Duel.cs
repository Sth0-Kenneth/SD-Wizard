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
        Enter=128, Back=256, Menu=512, One=1024, Two=2048, Three=4096, Language=8192
    }
    public enum ScreenMode { Title, Countdown, Duel, Paused, RoundOver, Result, Campaign, Loadout, Intro, Rest, Clear, Wipe, Settings }
    [Serializable] public class Wizard
    {
        public V pos, destination;
        [NonSerialized] public List<V> path=new List<V>();
        [NonSerialized] public bool held, autoAim;
        public int[] spells=new int[3];
        public int selected, charge, slow, bleed, burn, castTime, hurtTime;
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
    public partial class Duel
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
        public void StartPractice()
        {
            gate=null;
            solo=true;
            score[0]=score[1]=0;
            round=1;
            ResetRound();
        }
        public bool onlineMenu;
        public int pauseChoice,binding=-1;
        public const string Defaults="WASD123FGH";
        public string controls=Defaults;
        public bool japanese;
        public Action<string> saveControls;
        public void LoadControls(string data)
        {
            string[] parts=data.Split('|');
            japanese=parts.Length>1 && parts[1]=="ja";
            volume=70;
            int level;
            if(parts.Length>2 && int.TryParse(parts[2],out level) && level>=0 && level<=100) volume=level;
            muted=parts.Length>3 && parts[3]=="mute";
            string map=parts[0];
            if(map.Length==4) map+=Defaults.Substring(4);
            if(map.Length==10 && new HashSet<char>(map).Count==10 && Array.TrueForAll(map.ToCharArray(),ValidKey))
                controls=map;
        }
        void SaveControls()
        {
            if(saveControls!=null) saveControls(controls+(japanese?"|ja":"|en")+"|"+volume+(muted?"|mute":"|on"));
        }
        void ToggleLanguage() { japanese=!japanese; SaveControls(); }
        static bool ValidKey(char c) { return (c>='A' && c<='Z' && c!='M') || (c>='0' && c<='9'); }
        static readonly Keys[] actions={Keys.Up,Keys.Left,Keys.Down,Keys.Right,Keys.None,Keys.None,Keys.None,Keys.Bolt,Keys.Strike,Keys.Ward};
        public Keys Direction(char c)
        {
            int i=controls.IndexOf(c);
            return i<0?Keys.None:actions[i];
        }
        public int Slot(char c)
        {
            int i=controls.IndexOf(c);
            return i>=4 && i<=6?i-3:0;
        }
        public void Bind(char c)
        {
            if(binding<0 || !ValidKey(c)) return;
            char[] map=controls.ToCharArray();
            int old=controls.IndexOf(c);
            if(old>=0) map[old]=map[binding];
            map[binding]=c;
            controls=new string(map);
            binding=-1;
            SaveControls();
        }
        public const int AudioRow=12, BackRow=13;
        public int FirstControl { get { return mode==ScreenMode.Settings?1:0; } }
        public bool PauseInput(Keys press)
        {
            if(binding>=0) {
                if((press&Keys.Back)!=0) binding=-1;
                return false;
            }
            if((press&Keys.Up)!=0) pauseChoice=pauseChoice==FirstControl?BackRow:pauseChoice-1;
            if((press&Keys.Down)!=0) pauseChoice=pauseChoice==BackRow?FirstControl:pauseChoice+1;
            if(pauseChoice==AudioRow && (press&(Keys.Left|Keys.Right))!=0)
                AudioSetting(volume+((press&Keys.Right)!=0?10:-10),false);
            if((press&(Keys.Left|Keys.Right))!=0 && pauseChoice>=1 && pauseChoice<=10)
                pauseChoice=pauseChoice<=4?pauseChoice+4:pauseChoice<=8?pauseChoice-4:11;
            bool enter=(press&Keys.Enter)!=0;
            if(mode==ScreenMode.Settings && (press&Keys.Back)!=0) return true;
            if((press&Keys.Menu)!=0 || (enter && pauseChoice==BackRow)) return true;
            if((press&Keys.Back)!=0 || (enter && pauseChoice==0)) {
                if(onlineMenu) onlineMenu=false;
                else mode=beforePause;
            } else if(enter && pauseChoice==11) ToggleLanguage();
            else if(enter && pauseChoice==AudioRow) AudioSetting(volume==0?70:volume,volume>0 && !muted);
            else if(enter) binding=ControlIndex(pauseChoice);
            return false;
        }

        public bool HasMenu { get { return lobby || onlineMenu ||
            (mode!=ScreenMode.Duel && mode!=ScreenMode.Countdown && mode!=ScreenMode.Rest && mode!=ScreenMode.RoundOver); } }
        public int TitleRow(int i) { return 185+(2-CampaignChoice)*19+38*i; }
        public static int PauseRow(int i) { return i==0?76:i==BackRow?340:i==AudioRow?306:i==11?272:i<=4?117+31*(i-1):117+31*(i-5); }
        public static int PauseX(int i) { return i==AudioRow?146:i==0 || i==BackRow?231:i<=4 || i==11?146:389; }
        public static int PauseWidth(int i) { return i==AudioRow?476:i==0 || i==BackRow?306:233; }
        public static int ControlIndex(int i) { return i-1; }
        public Keys MenuPointer(float x,float y,bool click)
        {
            Keys confirm=click?Keys.Enter:Keys.None;
            if(onlineMenu || mode==ScreenMode.Paused || mode==ScreenMode.Settings) {
                if(binding>=0) return Keys.None;
                for(int i=FirstControl;i<=BackRow;i++)
                    if(x>=PauseX(i) && x<PauseX(i)+PauseWidth(i) && y>=PauseRow(i) && y<PauseRow(i)+26) {
                        pauseChoice=i;
                        if(i==AudioRow && click && x>=389) {
                            AudioSetting(10*(int)Math.Round((x-395)/22.0),false);
                            return Keys.None;
                        }
                        return confirm;
                    }
            } else if(lobby) {
                if(click && y>=337 && y<373 && x>=430 && x<610) return Keys.Back;
                if(connecting) return click && y>=337 && y<373 && x>=300 && x<460?Keys.Back:Keys.None;
                if(click && x>=176 && x<592) {
                    if(y>=149 && y<182) editingCode=editingPass=false;
                    if(y>=217 && y<250 && (x<364 || (!gateLan && x>=381))) {
                        editingCode=x<364; editingPass=!editingCode;
                    }
                    if(x>=262 && x<506 && y>=291 && y<328) return Keys.Enter;
                }
            } else if(mode==ScreenMode.Title) {
                if(click && x>=603 && x<756 && y>=12 && y<41) return Keys.Language;
                for(int i=0;i<=SettingsChoice;i++)
                    if(x>=276 && x<492 && y>=TitleRow(i) && y<TitleRow(i)+31) {
                        choice=i;
                        return confirm;
                    }
            } else if(mode==ScreenMode.Campaign) {
                for(int i=0;i<(networkAvailable?2:1);i++)
                    if(x>=156 && x<382 && y>=151+i*57 && y<196+i*57) {
                        gateLan=i==1;
                        return confirm;
                    }
                if(click && !gateLan && x>=420 && x<610 && y>=131 && y<287) return Keys.Right;
                if(click && unlocked && y>=315 && y<340 && x>=230 && x<538) return x<384?Keys.One:Keys.Two;
                if(click && y>=341 && y<375 && x>=300 && x<610) return x>=(japanese?458:467)?Keys.Back:Keys.Enter;
            } else if(mode==ScreenMode.Loadout) {
                previewSpell=-1;
                for(int i=0;i<3;i++)
                    if(click && x>=SlotX(i) && x<SlotX(i)+170 && y>=76 && y<179) pickSlot=i;
                for(int k=0;k<6;k++)
                    if(x>=SpellX(k) && x<SpellX(k)+86 && y>=215 && y<290) {
                        previewSpell=k;
                        if(click) Equip(k);
                    }
                if(click && y>=355 && y<384) {
                    if(x>=187 && x<391) return Keys.Enter;
                    if(x>=405 && x<581) return Keys.Back;
                }
            } else if(mode==ScreenMode.Result) {
                if(click && x>=260 && x<508 && y>=239 && y<289) return y<263?Keys.Enter:Keys.Menu;
            } else if(gate!=null && click && x>=200 && x<545 && y>=336 && y<371)
                return x<(japanese?315:355)?Keys.Enter:Keys.Back;
            return Keys.None;
        }

        public void Pause()
        {
            if(mode!=ScreenMode.Duel && mode!=ScreenMode.Countdown && mode!=ScreenMode.Rest) return;
            pauseChoice=0; binding=-1;
            beforePause=mode;
            mode=ScreenMode.Paused;
        }
        public int SettingsChoice { get { return CampaignChoice+1; } }
        public int CampaignChoice { get { return networkAvailable?2:1; } }
#if DESKTOP
        // Deterministic opponent for combat tests and captured demos.
        internal Keys? scriptedOpponent;
#endif
        public void Step(Keys first,Pointer pointer=default(Pointer))
        {
            Keys press=first & ~previous;
            previous=first;
            bool back=(press&Keys.Back)!=0, enter=(press&Keys.Enter)!=0;
            if(mode==ScreenMode.Title)
            {
                if((press&Keys.Language)!=0) ToggleLanguage();
                int options=SettingsChoice+1;
                if((press&Keys.Down)!=0) choice=(choice+1)%options;
                if((press&Keys.Up)!=0) choice=(choice+options-1)%options;
                if((press&Keys.One)!=0) { choice=0; enter=true; }
                if((press&Keys.Two)!=0) { choice=1; enter=true; }
                if(networkAvailable && (press&Keys.Three)!=0) { choice=2; enter=true; }
                if(enter && choice==SettingsChoice) {
                    mode=ScreenMode.Settings;
                    pauseChoice=11;
                    binding=-1;
                }
                else if(enter && choice==CampaignChoice) mode=ScreenMode.Campaign;
                else if(enter && choice==1) lobby=true;
                else if(enter) StartPractice();
                else if(back) quit=true;
                return;
            }
            if(mode==ScreenMode.Settings) {
                if(PauseInput(press)) mode=ScreenMode.Title;
                return;
            }
            if(mode==ScreenMode.Campaign || mode==ScreenMode.Loadout)
            {
                SetupGate(press);
                return;
            }
            if(gate!=null && mode!=ScreenMode.Paused)
            {
                if(back) {
                    if(mode==ScreenMode.Duel || mode==ScreenMode.Rest) Pause();
                    else LeaveGate();
                } else StepGate(new GateInput(first,pointer,enter),new GateInput());
                return;
            }
            if(mode==ScreenMode.Paused)
            {
                if(PauseInput(press)) LeaveGate();
                return;
            }
            if(mode==ScreenMode.Result)
            {
                if((press&Keys.Menu)!=0 || back) LeaveGate();
                else if(enter) StartPractice();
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
#if DESKTOP
            Keys second=scriptedOpponent ?? BotInput();
#else
            Keys second=BotInput();
#endif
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
        V[] Pillars { get { return gate==null?Columns:gate.pillars; } }
        V Legal(V p) { return gate==null?Navigation.Legal(p):gate.Clamp(p); }
        void Move(Wizard w,Keys input)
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
            V target=pointer.aim;
            if(w.autoAim || (gate==null && id==1) || pointer.aim.x==0)
                target=gate==null?players[1-id].pos:gate.Target(w.pos,kind);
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
                    if(w.charge==12) Sound(Cue.Charge);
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
            Sound((Cue)kind);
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
                    foreach(V c in Pillars) if((p-c).Length<64) ok=false;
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
        // Refresh duration without resetting the half-second damage cadence.
        static int Refresh(int timer) { return timer==0?90:61+(timer-1)%30; }
        static int TickEffects(ref int bleed,ref int burn)
        {
            int damage=0;
            if(bleed>0 && --bleed%30==0) damage+=2;
            if(burn>0 && --burn%30==0) damage++;
            return damage;
        }
        static void ApplyEffect(Spell kind,ref int bleed,ref int burn,ref int slow)
        {
            if(kind==Spell.Shard) bleed=Refresh(bleed);
            if(kind==Spell.Flame) burn=Refresh(burn);
            if(kind==Spell.Frost) slow=60;
        }
        void Damage(int victim,int amount,V source,bool lightning,bool push=true)
        {
            Wizard w=players[victim];
            bool block=w.shield>0;
            hits.Add(new Hit{pos=w.pos,label=block ? "BLOCK" : "-"+amount,lightning=lightning});
            if(block) return;
            w.hurtTime=18;
            w.life=Math.Max(0,w.life-amount);
            if(push) w.pos=Legal(w.pos+(w.pos-source).Unit*(lightning?15:9));
        }
        void ResolveShots()
        {
            if(gate==null) {
                foreach(Wizard w in players) {
                    int damage=TickEffects(ref w.bleed,ref w.burn);
                    if(damage==0 || w.shield>0) continue;
                    w.life=Math.Max(0,w.life-damage);
                    hits.Add(new Hit{pos=w.pos,label="-"+damage});
                }
            } else foreach(Goblin e in gate.enemies) {
                int damage=TickEffects(ref e.bleed,ref e.burn);
                if(damage>0) HitGoblin(e,damage,false);
            }
            // Advance both sides before resolving hits. Sweep relative motion for crossing spells.
            foreach(Shot s in shots)
            {
                s.pos+=s.speed;
                if(--s.ttl<=0 || (gate!=null ? !gate.InRoom(s.pos) : s.pos.x<52 || s.pos.x>716 || s.pos.y<73 || s.pos.y>380)) { s.ttl=0; continue; }
                foreach(V c in Pillars)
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
                    if(b.ttl==0 || (gate==null?a.owner==b.owner:(a.owner==2)==(b.owner==2))) continue;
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
                    if(storm.wait==1 && (gate==null?s.owner!=storm.owner:s.owner==2) && (s.pos-storm.pos).Length<=Radius+s.radius)
                    { s.ttl=0; hits.Add(new Hit{pos=s.pos,label="CLASH"}); break; }
                if(gate!=null) { GateImpact(s); continue; }
                Wizard victim=players[1-s.owner];
                if(s.ttl>0 && (s.pos-victim.pos).Length<16+s.radius)
                {
                    if(victim.shield==0) ApplyEffect((Spell)s.kind,ref victim.bleed,ref victim.burn,ref victim.slow);
                    Damage(1-s.owner,s.damage,s.pos,false,s.kind!=(int)Spell.Fireball);
                    s.ttl=0;
                }
            }
            shots.RemoveAll(s=>s.ttl==0);
        }
        void ResolveStorms()
        {
            if(gate==null && storms.Count==2 && storms[0].wait==1 && storms[1].wait==1 &&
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
                if(gate!=null) {
                    bool landed=false;
                    foreach(Goblin enemy in gate.enemies)
                        if(!enemy.airborne && (s.pos-enemy.pos).Length<=Radius+(enemy.boss?64:10)) {
                            HitGoblin(enemy,32,true);
                            landed=true;
                        }
                    if(!landed) hits.Add(new Hit{pos=s.pos,label="MISS",lightning=true});
                }
                else if((s.pos-players[1-s.owner].pos).Length<=Radius)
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
