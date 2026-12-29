using UnityEngine;
using UnityEngine.InputSystem;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampWalk
    {
        string extraAction,entry="";
        bool lockerInput;
        enum ActionArt { Hand,Enter,Exit,Open,Close,Pin,Take,Key,Read,Stun,Drawer,Standing,Crouching,Clock }
        ActionArt extraArt;
        void EnterPin(bool forLocker)
        {
            lockerInput=forLocker;
            entry="";
            wrongUntil=0;
            SetPage(Page.Safe);
        }
        float wrongUntil;


        float indoors,beam;
        bool exposureDirty=true;
        void UpdateExposure()
        {
            var p=transform.InverseTransformPoint(Feet)-map.cottage;
            bool house=SwampMap.InCageRoom(p) || (p.y>.68f && p.x> -6.4f && p.x<8.5f && p.z>-.3f &&
                p.z<(p.x>1.92f && p.y<3.8f?8.56f:10.8f));
            bool inside=house || map.InsideOutbuilding(Feet);
            float targetBeam=torch.enabled && !InCover?1f:0f;
            if(!exposureDirty && indoors==(inside?1f:0f) && beam==targetBeam)return;
            exposureDirty=false;
            beam=Mathf.MoveTowards(beam,targetBeam,Time.deltaTime*3);
            indoors=Mathf.MoveTowards(indoors,inside?1:0,Time.deltaTime*2);
            float strength=Mathf.Lerp(map.OutdoorLight,map.HouseLight,indoors);
            if(RenderSettings.sun)RenderSettings.sun.intensity=.26f*strength;
            RenderSettings.ambientLight=new Color(.095f,.126f,.19f)*((.55f+.09f*P.brightness)*strength);
            int rank=Campaign?DifficultyStats.Rank(PrototypeScreen.modeId):0;
            float limit=GameGraphics.Lightweight?14f:17f;
            float end=Mathf.Lerp(9.6f-rank*1.1f,13.45f-rank*.72f,indoors)+beam*1.05f;
            RenderSettings.fogEndDistance=Mathf.Min(limit-1f,end);
            // Keep the immediate surroundings clear, including on nightmare.
            RenderSettings.fogStartDistance=Mathf.Max(2.2f,RenderSettings.fogEndDistance*.28f);
            view.farClipPlane=Mathf.Min(limit,RenderSettings.fogEndDistance+1f);
        }

        float Drain=>DifficultyStats.Drain(PrototypeScreen.modeId);
        void UpdateBattery()
        {
            map.Glint(view);
            if(torch.enabled && Drain>0 && (phase==Phase.Play || phase==Phase.Hide))
            {
                map.Charge=Mathf.Max(0,map.Charge-Time.deltaTime*Drain/DifficultyStats.BatterySeconds);
                if(map.Charge<=0){torch.enabled=false;Say(T("Фонарь разряжен","Battery empty"));}
            }
            torch.intensity=(map.ExtraLight?22:15)*Mathf.Lerp(.48f,1,Mathf.Clamp01(map.Charge*4));
        }

        bool CanStun()
        {
            if(!hunter || hunter.Stunned)return false;
            var aim=hunter.Actor.position+Vector3.up*1.12f;
            var delta=aim-Eyes;
            float range=Vector3.Dot(view.transform.forward,delta);
            return range>0 && range<=7 && (delta-view.transform.forward*range).sqrMagnitude<.46f &&
                !Physics.Linecast(Eyes,aim,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        bool ExtraAction(RaycastHit hit,bool use)
        {
            if(map.TrayAction(hit.collider,use,out extraAction,out string message))
            {
                extraArt=extraAction==T("Прочитать","Read")?ActionArt.Read:ActionArt.Take;
                if(message!=null)Say(message);
                return true;
            }
            if(map.CabinetAction(hit.collider,use,out extraAction))
            {
                extraArt=extraAction==T("Открыть","Open")?ActionArt.Open:ActionArt.Close;
                return true;
            }
            if(Campaign && map.Held==Gear.Taser && CanStun())
            {
                if(!hit.collider || hit.distance>=Vector3.Dot(view.transform.forward,hunter.Actor.position+Vector3.up*1.12f-Eyes)-.25f)
                {
                    extraArt=ActionArt.Stun;
                    extraAction=T("Оглушить","Stun");
                    if(use){map.Fire(hunter);Say(T("Сахур оглушён • 8 с","Sahur stunned • 8 s"));}
                    return true;
                }
            }
            if(Campaign && (map.SafeAt(hit.collider) || map.PinAt(hit.collider)))
            {
                extraAction=T("Ввести код","Enter code");
                extraArt=ActionArt.Pin;
                if(use)EnterPin(map.PinAt(hit.collider));
                return true;
            }
            if(!map.ChestAt(hit.collider))return false;
            extraArt=map.ChestOpen?ActionArt.Take:ActionArt.Open;
            extraAction=map.ChestOpen?T("Взять батарею","Take battery"):T("Открыть","Open");
            if(use)Say(map.Loot(hunter));
            return true;
        }

        static Rect Digit(int i)=>new Rect(414+i%3*155,245+i/3*105,142,93);
        static readonly string[] pad={"1","2","3","4","5","6","7","8","9","‹","0","OK"};
        static readonly Key[] digits={Key.Digit0,Key.Digit1,Key.Digit2,Key.Digit3,Key.Digit4,
            Key.Digit5,Key.Digit6,Key.Digit7,Key.Digit8,Key.Digit9};
        static readonly Key[] numDigits={Key.Numpad0,Key.Numpad1,Key.Numpad2,Key.Numpad3,Key.Numpad4,
            Key.Numpad5,Key.Numpad6,Key.Numpad7,Key.Numpad8,Key.Numpad9};
        void SafeInput(Keyboard keyboard,Mouse mouse)
        {
            int key=-1;
            if(keyboard!=null)
            {
                if(keyboard.escapeKey.wasPressedThisFrame){SetPage(Page.Walk);return;}
                for(int i=0;i<10;i++)
                    if(keyboard[digits[i]].wasPressedThisFrame || keyboard[numDigits[i]].wasPressedThisFrame)
                        key=i==0?10:i-1;
                if(keyboard.backspaceKey.wasPressedThisFrame)key=9;
                if(keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)key=11;
            }
            Vector2? touch=null;
            if(mobile)
            {
                foreach(var f in Touchscreen.current.touches)
                    if(f.press.wasPressedThisFrame){touch=Point(f.position.ReadValue());break;}
            }
            else if(mouse?.leftButton.wasPressedThisFrame==true)touch=Point(mouse.position.ReadValue());
            if(touch.HasValue)
            {
                if(BackPressed(touch.Value)){SetPage(Page.Walk);return;}
                for(int i=0;i<12;i++)if(Digit(i).Contains(touch.Value))key=i;
            }
            if(key<0)return;
            wrongUntil=0;
            if(key==9){if(entry.Length>0)entry=entry.Substring(0,entry.Length-1);return;}
            if(key!=11){if(entry.Length<4)entry+=pad[key];return;}
            if(entry.Length!=4)return;
            if(lockerInput?map.EnterLockerPin(entry):map.Unlock(entry))
            {
                SetPage(Page.Walk);
                Say(lockerInput?T("Шкаф открыт","Locker open"):T("Сейф открыт","Safe open"));
            }
            else {entry="";wrongUntil=Time.unscaledTime+1.25f;}
        }

        void DrawSafe()
        {
            DrawBack();
            Fill(new Rect(372,22,536,676),MenuVisuals.Surface);
            Fill(new Rect(372,22,536,5),MenuVisuals.Crimson);
            Fill(new Rect(402,110,476,117),MenuVisuals.Card);
            bool error=Time.unscaledTime<wrongUntil;
            Letter(new Rect(390,36,500,44),error?T("НЕВЕРНЫЙ КОД","WRONG CODE"):lockerInput?T("ГАРАЖ   /   ШКАФ","GARAGE   /   LOCKER"):T("СЕЙФ   /   КОД","SAFE   /   PIN"),
                38,error?MenuVisuals.Gold:MenuVisuals.Paper);
            if(Hints)Letter(new Rect(392,77,496,28),lockerInput?map.LockerObjective:T("Ищите красные цифры на стене","Look for red digits on a wall"),20,MenuVisuals.Muted);
            for(int i=0;i<4;i++)
            {
                var slot=new Rect(414+116*i,126,104,90);
                Fill(slot,MenuVisuals.Ink);
                Letter(slot,i<entry.Length?entry[i].ToString():"–",56,i<entry.Length?MenuVisuals.Paper:MenuVisuals.Muted);
                if(i==entry.Length)Fill(new Rect(slot.x,slot.yMax-4,104,4),MenuVisuals.Gold);
            }
            for(int i=0;i<12;i++)
            {
                var r=Digit(i);
                bool disabled=i==11?entry.Length!=4:i==9 && entry.Length==0;
                Plaque(r,i==11 && !disabled?0:1,disabled?.5f:1);
                Letter(r,i==9?T("Стереть","Erase"):i==11?T("Открыть","Unlock"):pad[i],
                    i==9 || i==11?25:40,disabled?MenuVisuals.Muted:MenuVisuals.Paper,false);
            }
        }

        static void Fill(Rect area,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        (int charge,bool english) shownStatus;
        string statusText;
        void DrawStatus()
        {
            bool full=Hints;
            var r=Control(new Rect(14,12,320,full?103:55));
            Fill(r,MenuVisuals.WithAlpha(MenuVisuals.Surface,P.alpha*.1f));
            Fill(new Rect(r.x,r.y,6,r.height),MenuVisuals.Gold);
            if(full)Letter(new Rect(r.x+8,r.y+2,r.width-12,54),SessionLabel,34,MenuVisuals.Paper);
            int charge=Drain>0?Mathf.CeilToInt(map.Charge*100):torch.enabled?-1:-2;
            if(statusText==null || shownStatus!=(charge,P.english))
            {
                shownStatus=(charge,P.english);
                statusText=charge>=0?T("Заряд ","Charge ")+charge+"%":charge==-1?T("Свет","Light"):T("Темно","Dark");
            }
            Letter(new Rect(r.x+7,r.y+(full?52:7),r.width-10,40),statusText,24,MenuVisuals.Gold);
            if(!full)return;
            if(Campaign)Meter(new Rect(r.x+14,r.yMax-9,r.width-28,6),map.Completion,MenuVisuals.Gold);
            if(Guiding)return;
            var goal=Control(new Rect(350,12,510,103));
            Fill(goal,MenuVisuals.WithAlpha(MenuVisuals.Surface,P.alpha*.1f));
            Letter(new Rect(goal.x,goal.y+4,goal.width,32),Campaign?T("ЦЕЛЬ","OBJECTIVE"):T("РАЗВЕДКА","EXPLORATION"),21,MenuVisuals.Gold);
            string text=Campaign?map.Goal():T("Исследуйте территорию","Explore the grounds");
            Letter(new Rect(goal.x+6,goal.y+35,goal.width-12,65),text,30,MenuVisuals.Paper);
        }

        void FieldKey(Rect r,int icon,string caption,bool active,ActionArt art)
        {
            float d=Mathf.Min(r.width,r.height)-(caption.Length>0?36:4);
            var circle=new Rect(r.center.x-d/2,r.y+1,d,d);
            GUI.color=active?MenuVisuals.Gold:MenuVisuals.WithAlpha(MenuVisuals.Muted,P.alpha*.075f);
            GUI.DrawTexture(circle,MenuVisuals.Disc.texture);
            GUI.color=active?MenuVisuals.Crimson:MenuVisuals.WithAlpha(MenuVisuals.Surface,P.alpha*.1f);
            GUI.DrawTexture(new Rect(circle.x+3,circle.y+3,d-6,d-6),MenuVisuals.Disc.texture);
            GUI.color=Color.white;
            var image=new Rect(circle.x+d*.19f,circle.y+d*.19f,d*.62f,d*.62f);
            if(art==ActionArt.Hand)Glyph(image,icon,MenuVisuals.Paper);
            else ActionSymbol(image,art);
            if(caption.Length>0)Letter(new Rect(r.x,r.yMax-36,r.width,35),caption,P.large?26:23,active?MenuVisuals.Gold:MenuVisuals.Paper);
        }
    }
}
