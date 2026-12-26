using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EscapeFromSahur
{
    // Geometry is shared between instances. Editor previews never serialize into Manor.
    [ExecuteAlways]
    public sealed partial class SwampMap : MonoBehaviour
    {
        public Vector3 cottage=new(0,0,2),parkedCar=new(7,0,-8);
        public Vector3 brickBuilding=new(-12.4f,0,-1);
        public Vector3 wellPosition=new(9.65f,0,10.95f);
        const float GroundExtent=30;
        const float Section=2.6f, HalfWidth=5.5f*Section, Entrance=-13;
        const int ExtraLeft=2;
        const float LeftFence=-HalfWidth-ExtraLeft*Section;
        readonly Dictionary<int,List<(Mesh mesh,Material mat,int leaf)>> models=new();
        readonly List<Object> owned=new();
        Transform yard;
        Transform gate;
        readonly Dictionary<Collider,Wardrobe> wardrobes=new();
        bool physics;

        internal Wardrobe tutorialCloset;
        internal sealed class Wardrobe
        {
            public Transform root,left,right;
            public bool bed;

            public void Open(float angle)
            {
                if(bed) return;
                left.localRotation=Quaternion.Euler(0,-angle,0);
                right.localRotation=Quaternion.Euler(0,angle,0);
            }
        }

        internal Wardrobe FindWardrobe(RaycastHit hit,Vector3 feet)
        {
            if(hit.distance>1.8f || !wardrobes.TryGetValue(hit.collider,out var cabinet)) return null;
            var local=cabinet.root.InverseTransformPoint(feet);
            if(cabinet.bed) return Mathf.Abs(local.y)<.22f && Mathf.Abs(local.z)<.94f &&
                Mathf.Abs(local.x)>.59f ? cabinet:null;
            return Vector3.Dot(hit.normal,cabinet.root.forward)>.9f &&
                Mathf.Abs(local.x)<.72f && Mathf.Abs(local.y)<.22f && local.z>.48f
                ?cabinet:null;
        }

        void PlaceWardrobe(Vector3 position,float yaw)
        {
            var root=Node("Старинный шкаф",yard,position,yaw);
            var cabinet=new Wardrobe{
                root=root,
                left=Node("Левая петля",root,new Vector3(-.437f,0,.252f)),
                right=Node("Правая петля",root,new Vector3(.437f,0,.252f))
            };
            foreach(var part in Read(11))
            {
                var parent=part.leaf==1?cabinet.left:part.leaf==3?cabinet.right:root;
                var offset=parent==root?Vector3.zero:-parent.localPosition;
                Visual(Node(part.leaf==0?"Корпус":"Створка",parent,offset),part.mesh,part.mat);
            }
            if(!physics) return;
            var box=root.gameObject.AddComponent<BoxCollider>();
            box.center=new Vector3(0,1.07f,0);
            box.size=new Vector3(1.02f,2.14f,.54f);
            wardrobes.Add(box,cabinet);
            if(tutorialCloset==null) tutorialCloset=cabinet;
        }

        internal bool IsGateLeaf(HingeJoint joint) =>
            gate && joint && joint.transform.parent==gate;

        internal bool CrossedGate(Vector3 before,Vector3 after)
        {
            var a=gate.InverseTransformPoint(before);
            var b=gate.InverseTransformPoint(after);
            if(a.z<0 || b.z>=0) return false;
            float x=Mathf.Lerp(a.x,b.x,a.z/(a.z-b.z));
            return Mathf.Abs(x)<1.22f && b.y<.55f;
        }

        internal Vector3 GateCenter=>gate.position;

        void OnEnable()
        {
            if(Application.IsPlaying(gameObject)) return;
            var config=GetComponent<PrototypeScreen>();
            if(config && config.showMap) Build(false);
        }

        Transform Node(string label,Transform parent,Vector3 position=default,float yaw=0)
        {
            var o=new GameObject(label);
            if(!Application.IsPlaying(gameObject)) o.hideFlags=HideFlags.DontSave;
            o.transform.SetParent(parent,false);
            o.transform.localPosition=position;
            o.transform.localRotation=Quaternion.Euler(0,yaw,0);
            return o.transform;
        }

        static Material Surface(string key)
        {
            var material=Resources.Load<Material>("Swamp/Materials/"+key);
            if(!material) throw new FileNotFoundException("Missing Swamp material: "+key);
            return material;
        }

        List<(Mesh mesh,Material mat,int leaf)> Read(int id)
        {
            if(models.TryGetValue(id,out var cached)) return cached;
            var result=models[id]=new();
            var materials=new Dictionary<int,Material>();
            using var stream=new MemoryStream(Resources.Load<TextAsset>("Swamp/"+id).bytes);
            using var reader=new BinaryReader(stream);
            while(stream.Position<stream.Length)
            {
                int key=reader.ReadInt32(),count=reader.ReadInt32(),length=reader.ReadInt32();
                var points=new Vector3[count];
                var uv=new Vector2[count];
                var indices=new int[length];
                for(int i=0;i<count;i++)
                {
                    points[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                }
                for(int i=0;i<length;i++) indices[i]=reader.ReadUInt16();
                var mesh=new Mesh{name=$"Swamp {id}/{key}",vertices=points,uv=uv,triangles=indices};
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                owned.Add(mesh);
                if(!materials.TryGetValue(key/10,out var mat)) materials[key/10]=mat=Surface((id==28?5:id)+"_"+key/10);
                result.Add((mesh,mat,key%10));
            }
            return result;
        }

        void Visual(Transform t,Mesh mesh,Material mat)
        {
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }

        void Place(int id,string label,Vector3 position,float yaw)
        {
            var site=Node(label,yard,position,yaw);
            if(id==7) gate=site;
            Transform panel=null,handles=null;
            foreach(var part in Read(id))
            {
                bool movable=part.leaf is 1 or 3 || id==16 && part.leaf==4;
                var t=Node(movable?"Дверь "+part.leaf:part.mat.name,site);
                Visual(t,part.mesh,part.mat);
                if(id==9 || id==17)
                {
                    if(movable) panel=t;
                    if(part.leaf==2)
                    {
                        handles=t;
                        continue;
                    }
                }
                if(!physics) continue;
                if(movable) Door(t,part.mesh.bounds,id,part.leaf);
                else if(id==6)
                {
                    if(part.mat==Surface("6_1"))
                    {
                        var fence=t.gameObject.AddComponent<BoxCollider>();
                        fence.center=new Vector3(0,.95f,0);
                        fence.size=new Vector3(Section,1.9f,.12f);
                    }
                }
                else if(id==12 || id==13)
                {
                    var box=t.gameObject.AddComponent<BoxCollider>();
                    box.center=part.mesh.bounds.center;
                    box.size=part.mesh.bounds.size;
                }
                else if(id==3)
                {
                    var box=t.gameObject.AddComponent<BoxCollider>();
                    box.center=new Vector3(0,.69f,0);
                    box.size=new Vector3(1.71f,1.38f,4.14f);
                }
                else
                {
                    var mesh=part.mesh;
                    if(id==5 || id==7 || id==9 || id==17)
                    {
                        // Collide with thin surfaces from both sides.
                        var faces=mesh.triangles;
                        var both=new int[faces.Length*2];
                        for(int i=0;i<faces.Length;i++) both[i]=both[both.Length-1-i]=faces[i];
                        mesh=new Mesh{vertices=mesh.vertices,triangles=both};
                        owned.Add(mesh);
                    }
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
                }
            }
            if(handles && panel) handles.SetParent(panel,false);
        }

        static void Door(Transform t,Bounds bounds,int id,int leaf)
        {
            var o=t.gameObject;
            var box=o.AddComponent<BoxCollider>();
            box.center=bounds.center;
            box.size=new Vector3(bounds.size.x-.05f,bounds.size.y-.06f,id==7?.08f:.07f);
            if(id==16)
            {
                box.center=new Vector3(bounds.center.x,bounds.center.y,bounds.min.z+.045f);
                box.size=new Vector3(bounds.size.x-.025f,bounds.size.y-.015f,.065f);
            }
            if(id==17) box.size=new Vector3(bounds.size.x-.055f,bounds.size.y-.045f,.035f);
            var body=o.AddComponent<Rigidbody>();
            body.useGravity=false;
            body.mass=bounds.size.x*12;
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            body.centerOfMass=box.center;
            bool right=leaf==3;
            var hinge=o.AddComponent<HingeJoint>();
            hinge.axis=Vector3.up;
            hinge.anchor=new Vector3(right?bounds.max.x:bounds.min.x,box.center.y,box.center.z);
            // The brick door swings out into the yard, clear of the recessed frame.
            bool positive=right && id!=9;
            float limit=id==21?88:100;
            hinge.limits=new JointLimits{min=positive?0:-limit,max=positive?limit:0,contactDistance=1};
            hinge.useLimits=true;
            hinge.spring=new JointSpring{spring=body.mass*40,damper=body.mass*9,targetPosition=0};
            hinge.useSpring=true;
        }

        internal static float OpenAngle(HingeJoint door)=>
            door.limits.max>0?Mathf.Min(93,door.limits.max-1):Mathf.Max(-93,door.limits.min+1);

        void MarshPlants()
        {
            // Folded, arching leaves. Inner blades stand taller than the outer ring.
            var points=new List<Vector3>();
            var faces=new List<int>();
            for(int i=0;i<23;i++)
            {
                var rotation=Quaternion.Euler(0,i*137.5f,0);
                float spread=(i%7)/6f;
                float height=.82f-.36f*spread+.07f*Mathf.Sin(i*2);
                for(int k=0;k<=6;k++)
                {
                    float t=k/6f;
                    float width=.003f+.032f*Mathf.Sin(Mathf.PI*(.12f+.88f*t));
                    var center=new Vector3(.045f*Mathf.Sin(i)*t,
                        height*t-.24f*spread*t*t*t-.015f,
                        spread*.08f+(.1f+.34f*spread)*t*t);
                    int row=points.Count;
                    points.Add(rotation*(center-Vector3.right*width));
                    points.Add(rotation*(center+Vector3.forward*width*.42f));
                    points.Add(rotation*(center+Vector3.right*width));
                    if(k==0) continue;
                    for(int j=row;j<row+2;j++)
                    {
                        faces.AddRange(new[]{j-3,j,j+1,j-3,j+1,j-2});
                    }
                }
            }
            var mesh=new Mesh{name="Осока"};
            mesh.SetVertices(points);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            owned.Add(mesh);
            var mat=new Material(Surface("8_0").shader){name="Листья осоки"};
            mat.SetColor("_BaseColor",new Color(.31f,.41f,.16f));
            mat.SetFloat("_Cull",0);
            mat.SetFloat("_Smoothness",.27f);
            owned.Add(mat);
            Visual(Node("Осока",yard,new Vector3(-7,0,-5),74),mesh,mat);
            var clump=Node("Осока",yard,new Vector3(9,0,-3),157);
            clump.localScale=new Vector3(1.2f,.78f,1.2f);
            Visual(clump,mesh,mat);
        }

        void HallFurniture()
        {
            // Keep the doorway at the near end clear and align the four fronts.
            foreach(int side in new[]{-1,1})
            {
                Place(13,"Высокий шкаф",cottage+new Vector3(-.17f,0,1.1f+side*1.17f),-90);
                Place(12,"Тумба",cottage+new Vector3(-.28f,0,1.1f+side*.37f),-90);
            }
        }

        void Perimeter()
        {
            Place(7,"Ворота",new Vector3(0,0,Entrance),0);
            for(int i=-5-ExtraLeft;i<=5;i++)
            {
                float offset=i*Section;
                if(i!=0) Place(6,"Забор",new Vector3(offset,0,Entrance),0);
                Place(6,"Забор",new Vector3(offset,0,Entrance+2*HalfWidth),180);
                if(i< -5) continue;
                Place(6,"Забор",new Vector3(LeftFence,0,Entrance+HalfWidth+offset),90);
                Place(6,"Забор",new Vector3(HalfWidth,0,Entrance+HalfWidth+offset),-90);
            }
        }

        void Benches()
        {
            var byBrick=Node("Скамейка у кирпичного здания",yard,new Vector3(-12,0,-5.7f),-105);
            var byWell=Node("Скамейка у колодца",yard,new Vector3(5.9f,0,13.6f),-38);
            foreach(var part in Read(19))
            {
                var bench=part.leaf==1?byBrick:byWell;
                var t=Node(part.mat.name,bench);
                Visual(t,part.mesh,part.mat);
                if(physics) t.gameObject.AddComponent<MeshCollider>().sharedMesh=part.mesh;
            }
        }

        void Well()
        {
            var root=Node("Заброшенный колодец",yard,wellPosition);
            var soil=Surface("20_1");
            foreach(var part in Read(20))
            {
                if(part.mat!=soil)
                {
                    Visual(Node("Колодец",root),part.mesh,part.mat);
                    continue;
                }

                // Continue the yard texture over the slope under the GLB's feathered soil.
                var slope=Instantiate(part.mesh);
                owned.Add(slope);
                slope.name="Склон";
                var points=slope.vertices;
                var uv=new Vector2[points.Length];
                for(int i=0;i<points.Length;i++)
                {
                    var p=wellPosition+points[i];
                    uv[i]=new Vector2(.5f+p.x/(2*GroundExtent),.5f+p.z/(2*GroundExtent));
                }
                slope.uv=uv;
                slope.RecalculateTangents();
                var hill=Node("Горка",root);
                Visual(hill,slope,Surface("8_0"));
                if(physics) hill.gameObject.AddComponent<MeshCollider>().sharedMesh=slope;
                Visual(Node("Почва у колодца",root,Vector3.up*.003f),part.mesh,soil);
            }
        }

        void Ground(string material)
        {
            var ground=Node("Мокрая земля",yard);
            var m=Surface(material);

            var mesh=new Mesh{name="Болото",
                vertices=new[]{new Vector3(-GroundExtent,0,-GroundExtent),new Vector3(-GroundExtent,0,GroundExtent),
                    new Vector3(GroundExtent,0,GroundExtent),new Vector3(GroundExtent,0,-GroundExtent)},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},
                triangles=new[]{0,1,2,0,2,3}};
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            owned.Add(mesh);
            Visual(ground,mesh,m);
            if(!physics) return;
            var floor=ground.gameObject.AddComponent<BoxCollider>();
            floor.center=Vector3.down*.1f;
            floor.size=new Vector3(2*GroundExtent,.2f,2*GroundExtent);
            void Boundary(float x,float z,float width,float depth)
            {
                var edge=Node("Граница",yard,new Vector3(x,2,z)).gameObject.AddComponent<BoxCollider>();
                edge.size=new Vector3(width,4,depth);
            }
            const float left=LeftFence-1.7f, right=HalfWidth+1.7f;
            Boundary(left,0,1,38);
            Boundary(right,0,1,38);
            Boundary((left+right)/2,18,right-left,1);
            Boundary((left+right)/2,-18,right-left,1);
        }

        internal void Backdrop()
        {
            yard=Node("Фон",transform);
            Ground("8_0");
            Place(0,"Дом",-Vector3.forward*6,0);
        }

        internal void Build(bool playing)
        {
            Clear();
            physics=playing;
            yard=Node("Болото",transform);
            Ground("8_0");
            NightHouse();
            Place(9,"Кирпичное здание",brickBuilding,-90);
            Fixtures();
            Kitchen();
            Pictures();
            Benches();
            Well();
            Place(17,"Уличный туалет",new Vector3(-13,0,11.5f),155);
            PlaceWardrobe(brickBuilding+new Vector3(-4.48f,0,0),90);
            PlaceWardrobe(new Vector3(11,0,Entrance+.52f),0);
            MarshPlants();
            Perimeter();
            Place(3,"Лада 2103",parkedCar,-19);
            var sun=Node("Лунный свет",yard).gameObject.AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(39,-38,0);
            sun.color=new Color(.54f,.69f,1);
            sun.intensity=.42f;
            if(!playing) return;
            sun.shadows=PlayerProfile.P.eco?LightShadows.None:LightShadows.Soft;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.sun=sun;
            RenderSettings.reflectionIntensity=.08f;
            RenderSettings.ambientLight=new Color(.115f,.15f,.23f)*(.55f+.09f*PlayerProfile.P.brightness);
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.034f,.053f,.095f);
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=7;
            RenderSettings.fogEndDistance=32;
            var camera=GetComponentInChildren<Camera>();
            var sky=new Material(Resources.Load<Shader>("Swamp/NightSky"));
            owned.Add(sky);
            sky.SetVector("_MoonDir",-sun.transform.forward);
            RenderSettings.skybox=sky;
            camera.clearFlags=CameraClearFlags.Skybox;
            camera.backgroundColor=RenderSettings.fogColor;
            Physics.SyncTransforms();
            if(PrototypeScreen.modeId!="ghost") yard.gameObject.AddComponent<SwampPatrol>().Begin(this,GetComponent<PrototypeScreen>().finish);
        }

        void OnDisable()=>Clear();
        void Clear()
        {
            void Release(Object item)
            {
                if(!item) return;
                if(Application.IsPlaying(gameObject)) Destroy(item);
                else DestroyImmediate(item);
            }
            if(yard) Release(yard.gameObject);
            foreach(var item in owned) Release(item);
            owned.Clear();
            models.Clear();
            tutorialCloset=null;
            wardrobes.Clear();
            drawers.Clear();
        }
    }
}
