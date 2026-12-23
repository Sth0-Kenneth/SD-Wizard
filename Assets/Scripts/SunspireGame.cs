using System;
using UnityEngine;

namespace Sunspire
{
    [DisallowMultipleComponent]
    public sealed class SunspireGame : MonoBehaviour
    {
        readonly Duel duel=new Duel();
        readonly byte[] buffer=new byte[Canvas.W*Canvas.H*4];
        ArenaView view;
        NetworkMatch network;
        BattleAudio sounds;
        Texture2D surface;
        float accumulated;
        Keys pending;
        Pointer pointer;
        Vector3 lastMouse;
        bool suppressCast;

        static Art LoadArt(string name)
        {
            Texture2D texture=Resources.Load<Texture2D>(name);
            if (!texture) throw new InvalidOperationException("Missing game image "+name);
            int w=texture.width, h=texture.height;
            Color32[] colors=texture.GetPixels32();
            int[] data=new int[w*h];
            for(int j=0;j<h;j++)
                for(int i=0;i<w;i++)
                {
                    Color32 c=colors[(h-1-j)*w+i];
                    data[j*w+i]=(c.a<<24)|(c.r<<16)|(c.g<<8)|c.b;
                }
            return new Art(w,h,data);
        }
        void Awake()
        {
            var cam=gameObject.AddComponent<Camera>();
            cam.orthographic=true;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color32(12,11,28,255);
            cam.cullingMask=0;
            Application.targetFrameRate=60;
            Application.runInBackground=true;
            duel.unlocked=PlayerPrefs.GetInt("SanctumUnlocked",0)==1;
            duel.saveUnlock=delegate { PlayerPrefs.SetInt("SanctumUnlocked",1); PlayerPrefs.Save(); };
            duel.LoadControls(PlayerPrefs.GetString("MovementKeys","WASD"));
            duel.saveControls=delegate(string map) { PlayerPrefs.SetString("MovementKeys",map); PlayerPrefs.Save(); };
            sounds=new BattleAudio(duel,gameObject);
            network=new NetworkMatch(duel);
            view=new ArenaView(LoadArt);
            surface=new Texture2D(Canvas.W,Canvas.H,TextureFormat.RGBA32,false);
            surface.filterMode=FilterMode.Point;
            surface.wrapMode=TextureWrapMode.Clamp;
            Redraw();
        }
        void OnDestroy() { sounds?.Dispose(); network?.Dispose(); if(surface) Destroy(surface); }
        void OnApplicationFocus(bool focused)
        {
            if(!focused && view!=null) { if(!network.Active) duel.Pause(); pending=Keys.None; pointer=new Pointer(); Redraw(); }
        }
        static KeyCode Code(char c) { return (KeyCode)(c>='A'?(int)KeyCode.A+c-'A':(int)KeyCode.Alpha0+c-'0'); }
        void ReadInput()
        {
            if(duel.binding>=0) {
                pending=Input.GetKeyDown(KeyCode.Escape)?Keys.Back:Keys.None;
                foreach(char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")
                    if(Input.GetKeyDown(Code(c))) { duel.Bind(c); break; }
                return;
            }
            bool Down(KeyCode code) => Input.GetKey(code)||Input.GetKeyDown(code);
            foreach(char c in duel.controls)
                if((!duel.HasMenu || c>='A') && Down(Code(c))) pending|=duel.Direction(c);
            if(Down(KeyCode.LeftArrow)) pending|=Keys.Left;
            if(Down(KeyCode.RightArrow)) pending|=Keys.Right;
            if(Down(KeyCode.UpArrow)) pending|=Keys.Up;
            if(Down(KeyCode.DownArrow)) pending|=Keys.Down;
            if(Down(KeyCode.Return)||Down(KeyCode.KeypadEnter)) pending|=Keys.Enter;
            if(Down(KeyCode.Escape)) pending|=Keys.Back;
            if(Down(KeyCode.M)) pending|=Keys.Menu;
            if(Down(KeyCode.Alpha1)) pending|=Keys.One;
            if(Down(KeyCode.Alpha2)) pending|=Keys.Two;
            if(Down(KeyCode.Alpha3)) pending|=Keys.Three;
            if(Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen=!Screen.fullScreen;
        }
        void ReadPointer()
        {
            if(!Application.isFocused) return;
            float scale=Mathf.Min(Screen.width/(float)Canvas.W,Screen.height/(float)Canvas.H);
            Vector3 m=Input.mousePosition;
            float x=(m.x-Screen.width*.5f)/scale+Canvas.W*.5f;
            float y=(Screen.height*.5f-m.y)/scale+Canvas.H*.5f;
            bool click=Input.GetMouseButtonDown(0);
            bool moved=m!=lastMouse;
            lastMouse=m;
            if(!Input.GetMouseButton(0)) suppressCast=false;
            if(duel.HasMenu) {
                pointer=new Pointer();
                if(click) suppressCast=true;
                if(moved || click) {
                    Keys action=duel.MenuPointer(x,y,click);
                    if(duel.lobby && action==Keys.Enter) network.Connect();
                    else pending|=action;
                }
                return;
            }
            bool inside=x>=0 && x<Canvas.W && y>=44 && y<387;
            pointer.aim=new V(Mathf.Clamp((int)x,1,767),Mathf.Clamp((int)y,44,386));
            duel.cursor=inside?pointer.aim:new V();
            pointer.chargeKey=0;
            for(int i=0;i<3;i++) {
                KeyCode key=Code(duel.controls[4+i]);
                if(Input.GetKeyDown(key)) pointer.slot=i+1;
                if(Input.GetKey(key)) pointer.chargeKey=i+1;
            }
            if(click && duel.SpellClick(x,y,ref pointer,ref pending)) suppressCast=true;
            if(inside && Input.GetMouseButtonDown(1)) pointer.destination=pointer.aim;
            if(inside && !suppressCast && (Input.GetMouseButton(0)||Input.GetMouseButtonDown(0))) pointer.down=true;
        }
        void Update()
        {
            ReadInput();
            ReadPointer();
            if(network.Active)
            {
                network.Update(pending,pointer);
                pointer=new Pointer();
                pending=Keys.None;
                accumulated=0;
                Redraw();
                return;
            }
            const float delta=1f/60f;
            accumulated+=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(accumulated<delta) return;
            while(accumulated>=delta && !duel.lobby)
            {
                duel.Step(pending,pointer);
                pointer.ClearEdges();
                accumulated-=delta;
            }
            pending=Keys.None;
            pointer=new Pointer();
            if(duel.quit)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit();
#endif
                return;
            }
            Redraw();
        }
        void Redraw()
        {
            view.Draw(duel);
            // Bottom-up RGBA works on both the browser and native graphics backends.
            const int stride=Canvas.W*4;
            for(int y=0;y<Canvas.H;y++)
            {
                int dest=(Canvas.H-y-1)*stride;
                for(int x=0;x<Canvas.W;x++) {
                    int p=view.pixels[y*Canvas.W+x];
                    buffer[dest++]=(byte)(p>>16); buffer[dest++]=(byte)(p>>8);
                    buffer[dest++]=(byte)p; buffer[dest++]=255;
                }
            }
            surface.LoadRawTextureData(buffer);
            surface.Apply(false,false);
        }
        void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || !surface) return;
            float scale=Mathf.Min(Screen.width/(float)Canvas.W,Screen.height/(float)Canvas.H);
            float w=Canvas.W*scale, h=Canvas.H*scale;
            GUI.DrawTexture(new Rect((Screen.width-w)/2,(Screen.height-h)/2,w,h),surface,ScaleMode.StretchToFill,false);
        }
    }
}
