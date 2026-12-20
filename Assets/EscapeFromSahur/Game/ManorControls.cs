using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        int pausePage;
        bool notesOpen;
        static Rect Control(Rect r)
        {
            if(P.left) r.x=1280-r.xMax;
            if(P.large) { r.x-=4; r.y-=4; r.width+=8; r.height+=8; }
            return r;
        }
        static Rect Side(int i)=>new Rect(25,164+i*107,238,93);
        static Rect Option(int i)=>new Rect(304+(i%2)*365,130+(i/2)*94,350,84);
        int leaf;
        static readonly Rect Earlier=new(342,390,145,78),Later=new(966,390,145,78);
        int LeafCount=>Mathf.Max(1,stats.notes.Count+(stats.Has(2)?1:0));
        void Notebook()
        {
            leaf=Mathf.Clamp(leaf,0,LeafCount-1);
            string heading=T("ЗАПИСКИ","NOTES"),body=T("Записок пока нет","No notes yet");
            int index=0;
            foreach(var id in stats.notes)
            {
                if(index++!=leaf) continue;
                heading+="   /   "+id;
                body=Texts.Note(id)+(id=="U6"?"   "+frequency:"");
                break;
            }
            if(stats.Has(2) && leaf==stats.notes.Count)
            {
                string floor=soundMap.RoomAt(Feet).Substring(0,1);
                heading=Texts.Product(2);
                body="";
                foreach(var room in map.rooms)
                    if(room.id.StartsWith(floor)) body+=room.id+" "+room.name+(room.id.EndsWith("3")?"\n":"     ");
            }
            Glyph(new Rect(671,60,106,106),1,Color.white);
            Letter(new Rect(301,171,846,60),heading,34,MenuVisuals.Gold);
            Letter(new Rect(301,237,846,137),body,26,MenuVisuals.Paper);
            if(leaf>0) Panel(Earlier,"‹",38);
            Letter(new Rect(516,390,416,78),(leaf+1)+"   /   "+LeafCount,26,MenuVisuals.Gold);
            if(leaf+1<LeafCount) Panel(Later,"›",38);
        }
        readonly Dictionary<int,string> fingers=new();
        readonly HashSet<string> current=new(), previous=new();
        Vector2 move,look,origin,stick;
        bool Down(string key)=>current.Contains(key);
        bool Pressed(string key)=>Down(key) && !previous.Contains(key);
        bool Released(string key)=>!Down(key) && previous.Contains(key);
        static Rect Area=>Screen.safeArea;
        static float Scale=>Mathf.Min(Area.width/1280,Area.height/720);
        static Vector2 Point(Vector2 screen)=>new Vector2(640,360)+Vector2.Scale(screen-Area.center,new Vector2(1,-1))/Scale;

        static readonly (string key,string title,Rect box)[] Keys={
            ("Esc","II",new Rect(1160,12,105,90)),("Tab","Журнал",new Rect(990,12,154,90)),
            ("H","?",new Rect(882,12,92,90)),("B","Батарея",new Rect(12,104,155,90)),
            ("Shift","Бег",new Rect(12,215,140,100)),("C","Присесть",new Rect(170,215,150,100)),
            ("E","Действие",new Rect(1060,432,205,126)),("G","Бросить",new Rect(1095,591,170,114)),
            ("F","Фонарь",new Rect(900,591,174,114)),("1","1",new Rect(340,595,172,108)),
            ("2","2",new Rect(520,595,172,108)),("3","3",new Rect(700,595,172,108))
        };
        void ResetInput()
        {
            fingers.Clear();
            previous.Clear();
            current.Clear();
            move=look=stick=Vector2.zero;
            velocity=Vector3.zero;
        }

        void Poll()
        {
            previous.Clear();
            previous.UnionWith(current);
            current.Clear();
            move=look=Vector2.zero;
            var k=Keyboard.current;
            if(k!=null)
            {
                if(k.escapeKey.isPressed) current.Add("Esc");
                if(k.tabKey.isPressed) current.Add("Tab");
                if(k.eKey.isPressed) current.Add("E");
                if(k.fKey.isPressed) current.Add("F");
                if(k.cKey.isPressed) current.Add("C");
                if(k.gKey.isPressed) current.Add("G");
                if(k.bKey.isPressed) current.Add("B");
                if(k.hKey.isPressed) current.Add("H");
                if(k.qKey.isPressed) current.Add("Alarm");
                if(k.mKey.isPressed) current.Add("Map");
                if(k.rKey.isPressed) current.Add("Guide");
                if(k.leftShiftKey.isPressed) current.Add("Shift");
                if(k.digit1Key.isPressed) current.Add("1");
                if(k.digit2Key.isPressed) current.Add("2");
                if(k.digit3Key.isPressed) current.Add("3");
                move=new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue());
            }
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                look=mouse.delta.ReadValue()*.105f;
                if(Menu && mouse.leftButton.wasPressedThisFrame) MenuClick(Point(mouse.position.ReadValue()));
            }
            var touch=Touchscreen.current;
            if(touch!=null)
            {
                foreach(var finger in touch.touches)
                {
                    int id=finger.touchId.ReadValue();
                    if(!finger.press.isPressed) { fingers.Remove(id); continue; }
                    var p=Point(finger.position.ReadValue());
                    if(finger.press.wasPressedThisFrame)
                    {
                        if(Menu) { MenuClick(p); return; }
                        string action=(p.x<640)!=P.left?"move":"look";
                        foreach(var key in Keys) if(Control(key.box).Contains(p)) { action=key.key; break; }
                        if(stats.Has(1) && Control(Belt).Contains(p)) action="Alarm";
                        if(stats.Has(2) && Control(MapButton).Contains(p)) action="Map";
                        if(stats.Has(3) && Control(HintButton).Contains(p)) action="Guide";
                        if(fingers.ContainsValue(action)) continue;
                        fingers[id]=action;
                        if(action=="move") origin=p;
                    }
                    if(!fingers.TryGetValue(id,out var role)) continue;
                    if(role=="move")
                    {
                        stick=Vector2.ClampMagnitude(p-origin,102);
                        move=new Vector2(stick.x,-stick.y)/102;
                    }
                    else if(role=="look") look=finger.delta.ReadValue()*.16f/Scale;
                    else current.Add(role);
                }
            }
            move=Vector2.ClampMagnitude(move,1);
        }

        static Rect Digit(int i,bool plus)=>new Rect(410+i*160,plus?210:390,140,92);
        static readonly Rect Main=new(396,510,488,90), Back=new(396,612,488,90);
        void MenuClick(Vector2 p)
        {
            if((paused && pausePage==1) || (!paused && journal && notesOpen))
            {
                if(Earlier.Contains(p) && leaf>0) { leaf--;return; }
                if(Later.Contains(p) && leaf+1<LeafCount) { leaf++;return; }
            }
            if(paused || won || lost)
            {
                if(paused && pausePage!=0)
                {
                    if(Back.Contains(p)) { pausePage=0; return; }
                    if(pausePage==3 && Main.Contains(p))
                    {
                        started=false;
                        PrototypeScreen.resume=null;
                        ScreenTransition.Open(gameObject,"Manor",true,false,()=>started=true);
                    }
                    if(pausePage==2)
                    {
                        if(Option(0).Contains(p)) P.english=!P.english;
                        if(Option(1).Contains(p)) P.volume=(P.volume+1)%11;
                        if(Option(2).Contains(p)) P.flashes=!P.flashes;
                        if(Option(3).Contains(p)) P.subtitles=!P.subtitles;
                        if(Option(4).Contains(p)) P.left=!P.left;
                        if(Option(5).Contains(p)) P.large=!P.large;
                        if(Option(6).Contains(p)) P.sensitivity=P.sensitivity%10+1;
                        if(Option(7).Contains(p)) P.invert=!P.invert;
                        ApplySettings();
                        P.Save();
                    }
                    return;
                }
                if(paused) for(int i=0;i<3;i++) if(Side(i).Contains(p)) { pausePage=i+1; return; }
                if(Back.Contains(p)) { Checkpoint(); started=false; ScreenTransition.Open(gameObject,"Frontend",false,false,()=>started=true); }
                else if(Main.Contains(p))
                {
                    if(won || lost) { started=false; PrototypeScreen.prepare=true; ScreenTransition.Open(gameObject,"Frontend",false,false,()=>started=true); }
                    else { paused=false; CursorMode(); }
                }
                return;
            }
            if(journal && Side(0).Contains(p)) { notesOpen=!notesOpen; return; }
            if(journal && Main.Contains(p)) { waterGoal=!waterGoal; notesOpen=false; Checkpoint(); return; }
            if(tuning)
            {
                for(int i=0;i<3;i++)
                {
                    if(Digit(i,true).Contains(p)) digits[i]=(digits[i]+1)%10;
                    if(Digit(i,false).Contains(p)) digits[i]=(digits[i]+9)%10;
                }
                if(Main.Contains(p))
                {
                    if(digits[0]*100+digits[1]*10+digits[2]!=frequency)
                    { focus.Emit(9); SoundStage.Play("World.code_error",focus.transform.position); Say("Помехи • проверьте частоту"); return; }
                    focus.Emit(18);
                    SoundStage.Play("World.radio_call",focus.transform.position);
                    called=true;
                    boat=18;
                    Checkpoint();
                    tuning=false;
                    Say("Сигнал принят • идите в G6");
                    CursorMode();
                }
            }
            if(Back.Contains(p)) { tuning=journal=notesOpen=false; CursorMode(); }
        }

        string Location()
        {
            Vector3 p=player.transform.position;
            Room nearest=null;
            float best=float.MaxValue;
            foreach(var r in map.rooms)
            {
                var c=r.center;
                float d=(new Vector3(c[0],c[1],c[2])-p).sqrMagnitude;
                if(d<best) { best=d; nearest=r; }
            }
            return nearest.id+"   "+nearest.name;
        }
        GUIStyle style;
        Vector3 noiseSpot;
        float noiseRadius,noiseUntil;
        void EasyCues()
        {
            if(normal.id!="easy") return;
            if(noiseUntil>elapsed)
            {
                var offset=player.transform.InverseTransformDirection(noiseSpot-Feet);
                string side=offset.sqrMagnitude<1?"рядом":Mathf.Abs(offset.x)>Mathf.Abs(offset.z)?
                    (offset.x<0?"слева":"справа"):(offset.z>0?"впереди":"сзади");
                Panel(new Rect(12,334,265,54),$"Шум {side} • {noiseRadius:0} м",20,true);
            }
            if(!slots[selected] || slots[selected].kind!="can" || dropTime<=0) return;
            Vector3 start=view.transform.position+view.transform.forward*.62f;
            Vector3 last=start;
            for(int i=1;i<=40;i++)
            {
                float t=i*.05f;
                var p=start+view.transform.forward*(6*t)+Physics.gravity*(.5f*t*t);
                var d=p-last;
                if(Physics.SphereCast(last,.14f,d.normalized,out var hit,d.magnitude,LayerMask.GetMask("World")))
                {
                    var screen=view.WorldToScreenPoint(hit.point);
                    if(screen.z>0)
                    {
                        var mark=Point(screen);
                        Glyph(new Rect(mark.x-18,mark.y-18,36,36),14,Color.red);
                    }
                    break;
                }
                last=p;
            }
        }
        void Panel(Rect rect,string text,int size=23,bool accent=false)
        {
            if(rect.width==1280 && rect.height==720)
            {
                GUI.color=new Color(.01f,.018f,.024f,.85f);
                GUI.DrawTexture(new Rect(-1280,-720,3840,2160),Texture2D.whiteTexture);
                GUI.color=Color.white;
                Plaque(new Rect(8,4,1264,712),2,1);
                return;
            }
            if(rect.height>135 || (Menu && rect.height>100))
            {
                if(hidden && !Menu)
                {
                    GUI.color=new Color(.01f,.018f,.024f,.91f);
                    GUI.DrawTexture(new Rect(-1280,rect.y,3840,rect.height),Texture2D.whiteTexture);
                    GUI.color=Color.white;
                }
                if(text.Length>0) Letter(rect,text,size,size>34?MenuVisuals.Gold:MenuVisuals.Paper);
                return;
            }
            Plaque(rect,accent?0:1,Menu?1:P.alpha*.1f);
            Letter(new Rect(rect.x+9,rect.y,rect.width-18,rect.height),text,size,MenuVisuals.Paper);
        }
        void OnGUI()
        {
            if(ScreenTransition.Busy || !player || DisplayPolicy.Portrait || Event.current.type!=EventType.Repaint) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter,wordWrap=true };
            style.normal.textColor=Color.white;
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Area.center.x-640*Scale,Screen.height-Area.center.y-360*Scale,0),
                Quaternion.identity,Vector3.one*Scale);
            if(Menu)
            {
                Panel(new Rect(0,0,1280,720),"");
                if(paused && pausePage!=0)
                {
                    if(pausePage==1) Notebook();
                    if(pausePage==2)
                    {
                        string State(bool b)=>b?" +":" −";
                        string[] options={"RU / EN",T("Громкость ","Volume ")+P.volume,T("Вспышки","Flashes")+State(P.flashes),
                            T("Субтитры","Subtitles")+State(P.subtitles),T("Левша","Left handed")+State(P.left),
                            T("Крупные кнопки","Large buttons")+State(P.large),T("Чувствительность ","Sensitivity ")+P.sensitivity,
                            T("Инверсия","Invert Y")+State(P.invert)};
                        for(int i=0;i<8;i++) Panel(Option(i),options[i],23,true);
                    }
                    if(pausePage==3)
                    {
                        Panel(new Rect(240,175,800,230),T("Начать заново? Наград и возврата припасов не будет.","Restart? No rewards or supply refunds."),29);
                        Panel(Main,T("Заново","Restart"),27,true);
                    }
                    Panel(Back,T("Назад","Back"));
                }
                else if(paused || won || lost)
                {
                    if(paused)
                    {
                        Panel(Side(0),T("Записки","Notes"));
                        Panel(Side(1),T("Настройки","Settings"));
                        Panel(Side(2),T("Заново","Restart"));
                        Panel(new Rect(270,30,740,74),Hint());
                    }
                    Panel(new Rect(280,126,720,122),lost?"Попытки закончились":won?(waterWin?"Побег через водосброс":"Побег на лодке"):"Пауза",46);
                    Panel(new Rect(280,260,720,225),won || lost?result:
                        Application.isMobilePlatform?T("Слева — движение, справа — обзор.\nЛадонь — действие. Удерживайте для монтажа.\nКнига открывает журнал.","Move on the left, look on the right.\nTap the hand to interact, hold to install.\nOpen the book to view objectives."):
                        "WASD — шаг     Shift — бег     C — присесть\nE — действие     G — сброс / бросок\nF — фонарь     B — батарейка     H — подсказка",26);
                    Panel(Main,won || lost?"Ещё раз":"Продолжить",30,true);
                    Panel(Back,paused?T("Сохранить и выйти","Save and exit"):T("Домой","Home"));
                }
                else if(tuning)
                {
                    Letter(new Rect(340,35,600,52),T("РАДИОРУБКА    /    G3","RADIO ROOM    /    G3"),25,MenuVisuals.Gold);
                    Panel(new Rect(340,90,600,94),noticeTime>0?notice:"Частота • "+frequency,30);
                    for(int i=0;i<3;i++)
                    {
                        Panel(Digit(i,true),"+",42,true);
                        Panel(new Rect(410+i*160,303,140,86),digits[i].ToString(),48);
                        Panel(Digit(i,false),"−",42,true);
                    }
                    Panel(Main,"Передать сигнал",29,true);
                    Panel(Back,"Отойти");
                }
                else
                {
                    Panel(Side(0),notesOpen?T("Цели","Objectives"):T("Записки","Notes"));
                    if(notesOpen) Notebook();
                    else Panel(new Rect(274,60,920,430),waterGoal?
                        $"ВОДОСБРОС\n\nB4   Рукоять • {(handle?"установлена":"найти")}\nНасос • {turns*25}%   Осушение • {Mathf.CeilToInt(drain)} с\nB6   Прижимы • {bolts}/2\nРешётка • {(grate?"открыта":"закрыта")}\n\nЛестницы   U2 ↔ G2     G5 ↔ B5":
                        "ЖУРНАЛ   /   ПРИЛИВ\n\n"+
                        "B2   Питание   "+(power?"включено":"нужен предохранитель")+"\n"+
                        "G3   Радио   "+(coil?"катушка установлена":"нужна катушка")+"\n"+
                        "U6   Частота   "+(read?frequency.ToString():"осмотрите табличку")+"\n"+
                        "G6   Причал   "+(called?"лодка вызвана":"нет сигнала")+"\n\n"+
                        "Лестницы   U2 ↔ G2     G5 ↔ B5",29);
                    Panel(Main,waterGoal?"Цель • лодка":"Цель • водосброс",26,true);
                    Panel(Back,"Закрыть",26,true);
                }
            }
            else if(caught>0)
            {
                GUI.color=new Color(0,0,0,caught<.5f ? 1 : (P.motion && P.flashes ? .15f : .78f));
                GUI.DrawTexture(new Rect(-1280,-720,3840,2160),Texture2D.whiteTexture);
                GUI.color=Color.white;
                if(caught>.5f) Panel(new Rect(330,535,620,92),"Вас поймали",38);
            }
            else if(hidden)
            {
                Panel(new Rect(0,0,1280,210),"В шкафу   •   "+danger,32);
                Panel(new Rect(0,510,1280,210),noticeTime>0?notice:"");
                ActionKey(Control(Keys[6].box),6,T("Выйти","Exit"),true);
                ActionKey(Control(Keys[0].box),0,"",false);
            }
            else
            {
                for(int i=0;i<markers.Length;i++)
                {
                    if(!markers[i]) continue;
                    var target=markers[i].transform.position;
                    var dir=target-view.transform.position;
                    if(dir.sqrMagnitude>64 || !Physics.Raycast(view.transform.position,dir,out var hit,8,
                        LayerMask.GetMask("World")) || hit.transform!=markers[i].transform) continue;
                    var p=Point(view.WorldToScreenPoint(target+Vector3.up*.71f));
                    if(p.y>100 && p.y<550) Panel(new Rect(p.x-123,p.y-22,246,44),markerTitles[i],21,true);
                }
                var vitals=Control(new Rect(12,12,315,80));
                Plaque(vitals,1,P.alpha*.1f);
                Letter(new Rect(vitals.x,vitals.y+5,vitals.width,35),$"Свет {charge:0}%   •   Батареи {batteries}",20,MenuVisuals.Paper);
                Meter(new Rect(vitals.x+34,vitals.y+42,247,5),charge/100,charge<20?Color.red:MenuVisuals.Gold);
                Meter(new Rect(vitals.x+34,vitals.y+55,247,5),stamina/MaxRun,new Color(.42f,.77f,.73f));
                Panel(Control(new Rect(345,12,519,80)),Location()+"   •   Попытки "+(Ghost?"∞":lives.ToString())+"\n"+
                    (waterGoal?(drain>0?$"Осушение • {Mathf.CeilToInt(drain)} с":"Водосброс • B4 и B6"):
                    called?(boat>0?$"Лодка через {boat:0} с":"Уйти • G6"):"Вызовите лодку"),23);
                for(int k=0;k<Keys.Length;k++)
                {
                    var key=Keys[k];
                    if(k<9)
                    {
                        bool active=Down(key.key) || k==5 && crouched || k==8 && lit || k==6 && focus;
                        ActionKey(Control(key.box),k,k<3?"":key.title,active);
                        continue;
                    }
                    bool slot=key.key.Length==1 && char.IsDigit(key.key[0]);
                    string title=key.title;
                    bool highlight=Down(key.key);
                    if(slot)
                    {
                        int i=key.key[0]-'1';
                        highlight=i==selected;
                        if(slots[i]) title+="\n"+Item(slots[i].kind);
                    }
                    Panel(Control(key.box),title,(slot?19:23)+(P.large?2:0),highlight);
                    if(slot && icons && slots[key.key[0]-'1'])
                    {
                        var item=slots[key.key[0]-'1'];
                        int icon=item.kind switch { "fuse"=>0,"coil"=>1,"handle"=>2,"wrench"=>3,_=>5 };
                        Rect rect=Control(key.box);
                        GUI.DrawTextureWithTexCoords(new Rect(rect.x+7,rect.y+3,49,49),icons,new Rect(icon*.125f,1052f/2048,.125f,.0625f));
                    }
                }
                if(stats.Has(1)) ActionKey(Control(Belt),9,Texts.Product(1),Down("Alarm"));
                if(stats.Has(2)) ActionKey(Control(MapButton),10,Texts.Product(2),Down("Map"));
                if(stats.Has(3)) ActionKey(Control(HintButton),11,Texts.Product(3),Down("Guide"));
                bool dragging=fingers.ContainsValue("move");
                Vector2 pad=dragging?origin:Control(new Rect(110,435,205,205)).center;
                Vector2 thumb=dragging?origin+stick:pad;
                var tint=new Color(1,1,1,(dragging?.1f:.052f)*P.alpha);
                Glyph(new Rect(pad.x-116,pad.y-116,232,232),12,tint);
                Glyph(new Rect(thumb.x-42,thumb.y-42,84,84),13,tint);
                EasyCues();
                Glyph(new Rect(622,342,36,36),14,focus?Color.white:MenuVisuals.Gold);
                if(focus)
                {
                    Panel(new Rect(342,406,596,72),"E   "+Prompt(),24);
                    float duration=focus.kind=="radio"?1.3f*Install:focus.kind=="lock"?(bolts<2?1.5f:2):
                        focus.kind=="panel" || focus.kind=="pump" && !handle?Install:1;
                    if(progress>0) Meter(new Rect(360,477,560,7),progress/duration,MenuVisuals.Gold);
                }
                if(noticeTime>0) Panel(new Rect(275,114,730,76),notice,25,true);
            }
            if(!paused && !won && !lost && caught<=0)
            {
                string alert=danger;
                if(subtitle!="" && P.subtitles && elapsed<captionUntil) Panel(new Rect(345,270,590,54),subtitle,22);
                if(warning>=0) alert+="   "+(Boost?$"Острый слух • {Mathf.CeilToInt(7-elapsed+warning)} с":$"Удары • {beat}/3");
                if(!hunting) alert=Ghost?"Призрак • без охотников":leftStart?$"До охоты • {Mathf.CeilToInt(normal.grace-elapsed)} с":"В спальне безопасно до первого выхода";
                if(glassAlert!="") alert+="  "+glassAlert;
                if(alert.Length>0 && (P.subtitles || warning>=0 || danger!="" || glassAlert!="")) Panel(new Rect(345,201,590,60),alert,24,warning>=0);
            }
            GUI.matrix=old;
        }
    }
}
