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
        enum Page { Home,SaveChoice,Hub,Setup,Loadout,Store,Notes,Badges,Daily,Profile,Settings,Plan }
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
            if(wallet) wallet.text=Balance();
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
            Paint(shade,new Color(.01f,.012f,.014f,.86f));
            if(page==Page.SaveChoice)
            {
                float width=Mathf.Min(920,w*.76f),x=(w-width)/2,y=(h-680)/2;
                Text(At(screen,"Title",x,y,width,118),T("ИГРА","GAME"),76,Paper,true,TextAnchor.MiddleCenter);
                Text(At(screen,"Save details",x,y+121,width,76),
                    T("Сохранённая игра   /   ","Saved game   /   ")+ModeName(Mathf.Max(0,Array.IndexOf(Modes,saved.mode))),
                    38,Muted,true,TextAnchor.MiddleCenter);
                Button(screen,T("ПРОДОЛЖИТЬ ИГРУ","CONTINUE GAME"),()=>Launch(true),x,y+228,width,142,true);
                Button(screen,T("НОВАЯ ИГРА","NEW GAME"),()=>Go(Page.Setup),x,y+394,width,142);
                Button(screen,T("Назад","Back"),Back,x+width*.24f,y+562,width*.52f,108);
                return;
            }
            if(page!=Page.Hub) Button(screen,T("Профиль","Profile"),()=>Go(Page.Hub),0,0,290,86);
            ShowWallet(w-740);
            Button(screen,T("Назад","Back"),Back,w-280,0,280,86,false,5);
            statusText=Text(At(screen,"Status",0,h-34,w-300,34),"",25,Muted);
            Label(screen,"PLUM SOFTWARE  /  "+Application.version,w-280,h-32,280,28,15,Muted);
            string title=page switch {
                Page.Hub=>T("ПРОФИЛЬ И НАГРАДЫ","PROFILE & REWARDS"),
                Page.Setup=>T("01    /    ВЫБОР СЛОЖНОСТИ","01    /    DIFFICULTY"),Page.Loadout=>T("02    /    ПРИПАСЫ","02    /    LOADOUT"),
                Page.Store=>T("МАГАЗИН","SHOP"),Page.Notes=>T("АРХИВ ПАНСИОНАТА","SANATORIUM ARCHIVE"),
                Page.Badges=>T("ДОСТИЖЕНИЯ","ACHIEVEMENTS"),Page.Daily=>T("ЗАДАНИЯ НОЧИ","NIGHT MISSIONS"),
                Page.Profile=>T("СТАТИСТИКА ИГРОКА","PLAYER STATS"),Page.Settings=>T("НАСТРОЙКИ","SETTINGS"),
                _=>T("ПЛАН ПАНСИОНАТА","SANATORIUM MAP")};
            Label(screen,title,6,92,w-12,66,42,Paper,true);
            var sheet=At(screen,"Content panel",0,158,w,h-202);
            Paint(sheet,Surface);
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
        string Balance()=>T("Монеты  ","Coins  ")+P.shards.ToString("N0");
        void ShowWallet(float x)
        {
            var coin=At(screen,"Coin",x,6,74,74).gameObject.AddComponent<RawImage>();
            coin.texture=Resources.Load<Texture2D>("MenuArt/Actions");
            coin.uvRect=new Rect(.251f,.001f,.248f,.248f);
            coin.raycastTarget=false;
            wallet=Text(At(screen,"Balance",x+82,0,364,86),Balance(),38,Color.white,true);
            wallet.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(2,-3);
        }
        void Home(float w,float h)
        {
            float width=Mathf.Min(w*.45f,h*.8f);
            float x=w*.035f;
            float top=h*.035f;
            if(!P.english)
            {
                var logo=At(screen,"Title",x,top,width,width*.5f).gameObject.AddComponent<RawImage>();
                logo.texture=Resources.Load<Texture2D>("MenuArt/Title");
                logo.raycastTarget=false;
            }
            else Text(At(screen,"Title",x,top,width,width*.5f),"ESCAPE\nFROM SAHUR",94,Color.white,true,TextAnchor.MiddleCenter);
            void Link(string title,Action click,float left,float y,float size,float height,int font)
            {
                var link=Button(screen,title,click,left,y,size,height,title==T("ИГРАТЬ","PLAY"));
                var caption=link.GetComponentInChildren<UnityEngine.UI.Text>();
                caption.resizeTextMaxSize=font;
                caption.fontSize=font;
            }
            ShowWallet(w-420);
            Link(T("ИГРАТЬ","PLAY"),PlayEntry,x,h*.46f,width,h*.152f,78);
            Link(T("МАГАЗИН","SHOP"),()=>Go(Page.Store),x,h*.632f,width,h*.145f,62);
            Link(T("НАСТРОЙКИ","SETTINGS"),()=>Go(Page.Settings),x,h*.797f,width,h*.145f,62);
            Link(T("ПРОФИЛЬ","PROFILE"),()=>Go(Page.Hub),w-332,h-116,332,112,44);
        }
        void PlayEntry()
        {
            if(saved==null) { Go(Page.Setup); return; }
            Go(Page.SaveChoice);
        }
        void HubPage()
        {
            float w=ContentWidth;
            void Credits() {
                Modal("Tung Tung Tung Sahur","Scromniyboy  /  Sketchfab  /  CC BY 4.0\n"+
                    T("Адаптация сетки, скелет и анимации для игры.","Mesh adapted, rigged and animated for the game."),
                    T("Источник","Source"),()=>Application.OpenURL("https://sketchfab.com/3d-models/tung-tung-tung-sahur-1b552c9f781b4c19bbfcc28f1dbba80b"));
                Button(dialog.GetChild(0),"CC BY 4.0",()=>Application.OpenURL("https://creativecommons.org/licenses/by/4.0/"),220,344,680,91);
            }
            string[] names={T("Статистика","Statistics"),T("Записки","Notes"),T("Достижения","Achievements"),
                T("Задания","Missions"),T("Подарок дня","Daily gift"),T("Автор модели","Model credits")};
            Action[] actions={()=>Go(Page.Profile),()=>Go(Page.Notes),()=>Go(Page.Badges),()=>Go(Page.Daily),Gift,Credits};
            float cell=(w-26)/2,row=(viewport.rect.height-36)/3;
            for(int i=0;i<6;i++)
                Button(viewport,names[i],actions[i],i%2*(cell+26),i/2*(row+18),cell,row,i==4 && P.lastGift<Today);
        }
        void Gift()
        {
            bool available=P.lastGift<Today && Today>=P.day;
            Modal(T("ПОДАРОК ДНЯ","DAILY GIFT"),available?
                T("Монеты в подарок сегодня: ","Daily coin reward: ")+"+"+Gifts[P.gift]:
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
            card.sizeDelta=new Vector2(1120,626);
            Paint(card,Surface,null,true);
            Paint(At(card,"Rule",0,0,1120,6),Crimson);
            Text(At(card,"Title",42,42,1036,113),title,53,Paper,true,TextAnchor.MiddleCenter);
            Text(At(card,"Message",75,166,970,165),description,35,Muted,false,TextAnchor.MiddleCenter);
            Button(card,accept,()=>{CloseDialog();action();},48,464,570,124,true);
            Button(card,T("Назад","Back"),CloseDialog,644,464,428,124);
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
            Paint(r,Neutral);
            Paint(At(r,"Brass spine",0,9,3,height-18),Gold);
            return r;
        }
    }
}
