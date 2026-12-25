using UnityEngine;
using UnityEngine.InputSystem;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed class SwampWalk : ManorHud
    {
        Camera view;
        CharacterController walker;
        Light torch;
        HingeJoint target;
        SwampMap map;
        SwampMap.Wardrobe nearbyCabinet,shelter;
        Vector3 outside;
        Quaternion outsideFacing;
        float hideTime,peekYaw,peekPitch;
        bool leaving;
        public bool IsHidden=>shelter!=null && hideTime>=1 && !leaving;
        float pitch,fall,stamina=8,rest,stride,noticeUntil;
        int moveId=-1,lookId=-1,selected;
        Vector2 origin,stick;
        bool crouched,tired,sprint;
        string notice="";
        enum Page { Walk,Pause,Journal,Settings }
        Page page;
        bool mobile=>Touchscreen.current!=null;
        static readonly Rect Resume=new(98,561,530,116),Exit=new(652,561,530,116);
        static Rect Option(int i)=>new Rect(102+(i%2)*548,120+(i/2)*111,528,96);
        static Rect Side(int i)=>new Rect(54+i*396,324,380,112);
        static readonly Rect Return=new(24,14,250,88);
        int note;
        void Start()
        {
            map=GetComponent<SwampMap>();
            view=GetComponentInChildren<Camera>();
            view.backgroundColor=RenderSettings.fogColor;
            view.fieldOfView=70;
            view.nearClipPlane=.045f;
            view.farClipPlane=65;
            var actor=new GameObject("Осмотр").transform;
            actor.SetParent(transform,false);
            actor.localPosition=new Vector3(0,.1f,-16);
            actor.gameObject.layer=LayerMask.NameToLayer("Ignore Raycast");
            walker=actor.gameObject.AddComponent<CharacterController>();
            walker.height=1.76f;
            walker.radius=.29f;
            walker.center=Vector3.up*.89f;
            walker.stepOffset=.29f;
            walker.skinWidth=.035f;
            view.transform.SetParent(actor,false);
            view.transform.localPosition=Vector3.up*1.6f;
            view.transform.localRotation=Quaternion.identity;
            torch=view.gameObject.AddComponent<Light>();
            torch.type=LightType.Spot;
            torch.range=12;
            torch.spotAngle=52;
            torch.innerSpotAngle=27;
            torch.intensity=18;
            torch.shadows=P.eco?LightShadows.None:LightShadows.Soft;
            torch.enabled=false;
            SetPage(Page.Walk);
        }

        void SetPage(Page next)
        {
            page=next;
            moveId=lookId=-1;
            stick=Vector2.zero;
            sprint=false;
            bool paused=page!=Page.Walk;
            Time.timeScale=paused?0:1;
            AudioListener.pause=paused;
            Cursor.lockState=paused || mobile?CursorLockMode.None:CursorLockMode.Locked;
            Cursor.visible=paused || mobile;
        }

        void OnDestroy()
        {
            Time.timeScale=1;
            AudioListener.pause=false;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }

        void OnApplicationFocus(bool active)
        {
            if(!active && walker && page==Page.Walk && !ScreenTransition.Busy) SetPage(Page.Pause);
        }

        void MenuClick(Vector2 point)
        {
            if(page==Page.Pause)
            {
                if(Resume.Contains(point)) SetPage(Page.Walk);
                else if(Exit.Contains(point) || Side(2).Contains(point))
                {
                    bool restart=Side(2).Contains(point);
                    SetPage(Page.Walk);
                    ScreenTransition.Open(gameObject,restart?"Manor":"Frontend",failed:()=>SetPage(Page.Pause));
                }
                else if(Side(0).Contains(point)) SetPage(Page.Journal);
                else if(Side(1).Contains(point)) SetPage(Page.Settings);
                return;
            }
            if(Return.Contains(point)) { SetPage(Page.Pause); return; }
            if(page==Page.Journal)
            {
                if(Resume.Contains(point) && note>0) note--;
                if(Exit.Contains(point) && note+1<P.notes.Count) note++;
                return;
            }
            for(int i=0;i<8;i++)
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
                    case 6:P.sensitivity=P.sensitivity%10+1;break;
                    case 7:P.invert=!P.invert;break;
                }
                P.Apply();
                P.Save();
                return;
            }
        }

        void Say(string text)
        {
            notice=text;
            noticeUntil=Time.time+3;
        }

        void EnterWardrobe()
        {
            shelter=nearbyCabinet;
            nearbyCabinet=null;
            outside=walker.transform.position;
            outsideFacing=walker.transform.rotation;
            walker.enabled=false;
            hideTime=peekYaw=peekPitch=stride=fall=0;
            leaving=sprint=false;
            SoundStage.Play("World.door_open",shelter.root.position);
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
                leaving=true;
                SoundStage.Play("World.door_open",root.position);
            }

            // Reverse the same path to restore the exact approach position and stance.
            float previous=hideTime;
            hideTime=Mathf.MoveTowards(hideTime,leaving?0:1,Time.deltaTime/1.65f);
            float Ease(float from,float to)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,hideTime));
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
                SoundStage.Play("World.door_close",root.position);
            if(leaving && hideTime==0)
            {
                shelter=null;
                walker.enabled=true;
                leaving=false;
            }
        }

        void Update()
        {
            if(ScreenTransition.Busy) return;
            var k=Keyboard.current;
            var mouse=Mouse.current;
            if(k?.escapeKey.wasPressedThisFrame==true)
            {
                SetPage(page==Page.Walk || page==Page.Settings?Page.Pause:Page.Walk);
                return;
            }
            if(k?.tabKey.wasPressedThisFrame==true && (page==Page.Walk || page==Page.Journal))
            {
                SetPage(page==Page.Walk?Page.Journal:Page.Walk);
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
            bool use=k?.eKey.wasPressedThisFrame==true;
            bool lamp=k?.fKey.wasPressedThisFrame==true;
            bool squat=k?.cKey.wasPressedThisFrame==true;
            bool help=k?.hKey.wasPressedThisFrame==true;
            bool drop=k?.gKey.wasPressedThisFrame==true;
            Vector2 move=Vector2.zero,look=Vector2.zero;
            if(k!=null)
            {
                move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
                if(k.digit1Key.wasPressedThisFrame) selected=0;
                if(k.digit2Key.wasPressedThisFrame) selected=1;
                if(k.digit3Key.wasPressedThisFrame) selected=2;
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
                        while(index<Keys.Length && !Control(Keys[index].box).Contains(p)) index++;
                        if(index<Keys.Length)
                        {
                            switch(Keys[index].key)
                            {
                                case "Esc":SetPage(Page.Pause);return;
                                case "Tab":SetPage(Page.Journal);return;
                                case "H":help=true;break;
                                case "F":lamp=true;break;
                                case "C":squat=true;break;
                                case "E":use=true;break;
                                case "G":drop=true;break;
                                default:selected=index-GlyphIds.Length;break;
                            }
                            continue;
                        }
                        if((p.x<640)!=P.left) { moveId=id; origin=p; sprint=false; }
                        else lookId=id;
                    }
                    if(id==moveId)
                    {
                        moving=true;
                        Vector2 drag=p-origin;
                        stick=Vector2.ClampMagnitude(drag,116);
                        sprint=drag.magnitude>(sprint?102:122);
                        move+=new Vector2(drag.x,-drag.y)/86;
                    }
                    if(id==lookId)
                    {
                        looking=true;
                        if(!f.press.wasPressedThisFrame) look=f.delta.ReadValue()*.16f/Scale;
                    }
                }
                if(!moving) { moveId=-1;stick=Vector2.zero;sprint=false; }
                if(!looking) lookId=-1;
            }
            if(help) Say(shelter!=null?T("Нажмите «Выйти», чтобы покинуть шкаф.","Use Exit to leave the wardrobe."):
                T("Наведите прицел на дверь или шкаф и нажмите «Действие».","Aim at a door or wardrobe and press Action."));
            if(drop) Say(T("В выбранной ячейке нет предмета.","The selected slot is empty."));
            if(lamp)
            {
                torch.enabled=!torch.enabled;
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
            bool running=(sprint || k?.leftShiftKey.isPressed==true) && !crouched && !tired && move.sqrMagnitude>.01f;
            float dt=Time.deltaTime;
            if(running) { rest=0; stamina=Mathf.Max(0,stamina-dt); tired=stamina==0; }
            else if((rest+=dt)>1.5f) { stamina=Mathf.Min(8,stamina+dt*1.4f); if(stamina>=2)tired=false; }
            view.fieldOfView=Mathf.MoveTowards(view.fieldOfView,running && P.motion?69:65,dt*16);
            float speed=crouched?1.1f:running?4.2f:2.2f;
            fall=walker.isGrounded?-2:Mathf.Max(-18,fall-18*dt);
            Vector3 before=walker.transform.position;
            walker.Move(walker.transform.TransformDirection(new Vector3(move.x*speed,fall,move.y*speed))*dt);
            stride+=Vector3.ProjectOnPlane(walker.transform.position-before,Vector3.up).magnitude;
            if(stride>=(crouched?1.6f:running?1.15f:1.45f))
            {
                stride=0;
                SoundStage.Play("Player.step_stone",before);
            }
            target=null;
            nearbyCabinet=null;
            const float reach=3.3f;
            var aim=new Ray(view.transform.position,view.transform.forward);
            if(Physics.Raycast(aim,out var hit,reach))
            {
                target=hit.collider.GetComponent<HingeJoint>();
                nearbyCabinet=map.FindWardrobe(hit,walker.transform.position);
                if(use && nearbyCabinet!=null) { EnterWardrobe(); return; }
            }
            // Bridge the 7 cm centre gap without enlarging the physical colliders.
            else if(Physics.SphereCast(aim,.05f,out hit,reach) &&
                    (hit.point-aim.origin).sqrMagnitude<=reach*reach)
            {
                var nearby=hit.collider.GetComponent<HingeJoint>();
                if(map && map.IsGateLeaf(nearby)) target=nearby;
            }
            if(!target || !use) return;
            var spring=target.spring;
            bool open=spring.targetPosition==0;
            spring.targetPosition=open?(target.limits.max>0?93:-93):0;
            target.spring=spring;
            target.GetComponent<Rigidbody>().WakeUp();
            SoundStage.Play(open?"World.door_open":"World.door_close",hit.point);
        }

        void Panel(Rect r,string text,bool active=false,int size=28)
        {
            Plaque(r,active?0:1,page==Page.Walk?P.alpha*.1f:1);
            Letter(new Rect(r.x+8,r.y,r.width-16,r.height),text,size,MenuVisuals.Paper);
        }

        void DrawMenu()
        {
            float w=Screen.width/Scale,h=Screen.height/Scale;
            GUI.color=new Color(.01f,.018f,.024f,.91f);
            GUI.DrawTexture(new Rect(640-w,360-h,w*2,h*2),Texture2D.whiteTexture);
            GUI.color=Color.white;
            if(page==Page.Pause)
            {
                Letter(new Rect(90,34,1100,110),T("ПАУЗА","PAUSED"),69,MenuVisuals.Paper);
                Letter(new Rect(130,152,1020,124),T("Болото   •   Свободный осмотр","Swamp   •   Free exploration"),32,MenuVisuals.Muted);
                Panel(Side(0),T("Записки","Notes"));
                Panel(Side(1),T("Настройки","Settings"));
                Panel(Side(2),T("Заново","Restart"));
                Panel(Resume,T("Продолжить","Resume"),true);
                Panel(Exit,T("В меню","Main menu"));
                return;
            }
            Panel(Return,T("‹   Назад","‹   Back"));
            if(page==Page.Journal)
            {
                Letter(new Rect(300,24,680,80),T("ЖУРНАЛ","JOURNAL"),48,MenuVisuals.Paper);
                if(P.notes.Count==0)
                    Letter(new Rect(130,185,1020,190),T("Записок пока нет","No notes yet"),36,MenuVisuals.Muted);
                else
                {
                    Panel(new Rect(430,144,420,74),P.notes[note]+"    "+(note+1)+" / "+P.notes.Count);
                    Letter(new Rect(130,235,1020,280),Texts.Note(P.notes[note]),34,MenuVisuals.Paper);
                    if(note>0) Panel(Resume,T("Предыдущая","Previous"));
                    if(note+1<P.notes.Count) Panel(Exit,T("Следующая","Next"));
                }
                return;
            }
            Letter(new Rect(300,24,680,80),T("НАСТРОЙКИ","SETTINGS"),48,MenuVisuals.Paper);
            string State(bool b)=>b?" +":" −";
            string[] options={"RU / EN",T("Громкость ","Volume ")+P.volume,T("Вспышки","Flashes")+State(P.flashes),
                T("Субтитры","Subtitles")+State(P.subtitles),T("Левша","Left handed")+State(P.left),
                T("Крупные кнопки","Large buttons")+State(P.large),T("Чувствительность ","Sensitivity ")+P.sensitivity,
                T("Инверсия","Invert Y")+State(P.invert)};
            for(int i=0;i<options.Length;i++) Panel(Option(i),options[i]);
        }

        void DrawWalk()
        {
            string action=IsHidden?T("Выйти","Exit"):nearbyCabinet!=null?T("Спрятаться","Hide"):T("Действие","Action");
            bool canUse=target || IsHidden || nearbyCabinet!=null;
            var vitals=Control(new Rect(12,12,315,80));
            Plaque(vitals,1,P.alpha*.1f);
            Letter(new Rect(vitals.x,vitals.y+5,vitals.width,35),T("Свет 100%   •   Батареи ∞","Light 100%   •   Cells ∞"),20,MenuVisuals.Paper);
            Meter(new Rect(vitals.x+34,vitals.y+42,247,5),1,MenuVisuals.Gold);
            Meter(new Rect(vitals.x+34,vitals.y+55,247,5),stamina/8,new Color(.42f,.77f,.73f));
            Panel(Control(new Rect(345,12,519,80)),T("Болото\nСвободный осмотр","Swamp\nFree exploration"),false,23);
            for(int i=0;i<GlyphIds.Length;i++)
            {
                string caption=i switch
                {
                    3=>crouched?T("Встать","Stand"):T("Присесть","Crouch"),
                    4=>action,
                    5=>T("Бросить","Drop"),
                    6=>T("Фонарь","Light"),
                    _=>""
                };
                bool active=i==3 && crouched || i==4 && canUse || i==6 && torch.enabled;
                ActionKey(Control(Keys[i].box),GlyphIds[i],caption,active);
            }
            for(int i=0;i<3;i++)
            {
                var slot=Keys[GlyphIds.Length+i];
                Panel(Control(slot.box),slot.title,i==selected,P.large?25:23);
            }
            bool dragging=moveId!=-1;
            Vector2 pad=dragging?origin:Control(new Rect(116,435,205,205)).center;
            float half=Area.width/(2*Scale);
            pad.x=Mathf.Clamp(pad.x,640-half+116,640+half-116);
            pad.y=Mathf.Clamp(pad.y,116,604);
            Vector2 thumb=pad+stick;
            var tint=sprint && !tired && !crouched?MenuVisuals.Gold:new Color(1,1,1,(dragging?.1f:.052f)*P.alpha);
            Glyph(new Rect(pad.x-116,pad.y-116,232,232),12,tint);
            Glyph(new Rect(thumb.x-42,thumb.y-42,84,84),13,tint);
            Glyph(new Rect(622,342,36,36),14,canUse?Color.white:MenuVisuals.Gold);
            if(IsHidden || nearbyCabinet!=null)
                Panel(new Rect(342,406,596,72),(mobile?"":"E   ")+action);
            else if(target)
                Panel(new Rect(342,406,596,72),(mobile?"":"E   ")+(target.spring.targetPosition==0?T("Открыть","Open"):T("Закрыть","Close")));
            if(Time.time<noticeUntil) Panel(new Rect(275,114,730,76),notice,true,25);
        }

        void OnGUI()
        {
            if(!view || DisplayPolicy.Portrait || ScreenTransition.Busy || Event.current.type!=EventType.Repaint) return;
            style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true};
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Area.center.x-640*Scale,Screen.height-Area.center.y-360*Scale,0),
                Quaternion.identity,Vector3.one*Scale);
            if(page==Page.Walk) DrawWalk(); else DrawMenu();
            GUI.matrix=old;
        }
    }
}
