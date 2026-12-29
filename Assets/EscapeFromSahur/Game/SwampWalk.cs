using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampWalk : ManorHud
    {
        Camera view;
        CharacterController walker;
        SwampContact contacts;
        Light torch;
        HingeJoint target;
        SwampMap.Drawer drawer;
        SwampMap map;
        SwampMap.Wardrobe nearbyCabinet,shelter;
        Vector3 outside;
        Quaternion outsideFacing;
        float hideTime,peekYaw,peekPitch;
        bool leaving;
        public bool IsHidden=>shelter!=null && hideTime>=1 && !leaving;
        float pitch,fall,stride,noticeUntil;
        int moveId=-1,lookId=-1;
        SwampMap.Interaction interaction;
        float locateUntil;
        Vector2 origin,stick;
        bool crouched;
        internal bool IsCrouched=>crouched;
        string notice="";
        enum Page { Walk,Pause,Journal,Settings,Safe }
        Page page;
        bool mobile=>Touchscreen.current!=null;
        static Rect PauseRow(int i)=>new Rect(370,247+i*127,540,105);
        int previousSleepTimeout;
        void Awake()
        {
            previousSleepTimeout=Screen.sleepTimeout;
            Screen.sleepTimeout=SleepTimeout.NeverSleep;
        }
        internal System.Collections.IEnumerator PrepareViews()
        {
            map=GetComponent<SwampMap>();
            stickBase=MakeStickBase();
            view=GetComponentInChildren<Camera>();
            view.backgroundColor=RenderSettings.fogColor;
            view.fieldOfView=65;
            view.nearClipPlane=.045f;
            view.farClipPlane=17f;
            var actor=new GameObject("Осмотр").transform;
            actor.SetParent(transform,false);
            actor.localPosition=map.BedroomStart;
            actor.localRotation=Quaternion.Euler(0,49,0);
            actor.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
            walker=actor.gameObject.AddComponent<CharacterController>();
            contacts=actor.gameObject.AddComponent<SwampContact>();
            walker.height=1.76f;
            walker.radius=.29f;
            walker.center=Vector3.up*.89f;
            walker.stepOffset=.32f;
            walker.minMoveDistance=0;
            walker.skinWidth=.035f;
            view.transform.SetParent(actor,false);
            view.transform.localPosition=Vector3.up*1.6f;
            view.transform.localRotation=Quaternion.identity;
            torch=view.gameObject.AddComponent<Light>();
            torch.type=LightType.Spot;
            torch.range=12;
            torch.spotAngle=59.8f;
            torch.innerSpotAngle=31.05f;
            torch.intensity=15;
            ApplyViewQuality();
            torch.enabled=false;
            if(Campaign)
            {
                map.BindHand(view.transform);
                map.HandVisible(false);
            }
            BeginNight();
            // Render through the normal URP camera under the opaque loading canvas.
            // No cutscene timers, player input or patrol logic advance here.
            var eye=view.transform;
            var position=eye.localPosition;
            var rotation=eye.localRotation;
            if(Intro)
            {
                mess.gameObject.SetActive(true);
                HallView(1,0);
                yield return null;
                mess.gameObject.SetActive(false);
                HallView(0,0);
                yield return null;
            }
            if(Campaign)
            {
                WakeView(0,0);
                yield return null;
                WakeView(1,0);
                yield return null;
            }
            eye.localPosition=position;
            eye.localRotation=rotation;
            var photos=CaptureGuide();
            try
            {
                while(true)
                {
                    bool more;
                    try { more=photos.MoveNext(); }
                    catch(System.Exception e)
                    {
                        Debug.LogWarning("Guide camera: "+e.Message);
                        break;
                    }
                    if(!more)break;
                    yield return photos.Current;
                }
            }
            finally { (photos as System.IDisposable)?.Dispose(); }
            // The guide uses the brighter capture lighting. Match the playable horizon to darkness.
            RenderSettings.fogColor=view.backgroundColor=new Color(.018f,.018f,.021f);
            RenderSettings.fogStartDistance=2.2f;
            map.DrawSparkles(view,1);
            yield return null;
        }

        // Frame real objects once under the loading overlay. No camera runs in the guide.
        enum Photo { Closet,Bed,Trap,Hunter,Gate,Sofa,Tools,Power,Drive,Kitchen,Porch,Bench,Well,Clock,Stun,Count }
        readonly RenderTexture[] guideShots=new RenderTexture[(int)Photo.Count];
        Photo pagePhoto;

        Photo NotePhoto(string id)=>id switch
        {
            "U1"=>hunter?Photo.Hunter:Photo.Tools,
            "U6"=>Photo.Bench,
            "G1"=>Photo.Kitchen,
            "G3"=>Photo.Porch,
            "B2"=>Campaign?Photo.Power:Photo.Drive,
            _=>Photo.Well
        };

        bool NeedPhoto(Photo shot)
        {
            if(shot==Photo.Clock || shot==Photo.Stun)
                return Campaign && map.Available(shot==Photo.Clock?Alarm:StunGun);
            if(shot==Photo.Hunter)return hunter!=null;
            if((int)shot<=(int)Photo.Gate)return true;
            if(Campaign && (int)shot<=(int)Photo.Drive)return true;
            foreach(string id in P.notes)if(NotePhoto(id)==shot)return true;
            return false;
        }
        System.Collections.IEnumerator CaptureGuide()
        {
            var rig=new GameObject("Камера памятки");
            rig.transform.SetParent(transform,false);
            var camera=rig.AddComponent<Camera>();
            camera.enabled=false;
            var closet=map.tutorialCloset;
            Transform trap=null,preview=null;
            RenderTexture buffer=null;
            bool restoreView=view.enabled;
            try
            {
                camera.CopyFrom(view);
                camera.enabled=false;
                // The loading overlay stays on screen while the guide renders offscreen.
                view.enabled=false;
                var data=camera.GetUniversalAdditionalCameraData();
                data.requiresColorTexture=false;
                data.requiresDepthTexture=false;
                camera.depth=view.depth-1;
                camera.allowHDR=camera.allowMSAA=false;
                camera.nearClipPlane=.035f;
                var lamp=rig.AddComponent<Light>();
                lamp.type=LightType.Spot;
                lamp.spotAngle=105;
                lamp.innerSpotAngle=65;
                lamp.range=6;
                lamp.shadows=LightShadows.None;
                lamp.color=new Color(1,.92f,.8f);
                int height=GameGraphics.Lightweight?540:720;
                for(int i=0;i<guideShots.Length;i++)
                {
                    var shotType=(Photo)i;
                    if(!NeedPhoto(shotType))continue;
                    bool wide=shotType==Photo.Gate || shotType==Photo.Trap && !hunter;
                    int width=Mathf.RoundToInt(height*(wide?3.2f:1.59f));
                    Vector3 from,at;
                    float fov;
                    switch(shotType)
                    {
                        case Photo.Clock:
                        case Photo.Stun:
                            bool alarm=shotType==Photo.Clock;
                            preview=map.SupplyPreview(alarm);
                            at=preview.position+Vector3.up*(alarm?.14f:0);
                            from=at+new Vector3(.13f,.19f,-.5f);
                            fov=47;
                            break;
                        case Photo.Closet:
                            closet.Open(74);
                            from=closet.root.TransformPoint(-.48f,1.14f,2.52f);
                            at=closet.root.TransformPoint(0,1.01f,0);
                            fov=56;
                            break;
                        case Photo.Bed:
                            closet.Open(0);
                            from=home+new Vector3(-3.53f,4.48f,1.53f);
                            at=home+new Vector3(-5.65f,4.3f,.91f);
                            fov=46;
                            break;
                        case Photo.Trap:
                            trap=map.GuideTrap();
                            at=trap.position+Vector3.up*.046f;
                            from=at+new Vector3(.19f,.6f,-.53f);
                            fov=50;
                            break;
                        case Photo.Hunter:
                            trap.gameObject.SetActive(false);
                            at=hunter.Actor.position+Vector3.up*(Intro?.95f:1.15f);
                            from=at+hunter.Actor.forward*1.77f+Vector3.up*.14f;
                            fov=66;
                            break;
                        case Photo.Gate:
                            trap.gameObject.SetActive(false);
                            at=map.GateCenter+Vector3.up*1.15f;
                            from=at+transform.forward*3.1f+Vector3.up*.29f;
                            fov=47;
                            break;
                        case Photo.Sofa:
                            at=home+SwampMap.SofaSeat+new Vector3(.43f,.34f,.13f);
                            from=at+new Vector3(.53f,.91f,-.79f);
                            fov=46;
                            break;
                        case Photo.Tools:
                            at=transform.TransformPoint(map.brickBuilding+new Vector3(-2.87f,1.06f,-1.625f));
                            from=at+new Vector3(.15f,.68f,1.34f);
                            fov=48;
                            break;
                        case Photo.Power:
                            var panel=map.GuidePanel;
                            if(!panel)continue;
                            at=panel.TransformPoint(0,1.25f,.1f);
                            from=panel.TransformPoint(.37f,1.51f,1.94f);
                            fov=52;
                            break;
                        case Photo.Drive:
                            at=map.GateCenter+transform.TransformVector(1.34f,1.19f,.43f);
                            from=at+transform.TransformVector(-.58f,.26f,1.27f);
                            fov=47;
                            break;
                        case Photo.Kitchen:
                            at=home+new Vector3(-2.1f,1.47f,10.33f);
                            from=home+new Vector3(-1.3f,2.18f,8.35f);
                            fov=54;
                            break;
                        case Photo.Porch:
                            at=map.PorchCenter+Vector3.up*.96f;
                            from=at+new Vector3(-.25f,.26f,-3.22f);
                            fov=58;
                            break;
                        case Photo.Bench:
                            at=transform.TransformPoint(map.brickBuilding+new Vector3(-2.44f,1.04f,1.16f));
                            from=at+new Vector3(-.3f,.62f,-1.57f);
                            fov=55;
                            break;
                        default:
                            at=transform.TransformPoint(map.wellPosition)+Vector3.up*.87f;
                            from=at+new Vector3(2.1f,.84f,-1.6f);
                            fov=57;
                            break;
                    }
                    lamp.intensity=shotType switch
                    {
                        Photo.Clock or Photo.Stun=>.68f,
                        Photo.Trap=>.85f,Photo.Gate or Photo.Porch or Photo.Well=>16f,
                        Photo.Sofa or Photo.Drive=>2.3f,_=>5f
                    };
                    rig.transform.SetPositionAndRotation(from,Quaternion.LookRotation(at-from));
                    map.UpdateRoomLights(from,true);
                    buffer=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
                    camera.targetTexture=buffer;
                    camera.aspect=(float)width/height;
                    camera.fieldOfView=fov;
                    camera.enabled=true;
                    yield return null;
                    camera.enabled=false;
                    camera.targetTexture=null;
                    var shot=new RenderTexture(width,height,0,RenderTextureFormat.ARGB32)
                    {
                        filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
                    };
                    guideShots[i]=shot;
                    var active=RenderTexture.active;
                    try { Graphics.Blit(buffer,shot); }
                    finally { RenderTexture.active=active; }
                    RenderTexture.ReleaseTemporary(buffer);
                    buffer=null;
                    if(preview){preview.gameObject.SetActive(false);Destroy(preview.gameObject);preview=null;}
                }
            }
            finally
            {
                if(view)view.enabled=restoreView;
                rig.SetActive(false);
                map.UpdateRoomLights(view.transform.position,true);
                camera.targetTexture=null;
                if(buffer)RenderTexture.ReleaseTemporary(buffer);
                if(closet?.root)closet.Open(0);
                if(trap){trap.gameObject.SetActive(false);Destroy(trap.gameObject);}
                if(preview)Destroy(preview.gameObject);
                Destroy(rig);
            }
        }

        internal void StartPlaying()
        {
            if(!Campaign || Intro)GameTelemetry.Track("run_started",PrototypeScreen.modeId,Night);
            if(Campaign)GameTelemetry.Track("night_started",PrototypeScreen.modeId,Night);
            if(Campaign && Night==6)map.Consume(ExtraNight);
            if(!P.survivalGuideRead || Intro && (map.Available(Alarm) || map.Available(StunGun)))OpenGuide(true);
            else SetPage(Page.Walk);
        }

        int guideIndex,guideCount,guideFinger,basePages;
        bool guideAlarm;
        bool firstGuide;
        Vector2 guideDown;
        float pageShift;
        string guideTitle,guideBody,guideNumber;
        static readonly Rect Earlier=new(62,578,329,94),Later=new(889,578,329,94);

        void OpenGuide(bool first)
        {
            firstGuide=first;
            basePages=first?(P.survivalGuideRead?0:3):3+(Campaign?1+map.ObjectivePages:0)+P.notes.Count;
            guideAlarm=Campaign && map.Available(Alarm);
            bool guideStun=Campaign && map.Available(StunGun);
            guideCount=basePages+(guideAlarm?1:0)+(guideStun?1:0);
            guideFinger=-1;
            SetPage(Page.Journal);
            ShowSheet(0);
            pageShift=0;
        }

        void ShowSheet(int index)
        {
            pageShift=P.motion?Mathf.Sign(index-guideIndex)*120:0;
            guideIndex=index;
            guideNumber=(index+1)+"   /   "+guideCount;
            if(index>=basePages)
            {
                bool alarm=guideAlarm && index==basePages;
                pagePhoto=alarm?Photo.Clock:Photo.Stun;
                guideTitle=Texts.SupplyName(alarm?Alarm:StunGun);
                guideBody=alarm?
                    T("Нажмите кнопку с часами или клавишу 1. Будильник полетит вперёд. За 10 секунд успейте уйти. Звон отвлечёт Сахура на 5 секунд, затем будильник исчезнет.",
                      "Tap the clock or press 1 to throw it ahead. Move away within 10 seconds. It rings for 5 seconds to distract Sahur, then disappears."):
                    T("Наведитесь на Сахура с расстояния до 7 м. Нажмите кнопку с молнией или клавишу 2. Один выстрел оглушит его на 8 секунд. Шокер из сейфа можно использовать отдельно.",
                      "Aim at Sahur within 7 m and tap the lightning bolt or press 2. One shot stuns him for 8 seconds. The safe holds a separate stun gun.");
                return;
            }
            switch(index)
            {
                case 0:
                    guideTitle=T("Где спрятаться","Find cover");
                    guideBody=T("Наведитесь на шкаф или кровать и нажмите «Спрятаться».",
                        "Aim at a wardrobe or bed and tap Hide.");
                    break;
                case 1:
                    guideTitle=T("Сахур и капканы","Sahur and traps");
                    guideBody=T("Чтобы выбраться из капкана, посмотрите вниз и быстро нажимайте на экран.",
                        "Look down and tap rapidly to escape the trap before Sahur arrives.");
                    break;
                case 2:
                    guideTitle=T("Как сбежать","How to escape");
                    guideBody=T("Снимите доски, цепи и замок, подайте питание и включите привод слева.",
                        "Remove the boards, chains and lock, restore power and use the switch on the left.");
                    break;
                default:
                    if(Campaign && index==3)
                    {
                        guideTitle=T("Записка на схеме ворот","Note on the gate plan");
                        pagePhoto=Photo.Sofa;
                        guideBody=map.Journal();
                    }
                    else if(Campaign && index<4+map.ObjectivePages)
                    {
                        guideTitle=T("План побега","Escape plan");
                        pagePhoto=index switch {4=>Photo.Tools,5=>Photo.Power,_=>Photo.Drive};
                        guideBody=map.Objectives(index-4);
                    }
                    else
                    {
                        string id=P.notes[index-(Campaign?4+map.ObjectivePages:3)];
                        guideTitle=T("Записка  ·  ","Note  ·  ")+id;
                        pagePhoto=NotePhoto(id);
                        guideBody=Texts.Note(id);
                    }
                    break;
            }
            guideTitle=guideTitle.Replace('—','–');
            guideBody=guideBody.Replace('—','–');
        }

        void TurnSheet(int direction)
        {
            if(direction<0 && guideIndex==0)return;
            if(guideIndex==2 && direction>0 && !P.survivalGuideRead)
            {
                P.survivalGuideRead=true;
                P.Save();
            }
            if(guideIndex+direction>=guideCount)SetPage(Page.Walk);
            else ShowSheet(guideIndex+direction);
        }

        void GuideInput(Keyboard keyboard,Mouse mouse)
        {
            pageShift=Mathf.MoveTowards(pageShift,0,Time.unscaledDeltaTime*950);
            if(keyboard?.tabKey.wasPressedThisFrame==true){SetPage(Page.Walk);return;}
            if(keyboard?.leftArrowKey.wasPressedThisFrame==true){TurnSheet(-1);return;}
            if(keyboard?.rightArrowKey.wasPressedThisFrame==true || keyboard?.enterKey.wasPressedThisFrame==true)
            {TurnSheet(1);return;}
            void Pointer(int id,Vector2 point,bool pressed,bool released)
            {
                if(pressed && guideFinger<0){guideDown=point;guideFinger=id;}
                if(!released || guideFinger!=id)return;
                guideFinger=-1;
                Vector2 delta=point-guideDown;
                if(Mathf.Abs(delta.x)>76 && Mathf.Abs(delta.x)>Mathf.Abs(delta.y))
                    TurnSheet(delta.x<0?1:-1);
                else if(delta.sqrMagnitude<35*35)
                {
                    if(BackPressed(point))SetPage(Page.Walk);
                    else if(Later.Contains(point))TurnSheet(1);
                    else if(Earlier.Contains(point))TurnSheet(-1);
                }
            }
            if(mobile)
            {
                var touches=Touchscreen.current.touches;
                for(int i=0;i<touches.Count;i++)
                {
                    var touch=touches[i];
                    if(!touch.press.wasPressedThisFrame && !touch.press.wasReleasedThisFrame)continue;
                    Pointer(i,Point(touch.position.ReadValue()),touch.press.wasPressedThisFrame,touch.press.wasReleasedThisFrame);
                    if(page!=Page.Journal || guideFinger<0)break;
                }
            }
            else if(mouse!=null)Pointer(0,Point(mouse.position.ReadValue()),mouse.leftButton.wasPressedThisFrame,mouse.leftButton.wasReleasedThisFrame);
        }

        void DrawGuidePages()
        {
            Letter(new Rect(300,16,680,78),guideTitle,39,MenuVisuals.Paper);
            Letter(new Rect(988,16,234,78),guideNumber,32,MenuVisuals.Muted);
            float x=48+pageShift;
            Fill(new Rect(x,108,1184,437),MenuVisuals.Surface);
            Fill(new Rect(x,108,1184,5),MenuVisuals.Crimson);
            if(guideIndex<3 && guideIndex<basePages)
            {
                int first=guideIndex*2;
                var left=guideShots[first];
                var right=first<4?guideShots[first+1]:null;
                bool pair=right && right.IsCreated();
                if(left && left.IsCreated())
                {
                    GUI.DrawTexture(new Rect(x,113,pair?588:1184,370),left,ScaleMode.ScaleToFit);
                    if(pair)GUI.DrawTexture(new Rect(x+596,113,588,370),right,ScaleMode.ScaleAndCrop);
                    Letter(new Rect(x+12,483,1160,62),guideBody,33,MenuVisuals.Paper,false);
                }
                else Letter(new Rect(x+52,155,1080,330),guideBody,45,MenuVisuals.Paper,false);
            }
            else
            {
                var photo=guideShots[(int)pagePhoto];
                if(!photo || !photo.IsCreated())photo=guideShots[(int)Photo.Gate];
                if(photo && photo.IsCreated())
                {
                    GUI.DrawTexture(new Rect(x,113,644,432),photo,ScaleMode.ScaleAndCrop);
                    Letter(new Rect(x+668,129,492,400),guideBody,32,MenuVisuals.Paper,false);
                }
                else Letter(new Rect(x+54,134,1076,386),guideBody,36,MenuVisuals.Paper,false);
            }
            if(guideIndex>0)Panel(Earlier,T("Предыдущая","Previous"),false,32);
            float step=Mathf.Min(38,390f/guideCount);
            for(int i=0;i<guideCount;i++)
                Fill(new Rect(640+(i-guideCount*.5f)*step+3,618,step-6,9),i==guideIndex?MenuVisuals.Gold:MenuVisuals.Edge);
            Panel(Later,guideIndex+1<guideCount?T("Далее","Next"):
                firstGuide?T("Начать игру","Start game"):T("В игру","Resume"),true,34);
        }

        void SetPage(Page next)
        {
            page=next;
            moveId=lookId=-1;
            stick=Vector2.zero;
            bool paused=page!=Page.Walk;
            Time.timeScale=paused?0:1;
            AudioListener.pause=paused;
            Cursor.lockState=paused || mobile?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=paused || mobile;
        }

        void OnDestroy()
        {
            if(mistMaterial)Destroy(mistMaterial);
            Screen.sleepTimeout=previousSleepTimeout;
            if(lettering) Destroy(lettering);
            if(stickBase)Destroy(stickBase);
            foreach(var shot in guideShots)
                if(shot){shot.Release();Destroy(shot);}

            Time.timeScale=1;
            AudioListener.pause=false;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }

        void OnApplicationFocus(bool active)
        {
            if(active) Screen.sleepTimeout=SleepTimeout.NeverSleep;
            if(!active && walker && page==Page.Walk && !ScreenTransition.Busy) SetPage(Page.Pause);
        }

        void MenuClick(Vector2 point)
        {
            if(page==Page.Pause)
            {
                if(PauseRow(0).Contains(point)) SetPage(Page.Walk);
                else if(PauseRow(1).Contains(point)) SetPage(Page.Settings);
                else if(PauseRow(2).Contains(point))
                {
                    SetPage(Page.Walk);
                    ScreenTransition.Open(gameObject,"Frontend",failed:()=>SetPage(Page.Pause));
                }
                return;
            }
            if(BackPressed(point)) { SetPage(page==Page.Settings?Page.Pause:Page.Walk); return; }
            for(int i=0;i<10;i++)
            {
                if(!Option(i).Contains(point)) continue;
                switch(i)
                {
                    case 0:P.english=!P.english;break;
                    case 1:P.volume=(P.volume+1)%11;break;
                    case 2:P.flashes=!P.flashes;break;
                    case 3:P.subtitles=!P.subtitles;break;
                    case 4:P.left=!P.left;break;
                    case 5:P.large=!P.large;break;
                    case 6:
                        float x=point.x-Option(i).x;
                        if(x>90 && x<438) return;
                        P.sensitivity=Mathf.Clamp(P.sensitivity+(x<90?-1:1),1,10);
                        break;
                    case 7:P.invert=!P.invert;break;
                    case 8:
                        StartCoroutine(MenuVisuals.ChangeGraphics((P.graphicsMode+1)%4,ApplyViewQuality));
                        return;
                    case 9:P.showFps=!P.showFps;break;
                }
                P.Apply();
                P.Save();
                return;
            }
        }

        void Say(string text)
        {
            if(string.IsNullOrEmpty(text))return;
            notice=text;
            noticeUntil=Time.time+3;
        }

        void DoorSound(bool open,Vector3 position)
        {
            SoundStage.Play(shelter!=null?(open?"Closet.Open":"Closet.Close"):(open?"Door.Open":"Door.Close"),position);
            if(hunter && PrototypeScreen.modeId=="nightmare")hunter.Hear(Feet,8);
        }

        void EnterWardrobe()
        {
            if(hunter && (phase==Phase.Play || phase==Phase.Hide)) hunter.WitnessEntry(Eyes);
            shelter=nearbyCabinet;
            nearbyCabinet=null;
            outside=walker.transform.position;
            outsideFacing=walker.transform.rotation;
            walker.enabled=false;
            hideTime=peekYaw=peekPitch=stride=fall=0;
            leaving=false;
            if(shelter.bed) return;
            DoorSound(true,shelter.root.position);
        }

        void UpdateWardrobe(bool use,Vector2 look)
        {
            var root=shelter.root;
            if(IsHidden)
            {
                if(!use)
                {
                    peekYaw=Mathf.Clamp(peekYaw+look.x,-26,26);
                    peekPitch=Mathf.Clamp(peekPitch+look.y*(P.invert?1:-1),-20,20);
                    view.transform.localRotation=Quaternion.Euler(peekPitch,peekYaw,0);
                    return;
                }
                if(hunter && Campaign && hunter.CatchAtExit(outside)) return;
                leaving=true;
                if(!shelter.bed) DoorSound(true,root.position);
            }

            // Reverse the same path to restore the exact approach position and stance.
            float previous=hideTime;
            hideTime=Mathf.MoveTowards(hideTime,leaving?0:1,Time.deltaTime/1.65f);
            float Ease(float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,hideTime));
            if(shelter.bed)
            {
                var local=root.InverseTransformPoint(outside);
                float side=Mathf.Sign(local.x);
                float lower=Ease(0,.45f),slide=Ease(.36f,.91f),settle=Ease(.72f,1);
                var edge=root.TransformPoint(side*.94f,0,Mathf.Clamp(local.z,-.54f,.54f));
                var end=root.TransformPoint(0,0,Mathf.Clamp(local.z,-.44f,.44f));
                var glance=root.rotation*Quaternion.Euler(0,-90*side,0);
                var outward=root.rotation*Quaternion.Euler(0,90*side,0);
                walker.transform.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(outside,edge,lower),end,slide),
                    Quaternion.Slerp(Quaternion.Slerp(outsideFacing,glance,lower),outward,Ease(.35f,.83f)));
                float dip=Mathf.Sin(Mathf.PI*lower);
                view.transform.localPosition=Vector3.up*Mathf.Lerp(crouched?1:1.6f,.155f,lower);
                view.transform.localRotation=Quaternion.Euler(pitch*(1-lower)+21*dip+peekPitch*settle,
                    peekYaw*settle,side*(8*dip+15*Mathf.Sin(slide*Mathf.PI)));
            }
            else
            {
                float align=Ease(0,.21f),step=Ease(.3f,.71f),turn=Ease(.46f,.81f);
                float close=Ease(.74f,1);
                shelter.Open(96*Ease(.1f,.32f)-76*close);
                var approach=root.TransformPoint(0,0,.92f);
                var inside=root.TransformPoint(0,.23f,-.09f);
                var facing=root.rotation*Quaternion.Euler(0,180*(1-turn),0);
                walker.transform.SetPositionAndRotation(
                    Vector3.Lerp(Vector3.Lerp(outside,approach,align),inside,step),
                    Quaternion.Slerp(outsideFacing,facing,align));
                float eye=Mathf.Lerp(crouched?1:1.6f,1.08f,Ease(.08f,.65f));
                view.transform.localPosition=Vector3.up*(eye-.08f*Mathf.Sin(step*Mathf.PI));
                view.transform.localRotation=Quaternion.Euler(
                    pitch*(1-align)+peekPitch*close+6*Mathf.Sin(step*Mathf.PI),peekYaw*close,0);
                if(previous<1 && hideTime==1 || leaving && hideTime==0)
                    DoorSound(false,root.position);
                if(previous<1 && hideTime==1 && map.TakeWardrobeBattery(shelter))
                    Say(T("Новая батарея • заряд 100%","New battery • 100%"));
            }
            if(leaving && hideTime==0)
            {
                shelter=null;
                walker.enabled=true;
                leaving=false;
            }
        }

        Material mistMaterial;
        Mesh mistQuad;
        bool blurDistance;

        void LateUpdate()
        {
            if(!view || !map || ScreenTransition.Busy || page!=Page.Walk)return;
            map.UpdateRoomLights(Eyes);
            if(torch.enabled)
            {
                // Limit the unshadowed spot at a wall or a closed door.
                float reach=map.WallDistance(Eyes,view.transform.forward,12);
                torch.range=Mathf.Min(12,reach+.65f);
            }
            if(blurDistance)
                Graphics.DrawMesh(mistQuad,Matrix4x4.TRS(Eyes+view.transform.forward,view.transform.rotation,
                    Vector3.one),mistMaterial,0,view,0,null,UnityEngine.Rendering.ShadowCastingMode.Off,false);
        }

        void ApplyViewQuality()
        {
            if(RenderSettings.sun)RenderSettings.sun.shadows=GameGraphics.Shadows;
            torch.shadows=GameGraphics.Shadows;
            if(!mistMaterial)
            {
                var shader=Resources.Load<Shader>("Swamp/DistantMist");
                if(shader && shader.isSupported)
                {
                    mistQuad=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                    mistMaterial=new Material(shader);
                }
            }
            blurDistance=mistQuad && mistMaterial;
            if(blurDistance)
            {
                if(GameGraphics.Lightweight || P.eco)mistMaterial.EnableKeyword("_DISTANCE_LOW");
                else mistMaterial.DisableKeyword("_DISTANCE_LOW");
            }
            var data=view.GetUniversalAdditionalCameraData();
            data.requiresColorTexture=blurDistance;
            data.requiresDepthTexture=blurDistance;
            map.ApplyDetail(view);
            exposureDirty=true;
        }

        int fpsFrames,lastFps=-1;
        float fpsTime;
        string fpsLabel="— FPS";
        void SampleFps()
        {
            fpsTime+=Time.unscaledDeltaTime;
            fpsFrames++;
            if(fpsTime<.5f)return;
            int value=Mathf.RoundToInt(fpsFrames/fpsTime);
            if(P.showFps && value!=lastFps)
            {
                fpsLabel=value+" FPS";
                lastFps=value;
            }
            if((phase==Phase.Play || phase==Phase.Hide) && GameGraphics.Observe(value))
                ApplyViewQuality();
            fpsTime=0;
            fpsFrames=0;
        }

        void Update()
        {
            if(ScreenTransition.Busy || MenuVisuals.ApplyingGraphics) return;
            if(page==Page.Walk && (P.showFps || P.graphicsMode==GameGraphics.Auto || GameGraphics.Lightweight))SampleFps();
            else { fpsFrames=0; fpsTime=0; }
            if(page==Page.Walk)map.CullDetails();
            var k=Keyboard.current;
            var mouse=Mouse.current;
            if(page==Page.Safe)
            {
                SafeInput(k,mouse);
                return;
            }
            if(k?.escapeKey.wasPressedThisFrame==true)
            {
                SetPage(page==Page.Walk || page==Page.Settings?Page.Pause:Page.Walk);
                return;
            }
            if(page==Page.Journal)
            {
                GuideInput(k,mouse);
                return;
            }
            if(k?.tabKey.wasPressedThisFrame==true && page==Page.Walk)
            {
                OpenGuide(false);
                return;
            }
            if(page!=Page.Walk)
            {
                if(mobile)
                {
                    foreach(var f in Touchscreen.current.touches)
                        if(f.press.wasPressedThisFrame) { MenuClick(Point(f.position.ReadValue())); return; }
                }
                else if(mouse?.leftButton.wasPressedThisFrame==true) MenuClick(Point(mouse.position.ReadValue()));
                return;
            }
            if(mobile && (phase is Phase.Wake or Phase.Hall or Phase.Finale))
                foreach(var touch in Touchscreen.current.touches)
                    if(touch.press.wasPressedThisFrame && Control(Keys[0].box).Contains(Point(touch.position.ReadValue())))
                    {
                        SetPage(Page.Pause);
                        return;
                    }
            if(Campaign)
            {
                map.HandVisible(phase==Phase.Play && shelter==null && !Trapped);
                map.UpdateDrawerItem();

            }
            UpdateBattery();
            if(UpdateNight()) return;
            if(phase==Phase.Play)map.AmbientTick(view.transform.position);
            UpdateExposure();
            if(Trapped)
            {
                Struggle(k,mouse);
                return;
            }
            bool use=k?.eKey.wasPressedThisFrame==true;
            if(k?.digit1Key.wasPressedThisFrame==true)UseSupply(Alarm);
            if(k?.digit2Key.wasPressedThisFrame==true)UseSupply(StunGun);
            bool lamp=k?.fKey.wasPressedThisFrame==true;
            bool squat=k?.cKey.wasPressedThisFrame==true;
            bool help=k?.hKey.wasPressedThisFrame==true;
            bool drop=k?.gKey.wasPressedThisFrame==true;
            Vector2 move=Vector2.zero,look=Vector2.zero;
            if(k!=null)
            {
                move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
            }
            if(!mobile && mouse!=null)
            {
                look=mouse.delta.ReadValue()*.105f;
                if(mouse.leftButton.wasPressedThisFrame)
                {
                    if(Cursor.lockState!=CursorLockMode.Locked && TapSupply(Point(mouse.position.ReadValue())))return;
                    use=true;
                }
            }
            if(mobile)
            {
                bool moving=false,looking=false;
                foreach(var f in Touchscreen.current.touches)
                {
                    if(!f.press.isPressed && !f.press.wasPressedThisFrame) continue;
                    int id=f.touchId.ReadValue();
                    Vector2 p=Point(f.position.ReadValue());
                    if(f.press.wasPressedThisFrame)
                    {
                        if(moveId==id) moveId=-1;
                        if(lookId==id) lookId=-1;
                        if(TapSupply(p))continue;
                        int index=0;
                        while(index<GlyphIds.Length && (!ShowKey(index) || !KeyBounds(index).Contains(p))) index++;
                        if(index<GlyphIds.Length)
                        {
                            switch(Keys[index].key)
                            {
                                case "Esc":SetPage(Page.Pause);return;
                                case "Tab":OpenGuide(false);return;
                                case "H":help=true;break;
                                case "F":lamp=true;break;
                                case "C":squat=true;break;
                                case "E":use=true;break;
                                case "G":drop=true;break;
                            }
                            continue;
                        }
                        if((p.x<640)!=P.left) { moveId=id; origin=p; }
                        else lookId=id;
                    }
                    if(id==moveId)
                    {
                        moving=true;
                        Vector2 drag=p-origin;
                        stick=Vector2.ClampMagnitude(drag,StickRadius*.64f);
                        move+=new Vector2(drag.x,-drag.y)/68;
                    }
                    if(id==lookId)
                    {
                        looking=true;
                        if(!f.press.wasPressedThisFrame) look=f.delta.ReadValue()*.16f/Scale;
                    }
                }
                if(!moving) { moveId=-1;stick=Vector2.zero; }
                if(!looking) lookId=-1;
            }
            help&=Hints;
            if(help && Campaign && phase==Phase.Play)locateUntil=Time.time+12;
            if(help) Say(shelter!=null?T("Нажмите «Выйти», чтобы покинуть укрытие.","Use Exit to leave cover."):
                Campaign && phase==Phase.Play?map.Hint():
                T("Наведите прицел на дверь, шкаф, кровать или ящик.","Aim at a door, wardrobe, bed or drawer."));
            if(drop && Campaign && phase==Phase.Play && shelter==null)
            {
                map.Drop(Feet,walker.transform.forward,hunter);
                use=false;
            }
            if(lamp)
            {
                torch.enabled=!torch.enabled && map.Charge>0;
                SoundStage.Play("World.switch_click",walker.transform.position);
            }
            look*=P.sensitivity*.2f;
            if(shelter!=null)
            {
                UpdateWardrobe(use,look);
                return;
            }
            if(squat)
            {
                Vector3 feet=walker.transform.position;
                if(crouched && Physics.CheckCapsule(feet+Vector3.up*1.12f,feet+Vector3.up*1.48f,
                    .28f,~(1<<walker.gameObject.layer),QueryTriggerInteraction.Ignore))
                    Say(T("Здесь нельзя встать.","No room to stand."));
                else
                {
                    crouched=!crouched;
                    walker.height=crouched?1.12f:1.76f;
                    walker.center=Vector3.up*(walker.height*.5f+.01f);
                }
            }
            walker.transform.Rotate(0,look.x,0);
            pitch=Mathf.Clamp(pitch+look.y*(P.invert?1:-1),-80,80);
            view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            view.transform.localPosition=Vector3.up*(crouched?1:1.6f);
            move=Vector2.ClampMagnitude(move,1);
            float dt=Time.deltaTime;
            float speed=crouched?1.1f:DifficultyStats.Run(PrototypeScreen.modeId);
            fall=walker.isGrounded?-2:Mathf.Max(-18,fall-18*dt);
            Vector3 before=walker.transform.position;
            contacts.approach=walker.transform.TransformDirection(new Vector3(move.x,0,move.y))*speed;
            walker.Move((contacts.approach+Vector3.up*fall)*dt);
            if(Campaign && phase==Phase.Play && hunter && walker.isGrounded)
            {
                caughtTrap=hunter.CheckTrap(Feet);
                if(Trapped)
                {
                    releaseProgress=0;
                    moveId=lookId=-1;
                    stick=Vector2.zero;
                    return;
                }
            }
            if(crouched && map.BehindFridge(Feet) && !P.awards.Contains("backstage"))
            {
                P.Unlock("backstage");
                P.Save();
            }
            if(walker.isGrounded && fall< -4.5f)
            {
                SoundStage.Play("World.item_drop",Feet);
                if(hunter) hunter.Hear(Feet,12,true);
                stride=0;
            }
            stride+=Vector3.ProjectOnPlane(walker.transform.position-before,Vector3.up).magnitude;
            if(stride>=(crouched?1.6f:1.45f))
            {
                stride=0;
                SoundStage.Play("Player.step_stone",before);
                if(hunter && !crouched) hunter.Hear(before,5);
            }
            extraAction=null;
            target=null;
            drawer=null;
            interaction=default;
            nearbyCabinet=null;
            const float reach=3.3f;
            var aim=new Ray(view.transform.position,view.transform.forward);
            if(Physics.Raycast(aim,out var hit,reach))
            {
                hit.collider.TryGetComponent(out target);
                drawer=map.FindDrawer(hit.collider,hit.point);
                nearbyCabinet=map.FindWardrobe(hit,walker.transform.position);

            }
            // Catch the seam between two leaves, including when a wall is visible behind it.
            if(!target && drawer==null && nearbyCabinet==null && (!hit.collider || !hit.collider.isTrigger) &&
                Physics.SphereCast(aim,.085f,out var edge,hit.collider?hit.distance:reach) &&
                edge.collider.TryGetComponent<HingeJoint>(out var hinge))
            {
                target=hinge;
                hit=edge;
            }
            if(phase==Phase.Play && ExtraAction(hit,use))return;
            if(Campaign && phase==Phase.Play)
            {
                interaction=map.Inspect(hit.collider,target,drawer);
                if(interaction.Valid)
                {
                    if(use)
                    {
                        var result=map.Act(interaction,hit.collider,target,hit.point,hunter);
                        if(map.CanEscape)Escape();
                        else Say(result);
                    }
                    return;
                }
            }
            if(drawer!=null && use && (!Campaign || phase==Phase.Play))
            {
                map.SetDrawer(drawer,!drawer.open);
                SoundStage.Play(drawer.open?"World.door_open":"World.door_close",hit.point);
                if(hunter)hunter.Hear(hit.point,3);
                return;
            }
            if(phase==Phase.Hide && !enteredCover)
            {
                var closet=map.tutorialCloset;
                var local=closet.root.InverseTransformPoint(walker.transform.position);
                if(Mathf.Abs(local.y)<.25f && Mathf.Abs(local.x)<.8f &&
                    local.z>.45f && local.z<1.34f)nearbyCabinet=closet;
            }
            if(use && nearbyCabinet!=null) { EnterWardrobe(); return; }
            if(Campaign && phase!=Phase.Play && target && target.GetComponent<Rigidbody>().constraints==RigidbodyConstraints.FreezeAll)return;
            if(!target || !use) return;
            var spring=target.spring;
            bool open=spring.targetPosition==0;
            spring.targetPosition=open?SwampMap.OpenAngle(target):0;
            target.spring=spring;
            target.GetComponent<Rigidbody>().WakeUp();
            DoorSound(open,hit.point);
            if(open && !Campaign)map.TryCarAlarm(target,hunter);
        }

        void Panel(Rect r,string text,bool active=false,int size=28)
        {
            Plaque(r,active?0:1,page==Page.Walk?P.alpha*.1f:1);
            Letter(new Rect(r.x+8,r.y,r.width-16,r.height),text,size,MenuVisuals.Paper);
        }

        void DrawMenu()
        {
            float w=Screen.width/Scale,h=Screen.height/Scale;
            GUI.color=MenuVisuals.Scrim;
            GUI.DrawTexture(new Rect(640-w,360-h,w*2,h*2),Texture2D.whiteTexture);
            GUI.color=Color.white;
            if(page==Page.Safe){DrawSafe();return;}
            if(page==Page.Pause)
            {
                Letter(new Rect(90,34,1100,110),T("ПАУЗА","PAUSED"),69,MenuVisuals.Paper);
                if(Hints)Letter(new Rect(130,152,1020,124),SessionLabel,32,MenuVisuals.Muted);
                int size=Mathf.RoundToInt(MenuVisuals.ButtonSize(PauseRow(0).height/.8f)*.8f);
                Panel(PauseRow(0),T("Продолжить","Resume"),true,size);
                Panel(PauseRow(1),T("Настройки","Settings"),false,size);
                Panel(PauseRow(2),T("Главное меню","Main menu"),false,size);
                return;
            }
            DrawBack(page==Page.Settings);
            if(page==Page.Journal)
            {
                DrawGuidePages();
                return;
            }
            Letter(new Rect(300,24,680,80),T("НАСТРОЙКИ","SETTINGS"),48,MenuVisuals.Paper);
            DrawOptions(true);
            Letter(new Rect(92,662,1096,45),T("Детализация моделей изменится при следующей загрузке карты.",
                "Model detail changes the next time the map loads."),21,MenuVisuals.Muted);
        }

        (int night,bool english) shownNight;
        string nightText;
        string SessionLabel
        {
            get
            {
                if(!Campaign)return PrototypeScreen.modeId=="free"?T("Свободный режим","Free roam"):T("Без Сахура","No Sahur");
                if(shownNight!=(Night,P.english))
                {
                    shownNight=(Night,P.english);
                    nightText=P.english?$"Night {Night} of {map.Nights}":$"Ночь {Night} из {map.Nights}";
                }
                return nightText;
            }
        }

        Rect KeyBounds(int index)
        {
            var key=Control(Keys[index].box);
            if(index!=4 || !Guiding || nearbyCabinet==null) return key;
            float grow=Pulse*9;
            return new Rect(key.x-grow,key.y-grow,key.width+2*grow,key.height+2*grow);
        }

        bool CanUse=>shelter!=null?IsHidden:nearbyCabinet!=null ||
            target && (phase==Phase.Play || target.GetComponent<Rigidbody>().constraints!=RigidbodyConstraints.FreezeAll) ||
            phase==Phase.Play && (extraAction!=null || drawer!=null || Campaign && interaction.Valid);

        bool ShowKey(int i)=>i switch
        {
            2=>Hints,
            4=>CanUse,
            5=>Campaign && phase==Phase.Play && shelter==null && map.Held!=Gear.None,
            _=>true
        };

        const float StickRadius=116f*1.1f;
        Texture2D stickBase;
        static Texture2D MakeStickBase()
        {
            // One layer keeps the translucent rim from showing through the fill.
            const int size=256;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            var fill=MenuVisuals.WithAlpha(MenuVisuals.Surface,.75f);
            var rim=MenuVisuals.WithAlpha(MenuVisuals.Muted,.5f);
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float inset=StickRadius-new Vector2(x+.5f-size/2,y+.5f-size/2).magnitude;
                var color=Color.Lerp(rim,fill,inset-2.5f);
                color.a*=Mathf.Clamp01(inset+.5f);
                pixels[y*size+x]=color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }
        void DrawStick()
        {
            bool dragging=moveId!=-1;
            Vector2 pad=dragging?origin:Control(new Rect(44,410,StickRadius*2,StickRadius*2)).center;
            float half=Area.width/(2*Scale);
            pad.x=Mathf.Clamp(pad.x,640-half+StickRadius,640+half-StickRadius);
            pad.y=Mathf.Clamp(pad.y,StickRadius,720-StickRadius);
            float alpha=(dragging?.097f:.072f)*P.alpha;
            var accent=MenuVisuals.WithAlpha(dragging?MenuVisuals.Gold:MenuVisuals.Muted,alpha);
            var dark=MenuVisuals.WithAlpha(MenuVisuals.Surface,alpha);
            void Disc(Vector2 p,float radius,Color color)
            {
                GUI.color=color;
                GUI.DrawTexture(new Rect(p.x-radius,p.y-radius,2*radius,2*radius),MenuVisuals.Disc.texture);
                GUI.color=Color.white;
            }
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(pad.x-128,pad.y-128,256,256),stickBase);
            Vector2 thumb=pad+stick;
            Disc(thumb,46.2f,accent);
            Disc(thumb,42,dark);
            Disc(thumb,13,accent);
        }

        (int metres,bool english) shownDistance;
        string distanceText;
        void DrawWalk()
        {
            string action=IsHidden?T("Выйти","Exit"):nearbyCabinet!=null?T("Спрятаться","Hide"):
                drawer!=null?(drawer.open?T("Закрыть","Close"):T("Открыть","Open")):"";
            bool quest=Campaign && phase==Phase.Play && shelter==null && interaction.Valid;
            if(quest)action=interaction.pickup?T("Взять","Take"):T("Применить","Use");
            bool extra=shelter==null && extraAction!=null;
            if(extra)action=extraAction;
            else if(target && !quest && nearbyCabinet==null)action=target.spring.targetPosition==0?T("Открыть","Open"):T("Закрыть","Close");
            bool canUse=CanUse;
            var art=IsHidden?ActionArt.Exit:extra?extraArt:quest?(interaction.pickup?ActionArt.Take:ActionArt.Key):
                nearbyCabinet!=null?ActionArt.Enter:drawer!=null?(drawer.open?ActionArt.Close:ActionArt.Drawer):
                target?(target.spring.targetPosition==0?ActionArt.Open:ActionArt.Close):ActionArt.Hand;
            DrawStatus();
            DrawSupplies();
            if(Guiding) DrawGuide();
            for(int i=0;i<GlyphIds.Length;i++)
            {
                if(!ShowKey(i))continue;
                string caption=i switch
                {
                    4=>action,
                    5=>T("Бросить","Drop"),
                    6=>T("Фонарь","Light"),
                    _=>""
                };
                bool active=i==3 && crouched || i==4 && canUse || i==6 && torch.enabled;
                var key=KeyBounds(i);
                if(i==4 && Guiding)
                {
                    if(shelter!=null && !IsHidden) continue;
                    if(nearbyCabinet!=null) active=Pulse>.35f;
                }
                var symbol=i==3?(crouched?ActionArt.Crouching:ActionArt.Standing):i==4?art:ActionArt.Hand;
                FieldKey(key,GlyphIds[i],caption,active,symbol);
            }
            if(Campaign && !Guiding)
            {
                if(map.Held!=Gear.None)
                {
                    var belt=new Rect(454,627,372,72);
                    Plaque(belt,0,P.alpha*.1f);
                    Letter(belt,SwampMap.Label(map.Held),P.large?27:24,MenuVisuals.Paper);
                }
                if(Hints && Time.time<locateUntil && map.DroppedTarget(out var world))
                {
                    var screen=view.WorldToScreenPoint(world);
                    Vector2 spot=Point(screen);
                    if(screen.z<0)spot.x=spot.x<640?1210:70;
                    spot.x=Mathf.Clamp(spot.x,70,1210);
                    spot.y=Mathf.Clamp(spot.y,140,572);
                    var mark=new Rect(spot.x-57,spot.y-24,114,48);
                    Plaque(mark,1,.9f);
                    int metres=Mathf.CeilToInt(Vector3.Distance(world,Feet));
                    if(distanceText==null || shownDistance!=(metres,P.english))
                    {
                        shownDistance=(metres,P.english);
                        distanceText="◆  "+metres+T(" м"," m");
                    }
                    Letter(mark,distanceText,22,MenuVisuals.Gold);
                }
            }
            DrawStick();
            Glyph(new Rect(622,342,36,36),14,canUse?Color.white:MenuVisuals.Gold);
            if(Guiding && shelter!=null && !IsHidden) return;
            if(quest && Hints)
            {
                var key=KeyBounds(4);
                Letter(new Rect(Mathf.Clamp(key.center.x-165,0,950),key.y-76,330,72),map.Prompt(interaction),23,MenuVisuals.Paper);
            }
            if(Time.time<noticeUntil) Panel(new Rect(275,114,730,76),notice,true,25);
        }

        void OnGUI()
        {
            if(MenuVisuals.ApplyingGraphics)return;
            if(!view || DisplayPolicy.Portrait || ScreenTransition.Busy || Event.current.type!=EventType.Repaint) return;
            style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true};
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Area.center.x-640*Scale,Screen.height-Area.center.y-360*Scale,0),
                Quaternion.identity,Vector3.one*Scale);
            if(page!=Page.Walk) DrawMenu();
            else if(!DrawNight())
            {
                if(Trapped)DrawTrap();
                else DrawWalk();
            }
            if(P.showFps && page==Page.Walk)
            {
                var box=Control(new Rect(1140,126,126,42));
                Fill(box,MenuVisuals.WithAlpha(MenuVisuals.Surface,.82f));
                Letter(box,fpsLabel,23,MenuVisuals.Paper);
            }
            GUI.matrix=old;
        }
    }
}
