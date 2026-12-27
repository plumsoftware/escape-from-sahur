using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        void BirthdayRoom()
        {
            // Face the entrance across the room. The model's toes point towards -Z.
            var room=Node("День рождения",yard,cottage+new Vector3(4.4f,Down,7.53f),42);
            var pivot=Node("Подвес",room,Vector3.up*2.87f);
            var dancer=Node("Балерина",pivot,Vector3.down*2.49f);
            Vector3 Pose(Vector3 v)
            {
                if(v.y>1.21f)
                {
                    // Blend the eye sockets into the same curved surface as the lids.
                    float u=(Mathf.Abs(v.x)-.16f)/.115f;
                    float h=(v.y-1.58f)/.103f;
                    float weight=Mathf.Clamp01((1.32f-u*u-h*h)/.45f);
                    if(v.z<-.19f && weight>0)
                        v.z=Mathf.Lerp(v.z,SwampBirthday.FaceDepth(u,h),weight);
                    var neck=new Vector3(0,1.23f,0);
                    return neck+Quaternion.Euler(-30,0,0)*(v-neck);
                }
                if(v.y<1.035f || Mathf.Abs(v.x)<.115f)return v;
                float sign=Mathf.Sign(v.x);
                var shoulder=new Vector3(.135f*sign,1.115f,0);
                return shoulder+Quaternion.Euler(0,0,sign*58)*(v-shoulder);
            }
            foreach(var p in Read(46))
            {
                var mesh=Instantiate(p.mesh);
                owned.Add(mesh);
                var points=mesh.vertices;
                for(int i=0;i<points.Length;i++)points[i]=Pose(points[i]);
                mesh.vertices=points;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Visual(Node("Фигура",dancer),mesh,p.mat);
            }
            var lash=Finish(new Color(.04f,.016f,.012f));
            var skin=Finish(new Color(.91f,.705f,.525f));
            var eyes=Node("Веки",dancer,Vector3.up*1.23f);
            eyes.localRotation=Quaternion.Euler(-30,0,0);
            Mesh Eyelid(int side)
            {
                var lid=new Mesh{name="Веко"};
                owned.Add(lid);
                var eye=Node(side>0?"Закрытый глаз":"Прикрытый глаз",eyes);
                eye.gameObject.AddComponent<MeshFilter>().sharedMesh=lid;
                eye.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{skin,lash};
                SwampBirthday.ShapeLid(lid,side);
                return lid;
            }
            Eyelid(1);
            var halfLid=Eyelid(-1);

            if(physics) Box(room,Vector3.up*1.3f,new Vector3(.58f,1.88f,.59f));
            var wrists=new Transform[2];
            var chains=new Transform[2];
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                var chain=Node("Цепь",room,new Vector3(side*.93f,2.88f,0));
                chains[i]=chain;
                foreach(var p in Read(47)) Visual(Node("Звено",chain),p.mesh,p.mat);
                var wrist=Node("Запястье",dancer,Pose(new Vector3(side*.574f,1.098f,0)));
                SwampBirthday.Attach(chain,wrist);
                wrists[i]=wrist;
            }
            var table=Node("Праздничный стол",yard,cottage+new Vector3(4.46f,Down,6.03f),90);
            foreach(var p in Read(48)) Visual(Node("Стол",table),p.mesh,p.mat);
            if(physics) Box(table,Vector3.up*.39f,new Vector3(.78f,.79f,1.45f));
            var cake=Node("Торт",table,new Vector3(0,.795f,-.08f),45);
            foreach(var p in Read(49)) Visual(Node("Торт",cake),p.mesh,p.mat);

            Material Wax(Color color,float emission)
            {
                var m=new Material(Surface("8_0").shader);
                m.SetColor("_BaseColor",color);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",color*emission);
                owned.Add(m);
                return m;
            }
            var wax=Wax(new Color(1,.77f,.41f),.52f);
            var fire=Wax(new Color(1,.42f,.055f),5);
            // Reuse the built-in rounded geometry without adding physics objects.
            var sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            Transform Bead(Transform parent,Vector3 pos,Vector3 scale,Material material)
            {
                var t=Node("Воск",parent,pos);
                t.localScale=scale;
                Visual(t,sphere,material);
                return t;
            }
            var candle=Node("Свеча",cake,Vector3.up*.402f);
            candle.localScale=new Vector3(.031f,.092f,.031f);
            Visual(candle,Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"),wax);
            Block(cake,Vector3.up*.503f,new Vector3(.006f,.024f,.006f),lash);
            var flames=new[]{Bead(cake,Vector3.up*.537f,new Vector3(.028f,.068f,.028f),fire)};
            var glow=Node("Свет свечи",cake,Vector3.up*.59f).gameObject.AddComponent<Light>();
            glow.type=LightType.Point;
            glow.color=new Color(1,.49f,.17f);
            glow.range=3.45f;
            glow.intensity=2.3f;
            if(physics) room.gameObject.AddComponent<SwampBirthday>().Bind(pivot,chains,wrists,flames,glow,HouseLight,halfLid);
        }
    }

    public sealed class SwampBirthday : MonoBehaviour
    {
        // Coordinates in the original, untilted head of model 46.
        internal static float FaceDepth(float u,float h)
            =>-.302f+.05f*u*u*u-.017f*h*h-.004f*h;

        const int Segments=24;
        Mesh halfLid;
        readonly Vector3[] movingLid=new Vector3[(Segments+1)*4];
        float lastTwitch;

        static void LidPoints(Vector3[] points,int side,float twitch)
        {
            for(int i=0;i<=Segments;i++)
            {
                float u=2f*i/Segments-1;
                float arc=Mathf.Sqrt(Mathf.Max(0,1-u*u));
                float line=side>0 ? -.21f*arc*arc : (.06f+twitch)*arc;
                for(int row=0;row<4;row++)
                {
                    float h=row switch
                    {
                        0=>side>0 ? -arc : line-.055f*arc,
                        1=>line-.055f*arc,
                        2=>line+.055f*arc,
                        _=>arc
                    };
                    points[4*i+row]=new Vector3(side*(.16f+.115f*u),.35f+.103f*h,
                        FaceDepth(u,h)-.004f);
                }
            }
        }

        internal static void ShapeLid(Mesh mesh,int side)
        {
            var points=new Vector3[(Segments+1)*4];
            LidPoints(points,side,0);
            mesh.vertices=points;
            mesh.subMeshCount=2;
            var skin=new System.Collections.Generic.List<int>();
            var lashes=new System.Collections.Generic.List<int>();
            for(int i=0;i<Segments;i++)
            for(int row=side>0?0:1;row<3;row++)
            {
                int a=4*i+row;
                var indices=row==1?lashes:skin;
                indices.AddRange(side>0 ? new[]{a,a+1,a+4,a+4,a+1,a+5}
                                        : new[]{a,a+4,a+1,a+4,a+5,a+1});
            }
            mesh.SetTriangles(skin,0);
            mesh.SetTriangles(lashes,1);
            mesh.RecalculateNormals();
        }

        Transform pivot;
        Transform[] chains,wrists,flames;
        Light glow;
        float brightness;

        internal void Bind(Transform p,Transform[] links,Transform[] hands,Transform[] fire,Light light,float factor,Mesh lid)
        {
            halfLid=lid; pivot=p; chains=links; wrists=hands; flames=fire; glow=light;brightness=factor;
        }

        internal Transform[] SwapWrists(Transform[] next,bool showDancer)
        {
            var previous=wrists;
            wrists=next;
            pivot.gameObject.SetActive(showDancer);
            for(int i=0;i<2;i++)Attach(chains[i],wrists[i]);
            return previous;
        }

        internal static void Attach(Transform chain,Transform wrist)
        {
            var delta=wrist.position-chain.position;
            chain.rotation=Quaternion.FromToRotation(Vector3.up,delta);
            chain.localScale=new Vector3(.7f,delta.magnitude+.016f,.7f);
        }

        void Update()
        {
            float t=Time.time;
            float pulse=Mathf.Repeat(t,3.7f);
            float twitch=pulse<.32f ? -.048f*Mathf.Sin(39f*pulse)*Mathf.Sin(Mathf.PI*pulse/.32f) : 0;
            if(twitch!=lastTwitch)
            {
                LidPoints(movingLid,-1,twitch);
                halfLid.vertices=movingLid;
                halfLid.RecalculateNormals();
                lastTwitch=twitch;
            }
            pivot.localRotation=Quaternion.Euler(1.65f*Mathf.Sin(t*2.12f),0,0);
            flames[0].localScale=new Vector3(.028f,.066f+.011f*Mathf.Sin(t*17),.028f);
            glow.intensity=(1.65f+Mathf.PerlinNoise(t*7,2)*1.25f)*brightness;
        }

        void LateUpdate()
        {
            for(int i=0;i<2;i++)Attach(chains[i],wrists[i]);
        }
    }
}
