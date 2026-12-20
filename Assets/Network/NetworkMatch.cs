using System;
using UnityEngine;

namespace Sunspire
{
    public sealed class NetworkMatch : IDisposable
    {
        [Serializable] class Packet
        {
            public string type="", code="", error="";
            public int seat,mode,round,ticks,remaining,winner;
            public int[] score;
            public Wizard[] players;
            public V[] portals;
            public Shot[] shots;
            public Storm[] storms;
            public Hit[] hits;
        }
        readonly Duel g;
        DuelSocket socket;
        float lastData,nextInput;
        int lastMask=-1;
        bool joined;
        string pendingPass="";
        public NetworkMatch(Duel game)
        {
            g=game;
            g.networkAvailable=true;
#if UNITY_WEBGL && !UNITY_EDITOR
            if(Application.absoluteURL.StartsWith("https://")) g.address="";
#endif
        }
        public bool Active { get { return g.lobby || socket!=null; } }
        public void Dispose() { if(socket!=null) socket.Dispose(); socket=null; }

        void Exit(string reason)
        {
            Dispose();
            joined=false;
            g.seat=-1;
            g.mode=ScreenMode.Title;
            g.notice=reason;
            g.lobby=reason.Length>0;
            g.voted=g.connecting=false;
            g.code="";
            g.editingCode=g.editingPass=false;
            g.pass=pendingPass="";
            lastMask=-1;
        }
        static bool PrivateHost(string host)
        {
            if(host=="localhost") return true;
            System.Net.IPAddress ip;
            if(!System.Net.IPAddress.TryParse(host,out ip)) return false;
            byte[] b=ip.GetAddressBytes();
            return b.Length==4 && (b[0]==127 || b[0]==10 ||
                b[0]==192 && b[1]==168 || b[0]==172 && b[1]>=16 && b[1]<=31);
        }
        void Connect()
        {
            string url=g.address.Trim().ToLowerInvariant();
            if(url.StartsWith("https://")) url="wss://"+url.Substring(8);
            if(!url.Contains("://"))
            {
                bool local=PrivateHost(url.Split(':')[0]);
                if(local && !url.Contains(":")) url+=":8787";
                url=(local?"ws://":"wss://")+url;
            }
            Uri u;
            if(!Uri.TryCreate(url,UriKind.Absolute,out u) || (u.Scheme!="ws" && u.Scheme!="wss") ||
                u.UserInfo!="" || u.Query!="" || u.Fragment!="" || u.Host.Length==0 ||
                (u.AbsolutePath!="/" && u.AbsolutePath!="/duel"))
            { g.notice="CHECK THE SERVER ADDRESS"; return; }
            if(g.code.Length!=0 && g.code.Length!=6) { g.notice="ENTER ALL SIX LETTERS OR DIGITS"; return; }
            if(u.Scheme=="ws" && (!PrivateHost(u.Host) || Application.absoluteURL.StartsWith("https://")))
            { g.notice="USE WSS FOR ONLINE PLAY"; return; }
            if(g.pass.Length!=0 && g.pass.Length!=12) { g.notice="ENTER ALL 12 CHARACTERS OF YOUR PLAYER PASS"; return; }
            if(g.pass.Length!=0 && u.Scheme!="wss" && !u.IsLoopback)
            { g.notice="PLAYER PASSES REQUIRE WSS"; return; }
            pendingPass=g.pass;
            g.pass="";
            g.address=u.GetLeftPart(UriPartial.Authority);
            g.notice="CONNECTING";
            g.connecting=true;
            lastData=Time.realtimeSinceStartup;
            socket=new DuelSocket(u.GetLeftPart(UriPartial.Authority)+"/duel");
        }
        void Edit()
        {
            if(Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                int field=((g.editingPass?2:g.editingCode?1:0)+(Input.GetKeyDown(KeyCode.UpArrow)?2:1))%3;
                g.editingCode=field==1; g.editingPass=field==2; return;
            }
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { Connect(); return; }
            string s=g.editingPass?g.pass:g.editingCode?g.code:g.address;
            bool ctrl=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)||Input.GetKey(KeyCode.LeftCommand);
            string typed=Input.inputString;
            if((ctrl && Input.GetKeyDown(KeyCode.A)) || Input.GetKeyDown(KeyCode.Delete)) { s=""; typed=""; g.notice=""; }
#if !UNITY_WEBGL || UNITY_EDITOR
            if(ctrl && Input.GetKeyDown(KeyCode.V)) { s=""; typed=GUIUtility.systemCopyBuffer; }
#endif
            if(string.IsNullOrEmpty(typed) && Input.GetKeyDown(KeyCode.Backspace)) typed="\b";
            foreach(char c in typed??"")
            {
                g.notice="";
                if(c=='\b') { if(s.Length>0) s=s.Substring(0,s.Length-1); continue; }
                bool alpha=(c>='A'&&c<='Z')||(c>='a'&&c<='z')||(c>='0'&&c<='9');
                if(g.editingPass) { if(alpha && s.Length<12) s+=char.ToUpperInvariant(c); }
                else if(g.editingCode) { if(alpha && s.Length<6) s+=char.ToUpperInvariant(c); }
                else if((alpha || ".-:/".IndexOf(c)>=0) && s.Length<64) s+=c;
            }
            if(g.editingPass) g.pass=s; else if(g.editingCode) g.code=s; else g.address=s;
        }
        void Accept(Packet p)
        {
            if(p==null) throw new FormatException();
            if(p.type=="error")
            {
                Exit(p.error=="auth"?"GET A NEW PLAYER PASS AT YOUR SERVER /WIZARD.HTML":
                     p.error=="expired"?"SESSION ENDED / SIGN IN AGAIN":
                     p.error=="limit"?"TOO MANY ATTEMPTS / TRY AGAIN LATER":
                     p.error=="room"?"ROOM UNAVAILABLE / CHECK CODE AND GET A NEW PASS IF ONLINE":p.error=="left"?"YOUR OPPONENT LEFT":"SERVER REFUSED THIS CONNECTION");
                return;
            }
            if(p.type=="authenticated" && !joined) { socket.Send(g.code==""?"create":"join "+g.code); return; }
            if(p.type=="seat")
            {
                if(p.seat<0 || p.seat>1 || p.code==null || p.code.Length!=6) throw new FormatException();
                g.seat=p.seat; g.code=p.code; joined=true;
                g.notice="WAITING FOR RIVAL";
                return;
            }
            if(p.type=="ping") return;
            if(!joined || p.type!="frame" || p.players.Length!=2 || p.score.Length!=2 ||
               (p.mode!=1 && p.mode!=2 && p.mode!=4 && p.mode!=5) || p.shots.Length>32 ||
               p.portals.Length>3 || p.hits.Length>48 || p.storms.Length>4 || p.winner < -1 || p.winner>1) throw new FormatException();
            foreach(var w in p.players)
                if(w==null || w.cooldown.Length!=3 || w.spells.Length!=3 || w.selected<0 || w.selected>2 || Array.Exists(w.spells,k=>k<0 || k>=Duel.Recovery.Length) || w.life<0 || w.life>100 ||
                   !(w.pos.x>=0 && w.pos.x<=768 && w.pos.y>=0 && w.pos.y<=432)) throw new FormatException();
            foreach(var h in p.hits) if(h==null || h.label==null || h.label.Length>6) throw new FormatException();
            foreach(var s in p.storms) if(s==null || s.wait<0 || s.wait>35) throw new FormatException();
            foreach(var s in p.shots) if(s==null || s.kind<0 || s.kind>3 || s.radius<1 || s.radius>16) throw new FormatException();
            g.mode=(ScreenMode)p.mode;
            g.lobby=g.connecting=g.solo=false;
            if(g.mode!=ScreenMode.Result) g.voted=false;
            g.players=p.players; g.ticks=p.ticks; g.round=p.round;
            g.score=p.score; g.remaining=p.remaining; g.winner=p.winner;
            g.portals.Clear(); g.portals.AddRange(p.portals);
            g.shots.Clear(); g.shots.AddRange(p.shots);
            g.storms.Clear(); g.storms.AddRange(p.storms);
            g.hits.Clear(); g.hits.AddRange(p.hits);
        }
        public void Update(Keys held,Pointer pointer)
        {
            if(Input.GetKeyDown(KeyCode.Escape) || (g.mode==ScreenMode.Result && Input.GetKeyDown(KeyCode.M)))
            { Exit(""); return; }
            if(socket==null) { Edit(); return; }
            float now=Time.realtimeSinceStartup;
            if(now-lastData>12) { Exit("NO RESPONSE FROM SERVER"); return; }
            try
            {
                string msg;
                while(socket!=null && !string.IsNullOrEmpty(msg=socket.Read()))
                {
                    lastData=now;
                    if(msg=="CLOSED") { Exit(joined?"SERVER DISCONNECTED":"CANNOT CONNECT / CHECK SERVER AND PORT"); return; }
                    if(msg=="OPEN") {
                        socket.Send(pendingPass==""?"guest":"auth "+pendingPass);
                        pendingPass="";
                    }
                    else Accept(JsonUtility.FromJson<Packet>(msg));
                }
            }
            catch(Exception) { Exit("INCOMPATIBLE SERVER"); return; }
            if(!joined || socket==null) return;
            if(g.mode==ScreenMode.Result && !g.voted && (held&Keys.Enter)!=0)
            { socket.Send("again"); g.voted=true; }
            int mask=Application.isFocused?(((int)held&127)|(pointer.down?128:0)|(pointer.chargeKey<<8)):0;
            V aim=pointer.aim;
            if(mask!=lastMask || pointer.slot>0 || pointer.destination.x>0 || now>=nextInput)
            {
                socket.Send("c "+mask+" "+pointer.slot+" "+(int)aim.x+" "+(int)aim.y+" "+
                            (int)pointer.destination.x+" "+(int)pointer.destination.y);
                lastMask=mask;
                nextInput=now+(pointer.down || pointer.chargeKey>0 ? .033f : .15f);
            }
        }
    }
}
