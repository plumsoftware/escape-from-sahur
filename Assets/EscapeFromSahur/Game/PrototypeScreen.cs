using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static EscapeFromSahur.PlayerProfile;
using static EscapeFromSahur.Texts;
using static EscapeFromSahur.MenuVisuals;

namespace EscapeFromSahur
{
    public sealed partial class PrototypeScreen : MonoBehaviour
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
        enum Page { Home,Hub,Setup,Loadout,Store,Notes,Badges,Daily,Profile,Settings,Plan }
        Page page;
        readonly Stack<Page> history=new();
        RunSnapshot saved;
        Canvas menu;
        RectTransform safe,screen,dialog,viewport;
        CanvasGroup fade;
        Text wallet,statusText;
        int tab,floor,listPage,rowCount;
        Text pageCounter;
        Button previousPage,nextPage;
        bool loading;
        Rect lastSafe;
        float statusUntil;
        int Selected=>Mathf.Max(0,Array.IndexOf(Modes,modeId));
        bool Restricted=>modeId=="ghost" || modeId=="nightmare";
        float Width=>safe.rect.width;
        float Height=>safe.rect.height;
        float ContentWidth=>viewport.rect.width;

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
            page=prepare?Page.Setup:Page.Home;
            prepare=false; supplies=0;
            menu=MenuVisuals.CreateCanvas("Frontend • Manor",20);
            menu.transform.SetParent(transform,false);
            var curtain=Background(menu.transform);
            gameObject.AddComponent<ManorPortrait>().Open(curtain);
            var atmosphere=Node(menu.transform,"Rain and drifting river fog");Stretch(atmosphere);
            atmosphere.gameObject.AddComponent<MenuAtmosphere>();
            safe=Node(menu.transform,"Safe area");
            ApplySafe();
            Canvas.ForceUpdateCanvases();
            Render();

        }
        void ApplySafe()
        {
            lastSafe=Screen.safeArea;
            safe.anchorMin=new Vector2(lastSafe.xMin/Screen.width,lastSafe.yMin/Screen.height);
            safe.anchorMax=new Vector2(lastSafe.xMax/Screen.width,lastSafe.yMax/Screen.height);
            safe.offsetMin=safe.offsetMax=Vector2.zero;
        }
        void Update()
        {
            if(!menu) return;
            if(Screen.safeArea!=lastSafe) { ApplySafe(); Canvas.ForceUpdateCanvases(); Render(); }
            if(fade) fade.alpha=Mathf.MoveTowards(fade.alpha,1,Time.unscaledDeltaTime*5);
            if(wallet) wallet.text=P.shards.ToString("N0");
            if(statusText && Time.unscaledTime>statusUntil) statusText.text="";
            if(!loading && Keyboard.current?.escapeKey.wasPressedThisFrame==true) Back();
            if(DisplayPolicy.Portrait) menu.enabled=false; else menu.enabled=true;
        }
        void OnDestroy() { if(menu) Destroy(menu.gameObject); }
        void Go(Page target)
        {
            history.Push(page); page=target; tab=0; listPage=0; Render();
        }
        void Back()
        {
            if(dialog) { CloseDialog(); return; }
            if(page==Page.Settings) { P.configured=true; P.Apply(); P.Save(); }
            page=history.Count>0?history.Pop():Page.Home;
            listPage=0; Render();
        }
        void Toast(string message)
        {
            if(statusText) statusText.text=message;
            statusUntil=Time.unscaledTime+4;
        }
        void Render()
        {
            pageCounter=null;rowCount=0;
            if(screen) {screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
            screen=Node(safe,"Screen "+page); Stretch(screen,42,24,42,22);
            fade=screen.gameObject.AddComponent<CanvasGroup>(); fade.alpha=.2f;
            float w=Width-84,h=Height-46;
            if(page==Page.Home) { Home(w,h); return; }
            var shade=Node(screen,"Scrim");Stretch(shade,-180,-160,-180,-160);
            Paint(shade,new Color(.01f,.025f,.035f,.77f));
            Icon(screen,13,0,0,66);
            Button(screen,P.nickname+"   /   "+T("Ур. ","Lv. ")+P.Level,()=>Go(Page.Profile),64,0,258,64);
            Icon(screen,7,w-424,6,46);
            wallet=Text(At(screen,"Wallet",w-371,0,150,64),P.shards.ToString("N0"),25,Paper,true,TextAnchor.MiddleRight);
            Button(screen,T("Назад","Back"),Back,w-202,0,202,64,false,5);
            statusText=Text(At(screen,"Status",0,h-34,w-180,30),"",18,Muted);
            Label(screen,"PLUM SOFTWARE  /  "+Application.version,w-280,h-32,280,28,15,Muted);
            string title=page switch {
                Page.Hub=>T("ДОСЬЕ ПАНСИОНАТА","SANATORIUM DOSSIER"),
                Page.Setup=>T("01    /    ВЫБОР СЛОЖНОСТИ","01    /    DIFFICULTY"),Page.Loadout=>T("02    /    ПРИПАСЫ","02    /    LOADOUT"),
                Page.Store=>T("СНАРЯЖЕНИЕ","EQUIPMENT"),Page.Notes=>T("АРХИВ ПАНСИОНАТА","SANATORIUM ARCHIVE"),
                Page.Badges=>T("ДОСТИЖЕНИЯ","ACHIEVEMENTS"),Page.Daily=>T("ЗАДАНИЯ НОЧИ","NIGHT MISSIONS"),
                Page.Profile=>T("ДОСЬЕ ИГРОКА","PLAYER DOSSIER"),Page.Settings=>T("НАСТРОЙКИ","SETTINGS"),
                _=>T("ПЛАН ПАНСИОНАТА","SANATORIUM MAP")};
            Label(screen,title,6,92,w-12,66,42,Paper,true);
            var sheet=At(screen,"Content panel",0,169,w,h-216);
            Paint(sheet,new Color(.04f,.075f,.09f,.95f));
            var line=At(sheet,"Brass rule",0,0,w,2);Paint(line,Gold);
            viewport=Node(sheet,"Content"); Stretch(viewport,26,22,26,22);
            Canvas.ForceUpdateCanvases();
            switch(page)
            {
                case Page.Hub: HubPage();break;
                case Page.Setup: SetupPage();break;
                case Page.Loadout: LoadoutPage();break;
                case Page.Settings: SettingsPage();break;
                case Page.Store: StorePage();break;
                case Page.Notes: NotesPage();break;
                case Page.Badges: BadgesPage();break;
                case Page.Daily: DailyPage();break;
                case Page.Profile: ProfilePage();break;
                case Page.Plan: PlanPage();break;
            }
            if(pageCounter)
            {
                int pages=Mathf.Max(1,Mathf.CeilToInt(rowCount/2f));
                pageCounter.text=(listPage+1)+" / "+pages;
                previousPage.interactable=listPage>0;
                nextPage.interactable=listPage+1<pages;
            }
        }
        void Home(float w,float h)
        {
            float left=Mathf.Min(490,w*.43f);
            float top=(h-590)*.5f;
            if(!P.english)
            {
                var logo=At(screen,"Game title artwork",0,top,left,320).gameObject.AddComponent<RawImage>();
                logo.texture=Resources.Load<Texture2D>("MenuArt/Logo");
                logo.raycastTarget=false;
                float ratio=(float)logo.texture.width/logo.texture.height;
                float width=Mathf.Min(left,320*ratio);
                logo.rectTransform.sizeDelta=new Vector2(width,width/ratio);
                logo.rectTransform.anchoredPosition=new Vector2((left-width)/2,-top-(320-width/ratio)/2);
            }
            else Label(screen,"ESCAPE\nFROM SAHUR",0,top,left,295,76,Paper,true);
            Button(screen,T("ИГРАТЬ","PLAY"),PlayEntry,0,top+350,left,100,true,4);
            Button(screen,T("ДОСЬЕ","DOSSIER"),()=>Go(Page.Hub),0,top+468,left,94,false,9);
            Button(screen,"",()=>Go(Page.Settings),w-90,0,90,84,false,6);
        }
        void PlayEntry()
        {
            if(saved==null) { Go(Page.Setup); return; }
            Modal(T("ПРОДОЛЖИТЬ НОЧЬ?","CONTINUE THE NIGHT?"),
                T("В пансионате осталась незавершённая партия.","You have an unfinished run at the sanatorium."),
                T("Продолжить","Continue"),()=>Launch(true));
            var card=dialog.GetChild(0);
            Button(card,T("Новая игра","New game"),()=>{CloseDialog();Go(Page.Setup);},62,300,614,62);
        }
        void HubPage()
        {
            float w=ContentWidth;
            var tiles=new[]{T("Снаряжение","Equipment"),T("Коллекция","Collection"),T("Достижения","Achievements"),
                T("Задания","Missions"),T("Профиль","Profile"),T("Подарок дня","Daily gift")};
            var pages=new[]{Page.Store,Page.Notes,Page.Badges,Page.Daily,Page.Profile};
            float cell=(w-20)/2;
            for(int i=0;i<6;i++)
            {
                int n=i;float x=i%2*(cell+20),y=i/2*144;
                var card=At(viewport,"Dossier "+i,x,y,cell,130);
                Paint(card,new Color(.08f,.13f,.145f,.96f));
                Icon(card,i<4?8+i:i==4?13:12,18,16,96);
                Button(card,tiles[i],()=>{if(n==5)Gift();else Go(pages[n]);},125,26,cell-149,78);
                if(i==5 && P.lastGift<Today)Label(card,"+"+Gifts[P.gift],23,100,95,24,17,Gold);
            }
        }
        void Gift()
        {
            bool available=P.lastGift<Today && Today>=P.day;
            Modal(T("ПОДАРОК ДНЯ","DAILY GIFT"),available?
                T("Небольшой запас на следующую ночь.\nСегодня: ","A little help for the next night.\nToday: ")+"+"+Gifts[P.gift]:
                T("Вы уже забрали подарок. Возвращайтесь завтра.","You have claimed today's gift. Come back tomorrow."),
                available?T("Забрать","Claim"):T("Закрыть","Close"),()=>{if(available)P.Claim();Render();},12);
        }
        void Launch(bool continuing)
        {
            if(loading || continuing && saved==null) return;
            if(!continuing && saved!=null)
            {
                Modal(T("НОВАЯ НОЧЬ","A NEW NIGHT"),T("Текущая партия будет заменена. Начать заново?","The current run will be replaced. Start over?"),
                    T("Начать заново","Start over"),()=>Load(false),14);
                return;
            }
            Load(continuing);
        }
        void Load(bool continuing)
        {
            resume=continuing?saved:null;
            if(continuing)modeId=saved.mode;
            if(Restricted || continuing)supplies=0;
            loading=true; screen.GetComponent<CanvasGroup>().interactable=false;
            ScreenTransition.Open(gameObject,nextScene,true,continuing,()=>{
                loading=false; resume=null; Render();Toast(T("Не удалось открыть уровень. Повторите попытку.","Unable to open the level. Please try again."));
            });
        }
        void Modal(string title,string description,string accept,Action action,int icon=-1)
        {
            CloseDialog();
            dialog=Node(safe,"Modal input blocker"); Stretch(dialog);
            Paint(dialog,new Color(0,0,0,.78f),null,true);
            var card=Node(dialog,"Dialog");
            card.anchorMin=card.anchorMax=card.pivot=Vector2.one*.5f;
            card.sizeDelta=new Vector2(740,500);
            Paint(card,Color.white,Art(2),true);
            if(icon>=0)Icon(card,icon,320,36,100);
            Label(card,title,70,icon>=0?148:74,600,64,35,Paper,true);
            Label(card,description,70,icon>=0?212:160,600,130,24,Muted);
            Button(card,accept,()=>{CloseDialog();action();},62,370,350,78,true);
            Button(card,T("Назад","Back"),CloseDialog,426,370,250,78);
        }
        void CloseDialog() {if(dialog){dialog.gameObject.SetActive(false);Destroy(dialog.gameObject);dialog=null;}}
        RectTransform Scroll(float top=0)
        {
            rowCount=0;
            pageCounter=null;
            var root=Node(viewport,"Paged content");Stretch(root,0,top,0,70);
            var controls=At(viewport,"Pagination",0,viewport.rect.height-66,ContentWidth,66);
            previousPage=Button(controls,"‹",()=>{listPage=Mathf.Max(0,listPage-1);Render();},0,0,160,64);
            pageCounter=Text(At(controls,"Page count",180,0,ContentWidth-360,64),"",22,Gold,true,TextAnchor.MiddleCenter);
            nextPage=Button(controls,"›",()=>{listPage++;Render();},ContentWidth-160,0,160,64);
            Paint(root,new Color(0,0,0,.001f),null,true);
            var mask=Node(root,"Viewport");Stretch(mask,0,0,12,0); mask.gameObject.AddComponent<RectMask2D>();
            var content=Node(mask,"List");content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
            content.offsetMin=content.offsetMax=Vector2.zero;
            var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing=12;layout.childControlWidth=true;layout.childControlHeight=true;
            layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport=mask;scroll.content=content;scroll.horizontal=false;scroll.scrollSensitivity=35;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            var track=Node(root,"Scrollbar");track.anchorMin=new Vector2(1,0);track.anchorMax=Vector2.one;
            track.pivot=new Vector2(1,.5f);track.sizeDelta=new Vector2(5,0);
            Paint(track,new Color(1,1,1,.06f));
            var handle=Node(track,"Handle");Stretch(handle);
            var handleImage=Paint(handle,Gold);
            var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=handleImage;bar.direction=Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar=bar;
            return content;
        }
        RectTransform Row(Transform list,string name,float height=115)
        {
            var r=Node(list,name);
            int index=rowCount++;
            if(index/2!=listPage)r.gameObject.SetActive(false);
            r.gameObject.AddComponent<LayoutElement>().preferredHeight=height;
            Paint(r,new Color(.085f,.13f,.145f,.96f));
            Paint(At(r,"Brass spine",0,9,3,height-18),Gold);
            return r;
        }
    }
}
