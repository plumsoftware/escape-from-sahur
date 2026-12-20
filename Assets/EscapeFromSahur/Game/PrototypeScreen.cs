using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static EscapeFromSahur.PlayerProfile;
using static EscapeFromSahur.Texts;

namespace EscapeFromSahur
{
    public sealed class PrototypeScreen : MonoBehaviour
    {
        public ManorData data;
        public Mesh[] props;
        public Material finish;
        public UnityEngine.AI.NavMeshData navigation;
        public string nextScene,caption;
        public bool showMap;
        internal static string modeId="normal";
        internal static RunSnapshot resume;
        internal static bool prepare,noUpgrades;
        internal static int supplies;
        RunSnapshot saved;
        enum Page { Home,Setup,Store,Notes,Badges,Daily,Profile,Settings,Plan }
        Page page;
        int offset,buy=-1;
        bool confirm,loading;
        bool editing;
        string draft;
        TouchScreenKeyboard keyboard;
        string status="";
        float cooldown;
        readonly List<(Rect box,Action click)> actions=new();
        GUIStyle style;
        int Selected=>Array.IndexOf(Modes,modeId);
        bool Restricted=>modeId=="ghost" || modeId=="nightmare";

        void Start()
        {
            P.Apply();
            if(showMap)
            {
                enabled=false;
                gameObject.AddComponent<ManorRun>().Begin(data);
                return;
            }
            P.Calendar();
            saved=RunStore.Read();
            if(saved!=null && P.settled.Contains(saved.runId)) saved=null;
            page=!P.configured?Page.Settings:prepare?Page.Setup:Page.Home;
            prepare=false;
            supplies=0;
            status=RunStore.message;
        }
        void Go(Page target)
        {
            if(editing) EndName();
            page=target;
            offset=0;
            buy=-1;
            confirm=false;
            status="";
            actions.Clear();
        }
        void EditName()
        {
            if(editing) { EndName(); return; }
            draft=P.nickname;
            editing=true;
            if(TouchScreenKeyboard.isSupported)
                keyboard=TouchScreenKeyboard.Open(draft,TouchScreenKeyboardType.Default,false,false,false,false,"",16);
            else if(Keyboard.current!=null) Keyboard.current.onTextInput+=TypeName;
        }
        void TypeName(char c)
        {
            if(c=='\b' && draft.Length>0) draft=draft.Substring(0,draft.Length-1);
            else if(!char.IsControl(c) && draft.Length<16) draft+=c;
        }
        void EndName()
        {
            if(Keyboard.current!=null) Keyboard.current.onTextInput-=TypeName;
            if(keyboard!=null) keyboard.active=false;
            keyboard=null;
            editing=false;
            if(!string.IsNullOrWhiteSpace(draft)) { P.nickname=draft.Trim(); P.Save(); }
        }
        void OnDisable() { if(editing) EndName(); }
        void Back()
        {
            if(page==Page.Settings) { P.configured=true; P.Apply(); P.Save(); }
            Go(page==Page.Plan?Page.Setup:Page.Home);
        }
        void Launch(bool continuing)
        {
            if(loading) return;
            if(!continuing && saved!=null && !confirm) { confirm=true; return; }
            resume=continuing?saved:null;
            if(continuing) modeId=saved.mode;
            if(Restricted || continuing) supplies=0;
            loading=true;
            ScreenTransition.Open(gameObject,nextScene,true,continuing,()=>{
                loading=false;
                resume=null;
                status=T("Ошибка загрузки. Повторите запуск.","Load failed. Try again.");
            });
        }
        void Update()
        {
            if(editing)
            {
                if(keyboard!=null)
                {
                    if(keyboard.status==TouchScreenKeyboard.Status.Canceled) draft=P.nickname;
                    else draft=keyboard.text;
                    if(keyboard.status!=TouchScreenKeyboard.Status.Visible) EndName();
                }
                else if(Keyboard.current?.enterKey.wasPressedThisFrame==true) EndName();
            }
            if(loading || DisplayPolicy.Portrait || Time.unscaledTime<cooldown) return;
            if(Keyboard.current?.escapeKey.wasPressedThisFrame==true) { Back(); return; }
            var touch=Touchscreen.current?.primaryTouch;
            var mouse=Mouse.current;
            Vector2 point;
            if(touch!=null && touch.press.wasPressedThisFrame) point=touch.position.ReadValue();
            else if(mouse!=null && mouse.leftButton.wasPressedThisFrame) point=mouse.position.ReadValue();
            else return;
            var area=Screen.safeArea;
            point=new Vector2(640,360)+Vector2.Scale(point-area.center,new Vector2(1,-1))/Mathf.Min(area.width/1280,area.height/720);
            for(int i=actions.Count-1;i>=0;i--)
                if(actions[i].box.Contains(point))
                {
                    cooldown=Time.unscaledTime+.21f;
                    SoundStage.Play("UI.press");
                    actions[i].click();
                    return;
                }
        }
        static void Fill(Rect r,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Box(float x,float y,float w,float h,string title,Action click=null,bool active=false,int size=24)
        {
            var r=new Rect(x,y,w,h);
            if(click!=null) actions.Add((r,click));
            Fill(r,active?(Color)new Color32(141,35,40,255):click!=null?new Color(.19f,.18f,.2f):(Color)new Color32(16,17,20,244));
            if(active) Fill(new Rect(x,y,5,h),new Color(1,.74f,.35f));
            style.fontSize=size;
            style.normal.textColor=active?Color.white:y==12 && x==400?(Color)new Color32(184,149,255,255):(Color)new Color32(229,223,211,255);
            GUI.Label(r,title,style);
        }
        void OnGUI()
        {
            if(DisplayPolicy.Portrait || Event.current.type!=EventType.Repaint) return;
            var area=Screen.safeArea;
            float scale=Mathf.Min(area.width/1280,area.height/720);
            var prior=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(area.center.x-640*scale,Screen.height-area.center.y-360*scale,0),
                Quaternion.identity,Vector3.one*scale);
            style??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true};
            style.normal.textColor=new Color32(229,223,211,255);
            actions.Clear();
            if(!loading)
            {
                Box(18,12,370,78,"◆●▲■★✦"[P.icon]+"   "+P.nickname+"   •   LV "+P.Level,()=>Go(Page.Profile),false,21);
                Box(400,12,462,78,T("Осколки","Shards")+"   "+P.shards);
                Box(874,12,388,78,page==Page.Home?T("Настройки","Settings"):page==Page.Settings?T("Готово","Done"):T("Назад","Back"),
                    ()=>{ if(page==Page.Home) Go(Page.Settings); else Back(); });
                switch(page)
                {
                    case Page.Home: Home(); break;
                    case Page.Setup: Setup(); break;
                    case Page.Settings: Settings(); break;
                    default: Library(); break;
                }
                Box(18,659,1244,52,error?T("Ошибка записи","Save failed"):status!=""?LocalText.Render(status):
                    "v"+Application.version+"    /    "+T("Локальный профиль","Local profile"),null,false,20);
            }
            GUI.matrix=prior;
        }
        void Home()
        {
            Box(18,106,354,81,saved==null?T("Нет партии","No saved game"):T("Продолжить","Continue"),
                saved==null?(Action)null:()=>Launch(true),saved!=null);
            Box(18,197,354,81,T("Играть","Play"),()=>Go(Page.Setup),true);
            Box(18,288,354,81,T("Снаряжение","Equipment"),()=>Go(Page.Store));
            Box(18,379,354,81,T("Коллекция","Collection")+$"   {P.notes.Count}/6",()=>Go(Page.Notes));
            Box(18,470,354,81,T("Достижения","Achievements")+$"   {P.awards.Count}/22",()=>Go(Page.Badges));
            Box(18,561,354,81,T("Задания","Missions"),()=>Go(Page.Daily));
            Box(388,106,874,94,T("ПОБЕГ ОТ САХУРА","ESCAPE FROM SAHUR"),null,false,40);
            Fill(new Rect(388,200,874,335),new Color(.055f,.12f,.17f));
            Fill(new Rect(1060,219,80,80),new Color(.82f,.81f,.63f));
            float time=P.eco?0:Time.unscaledTime;
            for(int i=0;i<9;i++)
            {
                float height=i==4?268:i%4==0?218:178;
                float x=504+i*72;
                Fill(new Rect(x,535-height,74,height),new Color(.025f,.047f,.067f));
                for(int j=0;j<3;j++)
                {
                    var r=new Rect(x+19,483-j*53,32,36);
                    Fill(r,(i+j*2)%4==0?new Color(.87f,.59f,.27f):new Color(.09f,.17f,.19f));
                    if(i==4 && j==2 && time%18>15) Fill(new Rect(r.x+(time%18-15)*8,r.y+8,8,28),Color.black);
                }
            }
            if(!P.eco) for(int i=0;i<110;i++)
                Fill(new Rect(390+(i*137)%864,201+(i*83+time*360)%316,1,16),new Color(.72f,.89f,1,.22f));
            Box(388,550,874,92,P.lastGift>=Today || Today<P.day?T("Подарок получен","Gift claimed"):
                T("● Подарок дня","● Daily gift")+"   +"+Gifts[P.gift],()=>P.Claim(),P.lastGift<Today && Today>=P.day);
        }
        void Setup()
        {
            for(int i=0;i<5;i++)
            {
                int n=i;
                Box(18+i*250,104,242,80,ModeName(i),()=>{ modeId=Modes[n]; confirm=false; if(Restricted) supplies=0; },Selected==i);
            }
            var m=Array.Find(data.catalog.modes,x=>x.id==modeId);
            string info=m.id=="ghost"?T("Без охотников • без рекордов","No hunters • no records"):
                T("Звонарь","Bell")+$" {m.grace} s   /   "+T("Слух","Hearing")+$" ×{m.hearing}   /   "+T("Попытки","Lives")+$" {m.lives}   /   ×{m.reward}";
            if(m.glass) info+=T("   •   Стекольщик ","   •   Glass ")+(modeId=="hard"?T("деталь или 120 с","part or 120 s"):"8 s");
            Box(18,194,1244,72,info,null,false,21);
            if(modeId!="ghost")
            {
                var bronze=new Color(.78f,.51f,.25f);
                Fill(new Rect(47,207,32,31),bronze);
                Fill(new Rect(40,238,46,9),bronze);
                Fill(new Rect(50,219,26,6),Color.black);
            }
            if(m.glass)
            {
                Fill(new Rect(1190,207,34,41),new Color(.44f,.72f,.81f));
                Fill(new Rect(1196,218,22,6),Color.black);
                Fill(new Rect(1204,223,6,27),new Color(.17f,.34f,.52f));
            }
            float best=0;
            if(data.art && modeId!="ghost")
            {
                GUI.DrawTextureWithTexCoords(new Rect(27,195,70,70),data.art,new Rect(0,0,.5f,.25f));
                if(m.glass) GUI.DrawTextureWithTexCoords(new Rect(1180,195,70,70),data.art,new Rect(.5f,0,.5f,.25f));
            }
            for(int j=Selected*4;j<Selected*4+4;j++) if(P.best[j]>0 && (best==0 || P.best[j]<best)) best=P.best[j];
            Box(18,276,620,72,T("Прилив • выходы","Tide • exits")+$" {(P.exits==3?2:P.exits==0?0:1)}/2   •   "+T("План","Plan")+
                "\n"+T("Записки ","Notes ")+P.notes.Count+"/6   •   "+T("Рекорд ","Best ")+(best>0?best.ToString("F1")+" s":"—"),()=>Go(Page.Plan),false,21);
            Box(650,276,612,72,T("Школа / Музей • скоро","School / Museum • coming soon"));
            if(data.art) GUI.DrawTextureWithTexCoords(new Rect(20,278,122,68),data.art,new Rect(0,.25f,960f/1024,540f/2048));
            Box(18,358,1244,62,Restricted?T("Припасы отключены","Supplies disabled"):T("Выберите до двух разных припасов","Choose up to two different supplies"));
            for(int i=0;i<5;i++)
            {
                int bit=1<<i;
                Box(18+i*250,430,242,85,Product(i)+"  ×"+P.stock[i],Restricted || P.stock[i]==0?(Action)null:()=>{
                    if((supplies&bit)!=0) supplies^=bit;
                    else if((supplies&(supplies-1))==0) supplies|=bit;
                },(supplies&bit)!=0,21);
            }
            Box(18,535,470,104,noUpgrades?T("Без улучшений","No upgrades"):T("С улучшениями","Upgrades enabled"),()=>noUpgrades=!noUpgrades,noUpgrades);
            Box(500,535,762,104,confirm?T("Заменить сохранение? Нажмите ещё раз","Replace save? Press again"):T("Начать","Start"),()=>Launch(false),true);
        }

