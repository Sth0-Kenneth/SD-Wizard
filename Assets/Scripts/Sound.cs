using System;
using System.IO;
#if DESKTOP
using System.Runtime.InteropServices;
using System.Threading;
#else
using UnityEngine;
#endif

namespace Sunspire
{
    // The first six entries correspond to Spell. See Tools/MakeSfx.py for the mix.
    public enum Cue { Fireball, Flame, Frost, Shard, Strike, Ward, Charge, Roar, Volley, Breath, Dive, Land, Meteors, Defeat }

    public partial class Duel
    {
        public int volume=70;
        public bool muted;
        public Action<Cue> playSound;
        public Action<int> setVolume;
        public void Sound(Cue cue)
        {
            if(!muted && volume>0 && playSound!=null) playSound(cue);
        }
        void AudioSetting(int level,bool silence)
        {
            volume=Math.Max(0,Math.Min(100,level));
            muted=silence;
            SaveControls();
            if(setVolume!=null) setVolume(muted?0:volume);
            Sound(Cue.Shard);
        }
        // Network duels receive authoritative frames, unlike the locally simulated campaign.
        public void FrameSounds(Wizard[] next)
        {
            if(lobby || players.Length!=2) return;
            for(int i=0;i<2;i++) {
                Wizard old=players[i],w=next[i];
                if(old.charge<12 && w.charge>=12) Sound(Cue.Charge);
                for(int k=0;k<3;k++)
                    if(w.cooldown[k]>old.cooldown[k]) Sound((Cue)w.spells[k]);
            }
        }
    }

    sealed class BattleAudio : IDisposable
    {
        const int Rate=22050, Count=(int)Cue.Defeat+1;
        readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
        readonly long[] next=new long[Count];
        readonly Duel game;
#if DESKTOP
        readonly short[][] clips=new short[Count][];
        readonly int[] offsets=new int[Count*2];
        readonly object sync=new object();
        int volume;
        WaveOutput output;
#else
        readonly AudioClip[] clips=new AudioClip[Count];
        readonly AudioSource output;
#endif
#if DESKTOP
        public BattleAudio(Duel duel,bool device=true)
#else
        public BattleAudio(Duel duel,GameObject host)
#endif
        {
            game=duel;
#if DESKTOP
            Stream bank=typeof(BattleAudio).Assembly.GetManifestResourceStream("BattleSounds");
#else
            if(UnityEngine.Object.FindAnyObjectByType<AudioListener>()==null) host.AddComponent<AudioListener>();
            output=host.AddComponent<AudioSource>();
            output.playOnAwake=false;
            output.spatialBlend=0;
            Stream bank=new MemoryStream(Resources.Load<TextAsset>("BattleSounds").bytes);
#endif
            using(var reader=new BinaryReader(bank)) {
                for(int i=0;i<Count;i++) {
                    int bytes=reader.ReadInt32();
                    short[] pcm=new short[bytes/2];
                    Buffer.BlockCopy(reader.ReadBytes(bytes),0,pcm,0,bytes);
#if DESKTOP
                    clips[i]=pcm;
                    offsets[i]=offsets[i+Count]=pcm.Length;
#else
                    clips[i]=AudioClip.Create(((Cue)i).ToString(),pcm.Length,1,Rate,false);
                    clips[i].SetData(Array.ConvertAll(pcm,x=>x/32768f),0);
#endif
                }
            }
            SetVolume(game.muted?0:game.volume);
            game.setVolume=SetVolume;
            game.playSound=Play;
#if DESKTOP
            if(device) output=new WaveOutput(Mix);
#endif
        }
        void SetVolume(int level)
        {
#if DESKTOP
            lock(sync) {
                volume=level;
                if(level==0) for(int i=0;i<Count;i++) offsets[i]=offsets[i+Count]=clips[i].Length;
            }
#else
            output.volume=level/100f;
            if(level==0) output.Stop();
#endif
        }
        void Play(Cue cue)
        {
            int i=(int)cue;
            long ms=clock.ElapsedMilliseconds;
            if(ms<next[i]) return;
            next[i]=ms+(cue==Cue.Flame || cue==Cue.Frost?295:65);
#if DESKTOP
            lock(sync) {
                // Alternate voices to let the previous cast fade naturally.
                int voice=offsets[i]>=offsets[i+Count]?i:i+Count;
                offsets[voice]=0;
            }
#else
            output.PlayOneShot(clips[i]);
#endif
        }
#if DESKTOP
        internal void Mix(short[] block)
        {
            lock(sync) {
                for(int j=0;j<block.Length;j++) {
                    int sum=0;
                    for(int i=0;i<Count;i++) {
                        if(offsets[i]<clips[i].Length) sum+=clips[i][offsets[i]++];
                        if(offsets[i+Count]<clips[i].Length) sum+=clips[i][offsets[i+Count]++];
                    }
                    block[j]=(short)Math.Max(-32768,Math.Min(32767,sum*volume/100));
                }
            }
        }
#endif
        public void Dispose()
        {
            game.playSound=null;
            game.setVolume=null;
#if DESKTOP
            if(output!=null) output.Dispose();
#else
            foreach(AudioClip clip in clips) UnityEngine.Object.Destroy(clip);
#endif
        }
    }

#if DESKTOP
    // Queue short PCM blocks so effects overlap without interrupting the game thread.
    sealed class WaveOutput : IDisposable
    {
        [StructLayout(LayoutKind.Sequential,Pack=2)]
        struct Format {
            public ushort tag,channels;
            public uint rate,bytesPerSecond;
            public ushort align,bits,extra;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Header {
            public IntPtr data;
            public uint bytes,recorded;
            public IntPtr user;
            public uint flags,loops;
            public IntPtr next,reserved;
        }
        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr handle,uint id,ref Format format,IntPtr callback,IntPtr user,uint flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr handle,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr handle,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr handle,IntPtr header,int size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr handle);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr handle);

