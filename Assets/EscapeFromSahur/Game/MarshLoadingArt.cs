using UnityEngine;
using UnityEngine.UI;

namespace EscapeFromSahur
{
    // A single UI mesh, independent of the scene's render scale.
    public sealed class MarshLoadingArt : MaskableGraphic
    {
        int percent=-1,tick;
        static readonly Color32 Ember=new(210,48,36,255);
        static readonly Color32 Bone=new(255,215,173,255);
        static readonly Color32 Ash=new(55,47,48,255);

        internal void Display(int value)
        {
            if(percent==value)return;
            percent=value;
            SetVerticesDirty();
        }
        internal void Waiting()=>Display(-1);

        void Update()
        {
            if(percent>=0 || !PlayerProfile.P.motion)return;
            int frame=Mathf.FloorToInt(Time.unscaledTime*(PlayerProfile.P.eco?12:24));
            if(frame==tick)return;
            tick=frame;
            SetVerticesDirty();
        }

        static void Quad(VertexHelper m,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 start,Color32 end)
        {
            int n=m.currentVertCount;
            m.AddVert(a,start,Vector2.zero);
            m.AddVert(b,start,Vector2.zero);
            m.AddVert(c,end,Vector2.zero);
            m.AddVert(d,end,Vector2.zero);
            m.AddTriangle(n,n+1,n+2);
            m.AddTriangle(n,n+2,n+3);
        }

        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            var r=rectTransform.rect;
            var a=new Vector2(r.xMin,r.center.y-6);
            var b=new Vector2(r.xMax-8,r.center.y-6);
            var cut=new Vector2(8,12);
            Quad(m,a,a+cut,b+cut,b,Ash,Ash);
            if(percent==0)return;
            if(percent<0)
            {
                float phase=PlayerProfile.P.motion?Mathf.PingPong(Time.unscaledTime*.8f,1):.5f;
                var mid=Vector2.Lerp(a,b,.16f+.68f*phase);
                var span=Vector2.right*((b.x-a.x)*.16f);
                Quad(m,a,a+cut,mid-span+cut,mid-span,Ember,Ember);
                Quad(m,mid-span,mid-span+cut,mid+cut,mid,Ember,Bone);
                Quad(m,mid,mid+cut,mid+span+cut,mid+span,Bone,Ember);
                Quad(m,mid+span,mid+span+cut,b+cut,b,Ember,Ember);
                return;
            }
            var tip=Vector2.Lerp(a,b,percent*.01f);
            var hot=Vector2.Lerp(a,tip,.91f);
            Quad(m,a,a+cut,hot+cut,hot,new Color32(121,19,23,255),Ember);
            Quad(m,hot,hot+cut,tip+cut,tip,Ember,Bone);
        }
    }
}