        void Settings()
        {
            string On(bool v)=>v?T("Вкл","On"):T("Выкл","Off");
            void Option(int i,string title,Action change)=>Box(18+i%3*417,108+i/3*108,410,96,title,()=>{change();P.Apply();P.Save();});
            Option(0,"Русский / English",()=>P.english=!P.english);
            Option(1,T("Громкость ","Volume ")+P.volume,()=>P.volume=(P.volume+1)%11);
            Option(2,T("Субтитры ","Subtitles ")+On(P.subtitles),()=>P.subtitles=!P.subtitles);
            Option(3,T("Вспышки ","Flashes ")+On(P.flashes),()=>P.flashes=!P.flashes);
            Option(4,T("Чувствительность ","Sensitivity ")+P.sensitivity,()=>P.sensitivity=P.sensitivity%10+1);
            Option(5,T("Инверсия Y ","Invert Y ")+On(P.invert),()=>P.invert=!P.invert);
            Option(6,T("Левша ","Left handed ")+On(P.left),()=>P.left=!P.left);
            Option(7,T("Крупные кнопки ","Large buttons ")+On(P.large),()=>P.large=!P.large);
            Option(8,T("Видимость кнопок ","Opacity ")+P.alpha,()=>P.alpha=P.alpha>=10?4:P.alpha+1);
            Option(9,T("Яркость ","Brightness ")+P.brightness,()=>P.brightness=P.brightness%10+1);
            Option(10,P.eco?"30 FPS":"60 FPS",()=>P.eco=!P.eco);
            Option(11,T("Движение камеры ","Camera motion ")+On(P.motion),()=>P.motion=!P.motion);
            Option(12,T("Сброс управления","Reset controls"),()=>{ P.alpha=8; P.left=P.large=P.invert=false; P.sensitivity=5; });
            Box(435,540,262,96,T("Музыка ","Music ")+P.music,()=>{P.music=(P.music+1)%11;P.Save();});
            Box(711,540,262,96,T("Эффекты ","Effects ")+P.effects,()=>{P.effects=(P.effects+1)%11;P.Save();});
            Box(987,540,262,96,T("Угрозы ","Threats ")+P.threat,()=>{P.threat=(P.threat+1)%11;P.Save();});
        }

