using System;
using System.Threading;
#if !DESKTOP
using UnityEngine;
#endif

namespace Sunspire.Editor
{
    // Run via Tools/CheckGate.ps1 against a disposable LAN server on loopback.
    public static class GateCheck
    {

        public static void Run()
        {
#if !DESKTOP
            var road=Resources.Load<Texture2D>("EastRoad");
            var shrine=Resources.Load<Texture2D>("Sanctum");
            var dragon=Resources.Load<Texture2D>("Ignis");
            var effects=Resources.Load<Texture2D>("EmberMagic");
            if(!dragon || !dragon.isReadable || dragon.width!=1024 || dragon.height!=1024 ||
               !effects || !effects.isReadable || effects.width!=1024 || effects.height!=384)
                throw new Exception("Invalid Emberwing sprite sheets");
            if(road.width!=4096 || road.height!=1280 || shrine.width!=2048 || shrine.height!=2304 ||
               !road.isReadable || !shrine.isReadable)
                throw new Exception("Campaign texture import settings are invalid");
#endif
            var a=new Duel{gateLan=true,lobby=true,address="127.0.0.1:18785",loadout=new[]{1,4,5}};
            var b=new Duel{gateLan=true,lobby=true,address=a.address,loadout=new[]{1,4,5}};
            using(var host=new NetworkMatch(a))
            using(var guest=new NetworkMatch(b)) {
                var timer=System.Diagnostics.Stopwatch.StartNew();
                host.Connect();
                bool started=false;
                int stage=0;
                while(timer.Elapsed.TotalSeconds<160) {
                    Play(a,host);
                    if(a.seat==0 && !started) {
                        b.code=a.code;
                        guest.Connect();
                        started=true;
                    }
                    if(started) Play(b,guest);
                    if((a.gate==null && !a.connecting) || (started && b.gate==null && !b.connecting))
                        throw new Exception("LAN handshake failed "+a.notice+" / "+b.notice);
                    if(a.gate!=null && b.gate!=null && a.mode==b.mode) {
                        if(a.seat!=0 || b.seat!=1 || a.players[1].spells[0]!=1 || b.players[0].spells[0]!=1)
                            throw new Exception("Seat or loadout mismatch");
                        if(a.mode==ScreenMode.Wipe) throw new Exception("Team wiped in wave "+a.gate.wave);
                        if(stage==0 && a.mode==ScreenMode.Duel) stage=1;
                        if(stage==1 && a.mode==ScreenMode.Rest) stage=2;
                        if(stage==2 && a.mode==ScreenMode.Clear && a.gate.elapsed==b.gate.elapsed && a.chapter==2 && a.unlocked && b.unlocked) {
                            for(int i=0;i<2;i++)
                                if(a.players[i].life!=b.players[i].life ||
                                    (a.players[i].pos-b.players[i].pos).Length>0)
                                    throw new Exception("Final state diverged");
                            #if DESKTOP
                            System.IO.File.WriteAllText("Logs/GatePass.txt","Both clients cleared the road and defeated Ignis after Sanctum tick "+a.gate.elapsed);
#else
                            Debug.Log("PASS Outer Gate LAN. Both Unity clients cleared the road and defeated Ignis after Sanctum tick "+a.gate.elapsed);
#endif
                            return;
                        }
                    }
                    Thread.Sleep(10);
                }
                throw new TimeoutException("Gate timed out "+a.mode+" / "+b.mode+" stage "+stage);
            }
        }
        static void Play(Duel game,NetworkMatch match)
        {
            var input=Drive(game);
            match.Update(input.confirm?Keys.Enter:input.keys,input.pointer);
        }

        // Play using only regular controls and camera-relative pointer coordinates.
        public static GateInput Drive(Duel game)
        {
            Gate gate=game.gate;
            if(gate==null || game.mode==ScreenMode.Intro)
                return new GateInput{confirm=gate!=null && !gate.ready[game.Local]};
            if(game.mode!=ScreenMode.Duel && game.mode!=ScreenMode.Rest) return new GateInput();
            Wizard w=game.players[game.Local];
            bool rest=game.mode==ScreenMode.Rest;
            V target=rest?gate.Exit:gate.Target(w.pos,Spell.Flame);
            V delta=target-w.pos;
            Keys key=Keys.None;
            Pointer pointer=new Pointer();
            bool dodge=gate.fighting && gate.dragon.action==Attack.Dive;
            if(!rest) {
                key=Keys.Bolt;
                if(w.cooldown[1]==0 && delta.Length<315 && !dodge) key=Keys.Strike;
                if(gate.fighting && w.cooldown[2]==0 && gate.dragon.timer<30 &&
                    (gate.dragon.action==Attack.Volley || dodge || gate.dragon.action==Attack.Meteors))
                    key=Keys.Ward;
            }
            if(gate.fighting && gate.dragon.action==Attack.Breath && gate.dragon.timer>45) {
                V axis=gate.dragon.aim;
                V evade=Dragon.Turn(axis,-Math.PI/2);
                if(gate.dragon.timer>98)
                    key|=Math.Abs(evade.x)>Math.Abs(evade.y)?(evade.x>0?Keys.Right:Keys.Left):(evade.y>0?Keys.Down:Keys.Up);
                else key|=Math.Abs(delta.x)>Math.Abs(delta.y)?(delta.x>0?Keys.Right:Keys.Left):(delta.y>0?Keys.Down:Keys.Up);
            }
            else if(dodge) key|=gate.dragon.landing.x>1024?Keys.Left:Keys.Right;
            else if(delta.Length>(rest?25:gate.fighting?118:65) && game.ticks%12<3) {
                V step=w.pos+delta.Unit*Math.Min(145,delta.Length);
                pointer.destination=(step-gate.Camera(w.pos))*(1/gate.Zoom);
                pointer.destination.x=Math.Max(1,Math.Min(767,pointer.destination.x));
                pointer.destination.y=Math.Max(45,Math.Min(386,pointer.destination.y));
            }
            return new GateInput(key,pointer,false);
        }
    }
}
