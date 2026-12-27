using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public abstract class ManorHud : MonoBehaviour
    {
        protected static Rect Control(Rect r)
        {
            float extra=Mathf.Max(0,Area.width/Scale*.5f-640);
            if(r.xMax<=338) r.x-=extra;
            else if(r.x>=880) r.x+=extra;
            if(P.left) r.x=1280-r.xMax;
            if(P.large) { r.x-=4; r.y-=4; r.width+=8; r.height+=8; }
            return r;
        }
        protected static Rect Area=>Screen.safeArea;
        protected static float Scale=>Mathf.Max(.001f,Mathf.Min(Area.width/1280,Area.height/720));
        protected static Vector2 Point(Vector2 screen)=>new Vector2(640,360)+Vector2.Scale(screen-Area.center,new Vector2(1,-1))/Scale;

        protected static readonly (string key,string title,Rect box)[] Keys={
            ("Esc","II",new Rect(1160,12,105,90)),("Tab","Журнал",new Rect(990,12,154,90)),
            ("H","?",new Rect(882,12,92,90)),("C","Присесть",new Rect(24,128,138,121)),
            ("E","Действие",new Rect(1099,400,165,155)),("G","Бросить",new Rect(1120,578,144,122)),
            ("F","Фонарь",new Rect(947,578,144,122)),("1","1",new Rect(340,595,172,108)),
            ("2","2",new Rect(520,595,172,108)),("3","3",new Rect(700,595,172,108))
        };
        protected static readonly int[] GlyphIds={0,1,2,5,6,7,8};
        protected GUIStyle style;
        Texture2D actions;
        protected void Glyph(Rect rect,int index,Color tint)
        {
            if(!actions) actions=Resources.Load<Texture2D>("MenuArt/Actions");
            if(!actions) return;
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(rect,actions,new Rect(index%4*.25f+.001f,.751f-index/4*.25f,.248f,.248f));
            GUI.color=Color.white;
        }

        protected void Plaque(Rect box,int id,float opacity)
        {
            Color fill=id==0?MenuVisuals.Crimson:MenuVisuals.Neutral;
            fill.a*=opacity;
            GUI.color=fill;
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            GUI.color=id==0?MenuVisuals.Gold:new Color(.38f,.39f,.39f,opacity);
            GUI.DrawTexture(new Rect(box.x,box.yMax-3,box.width,3),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        // Moving labels can reuse the same layout. Bound the cache even when
        // charge percentages and distance markers change throughout a night.
        const int LayoutLimit=96;
        readonly System.Collections.Generic.Dictionary<(string,bool,int,float,float),(GUIContent content,int size)> layouts=new(LayoutLimit);
        readonly System.Collections.Generic.Queue<(string,bool,int,float,float)> layoutOrder=new(LayoutLimit);
        protected void Letter(Rect rect,string text,int size,Color color)
        {
            style.font=MenuVisuals.Title;
            var key=(text,P.english,size,rect.width,rect.height);
            if(!layouts.TryGetValue(key,out var layout))
            {
                if(layoutOrder.Count==LayoutLimit)
                {
                    var oldest=layoutOrder.Dequeue();
                    layout=layouts[oldest];
                    layouts.Remove(oldest);
                }
                else layout.content=new GUIContent();
                layout.content.text=LocalText.Render(text);
                style.fontSize=size;
                while(style.fontSize>15 && style.CalcHeight(layout.content,rect.width)>rect.height)
                    style.fontSize-=2;
                layout.size=style.fontSize;
                layouts.Add(key,layout);
                layoutOrder.Enqueue(key);
            }
            style.fontSize=layout.size;
            style.clipping=TextClipping.Clip;
            style.normal.textColor=Color.black;
            GUI.Label(new Rect(rect.x+1,rect.y+2,rect.width,rect.height),layout.content,style);
            style.normal.textColor=color;
            GUI.Label(rect,layout.content,style);
        }
        protected void ActionKey(Rect rect,int icon,string caption,bool active)
        {
            float alpha=P.alpha*.1f;
            float side=Mathf.Min(rect.width,rect.height);
            float diameter=active?side*.91f:side*.97f;
            var center=rect.center;
            if(caption.Length>0) center.y-=14;
            Color tint=active?new Color(1,.48f,.25f):new Color(1,1,1,alpha);
            Plaque(rect,active?0:1,alpha);
            float size=caption.Length>0?Mathf.Min(diameter*.59f,rect.height-45):diameter*.65f;
            Glyph(new Rect(center.x-size/2,center.y-size/2,size,size),icon,tint);
            if(caption.Length>0)
                Letter(new Rect(rect.x,rect.yMax-38,rect.width,34),caption,P.large?24:22,MenuVisuals.Paper);
        }
        protected void Meter(Rect track,float fraction,Color color)
        {
            GUI.color=new Color(0,0,0,.7f);
            GUI.DrawTexture(track,Texture2D.whiteTexture);
            track.width*=Mathf.Clamp01(fraction);
            GUI.color=color;
            GUI.DrawTexture(track,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
    }
}
