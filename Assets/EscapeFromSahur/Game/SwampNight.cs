using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampWalk
    {
        internal static int Night=1;
        internal Vector3 Eyes=>view.transform.position;
        internal Vector3 Feet=>walker.transform.position;
        internal bool InCover=>shelter!=null;
        internal Vector3 Entrance=>outside;
        internal Vector3 SearchPoint
        {
            get
            {
                if(shelter==null)return outside;
                var root=shelter.root;
                if(!shelter.bed)return root.TransformPoint(0,0,.92f);
                var side=root.InverseTransformPoint(outside);
                return root.TransformPoint(Mathf.Sign(side.x)*1.02f,0,Mathf.Clamp(side.z,-.5f,.5f));
            }
        }
        internal bool Exiting=>leaving;
        SwampPatrol hunter;
        Transform mess;
        Vector3 home;
        enum Phase { Title,Wake,Hall,Hide,Play,Caught,Finale,Escaped }
        SwampMap.Finale finale;
        Phase phase;
        bool enteredCover;
        bool Hints=>PrototypeScreen.modeId is not ("hard" or "nightmare");
        bool Guiding=>Hints && phase==Phase.Hide && !enteredCover && !IsHidden;
        float elapsed;
        float Pulse=>P.flashes?.55f+.45f*Mathf.Sin(Time.time*6):.85f;
        bool Campaign=>PrototypeScreen.modeId!="free" && PrototypeScreen.modeId!="ghost";
        bool Intro=>Campaign && Night==1;
        Texture2D lettering;
        float ContactTime=>shelter==null?.91f:shelter.bed?1.05f:1.36f;
        Vector3 attackStart;
        Quaternion attackRotation;
        Quaternion caughtLook;
        Vector3 caughtEye,attackEye;
        const float CaptureDistanceScale=1.5f;
        bool struck;
        bool restoreTorch;
        Light captureLight;
        AudioSource scare;
        AudioClip sting,impact;

        void BeginNight()
        {
            if(Campaign)Debug.Log($"[Swamp] Night {Night} scene ready");
            home=transform.TransformPoint(map.cottage);
            hunter=GetComponentInChildren<SwampPatrol>();
            if(hunter)
            {
                hunter.player=this;
                mess=map.SeatMess();
                mess.gameObject.SetActive(!Intro);
                if(Intro) hunter.Sit(home,0);
            }
            if(!Campaign) Change(Phase.Play);
            else
            {
                scare=view.gameObject.AddComponent<AudioSource>();
                scare.playOnAwake=false;
                scare.spatialBlend=0;
                scare.priority=12;
                sting=Resources.Load<AudioClip>("NightCapture");
                impact=Resources.Load<AudioClip>("BatImpact");
                if(Hints)
                {
                    lettering=NightLettering.Make(Night,total:map.Nights);
                    Change(Phase.Title);
                }
                else Change(Phase.Wake);
            }
        }

        void Change(Phase next)
        {
            phase=next;
            elapsed=0;
            if(next==Phase.Play && hunter) hunter.Scripted=false;
            if(next==Phase.Play && Intro && Hints)
            {
                Say(T("Откройте памятку, чтобы свериться с планом побега.",
                    "Open the guide to review your escape plan."));
                noticeUntil=Time.time+7;
            }
            if(next!=Phase.Hide && next!=Phase.Play) return;
            if(next==Phase.Hide)
            {
                var toward=map.tutorialCloset.root.position-Feet;
                walker.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(toward,Vector3.up));
                pitch=13;
                view.transform.localPosition=Vector3.up*1.6f;
                view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            }
        }

        internal void Capture()
        {
            if((phase!=Phase.Play && phase!=Phase.Hide) || !Campaign) return;
            Change(Phase.Caught);
            GameTelemetry.Track("player_caught",PrototypeScreen.modeId,Night);
            restoreTorch=torch.enabled;
            torch.enabled=false;
            captureLight=new GameObject("Capture light").AddComponent<Light>();
            captureLight.transform.SetParent(view.transform,false);
            captureLight.type=LightType.Point;
            captureLight.color=new Color(1,.83f,.68f);
            captureLight.range=4.5f;
            captureLight.intensity=2.1f;
            caughtLook=view.transform.rotation;
            caughtEye=Eyes;
            attackStart=hunter.Actor.position;
            attackRotation=hunter.Actor.rotation;
            if(shelter!=null && !shelter.bed) SoundStage.Play("Closet.Open",shelter.root.position);
            // Leave room for the raised bat even when the player ran into Sahur.
            var away=Vector3.ProjectOnPlane(caughtEye-hunter.Actor.position,Vector3.up);
            float back=Mathf.Max(0,1.04f-away.magnitude);
            away=away.sqrMagnitude>.0001f?away.normalized:hunter.Actor.forward;
            if(back>0 && Physics.SphereCast(caughtEye,.09f,away,out var wall,back,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                back=Mathf.Max(0,wall.distance-.025f);
            attackEye=shelter==null?caughtEye+away*back:caughtEye;
            struck=false;
            moveId=lookId=-1;
            stick=Vector2.zero;
            scare.volume=P.threat*.1f;
            if(sting) scare.PlayOneShot(sting,.8f);
        }

        void ShowStrike()
        {
            if(shelter!=null && shelter.bed)
            {
                ShowBedAttack();
                return;
            }
            // Rebuild the base pose each frame so the extra clearance never accumulates.
            hunter.Actor.position=attackStart;
            float swingTime=elapsed;
            if(shelter!=null)
            {
                float open=Mathf.SmoothStep(0,1,elapsed/.48f);
                shelter.Open(20+88*open);
                var door=shelter.root;
                hunter.Actor.position=Vector3.Lerp(attackStart,door.TransformPoint(0,0,1.08f),open);
                swingTime-=.45f;
            }
            hunter.Strike(attackEye,Mathf.InverseLerp(.12f,1.02f,swingTime));
            float turn=Mathf.SmoothStep(0,1,elapsed/.32f);
            var eye=Vector3.Lerp(caughtEye,attackEye,turn);
            var face=hunter.EyeCenter;
            eye.y=Mathf.Lerp(caughtEye.y,face.y,turn);
            var separation=Vector3.ProjectOnPlane(eye-face,Vector3.up);
            float distance=separation.magnitude;
            var away=distance>.001f?separation/distance:hunter.Actor.forward;
            // The camera is already inside the wardrobe. Keep it in front of the back panel.
            float extra=(CaptureDistanceScale-1)*Mathf.Max(distance,.84f)*turn;
            float retreat=shelter==null?extra:0;
            if(retreat>0 && Physics.SphereCast(eye,.09f,away,out var wall,retreat,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                retreat=Mathf.Max(0,wall.distance-.025f);
            eye+=away*retreat;
            var offset=away*(extra-retreat);
            hunter.Actor.position-=offset;
            face-=offset;
            var direction=face-eye;
            var facing=direction.sqrMagnitude>.001f?Quaternion.LookRotation(direction):caughtLook;
            float recoil=Mathf.SmoothStep(0,1,(elapsed-ContactTime)/.26f);
            var rotation=Quaternion.Slerp(caughtLook,facing,turn);
            if(P.motion) rotation*=Quaternion.Euler(-18*recoil,6*recoil,23*recoil);
            view.transform.SetPositionAndRotation(eye-Vector3.up*(P.motion?.27f*recoil:0),rotation);
            view.fieldOfView=65+turn*12;
            if(struck || elapsed<ContactTime) return;
            struck=true;
            if(impact) scare.PlayOneShot(impact);
        }

        void ShowBedAttack()
        {
            var actor=hunter.Actor;
            var outward=walker.transform.forward;
            var right=walker.transform.right;
            float drop=Mathf.SmoothStep(0,1,(elapsed-.08f)/.43f);
            float rush=Mathf.SmoothStep(0,1,(elapsed-.49f)/.62f);
            // Roll onto one shoulder so the face stays turned toward the camera.
            var prone=Quaternion.LookRotation(-outward, right);
            var head=caughtEye+outward*(Mathf.Lerp(1.02f,.21f,rush)*CaptureDistanceScale);
            actor.SetPositionAndRotation(Vector3.Lerp(attackStart,head-right*1.43f,drop),
                Quaternion.Slerp(attackRotation,prone,drop));
            hunter.FallPose();
            view.transform.rotation=Quaternion.Slerp(caughtLook,Quaternion.LookRotation(outward),drop);
            view.fieldOfView=65+12*rush;
            if(!struck && elapsed>=.5f)
            {
                struck=true;
                SoundStage.Play("World.item_drop",head);
            }
        }

        float cryDuration;
        bool victorySound;
        const float PorchCut=.85f,VictoryTitle=5.6f;
        int victoryCoins;
        void Escape()
        {
            victoryCoins=map.FinishCampaign(true);
            GameTelemetry.Track("run_won",PrototypeScreen.modeId,Night);
            Change(Phase.Escaped);
            // The victory shot moves six metres away from the porch.
            RenderSettings.fogEndDistance=Mathf.Max(9,RenderSettings.fogEndDistance);
            view.farClipPlane=Mathf.Max(10,view.farClipPlane);
            hunter.StopAtEscape();
            map.HandVisible(false);
            torch.enabled=false;
            moveId=lookId=-1;
            stick=Vector2.zero;
            cryDuration=0;
            victorySound=false;
        }

        void ShowEscape()
        {
            if(elapsed<PorchCut)return;
            float t=elapsed-PorchCut;
            var feet=map.PorchCenter;
            var outward=Vector3.ProjectOnPlane(map.GateCenter-feet,Vector3.up).normalized;
            if(cryDuration==0)
            {
                hunter.Actor.SetPositionAndRotation(feet,Quaternion.LookRotation(outward));
                var voice=hunter.Actor.GetComponentInParent<SwampVoice>();
                cryDuration=voice?Mathf.Clamp(voice.Shout(),1.5f,3.8f):2.4f;
                var light=new GameObject("Свет крыльца").AddComponent<Light>();
                light.transform.SetParent(transform,false);
                light.transform.position=feet+outward*1.65f+Vector3.up*2.35f+transform.right*.65f;
                light.color=new Color(1,.74f,.48f);
                light.range=4.2f;
                light.intensity=2.7f;
            }
            float cry=Mathf.SmoothStep(0,1,t/.35f)*Mathf.SmoothStep(1,0,(t-cryDuration)/.65f);
            hunter.ShoutPose(cry);
            float travel=Mathf.SmoothStep(0,1,t/(VictoryTitle-PorchCut));
            float distance=P.motion?Mathf.Lerp(1.05f,6.1f,travel):3.1f;
            var focus=feet+Vector3.up*(P.motion?Mathf.Lerp(1.64f,1.08f,travel):1.12f);
            var eye=feet+outward*distance+Vector3.up*(P.motion?1.55f+.32f*travel:1.55f);
            view.fieldOfView=54;
            view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
            if(elapsed>=VictoryTitle && !victorySound)
            {
                victorySound=true;
                SoundStage.Play("UI.win");
            }
        }

        void WakeView(float sit,float stand)
        {
            var pillow=home+new Vector3(-5.65f,4.91f,.45f);
            var edge=home+new Vector3(-5.02f,5.17f,.91f);
            var eye=Vector3.Lerp(Vector3.Lerp(pillow,edge,sit),Feet+Vector3.up*1.6f,stand);
            var facing=Quaternion.Slerp(Quaternion.Euler(-64,23,-14),Quaternion.Euler(17,91,3),sit);
            view.transform.SetPositionAndRotation(eye,Quaternion.Slerp(facing,walker.transform.rotation,stand));
        }

        void HallView(float crane,float rise)
        {
            var cameraAt=home+Vector3.Lerp(new Vector3(3.84f,3.36f,1.23f),new Vector3(3.96f,1.92f,2.69f),crane);
            var focus=home+SwampMap.SofaSeat+new Vector3(0,.78f+.25f*rise,-.3f*rise);
            view.transform.SetPositionAndRotation(cameraAt,Quaternion.LookRotation(focus-cameraAt));
        }

        bool UpdateNight()
        {
            elapsed+=Time.deltaTime;
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,elapsed));
            switch(phase)
            {
                case Phase.Title:
                    if(elapsed>=2.8f) Change(Phase.Wake);
                    return true;
                case Phase.Wake:
                    float sit=Ease(0,1.48f),stand=Ease(1.25f,3.05f);
                    WakeView(sit,stand);
                    if(elapsed>=3.3f) Change(Intro?Phase.Hall:Phase.Play);
                    return true;
                case Phase.Hall:
                    // Descend from the ceiling into a three-quarter view of the sofa.
                    float crane=Ease(0,2.1f),rise=Ease(2.15f,3.66f);
                    HallView(crane,rise);
                    if(elapsed-Time.deltaTime<3.66f) hunter.Sit(home,rise);
                    else hunter.Visit(home,false);
                    if(rise>.32f && !mess.gameObject.activeSelf) mess.gameObject.SetActive(true);
                    if(elapsed>=4.38f) Change(Phase.Hide);
                    return true;
                case Phase.Hide:
                    enteredCover|=IsHidden;
                    if(enteredCover && (leaving || shelter==null) && hunter.CatchAtExit(leaving?outside:Feet))return true;
                    if(hunter.Visit(home,true))
                    {
                        if(phase==Phase.Caught)return true;
                        Change(Phase.Play);
                    }
                    return false;
                case Phase.Escaped:
                    ShowEscape();
                    if(elapsed>=VictoryTitle+3)
                    {
                        ScreenTransition.Open(gameObject,"Frontend",failed:()=>elapsed=VictoryTitle);
                    }
                    return true;
                case Phase.Caught:
                    ShowStrike();
                    if(Night==map.Nights && elapsed>=ContactTime+.55f)
                    {
                        map.FinishCampaign(false);
                        GameTelemetry.Track("run_lost",PrototypeScreen.modeId,Night);
                        finale=new SwampMap.Finale(map,hunter.Actor);
                        Change(Phase.Finale);
                        captureLight.intensity=1.5f;
                        finale.Animate(0,view,scare);
                    }
                    else if(elapsed>=2.6f)LeaveNight();
                    return true;
                case Phase.Finale:
                    finale.Animate(elapsed,view,scare);
                    if(elapsed>=SwampMap.Finale.Shot+2.35f)LeaveNight();
                    return true;
                default:return false;
            }
        }

        void LeaveNight()
        {
            int previous=Night;
            bool over=Night>=map.Nights;
            Night=over?1:Night+1;
            Debug.Log($"[Swamp] Leaving night {previous}, loading {(over?"menu":Night.ToString())}");
            ScreenTransition.Open(gameObject,over?"Frontend":"Manor",showAd:previous==4,failed:()=>{
                Night=previous;
                if(finale!=null)
                {
                    finale.Restore();
                    finale=null;
                }
                Destroy(captureLight.gameObject);
                torch.enabled=restoreTorch;
                hunter.Actor.SetPositionAndRotation(attackStart,attackRotation);
                if(shelter!=null) shelter.Open(20);
                hunter.ResumeAfterCapture();
                view.transform.SetPositionAndRotation(caughtEye,caughtLook);
                view.fieldOfView=65;
                Change(Phase.Play);
            });
        }

        bool DrawNight()
        {
            void Fade(float alpha)
            {
                GUI.color=new Color(0,0,0,Mathf.Clamp01(alpha));
                GUI.DrawTexture(new Rect(-2048,-2048,5376,4816),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            if(phase==Phase.Title)
            {
                Fade(1);
                float alpha=Mathf.Clamp01(Mathf.Min(elapsed,2.8f-elapsed)*2);
                GUI.color=new Color(1,1,1,alpha);
                if(P.english)
                {
                    Letter(new Rect(275,250,298,220),"NIGHT",78,Color.white);
                    Letter(new Rect(578,250,115,220),Night.ToString(),110,Color.white);
                    Letter(new Rect(704,250,138,220),"OF",78,Color.white);
                    Letter(new Rect(852,250,115,220),map.Nights.ToString(),110,Color.white);
                }
                else GUI.DrawTexture(new Rect(178,265,924,190),lettering);
                GUI.color=Color.white;
                return true;
            }
            if(phase==Phase.Escaped)
            {
                float cut=1-Mathf.Clamp01(Mathf.Abs(elapsed-PorchCut)/.32f);
                Fade(Mathf.Max(cut,Mathf.InverseLerp(VictoryTitle-.52f,VictoryTitle,elapsed)));
                if(elapsed>=VictoryTitle)
                {
                    Letter(new Rect(0,225,1280,160),T("ВЫ СБЕЖАЛИ","YOU ESCAPED"),88,MenuVisuals.Paper);
                    if(Hints)Letter(new Rect(0,397,1280,64),SessionLabel,32,MenuVisuals.Gold);
                    Letter(new Rect(0,471,1280,76),victoryCoins>0?
                        T($"+{victoryCoins} монет    /    Баланс {P.shards}",$"+{victoryCoins} coins    /    Balance {P.shards}"):
                        T("Не удалось сохранить награду","Could not save reward"),38,MenuVisuals.Gold);
                }
                return true;
            }
            if(phase==Phase.Caught)
            {
                Fade((elapsed-ContactTime)*4.5f);
                return true;
            }
            if(phase==Phase.Finale)
            {
                float after=elapsed-SwampMap.Finale.Shot;
                Fade(Mathf.Max(1-Mathf.SmoothStep(0,1,elapsed/1.26f),Mathf.SmoothStep(0,1,after/.42f)));
                if(P.motion && elapsed<1.42f)
                {
                    float gap=560*Mathf.SmoothStep(0,1,elapsed/1.42f);
                    GUI.color=Color.black;
                    GUI.DrawTexture(new Rect(-2048,360-gap-2048,5376,2048),Texture2D.whiteTexture);
                    GUI.DrawTexture(new Rect(-2048,360+gap,5376,2048),Texture2D.whiteTexture);
                    GUI.color=Color.white;
                }
                if(mobile && after<0)ActionKey(Control(Keys[0].box),GlyphIds[0],"",false);
                if(after>.62f)
                {
                    Letter(new Rect(0,250,1280,220),T("ИГРА ОКОНЧЕНА","GAME OVER"),82,MenuVisuals.Paper);
                    if(PrototypeScreen.supplies!=0)
                        Letter(new Rect(60,440,1160,82),T("Вы потеряли все выбранные расходники","All selected supplies were lost"),32,MenuVisuals.Gold);
                }
                return true;
            }
            if(phase is Phase.Wake or Phase.Hall)
            {
                float duration=phase==Phase.Wake?3.3f:4.38f;
                Fade(1-Mathf.Min(elapsed,duration-elapsed)*3);
                if(mobile) ActionKey(Control(Keys[0].box),GlyphIds[0],"",false);
                return true;
            }
            if(phase==Phase.Hide || phase==Phase.Play && Campaign && !Intro)
                if(elapsed<.36f) Fade(1-elapsed/.36f);
            return false;
        }

        void DrawGuide()
        {
            if(!Guiding || shelter!=null) return;
            var spot=map.tutorialCloset.root.TransformPoint(0,1.24f,.28f);
            Vector3 screen=view.WorldToScreenPoint(spot);
            var p=Point(screen);
            if(nearbyCabinet==null)
            {
                float radius=21+Pulse*9;
                if(screen.z<0) p.x=p.x<640?1230:50;
                p.x=Mathf.Clamp(p.x,50,1230);
                p.y=Mathf.Clamp(p.y,55,665);
                GUI.color=MenuVisuals.WithAlpha(MenuVisuals.Gold,Pulse);
                for(int i=0;i<60;i++)
                {
                    float angle=i*Mathf.PI/30;
                    GUI.DrawTexture(new Rect(p.x+radius*Mathf.Cos(angle)-2,p.y+radius*Mathf.Sin(angle)-2,4,4),Texture2D.whiteTexture);
                }
                GUI.color=Color.white;
            }
            Panel(new Rect(330,44,620,74),nearbyCabinet==null?
                T("Сахур идёт! Спрячьтесь в шкафу","Sahur is coming! Hide in the wardrobe"):
                T("Нажмите «Спрятаться»","Press Hide"),true);
        }
    }
}
