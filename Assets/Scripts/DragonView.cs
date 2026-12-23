using System;

namespace Sunspire
{
    public partial class ArenaView
    {
        void Barrier(int x,int y,bool horizontal)
        {
            int length=horizontal?384:256;
            for(int j=0;j<length;j+=8) {
                int a=horizontal?x+j:x,b=horizontal?y:y+j;
                Box(a-8,b-8,horizontal?8:16,horizontal?16:8,0x57288a);
                Diamond(a,b,4,(j+clock/2)%32<9?Paper:Violet);
            }
        }
        void Marker(V p,string name,int color)
        {
            int x=ScreenX((int)p.x),y=ScreenY((int)p.y);
            if(x>26 && x<W-26 && y>63 && y<369) return;
            V saved=origin; float scale=zoom;
            zoom=1; origin=new V();
            int u=Math.Max(36,Math.Min(732,x)),v=Math.Max(76,Math.Min(340,y));
            V dir=new V(x-u,y-v).Unit;
            Frame(u-22,v-9,44,18,color,Ink);
            Text(name,u,v-3,color);
            Diamond(u+(int)(dir.x*28),v+(int)(dir.y*16),5,color);
            origin=saved; zoom=scale;
        }
        void BossBar(Dragon d)
        {
            Frame(213,71,342,26,Bronze,Ink);
            Text(d.body.life+" / "+d.body.maximum,384,76,Gold,1,true,2);
            Box(218,89,332,5,Dim);
            Box(218,89,332*d.body.life/d.body.maximum,5,d.Rage?0xff6836:Red);
        }
        void Warning(V p,int r,int timer,int duration)
        {
            int x=(int)p.x,y=(int)p.y;
            Ring(x,y,r,r,Ink,6);
            Ring(x,y,r,r,0xff5537,4);
            int inside=r*timer/duration;
            Ring(x,y,inside,inside,Gold,3);
            Star(x,y,11,Red);
        }
        void Ray(V start,V end,bool fire)
        {
            V step=(end-start).Unit;
            float length=(end-start).Length;
            for(int layer=0;layer<(fire?3:1);layer++)
            for(int n=0;n<length;n+=fire?5:10) {
                V p=start+step*n;
                int x=(int)p.x,y=(int)p.y;
                if(fire) {
                    Diamond(x,y,layer==0?23+(n+clock)%8:layer==1?17:10,
                        layer==0?0xd13221:layer==1?0xff8427:0xffed99);
                } else Diamond(x,y,4,0xff7355);
            }
        }
        // Emberwing128 has four eight-frame actions per facing. Match the casts
        // to the encounter timers while keeping the supplied 130 ms idle cadence.
        void Emberwing(Dragon d,int x,int y)
        {
            int row=0, frame=clock*5/39%8;
            if(d.action==Attack.Volley) {
                row=1; frame=Math.Min(7,(36-d.timer)*8/36);
            } else if(d.action==Attack.Breath) {
                row=2;
                frame=d.timer>120?(180-d.timer)/15:d.timer<=10?7-d.timer/6:4+((120-d.timer)/5)%2;
            } else if(d.action==Attack.Meteors) {
                row=3; frame=(78-d.timer)*8/78;
            }
            bool up=d.action==Attack.Breath?d.Beam.y<0:d.facingUp;
            if(up) row+=4;
            Image("Emberwing-"+row+"-"+frame,x,y+(up?-5:8),240);
            if(d.action==Attack.Volley)
                Image(Fx(2,10),x,y+(up?-46:25),72-d.timer);
            if(d.action==Attack.Breath && d.timer<=120 && (d.BeamEnd(d.Beam)-d.body.pos).Length>126) {
                V axis=d.Beam;
                Directed("EmberMagic-1-"+(3+clock/5%3),d.body.pos+axis*72,new V(axis.y,-axis.x),112);
            }
        }
        void DrawDragon(Dragon d)
        {
            V p=d.body.pos;
            int x=(int)p.x,y=(int)p.y;
            if(d.fireTime>0) {
                Ring((int)d.fire.x,(int)d.fire.y,86,86,0xf75b31,6);
                for(int i=0;i<16;i++) {
                    V flame=d.fire+Dragon.Turn(new V(86,0),i*Math.PI/8);
                    Image(Fx(2,8+(clock/4+i)%4),(int)flame.x,(int)flame.y,43);
                }
            }
            if(d.action==Attack.Dive) {
                Warning(d.landing,90,d.timer,72);
                Ring((int)d.landing.x,(int)d.landing.y,d.timer+10,d.timer/2+5,Ink,6);
                return;
            }
            if(d.action==Attack.Meteors) foreach(V m in d.marks) Warning(m,58,d.timer,78);
            if(d.action==Attack.Breath) {
                Ray(p,d.BeamEnd(d.Beam),d.timer<=120);
                if(d.timer>120) Ray(p,d.BeamEnd(Dragon.Turn(d.aim,Math.PI/3)),false);
            }
            if(d.action==Attack.Volley) {
                for(int j=-d.spread;j<=d.spread;j++) Ray(p,p+Dragon.Turn(d.aim,j*.24)*200,false);
            }
            Ring(x,y+47,86,19,Ink,9);
            Emberwing(d,x,y);
            StatusParticles(x,y,d.body.bleed,d.body.burn,d.body.slow,62);

        }
    }
}