        void Library()
        {
            if(page==Page.Profile)
            {
                Box(18,108,611,90,editing?draft+"   ✓":T("Имя • ","Name • ")+P.nickname,EditName,editing);
                Box(640,108,622,90,T("Значок ","Badge ")+(P.icon+1),()=>{P.icon=(P.icon+1)%6;P.Save();});
                Box(18,210,1244,76,$"XP {P.xp}   •   "+T("Игры ","Games ")+P.games+T("   Победы ","   Wins ")+P.wins);
                Box(18,296,1244,55,T("Время в секундах • А / Б без помощи   |   А / Б с помощью","Seconds • A / B unassisted   |   A / B assisted"));
                for(int i=1;i<5;i++)
                {
                    string Best(int j)=>P.best[i*4+j]>0?P.best[i*4+j].ToString("F1"):"—";
                    Box(18,360+(i-1)*70,1244,64,$"{ModeName(i)}    {Best(0)} / {Best(1)}     |     {Best(2)} / {Best(3)}");
                }
                return;
            }
            if(page==Page.Plan)
            {
                for(int i=0;i<3;i++)
                {
                    int n=i;
                    Box(18+417*i,110,407,86,T("Подвал|Первый этаж|Второй этаж","Basement|Ground floor|Upper floor").Split('|')[i],()=>offset=n,offset==i);
                }
                foreach(var room in data.catalog.rooms)
                    if(room.id[0]=="BGU"[offset]) Box(28+(room.center[0]-4)*51,220+(9-room.center[2])*34,396,194,room.id+"  "+LocalText.Render(room.name));
                return;
            }
            if(page==Page.Daily)
            {
                P.Calendar();
                for(int i=0;i<3;i++) Box(18,126+126*i,1244,112,TaskName(P.tasks[i])+$"   {P.progress[i]}/{Goals[P.tasks[i]]}    +{50*(i+1)}");
                Box(18,520,1244,100,T("Все три задания +100 • автоматическая выдача • UTC","All three +100 • automatic payout • UTC"));
                return;
            }
            int count=page==Page.Store?12:page==Page.Notes?6:data.catalog.achievements.Length;
            for(int i=offset;i<Math.Min(count,offset+5);i++)
            {
                int n=i,y=105+(i-offset)*91;
                if(page==Page.Store)
                {
                    int price=P.Price(i);
                    string owned=i<5?"×"+P.stock[i]:i<10?P.levels[i-5]+"/3":P.skin==i-9?"✓":"";
                    string tag=price>0?price.ToString():i<10?"MAX":T("Выбрать","Equip");
                    Box(18,y,1244,83,Product(i)+"   "+owned+"    •    "+(buy==i?T("Подтвердить ","Confirm "):"")+tag,()=>{
                        if(P.Price(n)>P.shards) {status=T("Мало осколков","Not enough shards");return;}
                        if(buy!=n) {buy=n;return;}
                        if(P.Buy(n)) status=T("Готово","Done");
                        buy=-1;
                    },buy==i);
                }
                if(page==Page.Notes) Box(18,y,1244,83,NoteIds[i]+"    "+(P.notes.Contains(NoteIds[i])?Note(NoteIds[i]):"???"));
                if(page==Page.Badges)
                {
                    var row=data.catalog.achievements[i];
                    Box(18,y,1244,83,(P.awards.Contains(row.key)?"✓  ":"")+Achievement(row)+"    +"+row.fields[3],null,false,22);
                }
            }
            Box(18,566,390,77,"<",()=>{offset=Math.Max(0,offset-5);buy=-1;});
            Box(420,566,440,77,$"{offset/5+1} / {(count+4)/5}");
            Box(872,566,390,77,">",()=>{if(offset+5<count) offset+=5;buy=-1;});
        }
    }
}