        readonly Thread thread;
        volatile bool stop;
        public WaveOutput(Action<short[]> mix)
        {
            thread=new Thread(()=>Run(mix)){IsBackground=true,Name="SD Wizard SFX"};
            thread.Start();
        }
        void Run(Action<short[]> mix)
        {
            IntPtr handle;
            var fmt=new Format{tag=1,channels=1,rate=22050,bytesPerSecond=44100,align=2,bits=16};
            if(waveOutOpen(out handle,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0)!=0) return;
            var block=new short[384];
            int size=Marshal.SizeOf(typeof(Header)),bytes=block.Length*2;
            int flags=Marshal.OffsetOf(typeof(Header),"flags").ToInt32();
            var headers=new IntPtr[4];
            int prepared=0;
            try {
                for(int i=0;i<headers.Length;i++) {
                    IntPtr h=headers[i]=Marshal.AllocHGlobal(size+bytes);
                    Marshal.StructureToPtr(new Header{data=IntPtr.Add(h,size),bytes=(uint)bytes},h,false);
                    if(waveOutPrepareHeader(handle,h,size)!=0) return;
                    prepared++;
                }
                int index=0;
                while(!stop) {
                    IntPtr h=headers[index];
                    if((Marshal.ReadInt32(h,flags)&16)!=0) { Thread.Sleep(4); continue; } // WHDR_INQUEUE
                    mix(block);
                    Marshal.Copy(block,0,IntPtr.Add(h,size),block.Length);
                    if(waveOutWrite(handle,h,size)!=0) return;
                    index=(index+1)%headers.Length;
                }
            } finally {
                waveOutReset(handle);
                for(int i=0;i<prepared;i++) waveOutUnprepareHeader(handle,headers[i],size);
                foreach(IntPtr h in headers) if(h!=IntPtr.Zero) Marshal.FreeHGlobal(h);
                waveOutClose(handle);
            }
        }
        public void Dispose() { stop=true; thread.Join(); }
    }
#endif
}
