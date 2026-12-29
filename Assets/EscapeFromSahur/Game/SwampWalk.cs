using UnityEngine;
using UnityEngine.InputSystem;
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
            stickTicks=MakeStickTicks();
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
            map.DrawSparkles(view,1);
            yield return null;
        }

        internal void StartPlaying()
        {
            if(!P.survivalGuideRead)OpenGuide(true);
            else SetPage(Page.Walk);
        }

        int guideIndex,guideCount,guideFinger;
        bool firstGuide;
        Vector2 guideDown;
        float pageShift;
        string guideTitle,guideBody,guideNumber;
        static readonly Rect Earlier=new(62,578,329,94),Later=new(889,578,329,94);

        void OpenGuide(bool first)
        {
            firstGuide=first;
            guideCount=first?3:3+(Campaign?1+map.ObjectivePages:0)+P.notes.Count;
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
            switch(index)
            {
                case 0:
                    guideTitle=T("Где спрятаться","Find cover");
                    guideBody=T("В спальне подойдите к шкафу спереди или к кровати сбоку. Наведите прицел и нажмите «Спрятаться» или E.\n\nДождитесь, пока шаги удалятся. Чтобы выйти, нажмите ту же кнопку.",
                        "Face the wardrobe or stand beside the bed. Aim at it and tap Hide or press E.\n\nWait until the footsteps fade. Use the same button to come out.");
                    break;
                case 1:
                    guideTitle=T("Сахур и капканы","Sahur and traps");
                    guideBody=T("Сахур слышит шум и продолжает погоню за углом. Если он заметил вас рядом с укрытием, то подойдёт и осмотрится.\n\nПопали в капкан? Посмотрите вниз и быстро нажимайте на экран или E, пока круг не заполнится. Сахур уже бежит на звук.",
                        "Sahur follows noise and keeps chasing around corners. If he saw you near cover, he will come and look around.\n\nCaught in a trap? Look down and tap rapidly or press E repeatedly until the ring fills. Sahur is on his way.");
                    break;
                case 2:
                    guideTitle=T("Как сбежать","How to escape");
                    guideBody=T("За пять ночей откройте ворота. Начните с синего ключа на диване в зале. Ищите блики в ящиках, шкафах и на полках.\n\nСбейте доски молотком, перекусите цепи и откройте замок. Установите предохранитель из машины в щиток. Включите привод слева от ворот.",
                        "Open the gate within five nights. Start with the blue key on the hall sofa. Look for glints in drawers, cabinets and on shelves.\n\nKnock off the boards, cut the chains and unlock the gate. Fit the car fuse in the power box, then use the drive on the left gatepost.");
                    break;
                default:
                    if(Campaign && index==3)
                    {
                        guideTitle=T("Записка на схеме ворот","Note on the gate plan");
                        guideBody=map.Journal();
                    }
                    else if(Campaign && index<4+map.ObjectivePages)
                    {
                        guideTitle=T("План побега","Escape plan");
                        guideBody=map.Objectives(index-4);
                    }
                    else
                    {
                        string id=P.notes[index-(Campaign?4+map.ObjectivePages:3)];
                        guideTitle=T("Записка  ·  ","Note  ·  ")+id;
                        guideBody=Texts.Note(id);
                    }
                    break;
            }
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
            Letter(new Rect(300,16,680,78),T("ПАМЯТКА","SURVIVAL GUIDE"),39,MenuVisuals.Paper);
            Letter(new Rect(988,16,234,78),guideNumber,32,MenuVisuals.Muted);
            float x=48+pageShift;
            Fill(new Rect(x,108,1184,437),MenuVisuals.Surface);
            Fill(new Rect(x,108,1184,5),MenuVisuals.Crimson);
            Letter(new Rect(x+42,124,1100,84),guideTitle,51,MenuVisuals.Gold,false);
            Letter(new Rect(x+54,213,1076,310),guideBody,36,MenuVisuals.Paper,false);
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
            Screen.sleepTimeout=previousSleepTimeout;
            if(lettering) Destroy(lettering);
            if(stickTicks)Destroy(stickTicks);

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
                    case 8:P.graphicsMode=(P.graphicsMode+1)%4;break;
                    case 9:P.showFps=!P.showFps;break;
                }
                P.Apply();
                if(i==8)ApplyViewQuality();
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

        void ApplyViewQuality()
        {
            if(RenderSettings.sun)RenderSettings.sun.shadows=GameGraphics.Shadows;
            torch.shadows=GameGraphics.Shadows;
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
            if(ScreenTransition.Busy) return;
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
                use|=mouse.leftButton.wasPressedThisFrame;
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
                P.awards.Add("backstage");
                P.Save();
                Say(T("Достижение • Закулисье","Achievement • Backstage"));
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
                drawer.Toggle();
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
                Letter(new Rect(130,152,1020,124),SessionLabel,32,MenuVisuals.Muted);
                int size=Mathf.RoundToInt(MenuVisuals.ButtonSize(PauseRow(0).height/.8f)*.8f);
                Panel(PauseRow(0),T("Продолжить","Resume"),true,size);
                Panel(PauseRow(1),T("Настройки","Settings"),false,size);
                Panel(PauseRow(2),T("Главное меню","Main menu"),false,size);
                return;
            }
            DrawBack();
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
                    nightText=P.english?$"Night {Night} of 5":$"Ночь {Night} из 5";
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
        Texture2D stickTicks;
        static Texture2D MakeStickTicks()
        {
            // Bake the stationary tick marks once, independent of tint and screen scale.
            const int size=256;
            var texture=new Texture2D(size,size,TextureFormat.Alpha8,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new byte[size*size];
            for(int i=0;i<24;i++)
            {
                float angle=i*Mathf.PI/12;
                var axis=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                bool major=i%6==0;
                float half=major?10.5f:4f;
                var center=Vector2.one*(size*.5f)+axis*(StickRadius-6-half);
                int cx=Mathf.RoundToInt(center.x),cy=Mathf.RoundToInt(center.y);
                for(int y=cy-12;y<=cy+12;y++)
                for(int x=cx-12;x<=cx+12;x++)
                {
                    if(x<0 || y<0 || x>=size || y>=size)continue;
                    var d=new Vector2(x+.5f,y+.5f)-center;
                    float end=half-Mathf.Abs(Vector2.Dot(d,axis));
                    float side=(major?3:1)-Mathf.Abs(d.x*axis.y-d.y*axis.x);
                    pixels[y*size+x]=(byte)(255*Mathf.Clamp01(.5f+Mathf.Min(end,side)));
                }
            }
            texture.LoadRawTextureData(pixels);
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
            Disc(pad,StickRadius,dark);
            GUI.color=accent;
            GUI.DrawTexture(new Rect(pad.x-128,pad.y-128,256,256),stickTicks);
            GUI.color=Color.white;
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
            if(Guiding) DrawGuide();
            for(int i=0;i<GlyphIds.Length;i++)
            {
                if(!ShowKey(i))continue;
                string caption=i switch
                {
                    1=>T("Памятка","Guide"),
                    3=>crouched?T("Встать","Stand"):T("Присесть","Crouch"),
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
                FieldKey(key,GlyphIds[i],caption,active,i==4?art:ActionArt.Hand);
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
