using System;
using System.Collections.Generic;

namespace Sunspire
{
    public class Art
    {
        public readonly int w,h;
        public readonly int[] pixels;
        public Art(int w,int h,int[] pixels) { this.w=w; this.h=h; this.pixels=pixels; }
    }

    // The two hosts share a fixed-resolution, point-sampled ARGB frame.
    public partial class Canvas
    {
        public const int W=768,H=432;
        public readonly int[] pixels=new int[W*H];
        protected readonly Dictionary<string,Art> art=new Dictionary<string,Art>();
        public Canvas(Func<string,Art> load)
        {
            foreach(string name in "Japanese Courtyard EastRoad Sanctum Raider Slinger Blue Red Pillar Title Bolt Strike Ward Burst Portal Flame Frost Shard".Split(' '))
                art[name]=load(name);
            foreach(string team in new[]{"Blue","Red"})
                foreach(string action in new[]{"idle","run","cast","hurt","death"})
                    Slice(team+action,load(team+action));
            Slice("Starfall",load("Starfall"));
            Slice("Emberwing",load("Ignis"),128);
            Slice("EmberMagic",load("EmberMagic"),128);
        }
        void Slice(string name,Art sheet,int size=64)
        {
            for(int y=0;y<sheet.h/size;y++) for(int x=0;x<sheet.w/size;x++)
            {
                var cell=new int[size*size];
                for(int j=0;j<size;j++) Array.Copy(sheet.pixels,(size*y+j)*sheet.w+x*size,cell,j*size,size);
                art[name+"-"+y+"-"+x]=new Art(size,size,cell);
            }
        }
        protected static string Fx(int row,int frame)
        {
            return "Starfall-"+row+"-"+frame;
        }
        // Apply the camera to world drawing only. The HUD stays at native resolution.
        protected V origin;
        protected float zoom=1;
        protected int ScreenX(int x) { return (int)Math.Floor((x-origin.x)/zoom); }
        protected int ScreenY(int y) { return (int)Math.Floor((y-origin.y)/zoom); }
        protected void Box(int x,int y,int w,int h,int color)
        {
            if(zoom!=1) {
                w=Math.Max(1,ScreenX(x+w)-ScreenX(x));
                h=Math.Max(1,ScreenY(y+h)-ScreenY(y));
            }
            x=ScreenX(x); y=ScreenY(y);
            int right=Math.Min(W,x+w), bottom=Math.Min(H,y+h);
            for(int j=Math.Max(0,y);j<bottom;j++)
                for(int i=Math.Max(0,x);i<right;i++) pixels[j*W+i]=color | unchecked((int)0xff000000);
        }
        protected void Darken()
        {
            for(int i=0;i<pixels.Length;i++)
                pixels[i]=unchecked((int)0xff07091a)+((pixels[i]&0xfefefe)>>1);
        }
        protected void Image(string key,int cx,int cy,int wide=0,bool flip=false)
        {
            Art a=art[key];
            cx=ScreenX(cx); cy=ScreenY(cy);
            int w=(int)((wide==0?a.w:wide)/zoom), h=a.h*w/a.w;
            int x=cx-w/2,y=cy-h/2;
            for(int j=Math.Max(0,-y); j<h && j+y<H;j++)
            {
                int row=j*a.h/h*a.w;
                for(int i=Math.Max(0,-x);i<w && i+x<W;i++)
                {
                    int u=i*a.w/w;
                    int col=a.pixels[row+(flip?a.w-1-u:u)];
                    if(col<0) pixels[(y+j)*W+x+i]=col;
                }
            }
        }
        protected void Directed(string key,V center,V velocity,int size)
        {
            Art a=art[key];
            center=(center-origin)*(1/zoom);
            size=(int)(size/zoom);
            V dir=velocity.Unit;
            int r=size*3/4;
            for(int y=-r;y<=r;y++) for(int x=-r;x<=r;x++)
            {
                int u=(int)Math.Floor((x*dir.x+y*dir.y)*a.w/size+a.w/2f);
                int v=(int)Math.Floor((y*dir.x-x*dir.y)*a.h/size+a.h/2f);
                if(u<0 || u>=a.w || v<0 || v>=a.h) continue;
                int px=(int)center.x+x, py=(int)center.y+y;
                int color=a.pixels[v*a.w+u];
                if(color<0 && px>=0 && px<W && py>=0 && py<H) pixels[py*W+px]=color;
            }
        }
        protected void Diamond(int x,int y,int r,int c)
        {
            for(int i=-r;i<=r;i++) { int n=r-Math.Abs(i); Box(x-n,y+i,2*n+1,1,c); }
        }
        protected void Ring(int x,int y,int rx,int ry,int c,int thick=1)
        {
            for(int i=0;i<360;i++)
            {
                double angle=i*Math.PI/180;
                Box(x+(int)Math.Round(rx*Math.Cos(angle)),y+(int)Math.Round(ry*Math.Sin(angle)),thick,thick,c);
            }
        }
        const string Alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-:/.!+_";
        static readonly string[] Font={
            "0E11111F111111","1E11111E11111E","0F10101010100F","1E11111111111E","1F10101E10101F",
            "1F10101E101010","0F10101311110F","1111111F111111","1F04040404041F","0702020202120C",
            "11121418141211","1010101010101F","111B1515111111","11191513111111","0E11111111110E",
            "1E11111E101010","0E11111115120D","1E11111E141211","0F10100E01011E","1F040404040404",
            "1111111111110E","11111111110A04","11111115151B11","11110A040A1111","11110A04040404","1F01020408101F",
            "0E11131519110E","040C040404040E","0E11010204081F","1E01010E01011E","02060A121F0202",
            "1F10101E01011E","0E10101E11110E","1F010204080808","0E11110E11110E","0E11110F01010E",
            "0000001F000000","00040000000400","01010204081010","00000000000C0C","04040404040004","0004041F040400","0000000000001F"
        };
        static readonly byte[,] Glyphs=MakeFont();
        static byte[,] MakeFont()
        {
            byte[,] glyphs=new byte[Font.Length,7];
            for(int i=0;i<Font.Length;i++) for(int y=0;y<7;y++)
                glyphs[i,y]=Convert.ToByte(Font[i].Substring(y*2,2),16);
            return glyphs;
        }
        protected void Text(string s,int x,int y,int color,int scale=1,bool center=true,int spacing=1,bool literal=false)
        {
            if(!literal) s=Tr(s);
            foreach(char ch in s) if(ch>127) { JapaneseText(s,x,y,color,scale,center); return; }
            int advance=scale*(5+spacing);
            if(center) x-=(s.Length*advance-spacing*scale)/2;
            foreach(char ch in s)
            {
                int id=Alphabet.IndexOf(ch);
                if(id>=0) for(int j=0;j<7;j++) for(int i=0;i<5;i++)
                    if((Glyphs[id,j]&(16>>i))!=0) Box(x+i*scale,y+j*scale,scale,scale,color);
                x+=advance;
            }
        }
    }
}
