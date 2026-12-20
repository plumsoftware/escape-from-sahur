using UnityEngine;
using UnityEngine.UI;

namespace EscapeFromSahur
{
    // Darken the title side and drift illuminated dust through the room.
    public sealed class MenuAtmosphere : MaskableGraphic
    {
        readonly Vector2[] drops=new Vector2[72];
        RawImage fogA,fogB;
        RectTransform a,b;
        protected override void Awake()
        {
            base.Awake();
            raycastTarget=false;
            for(int i=0;i<drops.Length;i++)drops[i]=new Vector2((i*.618034f)%1,(i*.754878f)%1);
            a=MenuVisuals.At(transform,"Near river mist",0,510,1900,380);
            fogA=a.gameObject.AddComponent<RawImage>();
            fogA.texture=Resources.Load<Texture2D>("MenuArt/Mist");fogA.raycastTarget=false;fogA.color=new Color(.49f,.65f,.73f,.12f);
            b=MenuVisuals.At(transform,"Distant river mist",-450,410,2200,400);
            fogB=b.gameObject.AddComponent<RawImage>();
            fogB.texture=fogA.texture;fogB.raycastTarget=false;fogB.color=new Color(.35f,.48f,.57f,.09f);
        }
        void Update()
        {
            if(PlayerProfile.P.eco)return;
            float time=Time.unscaledTime;
            a.anchoredPosition=new Vector2(-110+Mathf.Sin(time*.023f)*160,-rectTransform.rect.height*.61f);
            b.anchoredPosition=new Vector2(-420+Mathf.Sin(time*.017f+1)*210,-rectTransform.rect.height*.52f);
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var bounds=rectTransform.rect;
            var shade=new Color(.01f,.018f,.024f,.91f);
            mesh.AddVert(new Vector2(bounds.xMin,bounds.yMin),shade,Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMin,bounds.yMax),shade,Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMin+bounds.width*.68f,bounds.yMax),Color.clear,Vector2.zero);
            mesh.AddVert(new Vector2(bounds.xMin+bounds.width*.68f,bounds.yMin),Color.clear,Vector2.zero);
            mesh.AddTriangle(0,1,2);mesh.AddTriangle(0,2,3);
            if(PlayerProfile.P.eco)return;
            float time=Time.unscaledTime;
            for(int i=0;i<drops.Length;i++)
            {
                float y=(drops[i].y-time*(.014f+(i%4)*.003f))%1;
                if(y<0)y++;
                float x=(drops[i].x+time*.012f)%1;
                Vector2 p=new Vector2(bounds.xMin+x*bounds.width,bounds.yMin+y*bounds.height);
                float length=1+i%3;
                var c=new Color(1,.85f,.63f,x<.46f?.025f:.21f);
                int start=mesh.currentVertCount;
                mesh.AddVert(p,c,Vector2.zero);
                mesh.AddVert(p+Vector2.right*2,c,Vector2.zero);
                mesh.AddVert(p+new Vector2(2,length),c,Vector2.zero);
                mesh.AddVert(p+new Vector2(0,length),c,Vector2.zero);
                mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
            }
        }
    }
}
