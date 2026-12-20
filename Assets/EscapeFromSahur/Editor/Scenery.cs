using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace EscapeFromSahur.Editor
{
    // One UV palette shared by rigid body parts, props and room details.
    internal sealed class Scenery
    {
        readonly List<Vector3> vertices=new();
        readonly List<int> triangles=new();
        readonly List<Vector2> uv=new();
        static Material surface;
        static readonly string[] colors={"18171B","413131","794830","B97B45","E5B665","ECDDBD","2B474B","79A09B",
            "384B61","84B3C5","C7DFE3","AC4733","A17656","626568","3F2922","E19B33"};

        internal static void Palette()
        {
            var atlas=new Texture2D(1024,1024,TextureFormat.RGB24,true){name="Tide enamel"};
            var pixels=new Color32[1024*1024];
            var random=new System.Random(89);
            for(int i=0;i<16;i++)
            {
                ColorUtility.TryParseHtmlString("#"+colors[i],out var baseColor);
                for(int y=0;y<256;y++) for(int x=0;x<256;x++)
                {
                    float patina=.89f+.08f*Mathf.PerlinNoise(x*.032f,y*.04f)+.065f*(float)random.NextDouble();
                    if((x+3*y)%193==0 && random.NextDouble()>.5) patina*=.64f;
                    pixels[(i/4*256+y)*1024+i%4*256+x]=baseColor*patina;
                }
            }
            atlas.SetPixels32(pixels);
            atlas.Apply(true,true);
            AssetDatabase.CreateAsset(atlas,Path("Enamel"));
            surface=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Flood patina"};
            surface.SetTexture("_BaseMap",atlas);
            surface.SetFloat("_Smoothness",.27f);
            AssetDatabase.CreateAsset(surface,AssetDatabase.GenerateUniqueAssetPath("Assets/EscapeFromSahur/Generated/Patina.mat"));
        }
        static string Path(string id)=>AssetDatabase.GenerateUniqueAssetPath("Assets/EscapeFromSahur/Generated/"+id+".asset");
        void Face(int color,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int k=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            var origin=new Vector2(color%4*.25f+.012f,color/4*.25f+.012f);
            uv.Add(origin); uv.Add(origin+Vector2.right*.226f);
            uv.Add(origin+Vector2.one*.226f); uv.Add(origin+Vector2.up*.226f);
        }
        internal void Slab(int color,float x,float y,float z,float w,float h,float depth,float tilt=0,float yaw=0,float pitch=0)
        {
            var q=Quaternion.Euler(pitch,yaw,tilt);
            var p=new Vector3(x,y,z);
            var a=q*Vector3.right*w*.5f;
            var b=q*Vector3.up*h*.5f;
            var c=q*Vector3.forward*depth*.5f;
            void Pair(Vector3 u,Vector3 v,Vector3 n)
            {
                Face(color,p+n-u-v,p+n+u-v,p+n+u+v,p+n-u+v);
                Face(color,p-n-u-v,p-n-u+v,p-n+u+v,p-n+u-v);
            }
            Pair(a,b,c); Pair(b,c,a); Pair(c,a,b);
        }
        internal void Turn(int color,float x,float y,float z,float bottom,float top,float height,int sides=12,float depth=1,float pitch=0)
        {
            var q=Quaternion.Euler(pitch,0,0);
            var a=new Vector3(x,y,z)-q*Vector3.up*(height*.5f);
            var b=a+q*Vector3.up*height;
            Vector3 Axis(int i)
            {
                float t=2*Mathf.PI*i/sides;
                return q*new Vector3(Mathf.Sin(t),0,Mathf.Cos(t)*depth);
            }
            for(int i=0;i<sides;i++)
            {
                var u=Axis(i); var v=Axis(i+1);
                Face(color,a+u*bottom,a+v*bottom,b+v*top,b+u*top);
                Face(color,a,a+v*bottom,a+u*bottom,a);
                Face(color,b,b+u*top,b+v*top,b);
            }
        }
        internal Mesh Bake(string id)
        {
            var mesh=new Mesh{name=id};
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.SetUVs(0,uv);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if(id.EndsWith("_Fittings") || id.EndsWith("_Console") || id.EndsWith("_Shore"))
                Unwrapping.GenerateSecondaryUVSet(mesh);
            AssetDatabase.CreateAsset(mesh,Path(id));
            vertices.Clear(); triangles.Clear(); uv.Clear();
            return mesh;
        }
        internal Transform Finish(Transform parent,string id,Vector3 position)
        {
            var o=new GameObject(id);
            o.transform.SetParent(parent,false);
            o.transform.localPosition=position;
            o.AddComponent<MeshFilter>().sharedMesh=Bake(parent.name.Split(' ')[0]+"_"+id);
            o.AddComponent<MeshRenderer>().sharedMaterial=surface;
            return o.transform;
        }

        internal static void Items(PrototypeScreen config)
        {
            var m=new Scenery();
            config.finish=surface;
            config.props=new Mesh[6];
            m.Turn(5,0,0,0,.068f,.068f,.23f);
            foreach(int s in new[]{-1,1})
            {
                m.Turn(4,0,.115f*s,0,.08f,.08f,.048f);
                m.Slab(3,0,.158f*s,0,.065f,.055f,.022f);
            }
            m.Slab(11,0,0,.068f,.052f,.085f,.01f);
            config.props[0]=m.Bake("Porcelain");
            m.Turn(0,0,0,0,.074f,.074f,.32f,8);
            for(int i=-3;i<=3;i++) m.Turn(i%2==0?11:3,0,i*.029f,0,.114f,.114f,.027f,8);
            foreach(int s in new[]{-1,1}) m.Turn(13,0,s*.119f,0,.138f,.138f,.022f,8);
            config.props[1]=m.Bake("Copper");
            m.Slab(3,0,0,0,.04f,.28f,.04f);
            m.Slab(15,.062f,.12f,0,.16f,.046f,.06f);
            m.Slab(13,-.058f,-.12f,0,.142f,.046f,.048f);
            m.Turn(14,.126f,.065f,0,.032f,.032f,.13f,8);
            config.props[2]=m.Bake("Crank");
            m.Slab(13,0,-.038f,0,.053f,.291f,.038f);
            m.Slab(15,0,-.054f,0,.065f,.153f,.05f);
            foreach(int s in new[]{-1,1}) m.Slab(10,.057f*s,.119f,0,.052f,.117f,.05f,-24*s);
            m.Slab(10,0,.077f,0,.115f,.047f,.05f);
            config.props[3]=m.Bake("Spanner");
            m.Turn(6,0,0,0,.08f,.08f,.264f);
            m.Turn(7,0,.09f,0,.081f,.081f,.07f);
            m.Turn(4,0,.148f,0,.04f,.04f,.032f);
            m.Slab(5,0,0,.08f,.08f,.02f,.01f);
            m.Slab(5,0,0,.081f,.02f,.08f,.01f);
            config.props[4]=m.Bake("Cell");
            m.Turn(8,0,0,0,.108f,.108f,.278f);
            m.Turn(5,0,0,0,.109f,.109f,.113f);
            foreach(int s in new[]{-1,1}) m.Turn(10,0,s*.14f,0,.115f,.115f,.018f);
            config.props[5]=m.Bake("Tin");
        }

        internal static void Hunter(Transform model,bool glass)
        {
            var m=new Scenery();
            float hips=glass?.81f:.96f;
            for(int side=-1;side<=1;side+=2)
            {
                m.Turn(0,0,-hips*.5f,0,.067f,.112f,hips*.95f,8);
                m.Turn(glass?8:2,0,-hips*.7f,0,.093f,.082f,.31f,8);
                m.Slab(0,0,-hips+.072f,.056f,.172f,.135f,.32f);
                m.Finish(model,"Leg"+side,new Vector3(side*.136f,hips,0));
            }
            if(glass)
            {
                m.Turn(0,0,.97f,0,.285f,.198f,1.14f,10,.79f);
                for(int i=0;i<14;i++)
                {
                    float a=360f*i/14;
                    var point=Quaternion.Euler(0,a,0)*Vector3.forward*.245f;
                    m.Slab(i%3==0?9:8,point.x,.92f,point.z,.119f,1.15f+(i%4)*.068f,.038f,5,a,-8);
                    m.Slab(10,point.x,1.44f,point.z,.028f,.208f,.051f,5,a,-8);
                }
                m.Finish(model,"Mantle",Vector3.zero);
                m.Turn(8,0,-.07f,0,.098f,.178f,.215f,16,1.1f);
                m.Turn(10,0,.065f,0,.178f,.15f,.08f,16,1.1f);
                m.Turn(9,0,.145f,0,.15f,.062f,.08f,16);
                m.Slab(0,0,.015f,.187f,.206f,.037f,.021f);
                m.Finish(model,"Mask",new Vector3(0,1.765f,0));
            }
            else
            {
                m.Turn(14,0,1.315f,-.065f,.21f,.31f,.776f,12,.76f);
                m.Turn(1,0,1.725f,0,.29f,.119f,.22f,12,.72f);
                m.Turn(3,0,2,0,.226f,.143f,.37f,16);
                m.Turn(4,0,1.823f,0,.275f,.246f,.06f,16);
                m.Turn(1,0,2.211f,0,.159f,.075f,.083f,16);
                m.Turn(3,0,2.267f,0,.075f,.046f,.062f);
                m.Slab(0,0,2.01f,.185f,.255f,.047f,.037f);
                m.Slab(2,-.08f,1.57f,.155f,.091f,.68f,.05f,34);
                for(int i=0;i<4;i++) m.Slab(4,-.23f+i*.093f,1.79f-i*.137f,.183f,.037f,.037f,.018f);
                m.Finish(model,"Harness",Vector3.zero);
                m.Turn(3,0,0,0,.145f,.098f,.29f,16);
                m.Turn(4,0,-.185f,0,.209f,.14f,.09f,16);
                m.Turn(1,0,-.239f,0,.215f,.21f,.023f,16);
                m.Turn(4,0,-.277f,0,.05f,.036f,.063f,8);
                m.Finish(model,"Chest",new Vector3(0,1.412f,.205f));
            }
            foreach(int s in new[]{-1,1})
            {
                m.Turn(glass?8:2,0,-.195f,0,.065f,.108f,.401f,8);
                m.Turn(glass?10:4,0,-.399f,0,.085f,.084f,.064f,8);
                m.Turn(glass?8:12,0,-.604f,.025f,.057f,.075f,.356f,8);
                m.Slab(glass?9:1,0,-.823f,.047f,.125f,.124f,.094f);
                for(int f=0;f<4;f++)
                {
                    float x=(f-1.5f)*.04f;
                    m.Slab(glass?10:3,x,-.965f,.065f,.032f,.187f,.038f,x*125,0,-12);
                    m.Slab(glass?8:2,x*1.17f,-1.082f,.114f,.029f,.105f,.034f,0,0,-37);
                }
                var limb=m.Finish(model,"Arm"+s,new Vector3(s*(glass?.254f:.327f),glass?1.52f:1.689f,0));
                var wrist=new GameObject("Hand").transform;
                wrist.SetParent(limb,false); wrist.localPosition=new Vector3(0,-.82f,.047f);
            }
            foreach(string id in new[]{"Eyes","Emitter"})
            {
                var anchor=new GameObject(id).transform;
                anchor.SetParent(model,false);
                anchor.localPosition=new Vector3(0,id=="Eyes"?(glass?1.78f:2.01f):1.34f,.19f);
            }
        }
    }
}
