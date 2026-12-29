using UnityEngine;
using UITheme = EscapeFromSahur.MenuVisuals;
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

        // Match the 1600 x 900 menu canvas, including devices with cutouts.
        static float MenuScale=>Mathf.Min(Screen.width/1600f,Screen.height/900f)/Scale;
        protected static Rect BackBounds
        {
            get
            {
                float s=MenuScale;
                return new Rect(640-Area.width/(2*Scale)+UITheme.InsetX*s,
                    360-Area.height/(2*Scale)+UITheme.InsetY*s,UITheme.BackWidth*s,UITheme.BackHeight*s);
            }
        }
        protected static bool BackPressed(Vector2 point)
        {
            if(!BackBounds.Contains(point))return false;
            SoundStage.Play("UI.press");
            return true;
        }
        protected void DrawBack()
        {
            var box=BackBounds;
            float s=MenuScale,side=UITheme.IconSize*s;
            Plaque(box,1,1);
            var icon=UITheme.Art(UITheme.BackIcon);
            if(icon)
            {
                var uv=icon.rect;
                var texture=icon.texture;
                GUI.DrawTextureWithTexCoords(new Rect(box.x+UITheme.IconLeft*s,box.center.y-side/2,side,side),
                    texture,new Rect(uv.x/texture.width,uv.y/texture.height,uv.width/texture.width,uv.height/texture.height));
            }
            Letter(Rect.MinMaxRect(box.x+UITheme.IconTextLeft*s,box.y+UITheme.TextTop*s,
                box.xMax-UITheme.TextPad*s,box.yMax-UITheme.TextTop*s),UITheme.BackLabel,
                Mathf.RoundToInt(UITheme.ButtonSize(UITheme.BackHeight)*s),UITheme.Paper,false);
        }
        protected void Plaque(Rect box,int id,float opacity)
        {
            Color fill=id==0?MenuVisuals.Crimson:MenuVisuals.Neutral;
            fill.a*=opacity;
            GUI.color=fill;
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            var edge=id==0?UITheme.AccentEdge:UITheme.Edge;
            edge.a*=opacity;
            GUI.color=edge;
            float thickness=UITheme.EdgeHeight*.8f;
            GUI.DrawTexture(new Rect(box.x,box.yMax-thickness,box.width,thickness),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        // Moving labels can reuse the same layout. Bound the cache even when
        // charge percentages and distance markers change throughout a night.
        const int LayoutLimit=96;
        readonly System.Collections.Generic.Dictionary<(string,bool,int,float,float),(GUIContent content,int size)> layouts=new(LayoutLimit);
        readonly System.Collections.Generic.Queue<(string,bool,int,float,float)> layoutOrder=new(LayoutLimit);
        protected void Letter(Rect rect,string text,int size,Color color,bool shadow=true)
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
            if(shadow)GUI.Label(new Rect(rect.x+1,rect.y+2,rect.width,rect.height),layout.content,style);
            style.normal.textColor=color;
            GUI.Label(rect,layout.content,style);
        }
        protected static Rect Option(int i)=>new Rect(102+(i%2)*548,120+(i/2)*111,528,96);
        protected void DrawOptions(bool extended)
        {
            void Choice(int i,string name,string value,bool selected=false)
            {
                Rect r=Option(i);
                GUI.color=UITheme.Card;
                GUI.DrawTexture(r,Texture2D.whiteTexture);
                GUI.color=Color.white;
                Letter(new Rect(r.x+8,r.y,292,r.height),name,27,UITheme.Paper,false);
                Rect button=new Rect(r.x+302,r.y+10,216,r.height-20);
                Plaque(button,selected?0:1,1);
                Letter(button,value,27,UITheme.Paper,false);
            }
            void Toggle(int i,string name,bool on)=>Choice(i,name,UITheme.ToggleLabel(on),on);
            Choice(0,T("Язык","Language"),T("Русский","English"));
            Choice(1,T("Громкость","Volume"),P.volume.ToString());
            Toggle(2,T("Вспышки","Flashes"),P.flashes);
            Toggle(3,T("Субтитры","Subtitles"),P.subtitles);
            Toggle(4,T("Левша","Left handed"),P.left);
            Toggle(5,T("Крупные кнопки","Large buttons"),P.large);
            Toggle(7,T("Инверсия","Invert Y"),P.invert);
            if(!extended)
            {
                Choice(6,T("Чувствительность","Sensitivity"),P.sensitivity.ToString());
                return;
            }
            Rect range=Option(6);
            GUI.color=UITheme.Card;
            GUI.DrawTexture(range,Texture2D.whiteTexture);
            GUI.color=Color.white;
            for(int i=0;i<2;i++)
            {
                var key=new Rect(range.x+438*i,range.y+10,90,range.height-20);
                Plaque(key,1,1);
                Letter(key,i==0?"−":"+",30,UITheme.Paper,false);
            }
            Letter(new Rect(range.x+90,range.y,348,range.height),T("Чувствительность ","Sensitivity ")+P.sensitivity,25,UITheme.Paper,false);
            Choice(8,T("Графика","Graphics"),GameGraphics.Selection);
            Toggle(9,T("Показывать FPS","Show FPS"),P.showFps);
        }
        protected void ActionKey(Rect rect,int icon,string caption,bool active)
        {
            float alpha=P.alpha*.1f;
            float side=Mathf.Min(rect.width,rect.height);
            float diameter=active?side*.91f:side*.97f;
            var center=rect.center;
            if(caption.Length>0) center.y-=14;
            Color tint=active?UITheme.Gold:new Color(1,1,1,alpha);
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
