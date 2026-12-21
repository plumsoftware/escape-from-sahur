using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        Texture2D actions;
        void Glyph(Rect rect,int index,Color tint)
        {
            if(!actions) actions=Resources.Load<Texture2D>("MenuArt/Actions");
            if(!actions) return;
            GUI.color=tint;
            GUI.DrawTextureWithTexCoords(rect,actions,new Rect(index%4*.25f+.001f,.751f-index/4*.25f,.248f,.248f));
            GUI.color=Color.white;
        }

        void Plaque(Rect box,int id,float opacity)
        {
            Color fill=id==0?MenuVisuals.Crimson:MenuVisuals.Neutral;
            fill.a*=opacity;
            GUI.color=fill;
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            GUI.color=id==0?MenuVisuals.Gold:new Color(.38f,.39f,.39f,opacity);
            GUI.DrawTexture(new Rect(box.x,box.yMax-3,box.width,3),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void Letter(Rect rect,string text,int size,Color color)
        {
            style.font=MenuVisuals.Title;
            style.fontSize=size;
            string value=LocalText.Render(text);
            while(style.fontSize>15 && style.CalcHeight(new GUIContent(value),rect.width)>rect.height)
                style.fontSize-=2;
            style.clipping=TextClipping.Clip;
            style.normal.textColor=Color.black;
            GUI.Label(new Rect(rect.x+1,rect.y+2,rect.width,rect.height),value,style);
            style.normal.textColor=color;
            GUI.Label(rect,value,style);
        }
        void ActionKey(Rect rect,int icon,string caption,bool active)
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
        void Meter(Rect track,float fraction,Color color)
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
