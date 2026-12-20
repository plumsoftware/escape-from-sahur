using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NightHunt
{
    public sealed partial class ManorRun
    {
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
                        string action=p.x<640?"move":"look";
                        foreach(var key in Keys) if(key.box.Contains(p)) { action=key.key; break; }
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
            if(paused || won || lost)
            {
                if(Back.Contains(p)) { Checkpoint(); started=false; SceneManager.LoadScene("Frontend"); }
                else if(Main.Contains(p))
                {
                    if(won || lost) { started=false; SceneManager.LoadScene("Manor"); }
                    else { paused=false; CursorMode(); }
                }
                return;
            }
            if(journal && Main.Contains(p)) { waterGoal=!waterGoal; Checkpoint(); return; }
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
                    { focus.Emit(9); Say("Помехи • проверьте частоту"); return; }
                    focus.Emit(18);
                    called=true;
                    boat=18;
                    Checkpoint();
                    tuning=false;
                    Say("Сигнал принят • идите в G6");
                    CursorMode();
                }
            }
            if(Back.Contains(p)) { tuning=journal=false; CursorMode(); }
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
                        Panel(new Rect(mark.x-18,mark.y-18,36,36),"×",25,true);
                    }
                    break;
                }
                last=p;
            }
        }
        void Panel(Rect rect,string text,int size=23,bool accent=false)
        {
            GUI.color=accent?new Color(.14f,.45f,.48f,.94f):new Color(.034f,.07f,.1f,.86f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=Color.white;
            style.fontSize=size;
            GUI.Label(rect,text,style);
        }
        void OnGUI()
        {
            if(!player || DisplayPolicy.Portrait || Event.current.type!=EventType.Repaint) return;
            style ??= new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter,wordWrap=true };
            style.normal.textColor=Color.white;
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(Area.center.x-640*Scale,Screen.height-Area.center.y-360*Scale,0),
                Quaternion.identity,Vector3.one*Scale);
            if(Menu)
            {
                Panel(new Rect(0,0,1280,720),"");
                if(paused || won || lost)
                {
                    Panel(new Rect(280,126,720,122),lost?"Попытки закончились":won?(waterWin?"Побег через водосброс":"Побег на лодке"):"Пауза",46);
                    Panel(new Rect(280,260,720,184),won || lost?$"Время • {elapsed:F1} с     Поимки • {normal.lives-lives}":
                        "WASD — шаг     Shift — бег     C — присесть\nE — действие     G — сброс / бросок\nF — фонарь     B — батарейка     H — подсказка",26);
                    Panel(Main,won || lost?"Ещё раз":"Продолжить",30,true);
                    Panel(Back,"В меню");
                }
                else if(tuning)
                {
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
                    Panel(new Rect(190,60,900,430),waterGoal?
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
                Panel(new Rect(0,0,1280,720),caught>.5f?"Вас поймали":"",48);
            }
            else if(hidden)
            {
                Panel(new Rect(0,0,1280,210),"В шкафу   •   "+danger,32);
                Panel(new Rect(0,510,1280,210),noticeTime>0?notice:"");
                Panel(new Rect(1060,432,205,126),"E   Выйти",26,true);
                Panel(new Rect(1160,12,105,90),"II");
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
                Panel(new Rect(12,12,315,80),$"Свет {charge:0}%   •   Батареи {batteries}\nБег {stamina:F1} с");
                Panel(new Rect(345,12,519,80),Location()+"   •   Попытки "+(Ghost?"∞":lives.ToString())+"\n"+
                    (waterGoal?(drain>0?$"Осушение • {Mathf.CeilToInt(drain)} с":"Водосброс • B4 и B6"):
                    called?(boat>0?$"Лодка через {boat:0} с":"Уйти • G6"):"Вызовите лодку"),23);
                foreach(var key in Keys)
                {
                    bool slot=key.key.Length==1 && char.IsDigit(key.key[0]);
                    string title=key.title;
                    bool highlight=Down(key.key);
                    if(slot)
                    {
                        int i=key.key[0]-'1';
                        highlight=i==selected;
                        if(slots[i]) title+="\n"+Item(slots[i].kind);
                    }
                    Panel(key.box,title,slot?19:23,highlight);
                }
                if(fingers.ContainsValue("move"))
                {
                    Panel(new Rect(origin.x-85,origin.y-85,170,170),"");
                    Panel(new Rect(origin.x+stick.x-38,origin.y+stick.y-38,76,76),"",20,true);
                }
                EasyCues();
                Panel(new Rect(635,355,10,10),"",10,true);
                if(focus)
                {
                    Panel(new Rect(342,406,596,72),"E   "+Prompt(),24);
                    float duration=focus.kind=="radio"?1.3f:focus.kind=="lock"?(bolts<2?1.5f:2):1;
                    if(progress>0) Panel(new Rect(342,478,596*Mathf.Clamp01(progress/duration),9),"",10,true);
                }
                if(noticeTime>0) Panel(new Rect(275,114,730,76),notice,25,true);
            }
            if(!paused && !won && !lost && caught<=0)
            {
                string alert=danger;
                if(warning>=0) alert+="   "+(Boost?$"Острый слух • {Mathf.CeilToInt(7-elapsed+warning)} с":$"Удары • {beat}/3");
                if(!hunting) alert=Ghost?"Призрак • без охотников":leftStart?$"До охоты • {Mathf.CeilToInt(normal.grace-elapsed)} с":"В спальне безопасно до первого выхода";
                if(glassAlert!="") alert+="  "+glassAlert;
                if(alert.Length>0) Panel(new Rect(345,201,590,60),alert,24,warning>=0);
            }
            GUI.matrix=old;
        }
    }
}
