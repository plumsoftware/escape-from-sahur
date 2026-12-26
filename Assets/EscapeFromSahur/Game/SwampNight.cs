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
        SwampPatrol hunter;
        Transform mess;
        Vector3 home;
        enum Phase { Title,Wake,Hall,Hide,Play,Caught,Escaped }
        Phase phase;
        bool Guiding=>phase==Phase.Hide;
        float elapsed;
        float Pulse=>P.flashes?.55f+.45f*Mathf.Sin(Time.time*6):.85f;
        bool Campaign=>PrototypeScreen.modeId!="free" && PrototypeScreen.modeId!="ghost";
        bool Intro=>Campaign && Night==1;
        Texture2D lettering;

        void BeginNight()
        {
            home=transform.TransformPoint(map.cottage);
            hunter=GetComponentInChildren<SwampPatrol>();
            if(hunter)
            {
                hunter.player=this;
                mess=map.SeatMess();
                mess.gameObject.SetActive(!Intro);
                if(Intro)
                {
                    if(map.bedroomDoor) map.bedroomDoor.isKinematic=true;
                    hunter.Sit(home,0);
                }
            }
            if(!Campaign) Change(Phase.Play);
            else
            {
                lettering=NightLettering.Make(Night);
                Change(Phase.Title);
            }
        }

        void Change(Phase next)
        {
            phase=next;
            elapsed=0;
            if(next==Phase.Play && hunter) hunter.Scripted=false;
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
            if(phase!=Phase.Play || !Campaign) return;
            Change(Phase.Caught);
            var hit=Resources.Load<AudioClip>("NightCapture");
            if(hit) AudioSource.PlayClipAtPoint(hit,Eyes);
        }

        void Escape()
        {
            Change(Phase.Escaped);
            hunter.Scripted=true;
            hunter.StopAtEscape();
            SoundStage.Play("UI.win");
        }

        bool UpdateNight()
        {
            elapsed+=Time.deltaTime;
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,elapsed));
            switch(phase)
            {
                case Phase.Title:
                    if(elapsed>=2.8f) Change(Intro?Phase.Wake:Phase.Play);
                    return true;
                case Phase.Wake:
                    float sit=Ease(0,1.48f),stand=Ease(1.25f,3.05f);
                    var pillow=home+new Vector3(-4.99f,4.91f,.92f);
                    var edge=home+new Vector3(-4.38f,5.17f,1.35f);
                    var eye=Vector3.Lerp(Vector3.Lerp(pillow,edge,sit),Feet+Vector3.up*1.6f,stand);
                    var facing=Quaternion.Slerp(Quaternion.Euler(-64,23,-14),Quaternion.Euler(17,91,3),sit);
                    view.transform.SetPositionAndRotation(eye,Quaternion.Slerp(facing,Quaternion.Euler(0,62,0),stand));
                    if(elapsed>=3.3f) Change(Phase.Hall);
                    return true;
                case Phase.Hall:
                    // Descend from the ceiling into a three-quarter view of the sofa.
                    float crane=Ease(0,2.1f),rise=Ease(2.15f,3.66f);
                    var cameraAt=home+Vector3.Lerp(new Vector3(3.84f,3.36f,1.23f),new Vector3(3.96f,1.92f,2.69f),crane);
                    var focus=home+new Vector3(5.64f,1.54f+.14f*rise,3.88f-.28f*rise);
                    view.transform.SetPositionAndRotation(cameraAt,Quaternion.LookRotation(focus-cameraAt));
                    if(elapsed<3.66f) hunter.Sit(home,rise);
                    else hunter.Visit(home,false);
                    if(rise>.32f && !mess.gameObject.activeSelf) mess.gameObject.SetActive(true);
                    if(elapsed>=4.38f) Change(Phase.Hide);
                    return true;
                case Phase.Hide:
                    if(IsHidden && map.bedroomDoor && map.bedroomDoor.isKinematic)
                        map.bedroomDoor.isKinematic=false;
                    if(hunter.Visit(home,IsHidden)) Change(Phase.Play);
                    return false;
                case Phase.Escaped:
                    if(elapsed>=3.5f)
                    {
                        ScreenTransition.Open(gameObject,"Frontend",failed:()=>Change(Phase.Play));
                    }
                    return true;
                case Phase.Caught:
                    if(elapsed>=2.6f)
                    {
                        int previous=Night;
                        bool over=Night>=5;
                        Night=over?1:Night+1;
                        ScreenTransition.Open(gameObject,over?"Frontend":"Manor",failed:()=>{
                            Night=previous;
                            Change(Phase.Play);
                        });
                    }
                    return true;
                default:return false;
            }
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
                if(P.english) Letter(new Rect(0,250,1280,220),$"NIGHT {Night} OF 5",96,Color.white);
                else GUI.DrawTexture(new Rect(178,265,924,190),lettering);
                GUI.color=Color.white;
                return true;
            }
            if(phase==Phase.Escaped)
            {
                Fade(elapsed*1.7f);
                if(elapsed>.45f)
                {
                    Letter(new Rect(0,225,1280,160),T("ВЫ СБЕЖАЛИ","YOU ESCAPED"),88,MenuVisuals.Paper);
                    Letter(new Rect(0,397,1280,64),SessionLabel,32,MenuVisuals.Gold);
                }
                return true;
            }
            if(phase==Phase.Caught)
            {
                Fade(elapsed*3);
                if(Night==5 && elapsed>.48f)
                    Letter(new Rect(0,250,1280,220),T("ИГРА ОКОНЧЕНА","GAME OVER"),82,MenuVisuals.Paper);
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
                GUI.color=new Color(1,.83f,.48f,Pulse);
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
