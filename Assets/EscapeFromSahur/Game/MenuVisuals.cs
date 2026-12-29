using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace EscapeFromSahur
{
    internal static class MenuVisuals
    {
        internal static readonly Color Surface=new Color32(17,18,20,247);
        internal static readonly Color Neutral=new Color32(39,41,44,246);
        internal static readonly Color Scrim=new Color32(3,4,6,229);
        internal static readonly Color Card=new Color32(32,33,37,247);
        internal static readonly Color Edge=new Color32(97,99,99,255);
        internal static readonly Color AccentEdge=new Color32(219,56,43,255);
        internal static Color WithAlpha(Color color,float alpha)
        {
            color.a=Mathf.Clamp01(alpha);
            return color;
        }
        internal static string ToggleLabel(bool value)=>value?PlayerProfile.T("Выключить","Disable"):PlayerProfile.T("Включить","Enable");
        internal static readonly Color Crimson=new Color32(127,23,25,250);
        internal static readonly Color Ink=new Color32(9,17,22,248);
        internal static readonly Color Paper=new Color32(245,243,239,255);
        internal static readonly Color Gold=new Color32(231,126,112,255);
        internal static readonly Color Muted=new Color32(203,204,205,255);
        internal static readonly Color CoinGold=new Color32(255,215,100,255);
        internal const int Heading=40, BodySize=30;
        static Sprite disc;
        internal static Sprite Disc
        {
            get
            {
                if(disc) return disc;
                var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
                tex.wrapMode=TextureWrapMode.Clamp;
                for(int y=0;y<64;y++) for(int x=0;x<64;x++)
                    tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(31.5f-new Vector2(x-31.5f,y-31.5f).magnitude)));
                tex.Apply(false,true);
                return disc=Sprite.Create(tex,new Rect(0,0,64,64),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            }
        }
        internal static void Dot(Transform parent)
        {
            var dot=Node(parent,"Reward available");
            dot.anchorMin=dot.anchorMax=Vector2.one;
            dot.anchoredPosition=new Vector2(-20,-20);
            dot.sizeDelta=Vector2.one*34;
            Paint(dot,Surface,Disc);
            Paint(At(dot,"Notification",4,4,26,26),new Color32(255,43,48,255),Disc);
        }
        internal static void Coin(Transform parent,float x,float y,float size)
        {
            var image=At(parent,"Coin",x,y,size,size).gameObject.AddComponent<RawImage>();
            image.texture=Resources.Load<Texture2D>("MenuArt/Coin");
            image.raycastTarget=false;
        }
        internal const int InsetX=42,InsetY=24,BackWidth=262,BackHeight=94,BackIcon=5;
        internal const int IconLeft=18,IconSize=40,IconTextLeft=64,TextPad=22,TextTop=7,EdgeHeight=3;
        internal static string BackLabel=>PlayerProfile.T("Назад","Back");
        internal static int ButtonSize(float height)=>height>=115?48:height>=80?38:32;
        internal static void BackButton(Transform parent,Action action,bool inset=false,bool primary=false)
        {
            Button(parent,BackLabel,action,inset?InsetX:0,inset?InsetY:0,BackWidth,BackHeight,primary,BackIcon);
        }
        static readonly Dictionary<int,Sprite> sprites=new();
        static Texture2D ui,inventory;
        static Font body,title;
        internal static Font Body=>body?body:body=Resources.Load<Font>("MenuArt/Manrope")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        internal static Font Title=>title?title:title=Resources.Load<Font>("MenuArt/Oswald")??Body;
        internal static Sprite Art(int index,bool item=false)
        {
            int key=index+(item?100:0);
            if(sprites.TryGetValue(key,out var sprite) && sprite) return sprite;
            var texture=item?(inventory?inventory:inventory=Resources.Load<Texture2D>("MenuArt/Inventory")):
                (ui?ui:ui=Resources.Load<Texture2D>("MenuArt/Interface"));
            if(!texture) return null;
            int rows=item?3:4;
            float w=texture.width/4f,h=(float)texture.height/rows;
            Rect rect=new Rect(index%4*w,texture.height-(index/4+1)*h,w,h);
            Vector4 border=Vector4.zero;
            if(!item && index<2)
            {
                rect.y+=h*.28f;
                rect.height=h*.44f;
                border=new Vector4(w*.16f,h*.12f,w*.16f,h*.12f);
            }
            if(!item && index==2) border=Vector4.one*w*.18f;
            sprite=Sprite.Create(texture,rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,border);
            sprite.name=(item?"Item":"Interface")+index;
            return sprites[key]=sprite;
        }
        internal static RectTransform Node(Transform parent,string name)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            return rect;
        }
        internal static void Stretch(RectTransform r,float l=0,float top=0,float right=0,float bottom=0)
        {
            r.anchorMin=Vector2.zero; r.anchorMax=Vector2.one;
            r.offsetMin=new Vector2(l,bottom); r.offsetMax=new Vector2(-right,-top);
        }
        internal static RectTransform At(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=Node(parent,name);
            r.anchorMin=r.anchorMax=new Vector2(0,1);
            r.pivot=new Vector2(0,1); r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(w,h);
            return r;
        }
        internal static Image Paint(RectTransform r,Color color,Sprite sprite=null,bool hit=false)
        {
            var i=r.gameObject.AddComponent<Image>(); i.color=color; i.sprite=sprite;
            if(sprite && sprite.border!=Vector4.zero) i.type=Image.Type.Sliced;
            i.raycastTarget=hit;
            return i;
        }
        internal static Text Text(Transform parent,string value,int size=24,Color? color=null,bool heading=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var r=Node(parent,"Text");
            Stretch(r);
            var text=r.gameObject.AddComponent<Text>();
            text.font=heading?Title:Body;
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=Mathf.Min(size,20);
            text.resizeTextMaxSize=size;
            text.text=value; text.fontSize=size; text.color=color??Paper;
            text.alignment=align; text.raycastTarget=false;
            text.supportRichText=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;
            text.verticalOverflow=VerticalWrapMode.Truncate;
            return text;
        }
        internal static void Label(Transform parent,string value,float x,float y,float w,float h,int size=24,Color? color=null,bool heading=false)
            =>Text(At(parent,"Label",x,y,w,h),value,size,color,heading);

        internal static void Icon(Transform parent,int index,float x,float y,float size,bool item=false)
        {
            var image=Paint(At(parent,"Icon",x,y,size,size),Color.white,Art(index,item));
            image.preserveAspect=true;
        }
        internal static Button Button(Transform parent,string caption,Action action,float x,float y,float w,float h,
            bool primary=false,int icon=-1,bool enabled=true)
        {
            var r=At(parent,"Button "+caption,x,y,w,h);
            var image=Paint(r,primary?Crimson:Neutral,null,true);
            Paint(At(r,"Edge",0,h-EdgeHeight,w,EdgeHeight),primary?AccentEdge:Edge);
            var b=r.gameObject.AddComponent<Button>();
            b.targetGraphic=image;
            var colors=b.colors;
            colors.normalColor=Color.white; colors.highlightedColor=new Color(1.13f,1.08f,1);
            colors.pressedColor=new Color(.68f,.61f,.52f); colors.disabledColor=new Color(.42f,.44f,.45f,.68f);
            colors.fadeDuration=.12f; b.colors=colors; b.interactable=enabled;
            b.onClick.AddListener(()=>{SoundStage.Play("UI.press"); action?.Invoke();});
            var label=Text(r,caption,primary?30:24,null,true,TextAnchor.MiddleCenter);
            Stretch(label.rectTransform,icon<0?TextPad:IconTextLeft,TextTop,TextPad,TextTop);
            if(icon>=0) Icon(r,icon,caption.Length==0?(w-IconSize)/2:IconLeft,(h-IconSize)/2,IconSize);
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=17;
            label.resizeTextMaxSize=ButtonSize(h);
            label.fontSize=label.resizeTextMaxSize;
            r.gameObject.AddComponent<MenuButtonMotion>();
            return b;
        }
        internal static bool ApplyingGraphics {get;private set;}
        internal static System.Collections.IEnumerator ChangeGraphics(int preset,Action refresh)
        {
            if(ApplyingGraphics || preset==PlayerProfile.P.graphicsMode)yield break;
            var overlay=CreateCanvas("Graphics dialog",500);
            ApplyingGraphics=true;
            try
            {
                var blocker=Node(overlay.transform,"Scrim");
                Stretch(blocker);
                Paint(blocker,Scrim,null,true);
                var card=Node(blocker,"Dialog");
                card.anchorMin=card.anchorMax=card.pivot=Vector2.one*.5f;
                card.sizeDelta=new Vector2(830,246);
                Paint(card,Surface);
                Paint(At(card,"Rule",0,0,830,6),AccentEdge);
                Text(At(card,"Title",20,24,790,78),PlayerProfile.T("Применяем настройки графики","Applying graphics settings"),
                    44,Paper,true,TextAnchor.MiddleCenter);
                Text(At(card,"Preset",20,105,790,62),GameGraphics.LabelFor(preset),34,Gold,true,TextAnchor.MiddleCenter);
                Paint(At(card,"Track",60,193,710,10),Edge);
                var bar=At(card,"Progress",60,193,142,10);
                Paint(bar,AccentEdge);
                // Render the dialog before the pipeline changes, even when paused.
                yield return null;
                PlayerProfile.P.graphicsMode=preset;
                PlayerProfile.P.Apply();
                bar.sizeDelta=new Vector2(480,10);
                yield return null;
                PlayerProfile.P.Save();
                refresh();
                bar.sizeDelta=new Vector2(710,10);
                yield return new WaitForSecondsRealtime(.32f);
            }
            finally
            {
                ApplyingGraphics=false;
                if(overlay)UnityEngine.Object.Destroy(overlay.gameObject);
            }
        }

        internal static Canvas CreateCanvas(string name,int order)
        {
            var canvas=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=order;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            if(!EventSystem.current)
            {
                var events=new GameObject("Menu Event System",typeof(EventSystem),typeof(InputSystemUIInputModule));
                UnityEngine.Object.DontDestroyOnLoad(events);
            }
            return canvas;
        }
        internal static RawImage Background(Transform parent)
        {
            var rect=Node(parent,"Sanatorium illustration");
            Stretch(rect);
            var image=rect.gameObject.AddComponent<RawImage>();
            image.texture=Resources.Load<Texture2D>("MenuArt/River");
            image.raycastTarget=false;
            rect.gameObject.AddComponent<MenuBackgroundFit>();
            return image;
        }
    }

}
