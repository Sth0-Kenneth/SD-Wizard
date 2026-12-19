using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Sunspire
{
    [DisallowMultipleComponent]
    public sealed class SunspireGame : MonoBehaviour
    {
        readonly Duel duel=new Duel();
        readonly byte[] buffer=new byte[Canvas.W*Canvas.H*4];
        ArenaView view;
        NetworkMatch network;
        Texture2D surface;
        float accumulated;
        Keys pendingA, pendingB;
        Pointer pointer;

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
            network=new NetworkMatch(duel);
            view=new ArenaView(LoadArt);
            surface=new Texture2D(Canvas.W,Canvas.H,TextureFormat.RGBA32,false);
            surface.filterMode=FilterMode.Point;
            surface.wrapMode=TextureWrapMode.Clamp;
            Redraw();
        }
        void OnDestroy() { network?.Dispose(); if(surface) Destroy(surface); }
        void OnApplicationFocus(bool focused)
        {
            if(!focused && view!=null) { if(!network.Active) duel.Pause(); pendingA=pendingB=Keys.None; pointer=new Pointer(); Redraw(); }
        }
        void ReadInput()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k=Keyboard.current;
            if(k==null) return;
            bool Down(Key code) => k[code].isPressed || k[code].wasPressedThisFrame;
            if(Down(Key.A)) pendingA|=Keys.Left;
            if(Down(Key.D)) pendingA|=Keys.Right;
            if(Down(Key.W)) pendingA|=Keys.Up;
            if(Down(Key.S)) pendingA|=Keys.Down;
            if(Down(Key.F)) pendingA|=Keys.Bolt;
            if(Down(Key.G)) pendingA|=Keys.Strike;
            if(Down(Key.H)) pendingA|=Keys.Ward;
            if(Down(Key.LeftArrow)) pendingB|=Keys.Left;
            if(Down(Key.RightArrow)) pendingB|=Keys.Right;
            if(Down(Key.UpArrow)) pendingB|=Keys.Up;
            if(Down(Key.DownArrow)) pendingB|=Keys.Down;
            if(Down(Key.J)||Down(Key.Numpad1)) pendingB|=Keys.Bolt;
            if(Down(Key.K)||Down(Key.Numpad2)) pendingB|=Keys.Strike;
            if(Down(Key.L)||Down(Key.Numpad3)) pendingB|=Keys.Ward;
            if(Down(Key.Enter)||Down(Key.NumpadEnter)) pendingA|=Keys.Enter;
            if(Down(Key.Escape)) pendingA|=Keys.Back;
            if(Down(Key.M)) pendingA|=Keys.Menu;
            if(Down(Key.Digit1)) pendingA|=Keys.One;
            if(Down(Key.Digit2)) pendingA|=Keys.Two;
            if(k.f11Key.wasPressedThisFrame) Screen.fullScreen=!Screen.fullScreen;
#else
            bool Down(KeyCode code) => Input.GetKey(code)||Input.GetKeyDown(code);
            if(Down(KeyCode.A)) pendingA|=Keys.Left;
            if(Down(KeyCode.D)) pendingA|=Keys.Right;
            if(Down(KeyCode.W)) pendingA|=Keys.Up;
            if(Down(KeyCode.S)) pendingA|=Keys.Down;
            if(Down(KeyCode.F)) pendingA|=Keys.Bolt;
            if(Down(KeyCode.G)) pendingA|=Keys.Strike;
            if(Down(KeyCode.H)) pendingA|=Keys.Ward;
            if(Down(KeyCode.LeftArrow)) pendingB|=Keys.Left;
            if(Down(KeyCode.RightArrow)) pendingB|=Keys.Right;
            if(Down(KeyCode.UpArrow)) pendingB|=Keys.Up;
            if(Down(KeyCode.DownArrow)) pendingB|=Keys.Down;
            if(Down(KeyCode.J)||Down(KeyCode.Keypad1)) pendingB|=Keys.Bolt;
            if(Down(KeyCode.K)||Down(KeyCode.Keypad2)) pendingB|=Keys.Strike;
            if(Down(KeyCode.L)||Down(KeyCode.Keypad3)) pendingB|=Keys.Ward;
            if(Down(KeyCode.Return)||Down(KeyCode.KeypadEnter)) pendingA|=Keys.Enter;
            if(Down(KeyCode.Escape)) pendingA|=Keys.Back;
            if(Down(KeyCode.M)) pendingA|=Keys.Menu;
            if(Down(KeyCode.Alpha1)) pendingA|=Keys.One;
            if(Down(KeyCode.Alpha2)) pendingA|=Keys.Two;
            if(Input.GetKeyDown(KeyCode.F11)) Screen.fullScreen=!Screen.fullScreen;
#endif
        }
        void ReadPointer()
        {
            if(!Application.isFocused || duel.lobby ||
                (duel.mode!=ScreenMode.Duel && duel.mode!=ScreenMode.Countdown)) return;
            float scale=Mathf.Min(Screen.width/(float)Canvas.W,Screen.height/(float)Canvas.H);
            Vector3 m=Input.mousePosition;
            float x=(m.x-Screen.width*.5f)/scale+Canvas.W*.5f;
            float y=(Screen.height*.5f-m.y)/scale+Canvas.H*.5f;
            bool inside=x>=0 && x<Canvas.W && y>=44 && y<387;
            pointer.aim=new V(Mathf.Clamp((int)x,1,767),Mathf.Clamp((int)y,44,386));
            duel.cursor=inside?pointer.aim:new V();
            if(Input.GetKeyDown(KeyCode.Alpha1)) pointer.slot=1;
            if(Input.GetKeyDown(KeyCode.Alpha2)) pointer.slot=2;
            if(Input.GetKeyDown(KeyCode.Alpha3)) pointer.slot=3;
            pointer.chargeKey=Input.GetKey(KeyCode.Alpha1)?1:Input.GetKey(KeyCode.Alpha2)?2:Input.GetKey(KeyCode.Alpha3)?3:0;
            if(inside && Input.GetMouseButtonDown(1)) pointer.destination=pointer.aim;
            if(inside && (Input.GetMouseButton(0)||Input.GetMouseButtonDown(0))) pointer.down=true;
        }
        void Update()
        {
            ReadInput();
            ReadPointer();
            if(network.Active)
            {
                network.Update(pendingA|pendingB,pointer);
                pointer=new Pointer();
                pendingA=pendingB=Keys.None;
                accumulated=0;
                Redraw();
                return;
            }
            if(duel.mode==ScreenMode.Title && Input.GetKeyDown(KeyCode.Alpha3))
            {
                duel.choice=2;
                duel.lobby=true;
                pendingA=pendingB=Keys.None;
                Redraw();
                return;
            }
            const float delta=1f/60f;
            accumulated+=Mathf.Min(.1f,Time.unscaledDeltaTime);
            if(accumulated<delta) return;
            while(accumulated>=delta && !duel.lobby)
            {
                duel.Step(pendingA,pendingB,pointer);
                pointer.ClearEdges();
                accumulated-=delta;
            }
            pendingA=pendingB=Keys.None;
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
