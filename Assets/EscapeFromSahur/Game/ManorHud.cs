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

        // Draw the same atlas artwork as the frontend, keeping the engraved corners intact.
        void Plaque(Rect box,int id,float opacity)
        {
            var art=MenuVisuals.Art(id);
            if(!art) return;
            var src=art.rect;
            var tex=art.texture;
            float dx=Mathf.Min(box.width*.24f,id==2?54:24);
            float dy=Mathf.Min(box.height*.3f,id==2?54:17);
            var border=art.border;
            GUI.color=new Color(1,1,1,opacity);
            for(int y=0;y<3;y++)
            for(int x=0;x<3;x++)
            {
                float X(int i)=>i switch {0=>0,1=>dx,2=>box.width-dx,_=>box.width};
                float Y(int i)=>i switch {0=>0,1=>dy,2=>box.height-dy,_=>box.height};
                float U(int i)=>i switch {0=>0,1=>border.x,2=>src.width-border.z,_=>src.width};
                float V(int i)=>i switch {0=>0,1=>border.y,2=>src.height-border.w,_=>src.height};
                GUI.DrawTextureWithTexCoords(new Rect(box.x+X(x),box.yMax-Y(y+1),X(x+1)-X(x),Y(y+1)-Y(y)),tex,
                    new Rect((src.x+U(x))/tex.width,(src.y+V(y))/tex.height,(U(x+1)-U(x))/tex.width,(V(y+1)-V(y))/tex.height));
            }
            GUI.color=Color.white;
        }
        void Letter(Rect rect,string text,int size,Color color)
        {
            style.font=MenuVisuals.Title;
            style.fontSize=size;
            string value=LocalText.Render(text);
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
            var ring=new Rect(center.x-diameter/2,center.y-diameter/2,diameter,diameter);
            Color tint=active?new Color(1,.48f,.25f):new Color(1,1,1,alpha);
            Glyph(ring,12,tint);
            float size=diameter*.55f;
            Glyph(new Rect(center.x-size/2,center.y-size/2,size,size),icon,tint);
            if(caption.Length>0)
                Letter(new Rect(rect.x,ring.yMax-16,rect.width,30),caption,P.large?21:18,MenuVisuals.Paper);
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
