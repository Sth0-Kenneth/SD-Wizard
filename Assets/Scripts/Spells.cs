using System;
using System.Collections.Generic;

namespace Sunspire
{
    public enum Spell { Fireball, Flame, Frost, Shard, Strike, Ward }

    // Move and slot are one-shot commands. Aim and left button are continuous.
    public struct Pointer
    {
        public V aim, destination;
        public int slot; // 1..3, zero leaves selection unchanged
        public bool down;
        public int chargeKey; // held number, independent of the click and selection edge
        public void ClearEdges() { destination=new V(); slot=0; }
    }

    public static class Navigation
    {
        public static V Legal(V p)
        {
            p=new V(Math.Max(80,Math.Min(688,p.x)),Math.Max(106,Math.Min(351,p.y)));
            foreach(V c in Duel.Columns)
                if((p-c).Length<35) p=c+(p-c).Unit*35;
            return p;
        }
        public static float SegmentDistance(V a,V b,V p)
        {
            V d=b-a, f=p-a;
            float den=d.x*d.x+d.y*d.y;
            float t=den<0.0001f?0:Math.Min(1,Math.Max(0,(f.x*d.x+f.y*d.y)/den));
            return (a+d*t-p).Length;
        }
        static bool Clear(V a,V b)
        {
            foreach(V c in Duel.Columns) if(SegmentDistance(a,b,c)<34.99f) return false;
            return true;
        }
        // A small visibility graph routes right-click orders around the four pillars.
        public static void Plot(Wizard w,V target)
        {
            target=Legal(target);
            w.path.Clear();
            if(Clear(w.pos,target)) { w.path.Add(target); return; }
            var nodes=new List<V>{w.pos,target};
            foreach(V c in Duel.Columns)
                for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++)
                    if(i!=0 || j!=0) nodes.Add(c+new V(i*37,j*37));
            int n=nodes.Count;
            float[] cost=new float[n];
            bool[] seen=new bool[n];
            int[] prev=new int[n];
            for(int i=1;i<n;i++) cost[i]=float.MaxValue;
            while(true)
            {
                int best=-1;
                for(int i=0;i<n;i++)
                    if(!seen[i] && cost[i]<float.MaxValue && (best<0 || cost[i]<cost[best])) best=i;
                if(best<0) return;
                if(best==1) break;
                seen[best]=true;
                for(int i=1;i<n;i++)
                {
                    if(seen[i]) continue;
                    float alt=cost[best]+(nodes[best]-nodes[i]).Length;
                    if(alt>=cost[i] || !Clear(nodes[best],nodes[i])) continue;
                    cost[i]=alt; prev[i]=best;
                }
            }
            for(int i=1;i!=0;i=prev[i]) w.path.Insert(0,nodes[i]);
        }
    }
}
