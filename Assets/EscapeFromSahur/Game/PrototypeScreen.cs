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
        enum Page { Home,SaveChoice,Hub,Setup,Loadout,Store,Notes,Badges,Daily,Profile,Settings }
        Page page;
        readonly Stack<Page> history=new();
        RunSnapshot saved;
        Canvas menu;
        RectTransform safe,screen,dialog,viewport;
        CanvasGroup fade;
        Text wallet,statusText;
        int tab;
        ScrollRect activeList;
        Page renderedPage;
        int renderedTab;
        bool GiftReady=>P.lastGift<Today && Today>=P.day;
        bool RewardsReady=>GiftReady || P.pendingAwards.Count>0 || P.missionCoins>0;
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
            AudioListener.pause=false;
            P.Apply();
            if(showMap)
            {
                enabled=false;
                GetComponent<SwampMap>().Build(true);
                gameObject.AddComponent<SwampWalk>();
                return;
            }
            P.Calendar();
            saved=null; // Leave campaign saves untouched during free exploration.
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
            if(!loading && !dialog && !PlayerProfile.error && Today>P.day) { P.Calendar(); Render(); }
            if(statusText && Time.unscaledTime>statusUntil) statusText.text="";
            if(!loading && Keyboard.current?.escapeKey.wasPressedThisFrame==true) Back();
            if(DisplayPolicy.Portrait) menu.enabled=false; else menu.enabled=true;
        }
        void OnDestroy() { if(menu) Destroy(menu.gameObject); }
        void Go(Page target)
        {
            history.Push(page); page=target; tab=0;  Render();
        }
        void Back()
        {
            if(dialog) { CloseDialog(); return; }
            if(page==Page.Settings) { P.configured=true; P.Apply(); P.Save(); }
            page=history.Count>0?history.Pop():Page.Home;
             Render();
        }
        void Toast(string message)
        {
            if(statusText) statusText.text=message;
            statusUntil=Time.unscaledTime+4;
        }
        void Render()
        {
            GetComponent<ManorPortrait>().SetMenuState(page==Page.Settings,page==Page.Home);
            float position=activeList && page==renderedPage && tab==renderedTab?activeList.verticalNormalizedPosition:1;
            activeList=null;renderedPage=page;renderedTab=tab;
            if(screen) {screen.gameObject.SetActive(false);Destroy(screen.gameObject);}
            screen=Node(safe,"Screen "+page); Stretch(screen,42,24,42,22);
            fade=screen.gameObject.AddComponent<CanvasGroup>(); fade.alpha=.2f;
            float w=Width-84,h=Height-46;
            if(page==Page.Home) { Home(w,h); return; }
            var shade=Node(screen,"Scrim");Stretch(shade,-180,-160,-180,-160);
            Paint(shade,new Color(.01f,.012f,.014f,.86f));
            BackButton(screen,Back);
            if(page==Page.SaveChoice)
            {
                float width=Mathf.Min(920,w*.76f),x=(w-width)/2,y=(h-680)/2;
                Text(At(screen,"Title",x,y,width,118),T("ИГРА","GAME"),76,Paper,true,TextAnchor.MiddleCenter);
                Text(At(screen,"Save details",x,y+121,width,76),
                    T("Сохранённая игра   /   ","Saved game   /   ")+ModeName(Mathf.Max(0,Array.IndexOf(Modes,saved.mode))),
                    38,Muted,true,TextAnchor.MiddleCenter);
                Button(screen,T("ПРОДОЛЖИТЬ ИГРУ","CONTINUE GAME"),()=>Launch(true),x,y+228,width,142,true);
                Button(screen,T("НОВАЯ ИГРА","NEW GAME"),()=>Go(Page.Setup),x,y+394,width,142);
                return;
            }
            ShowWallet(w-420);
            statusText=Text(At(screen,"Status",0,h-34,w-300,34),"",25,Muted);
            Label(screen,"PLUM SOFTWARE  /  "+Application.version,w-280,h-32,280,28,15,Muted);
            string title=page switch {
                Page.Hub=>T("ПРОФИЛЬ И НАГРАДЫ","PROFILE & REWARDS"),
                Page.Setup=>T("01    /    ВЫБОР СЛОЖНОСТИ","01    /    DIFFICULTY"),Page.Loadout=>T("02    /    ПРИПАСЫ","02    /    LOADOUT"),
                Page.Store=>T("МАГАЗИН","SHOP"),Page.Notes=>T("АРХИВ ПАНСИОНАТА","SANATORIUM ARCHIVE"),
                Page.Badges=>T("ДОСТИЖЕНИЯ","ACHIEVEMENTS"),Page.Daily=>T("ЗАДАНИЯ НОЧИ","NIGHT MISSIONS"),
                Page.Profile=>T("СТАТИСТИКА НА УСТРОЙСТВЕ","LOCAL STATISTICS"),Page.Settings=>T("НАСТРОЙКИ","SETTINGS"),
                _=>""};
            Text(At(screen,"Title",278,0,w-710,94),title,47,Paper,true,TextAnchor.MiddleCenter);
            var sheet=At(screen,"Content panel",0,114,w,h-158);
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
            }
            if(activeList)
            {
                Canvas.ForceUpdateCanvases();
                activeList.verticalNormalizedPosition=Mathf.Clamp01(position);
            }
        }
        string Balance()=>T("Монеты  ","Coins  ")+P.shards.ToString("N0");
        void ShowWallet(float x)
        {
            Paint(At(screen,"Wallet",x,0,420,96),new Color(.045f,.035f,.025f,.94f));
            Coin(screen,x+12,5,86);
            wallet=Text(At(screen,"Balance",x+111,0,294,96),Balance(),46,CoinGold,true);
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
            void Link(string title,Action click,float left,float y,float size,float height,int font,bool reward=false)
            {
                var link=Button(screen,title,click,left,y,size,height,title==T("ИГРАТЬ","PLAY"));
                if(reward) Dot(link.transform);
                var caption=link.GetComponentInChildren<UnityEngine.UI.Text>();
                caption.resizeTextMaxSize=font;
                caption.fontSize=font;
            }
            ShowWallet(w-420);
            Link(T("ИГРАТЬ","PLAY"),PlayEntry,x,h*.46f,width,h*.152f,78);
            Link(T("МАГАЗИН","SHOP"),()=>Go(Page.Store),x,h*.632f,width,h*.145f,62);
            Link(T("НАСТРОЙКИ","SETTINGS"),()=>Go(Page.Settings),x,h*.797f,width,h*.145f,62);
            Link(T("ПРОФИЛЬ","PROFILE"),()=>Go(Page.Hub),w-332,h-116,332,112,44,RewardsReady);
        }
        void PlayEntry()
        {
            Go(Page.Setup);
        }
        void HubPage()
        {
            float w=ContentWidth;
            void Credits() {
                Modal("Tung Tung Tung Sahur","Scromniyboy  /  Sketchfab  /  CC BY 4.0\n"+
                    T("Адаптация сетки, скелет и анимации для игры.","Mesh adapted, rigged and animated for the game."),
                    T("Источник","Source"),()=>Application.OpenURL("https://sketchfab.com/3d-models/tung-tung-tung-sahur-1b552c9f781b4c19bbfcc28f1dbba80b"));
                Button(dialog.Find("Dialog"),"CC BY 4.0",()=>Application.OpenURL("https://creativecommons.org/licenses/by/4.0/"),220,344,680,91);
            }
            string[] names={T("Статистика","Statistics"),T("Записки","Notes"),T("Достижения","Achievements"),
                T("Задания","Missions"),T("Подарок дня","Daily gift"),T("Автор модели","Model credits")};
            Action[] actions={()=>Go(Page.Profile),()=>Go(Page.Notes),()=>Go(Page.Badges),()=>Go(Page.Daily),Gift,Credits};
            float cell=(w-26)/2,row=(viewport.rect.height-36)/3;
            for(int i=0;i<6;i++)
            {
                var button=Button(viewport,names[i],actions[i],i%2*(cell+26),i/2*(row+18),cell,row,i==4 && GiftReady);
                if(i==2 && P.pendingAwards.Count>0 || i==3 && P.missionCoins>0 || i==4 && GiftReady)
                    Dot(button.transform);
            }
        }
        void Gift()
        {
            bool available=P.lastGift<Today && Today>=P.day;
            if(!available) { Notice(T("ПОДАРОК УЖЕ ПОЛУЧЕН","GIFT ALREADY CLAIMED")); return; }
            Modal(T("ПОДАРОК ДНЯ","DAILY GIFT"),T("Монеты в подарок сегодня: ","Daily coin reward: ")+"+"+Gifts[P.gift],
                T("Забрать","Claim"),()=>{P.Claim();Render();},12);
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
            SwampWalk.Night=1;
            resume=continuing?saved:null;
            if(continuing)modeId=saved.mode;
            if(Restricted || continuing)supplies=0;
            loading=true; screen.GetComponent<CanvasGroup>().interactable=false;
            ScreenTransition.Open(gameObject,nextScene,false,continuing,()=>{
                loading=false; resume=null; Render();Toast(T("Не удалось открыть уровень. Повторите попытку.","Unable to open the level. Please try again."));
            });
        }
        void Notice(string title)=>Modal(title,null,T("Понятно","Understood"),()=>{});
        void Modal(string title,string description,string accept,Action action,int icon=-1)
        {
            CloseDialog();
            dialog=Node(safe,"Modal input blocker"); Stretch(dialog);
            Paint(dialog,new Color(0,0,0,.78f),null,true);
            var card=Node(dialog,"Dialog");
            card.anchorMin=card.anchorMax=card.pivot=Vector2.one*.5f;
            bool simple=description==null;
            card.sizeDelta=new Vector2(1120,simple?350:626);
            Paint(card,Surface,null,true);
            Paint(At(card,"Rule",0,0,1120,6),Crimson);
            Text(At(card,"Title",50,24,1020,124),title,53,Paper,true,TextAnchor.MiddleCenter);
            if(!simple)
            {
                Text(At(card,"Message",75,166,970,165),description,35,Muted,false,TextAnchor.MiddleCenter);
                var outside=Node(dialog,"Dismiss");
                Stretch(outside);
                outside.SetAsFirstSibling();
                Paint(outside,Color.clear,null,true);
                outside.gameObject.AddComponent<Button>().onClick.AddListener(CloseDialog);
            }
            Button(card,accept,()=>{CloseDialog();action();},220,simple?180:464,680,124,true);
        }
        void CloseDialog() {if(dialog){dialog.gameObject.SetActive(false);Destroy(dialog.gameObject);dialog=null;}}
        RectTransform Scroll(float top=0)
        {
            var root=Node(viewport,"Scroll list");Stretch(root,0,top,0,0);
            Paint(root,new Color(0,0,0,.001f),null,true);
            var mask=Node(root,"Viewport");Stretch(mask,0,0,12,0); mask.gameObject.AddComponent<RectMask2D>();
            var content=Node(mask,"List");content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
            content.offsetMin=content.offsetMax=Vector2.zero;
            var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing=12;layout.childControlWidth=true;layout.childControlHeight=true;
            layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=root.gameObject.AddComponent<ScrollRect>();
            activeList=scroll;scroll.inertia=true;scroll.decelerationRate=.16f;
            scroll.viewport=mask;scroll.content=content;scroll.horizontal=false;scroll.scrollSensitivity=90;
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
            r.gameObject.AddComponent<LayoutElement>().preferredHeight=height;
            Paint(r,new Color(.125f,.13f,.145f,.97f));
            Paint(At(r,"Brass spine",0,9,3,height-18),Gold);
            return r;
        }
    }
}
