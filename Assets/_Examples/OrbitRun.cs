using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Game.UI;
using Cinemachine;
using Cysharp.Threading.Tasks;
using LitMotion;
using LitMotion.Extensions;

namespace D1.Examples
{
    public sealed class OrbitRun : MonoBehaviour
    {
        public bool flat;
        public Transform Player { get; private set; }
        public int Score { get; private set; }
        readonly List<GameObject> gems = new List<GameObject>();
        readonly List<Object> allocated = new List<Object>();
        Rigidbody body;
        Rigidbody2D body2;
        TouchStick stick;
        Text counter;
        RectTransform safe;
        Sprite circle, square;
        MotionHandle pulse;
        int generation;
        static Color Ink(string hex) { ColorUtility.TryParseHtmlString("#"+hex, out var c); return c; }
        T Own<T>(T asset) where T:Object { allocated.Add(asset); return asset; }
        void OnDestroy()
        {
            if (pulse.IsActive()) pulse.Cancel();
            foreach(var obj in allocated) Destroy(obj);
        }
        Sprite Disc(bool round)
        {
            var tex = Own(new Texture2D(96,96,TextureFormat.RGBA32,false));
            for(int y=0;y<96;y++) for(int x=0;x<96;x++) {
                float a=round?Mathf.Clamp01(48-Vector2.Distance(new Vector2(x,y),new Vector2(47.5f,47.5f))):1;
                tex.SetPixel(x,y,new Color(1,1,1,a));
            }
            tex.Apply();
            return Own(Sprite.Create(tex,new Rect(0,0,96,96),Vector2.one*.5f,96));
        }
        Vector3 At(float x,float z,float h=0) => flat?new Vector3(x,z,-h):new Vector3(x,h,z);
        GameObject Shape(string label,Vector3 pos,Vector3 size,string hex,bool solid=false,bool round=false)
        {
            GameObject obj;
            if(flat) {
                obj=new GameObject(label);
                var sr=obj.AddComponent<SpriteRenderer>();
                sr.sprite=round?circle:square; sr.color=Ink(hex);
                if(solid) { if(round)obj.AddComponent<CircleCollider2D>();else obj.AddComponent<BoxCollider2D>(); }
            } else {
                obj=GameObject.CreatePrimitive(round?PrimitiveType.Sphere:PrimitiveType.Cube);
                obj.name=label;
                var material=Own(new Material(obj.GetComponent<Renderer>().sharedMaterial));
                material.color=Ink(hex); obj.GetComponent<Renderer>().sharedMaterial=material;
                if(!solid)obj.GetComponent<Collider>().enabled=false;
            }
            obj.transform.SetParent(transform);
            obj.transform.position=pos;
            obj.transform.localScale=size;
            return obj;
        }
        void Block(float x,float z,float w,float d,string color)
        {
            Shape("Barrier",At(x,z,.48f),flat?new Vector3(w,d,1):new Vector3(w,1,d),color,true);
        }
        void Start()
        {
            circle=Disc(true); square=Disc(false);
            for(int i=-6;i<=6;i++)for(int j=-6;j<=6;j++)
                Shape("Tile",At(i*2,j*2,-.16f),flat?new Vector3(1.95f,1.95f,1):new Vector3(1.98f,.3f,1.98f),
                    ((i+j)&1)==0?"263354":"29385B");
            foreach(int f in new[]{-1,1}) {
                Block(0,f*12,25,1,"5553B3"); Block(f*12,0,1,23,"5553B3");
                Block(f*5,f*3,5,1,"696CE3"); Block(f*3,-f*6,1,4,"4A95B8");
            }
            for(int i=0;i<8;i++) {
                float a=i*Mathf.PI/4;
                var gem=Shape("Shard",At(Mathf.Cos(a)*6,Mathf.Sin(a)*6,.65f),Vector3.one*.64f,"FFBB55");
                gem.transform.rotation=Quaternion.Euler(flat?0:35,0,45);
                gems.Add(gem);
            }
            Player=Shape("Runner",At(0,0,.56f),Vector3.one,"42F4DD",true,true).transform;
            if(flat) {
                body2=Player.gameObject.AddComponent<Rigidbody2D>();
                body2.gravityScale=0; body2.freezeRotation=true;
            } else {
                body=Player.gameObject.AddComponent<Rigidbody>();
                body.useGravity=false; body.constraints=RigidbodyConstraints.FreezePositionY|RigidbodyConstraints.FreezeRotation;
            }
            var visor=Shape("Visor",At(0,.26f,.96f),new Vector3(.56f,.22f,.32f),"111939");
            visor.transform.SetParent(Player,true);
            var camera=GetComponentInChildren<Camera>();
            camera.gameObject.AddComponent<CinemachineBrain>();
            var v=new GameObject("Follow").AddComponent<CinemachineVirtualCamera>();
            v.transform.SetParent(transform); v.Follow=Player;
            v.transform.rotation=flat?Quaternion.identity:Quaternion.Euler(55,0,0);
            v.m_Lens.OrthographicSize=7; v.m_Lens.FieldOfView=52;
            var follow=v.AddCinemachineComponent<CinemachineTransposer>();
            follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;
            follow.m_FollowOffset=flat?new Vector3(0,0,-12):new Vector3(0,10,-7);
            follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.22f;
            MakeHud(); Restart();
        }
        RectTransform Box(Transform host,string label,Vector2 anchor,Vector2 offset,Vector2 size)
        {
            var r=new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(host,false); r.anchorMin=r.anchorMax=anchor;
            r.sizeDelta=size; r.anchoredPosition=offset; return r;
        }
        Text Caption(RectTransform parent,string text)
        {
            var t=Box(parent,"Label",Vector2.one*.5f,Vector2.zero,parent.sizeDelta).gameObject.AddComponent<Text>();
            t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize=26; t.text=text; t.alignment=TextAnchor.MiddleCenter; t.raycastTarget=false; return t;
        }
        void MakeHud()
        {
            var ev=new GameObject("Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
            ev.transform.SetParent(transform);
            var canvas=new GameObject("HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform); canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scale=canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scale.referenceResolution=new Vector2(900,900);
            scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            safe=Box(canvas.transform,"Safe area",Vector2.zero,Vector2.zero,Vector2.zero);
            var card=Box(safe,"Score",Vector2.up,new Vector2(147,-68),new Vector2(238,74));
            card.gameObject.AddComponent<Image>().color=Ink("161F3D");
            counter=Caption(card,"");
            var reset=Box(safe,"Restart",Vector2.one,new Vector2(-120,-68),new Vector2(182,74));
            reset.gameObject.AddComponent<Image>().color=Ink("6757D9");
            reset.gameObject.AddComponent<Button>().onClick.AddListener(Restart); Caption(reset,"RESTART");
            var pad=Box(safe,"Joystick",Vector2.zero,new Vector2(180,180),Vector2.one*250);
            var bg=pad.gameObject.AddComponent<Image>(); bg.sprite=circle; bg.color=new Color(.6f,.78f,1,.3f);
            stick=pad.gameObject.AddComponent<TouchStick>();
            stick.knob=Box(pad,"Grip",Vector2.one*.5f,Vector2.zero,Vector2.one*98);
            var thumb=stick.knob.gameObject.AddComponent<Image>(); thumb.sprite=circle; thumb.color=Ink("6FF6EB");
        }
        void FixedUpdate()
        {
            if(!stick)return;
            var m=stick.Value;
            if (flat) body2.velocity=m*6;
            else body.velocity=At(m.x,m.y)*6;
            if (m.sqrMagnitude>.01f)Player.rotation=flat?Quaternion.Euler(0,0,-Mathf.Atan2(m.x,m.y)*Mathf.Rad2Deg):Quaternion.LookRotation(At(m.x,m.y));
        }
        void Update()
        {
            if(!safe)return;
            var a=Screen.safeArea; var s=new Vector2(Mathf.Max(Screen.width,1),Mathf.Max(Screen.height,1));
            safe.anchorMin=a.min/s; safe.anchorMax=a.max/s;
            foreach(var gem in gems) {
                if(!gem.activeSelf)continue;
                gem.transform.Rotate(flat?Vector3.forward:Vector3.up,65*Time.deltaTime,Space.World);
                if((gem.transform.position-Player.position).sqrMagnitude>.95f)continue;
                gem.SetActive(false); Score++;
                counter.text="SHARDS   "+Score+" / 8";
                if(pulse.IsActive())pulse.Cancel();
                pulse=LMotion.Create(Vector3.one*1.32f,Vector3.one,.25f).WithEase(Ease.OutCubic).BindToLocalScale(counter.transform);
                if(Score==8) Victory(generation).Forget();
            }
        }
        async UniTask Victory(int version)
        {
            counter.text="COMPLETE!";
            if(!await UniTask.Delay(1800,cancellationToken:this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow() && version==generation)Restart();
        }
        public void Restart()
        {
            generation++; Score=0;
            Player.position=At(0,0,.56f); counter.text="SHARDS   0 / 8";
            foreach(var gem in gems)gem.SetActive(true);
        }
    }
}
