using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EscapeFromSahur
{
    // Geometry is shared between instances. Editor previews never serialize into Manor.
    [ExecuteAlways]
    public sealed class SwampMap : MonoBehaviour
    {
        public Vector3 houseA=new(-9,0,9),houseB=new(-10,0,-9),barn=new(9,0,9),
            garage=new(10,0,-8),car=new(2,0,-7);
        readonly Dictionary<int,List<(Mesh mesh,Material mat,int leaf)>> models=new();
        readonly List<Object> owned=new();
        Transform yard;
        bool physics;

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
                if(!materials.TryGetValue(key/10,out var mat)) materials[key/10]=mat=Surface(id+"_"+key/10);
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
            foreach(var part in Read(id))
            {
                var t=Node(part.leaf==0?part.mat.name:"Дверь "+part.leaf,site);
                Visual(t,part.mesh,part.mat);
                if(!physics) continue;
                if(part.leaf!=0) Door(t,part.mesh.bounds,id,part.leaf);
                else if(id==3)
                {
                    var box=t.gameObject.AddComponent<BoxCollider>();
                    box.center=new Vector3(0,.69f,0);
                    box.size=new Vector3(1.71f,1.38f,4.14f);
                }
                else
                {
                    var mesh=part.mesh;
                    if(id==1)
                    {
                        // The garage walls are single planes. Make the inside solid too.
                        var faces=mesh.triangles;
                        var both=new int[faces.Length*2];
                        for(int i=0;i<faces.Length;i++) both[i]=both[both.Length-1-i]=faces[i];
                        mesh=new Mesh{vertices=mesh.vertices,triangles=both};
                        owned.Add(mesh);
                    }
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
                }
            }
        }

        static void Door(Transform t,Bounds bounds,int id,int leaf)
        {
            var o=t.gameObject;
            var box=o.AddComponent<BoxCollider>();
            box.center=bounds.center;
            box.size=new Vector3(bounds.size.x-.05f,bounds.size.y-.06f,id==2?.115f:.065f);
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
            bool positive=right || id==2 || leaf==4;
            hinge.limits=new JointLimits{min=positive?0:-100,max=positive?100:0,contactDistance=1};
            hinge.useLimits=true;
            hinge.spring=new JointSpring{spring=body.mass*40,damper=body.mass*9,targetPosition=0};
            hinge.useSpring=true;
        }

        void Ground()
        {
            var ground=Node("Мокрая земля",yard);
            var m=Surface("4_0");

            var mesh=new Mesh{name="Болото",
                vertices=new[]{new Vector3(-30,0,-30),new Vector3(-30,0,30),new Vector3(30,0,30),new Vector3(30,0,-30)},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},
                triangles=new[]{0,1,2,0,2,3}};
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            owned.Add(mesh);
            Visual(ground,mesh,m);
            if(!physics) return;
            var floor=ground.gameObject.AddComponent<BoxCollider>();
            floor.center=Vector3.down*.1f;
            floor.size=new Vector3(60,.2f,60);
            for(int i=0;i<4;i++)
            {
                var edge=Node("Граница",yard,default,i*90).gameObject.AddComponent<BoxCollider>();
                edge.center=new Vector3(0,2,26);
                edge.size=new Vector3(54,4,1);
            }
        }

        internal void Backdrop()
        {
            yard=Node("Фон",transform);
            Ground();
            Place(0,"Дом",-Vector3.forward*6,0);
        }

        internal void Build(bool playing)
        {
            Clear();
            physics=playing;
            yard=Node("Болото",transform);
            Ground();
            Place(0,"Дом у сарая",houseA,146);
            Place(0,"Дом у въезда",houseB,47);
            Place(2,"Сарай",barn,26);
            Place(1,"Гараж",garage,-72);
            Place(3,"Лада 2103",car,-19);
            var sun=Node("Вечерний свет",yard).gameObject.AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(31,-46,0);
            sun.color=new Color(1,.86f,.69f);
            sun.intensity=1.35f;
            if(!playing) return;
            sun.shadows=PlayerProfile.P.eco?LightShadows.None:LightShadows.Soft;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.58f,.66f,.69f)*(.55f+.09f*PlayerProfile.P.brightness);
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(.42f,.51f,.51f);
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=9;
            RenderSettings.fogEndDistance=36;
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
        }
    }
}
