using UnityEngine;
using UnityEngine.UI;

namespace EscapeFromSahur
{
    // Untextured UI geometry. The panorama stays still while the dial advances.
    public sealed class MarshLoadingArt : MaskableGraphic
    {
        internal enum Layer { Shade, Dial, Tally }
        internal Layer layer;
        internal int night;
        int head=-1,percent;
        static readonly Color32 Ember=new(238,91,65,255);
        static readonly Color32 Ash=new(122,131,129,195);
        static readonly Color32 Bone=new(255,230,190,255);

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
            if(layer==Layer.Shade)
            {
                void Band(float low,float high,byte bottom,byte top)
                {
                    float a=r.yMin+r.height*low,b=r.yMin+r.height*high;
                    Quad(m,new Vector2(r.xMin,a),new Vector2(r.xMax,a),
                        new Vector2(r.xMax,b),new Vector2(r.xMin,b),
                        new Color32(4,10,14,bottom),new Color32(4,10,14,top));
                }
                Band(0,.27f,255,209);
                Band(.27f,.61f,209,24);
                Band(.61f,1,24,112);
                return;
            }
            if(layer==Layer.Tally)
            {
                for(int i=0;i<5;i++)
                {
                    var a=r.min+new Vector2(6+i*14,i%3*3);
                    var b=a+new Vector2(6-i,41-i%2*6);
                    if(i==4){a=r.min+new Vector2(0,7);b=r.min+new Vector2(66,36);}
                    var side=Vector2.Perpendicular(b-a).normalized;
                    var ink=i<night?Ember:Ash;
                    Quad(m,a,a+side*2,b+side*4,b-side*2,ink,ink);
                }
                return;
            }
            // Twelve chipped strokes and a finer, continuous progress scale.
            for(int i=0;i<100;i++)
            {
                float angle=i*Mathf.PI*.02f;
                var axis=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                var side=Vector2.Perpendicular(axis)*(i%5==0?1.5f:.85f);
                var a=r.center+axis*61;
                var b=a+axis*(i%5==0?9:4);
                var ink=i<percent?Ember:Ash;
                Quad(m,a-side,a+side,b+side,b-side,ink,ink);
            }
            for(int i=0;i<12;i++)
            {
                float angle=i*Mathf.PI/6;
                var axis=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                var side=Vector2.Perpendicular(axis);
                var a=r.center+axis*77;
                var b=r.center+axis*(i%3==0?112:102);
                int age=(head+12-i)%12;
                float glow=head<0?0:Mathf.Clamp01(1-age*.26f);
                Color ink=Color.Lerp(i*100<percent*12?Ember:Ash,Bone,glow);
                Quad(m,a-side*3,a+side*6,b+side*3,b-side*6-axis*5,ink,ink);
            }
        }
    }
}
