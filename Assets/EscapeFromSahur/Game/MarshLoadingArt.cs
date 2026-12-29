using UnityEngine;
using UnityEngine.UI;

namespace EscapeFromSahur
{
    // A single UI mesh, independent of the scene's render scale.
    public sealed class MarshLoadingArt : MaskableGraphic
    {
        int head=-1,percent;
        static readonly Color32 Ember=new(231,91,67,255);
        static readonly Color32 Bone=new(255,224,193,255);
        static readonly Color32 Ash=new(71,75,79,255);

        internal void Display(int value,int tick)
        {
            if(percent==value && head==tick)return;
            percent=value;
            head=tick;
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
            var center=r.min+new Vector2(570,121);
            for(int i=0;i<12;i++)
            {
                float angle=i*Mathf.PI/6;
                var axis=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                var side=Vector2.Perpendicular(axis)*3.6f;
                var a=center+axis*21;
                var b=center+axis*42;
                int age=(head+12-i)%12;
                float glow=head<0?0:Mathf.Clamp01(1-age*.2f);
                Color ink=Color.Lerp(i*100<percent*12?Ember:Ash,Bone,glow);
                Quad(m,a-side,a+side,b+side,b-side-axis*4,ink,ink);
            }

            // Slanted ends and small breaks at each tenth of the track.
            var origin=r.min+new Vector2(0,20);
            var cut=new Vector2(5,9);
            for(int i=0;i<10;i++)
            {
                var a=origin+Vector2.right*(i*62);
                var b=a+Vector2.right*57;
                Quad(m,a,a+cut,b+cut,b,Ash,Ash);
                float amount=Mathf.Clamp01((percent-i*10)*.1f);
                if(amount<=0)continue;
                var tip=Vector2.Lerp(a,b,amount);
                Quad(m,a,a+cut,tip+cut,tip,Ember,percent<100 && percent<=(i+1)*10?Bone:Ember);
            }
        }
    }
}
