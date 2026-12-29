using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace EscapeFromSahur
{
    // Geometry is shared between instances. Editor previews never serialize into Manor.
    [ExecuteAlways]
    public sealed partial class SwampMap : MonoBehaviour
    {
        internal float OutdoorLight=>PrototypeScreen.modeId is "easy" or "normal" ? HouseLight : .45f;
        static readonly Color GuideMist=new Color(.205f,.255f,.295f);
        public Vector3 cottage=new(0,0,2);
        public Vector3 brickBuilding=new(-12.4f,0,-1);
        public Vector3 wellPosition=new(9.65f,0,10.95f);
        const float GroundExtent=30;
        const float Section=2.6f, Entrance=-19.5f;
        const int West=9,East=8,SideCount=16;
        const float LeftFence=-(West+.5f)*Section,RightFence=(East+.5f)*Section;
        // Double the previous 13 by 11 sections, retaining the gate width.
        const float Depth=2*13*11*Section/(West+East+1);
        const float Back=Entrance+Depth;
        readonly Dictionary<int,List<(Mesh mesh,Material mat,int leaf)>> models=new();
        readonly List<Renderer> fineDetails=new();
        Transform cageDecor;
        Camera gameCamera;
        bool lowDetail;
        float detailCheck;
        bool compactModels;

        void Detail(Transform piece)
        {
            if(physics)fineDetails.Add(piece.GetComponent<Renderer>());
        }

        internal void ApplyDetail(Camera camera)
        {
            gameCamera=camera;
            lowDetail=GameGraphics.Lightweight;
            foreach(var item in fineDetails)if(item)item.enabled=!lowDetail;
            if(RenderSettings.skybox)
            {
                if(lowDetail)RenderSettings.skybox.EnableKeyword("SWAMP_LOW");
                else RenderSettings.skybox.DisableKeyword("SWAMP_LOW");
            }
            if(cageDecor)cageDecor.gameObject.SetActive(true);
            detailCheck=0;
            camera.farClipPlane=lowDetail?14f:17f;
        }

        internal void CullDetails()
        {
            if(!lowDetail || Time.time<detailCheck || !cageDecor || !gameCamera)return;
            detailCheck=Time.time+.2f;
            var delta=gameCamera.transform.position-cageDecor.position;
            // Only the figures and balloons are grouped here. The cages, light,
            // dresser, loot, navigation and colliders remain in the world.
            bool visible=delta.sqrMagnitude<(cageDecor.gameObject.activeSelf?100f:81f);
            if(visible!=cageDecor.gameObject.activeSelf)cageDecor.gameObject.SetActive(visible);
        }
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
            internal Drawer pocket;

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
            cabinet.pocket=new Drawer{cabinet=root,hideout=true};
            RegisterTray(cabinet.pocket,new Vector3(.25f,.26f,.08f),false);
            if(tutorialCloset==null) tutorialCloset=cabinet;
        }

        internal Vector3 GateCenter=>gate.position;
        internal Transform GuideTrap()=>Model(69,yard,cottage+new Vector3(-3.9f,Up+.008f,1.58f));
        internal Transform GuidePanel=>yard.Find("Электрощит");

        void OnEnable()
        {
            if(Application.IsPlaying(gameObject)) return;
            var config=GetComponent<PrototypeScreen>();
            if(config && config.showMap)
            {
                var preview=Build(false);
                while(preview.MoveNext()) { }
            }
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

        readonly Dictionary<string,Material> surfaces=new();
        Material Surface(string key)
        {
            if(surfaces.TryGetValue(key,out var existing) && existing)return existing;
            var material=Resources.Load<Material>("Swamp/Materials/"+key);
            if(!material) throw new FileNotFoundException("Missing Swamp material: "+key);
            surfaces[key]=material;
            return material;
        }

        List<(Mesh mesh,Material mat,int leaf)> Read(int id)
        {
            if(models.TryGetValue(id,out var cached)) return cached;
            var result=models[id]=new();
            var materials=new Dictionary<int,Material>();
            var lite=compactModels && id is 18 or 25 or 33 or 46 or 47 or 60 or 61 or 62 or 63 or 64 or 72 or 73;
            var asset=lite?Resources.Load<TextAsset>("Swamp/"+id+"_lite"):null;
            if(!asset)asset=Resources.Load<TextAsset>("Swamp/"+id);
            using var stream=new MemoryStream(asset.bytes);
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
                if(!materials.TryGetValue(key/10,out var mat)) materials[key/10]=mat=Surface((id==28?5:id)+"_"+key/10);
                if(mat.IsKeywordEnabled("_NORMALMAP"))mesh.RecalculateTangents();
                // These props use separate primitive colliders and no CPU mesh deformation.
                // Upload here also covers the clock first loaded after the map is built.
                if(physics && id is >=69 and <=73)mesh.UploadMeshData(true);
                owned.Add(mesh);
                result.Add((mesh,mat,key%10));
            }
            return result;
        }

        void Visual(Transform t,Mesh mesh,Material mat)
        {
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }

        // Only merge direct, rigidly attached cube pieces of one material.
        // Drawer fronts and door leaves remain separate moving parents.
        readonly List<CombineInstance> pieces=new();
        readonly List<MeshRenderer> pieceRenderers=new();
        void BatchBlocks(Transform root,Material material)
        {
            if(!physics)return;
            if(!cubeMesh)cubeMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var cube=cubeMesh;
            if(!cube || !cube.isReadable)return;
            pieces.Clear();
            pieceRenderers.Clear();
            for(int i=0;i<root.childCount;i++)
            {
                var part=root.GetChild(i);
                if(!part.TryGetComponent<MeshFilter>(out var filter) || filter.sharedMesh!=cube ||
                   !part.TryGetComponent<MeshRenderer>(out var renderer) || renderer.sharedMaterial!=material ||
                   !renderer.enabled)continue;
                pieces.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(
                    part.localPosition,part.localRotation,part.localScale)});
                pieceRenderers.Add(renderer);
            }
            if(pieces.Count<2)return;
            var merged=new Mesh{name="Детали "+root.name};
            merged.CombineMeshes(pieces.ToArray());
            owned.Add(merged);
            Visual(Node("Обшивка",root),merged,material);
            foreach(var renderer in pieceRenderers)renderer.enabled=false;
        }

        void Place(int id,string label,Vector3 position,float yaw)
        {
            var site=Node(label,yard,position,yaw);
            if(id==13)
            {
                site.localRotation*=Quaternion.Euler(0,180,0);
                Storage(site,.84f,2.12f,.6f,true);
                return;
            }
            if(id==7) gate=site;
            if(id==9)
            {
                workshopFloor=TimberFloor(site,new Vector3(0,WorkshopDeck,2.60f),3.64f,5.14f,16);
                CeilingFixture(site,new Vector3(0,2.43f,2.56f),4.6f,2.1f);
            }
            if(id==17)
            {
                hutFloor=TimberFloor(site,new Vector3(0,.08f,.007f),1.54f,2.09f,7);
                HangingBulb(site,new Vector3(0,2.56f,.1f),2.16f,3.6f,4.1f);
            }
            Transform panel=null,handles=null;
            Material hutTimber=null;
            foreach(var part in Read(id))
            {
                bool movable=part.leaf is 1 or 3 || id==16 && part.leaf==4;
                var t=Node(movable?"Дверь "+part.leaf:part.mat.name,site);
                var surface=part.mat;
                if(id==17 && surface==Surface("17_0"))
                {
                    // The single-sided timber has outward normals even on its interior.
                    if(!hutTimber)
                    {
                        hutTimber=new Material(surface);
                        owned.Add(hutTimber);
                        hutTimber.EnableKeyword("_EMISSION");
                        hutTimber.SetTexture("_EmissionMap",surface.GetTexture("_BaseMap"));
                        hutTimber.SetColor("_EmissionColor",new Color(.23f,.18f,.13f));
                    }
                    surface=hutTimber;
                }
                Visual(t,part.mesh,surface);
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
                if(movable)
                {
                    Door(t,part.mesh.bounds,id,part.leaf);
                    if(id==16)
                    {
                        if(part.leaf==4)freezerDoor=t.GetComponent<HingeJoint>();
                        else fridgeDoor=t.GetComponent<HingeJoint>();
                    }
                }
                else if(id==6)
                {
                    if(part.mat==Surface("6_1"))
                    {
                        var fence=t.gameObject.AddComponent<BoxCollider>();
                        fence.center=new Vector3(0,.95f,0);
                        fence.size=new Vector3(Section,1.9f,.12f);
                    }
                }
                else if(id==16)FridgeCase(t);
                else if(id==12 || id==13)
                {
                    var box=t.gameObject.AddComponent<BoxCollider>();
                    box.center=part.mesh.bounds.center;
                    box.size=part.mesh.bounds.size;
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

        void Door(Transform t,Bounds bounds,int id,int leaf)
        {
            var o=t.gameObject;
            var box=o.AddComponent<BoxCollider>();
            box.center=bounds.center;
            box.size=new Vector3(bounds.size.x-.05f,bounds.size.y-.06f,id==7?.08f:.07f);
            if(id==21)box.size=new Vector3(bounds.size.x-.05f,bounds.size.y-.025f,.054f);
            if(id==7)
            {
                // Leave the post and hinge pin outside the moving collision box.
                box.center+=Vector3.right*(leaf==3?-.065f:.065f);
                box.size-=Vector3.right*.13f;
            }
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
            float limit=id==21?88:id==7?70:100;
            hinge.limits=new JointLimits{min=positive?0:-limit,max=positive?limit:0,contactDistance=1};
            hinge.useLimits=true;
            hinge.spring=new JointSpring{spring=body.mass*(id==7?110:40),damper=body.mass*(id==7?14:9),targetPosition=0};
            hinge.useSpring=true;
            // The workshop (9) and outhouse (17) already include their own handles.
            if(id is 21 or 36)
            {
                var wood=Surface("21_22");
                var pin=box.center+Vector3.right*((right?-1:1)*(box.size.x*.5f-.105f));
                foreach(int side in new[]{-1,1})
                {
                    Block(t,pin+Vector3.forward*(side*.052f),new Vector3(.057f,.17f,.044f),wood);
                    Block(t,pin+Vector3.forward*(side*.09f),new Vector3(.035f,.04f,.072f),wood);
                    Block(t,pin+new Vector3(right?.058f:-.058f,0,side*.13f),new Vector3(.17f,.042f,.047f),wood);
                }
                BatchBlocks(t,wood);
            }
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
            // Batch low shoots in small groups to retain local frustum culling.
            var rng=new System.Random(427);
            for(int start=0;start<bushes.Count;start+=6)
            {
                var shoots=new List<CombineInstance>();
                for(int i=start;i<Mathf.Min(start+6,bushes.Count);i++)
                for(int j=0;j<3;j++)
                {
                    var rot=Quaternion.Euler(0,rng.Next(360),0);
                    var pos=bushes[i].localPosition+rot*Vector3.forward*(.45f+.75f*(float)rng.NextDouble());
                    pos.y=0;
                    shoots.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(pos,rot,
                        new Vector3(.66f,.19f+.33f*(float)rng.NextDouble(),.66f))});
                }
                var strip=new Mesh{name="Низкая трава"};
                strip.CombineMeshes(shoots.ToArray());
                owned.Add(strip);
                var patch=Node("Трава у кустов",yard);
                Visual(patch,strip,mat);
                Detail(patch);
            }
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
            for(int i=-West;i<=East;i++)
            {
                float offset=i*Section;
                if(i!=0) Place(6,"Забор",new Vector3(offset,0,Entrance),0);
                Place(6,"Забор",new Vector3(offset,0,Back),180);
            }
            for(int i=0;i<SideCount;i++)
            {
                float z=Entrance+(i+.5f)*Depth/SideCount;
                Place(6,"Забор",new Vector3(LeftFence,0,z),90);
                Place(6,"Забор",new Vector3(RightFence,0,z),-90);
            }
        }

        void GrassPatches()
        {
            // Pick from open ground, leaving the gate, porches and well clear.
            Vector2[] sites={
                new(-21,-4),new(-21,3),new(-19,10),new(-20,17),new(-13,18),
                new(-8,14),new(-5,18),new(2,18),new(10,18),new(12,9),
                new(16,8),new(14,5),new(11,1),new(10,-6),new(10,-13),
                new(17,-17),new(6,-16),new(4,-9),new(-3,-6),new(-7,-12),
                new(-9,-16),new(-10,6),new(-5,-16),new(1,-12)
            };
            var random=physics?new System.Random():new System.Random(41);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            var verts=new List<Vector3>();
            var uv=new List<Vector2>();
            var tris=new List<int>();
            for(int i=0;i<sites.Length;i++)
            {
                int pick=random.Next(i,sites.Length);
                var p=sites[pick];
                sites[pick]=sites[i];
                int count=random.Next(4,7);
                for(int j=0;j<count;j++)
                {
                    var center=new Vector3(p.x+Range(-1,1),.012f,p.y+Range(-1,1));
                    var rot=Quaternion.Euler(0,Range(0,360),0);
                    var x=rot*Vector3.right*Range(1.25f,2.4f);
                    var z=rot*Vector3.forward*Range(1.15f,1.95f);
                    int n=verts.Count;
                    verts.AddRange(new[]{center-x-z,center-x+z,center+x+z,center+x-z});
                    uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
                    tris.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                }
            }
            var mesh=new Mesh{name="Островки травы"};
            mesh.SetVertices(verts);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(tris,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            owned.Add(mesh);
            var patch=Node("Трава",yard);
            Visual(patch,mesh,Surface("41_0"));
            Detail(patch);
        }

        void ScatterLitter()
        {
            // Jitter within clear patches, away from thresholds and the gate swings.
            Vector2[] patches={
                new(-22.8f,-4.8f),new(-18.9f,-3.6f),new(-15.8f,2.4f),
                new(-22.7f,8.5f),new(-17.2f,14.4f),new(-9.4f,11.3f),
                new(-15.3f,20.5f),new(-3.7f,20.6f),new(10.3f,20.5f),
                new(13.4f,11.6f),new(20.3f,6.1f),new(16.7f,3.8f),
                new(20.7f,-7.3f),new(15.1f,-15.7f),new(7.5f,-17.8f),
                new(-6.3f,-17.9f),new(-8.1f,-5.7f),new(9.9f,7.3f)
            };
            var random=new System.Random(8347);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            var parts=Read(40);
            for(int i=0;i<patches.Length;i++)
            {
                int pick=random.Next(i,patches.Length);
                var p=patches[pick];
                patches[pick]=patches[i];
                var at=new Vector3(p.x+Range(-.32f,.32f),0,p.y+Range(-.32f,.32f));
                var pile=Node("Мусор",yard,at,Range(0,360));
                pile.localScale=Vector3.one*Range(.82f,1.08f);
                foreach(var part in parts)
                    if(part.leaf==i%9) Visual(Node(part.mat.name,pile),part.mesh,part.mat);
            }
        }

        void Benches()
        {
            var byBrick=Node("Скамейка у кирпичного здания",yard,new Vector3(-12,0,-5.7f),-105);
            var byWell=Node("Скамейка у колодца",yard,new Vector3(7.6f,0,15.25f),-38);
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
            if(physics)
            {
                for(int i=0;i<4;i++)
                    Box(Node("Каменное основание",root,Vector3.zero,i*45),
                        Vector3.up*1.12f,new Vector3(1.48f,1.9f,.61f));
                foreach(int side in new[]{-1,1})
                    Box(root,new Vector3(0,1.53f,side*.73f),new Vector3(.19f,1.99f,.21f));
            }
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
            const float left=LeftFence-1.7f, right=RightFence+1.7f;
            Boundary(left,0,1,Depth+12);
            Boundary(right,0,1,Depth+12);
            Boundary((left+right)/2,Back+2,right-left,1);
            Boundary((left+right)/2,Entrance-4,right-left,1);
        }

        internal void Backdrop()
        {
            yard=Node("Фон",transform);
            Ground("8_0");
            Place(0,"Дом",-Vector3.forward*6,0);
        }

        // Model 71 uses a 1.2 scale. Local y=0 is the continuous porch and room floor.
        internal static readonly Vector3 GazeboCenter=new(16.7f,.30f,17.4f);
        readonly Transform[] gazeboRacks=new Transform[2];
        Transform gazebo;
        void BuildGazebo()
        {
            gazebo=Node("Беседка",yard,GazeboCenter);
            Model(71,gazebo,Vector3.down*.36f);
            if(physics)
            {
                Box(gazebo,new Vector3(0,-.16f,-1.02f),new Vector3(7.2f,.32f,7.56f));
                Box(gazebo,new Vector3(1.68f,-.225f,-5.37f),new Vector3(1.42f,.15f,1.14f));
                foreach(float side in new[]{-1f,1f})
                    Box(gazebo,new Vector3(side*3.54f,1.44f,.36f),new Vector3(.12f,2.88f,4.8f));
                Box(gazebo,new Vector3(0,1.44f,2.7f),new Vector3(7.2f,2.88f,.12f));
                // Leave the doorway clear between the jambs at x=1.14 and 2.22.
                Box(gazebo,new Vector3(-1.23f,1.44f,-1.95f),new Vector3(4.74f,2.88f,.18f));
                Box(gazebo,new Vector3(2.91f,1.44f,-1.95f),new Vector3(1.38f,2.88f,.18f));
                Box(gazebo,new Vector3(1.68f,2.64f,-1.95f),new Vector3(1.08f,.50f,.18f));
                foreach(float x in new[]{-2.88f,-1.2f,.48f,2.4f})
                    Box(gazebo,new Vector3(x,1.4f,-4.26f),new Vector3(.14f,2.8f,.14f));
                Box(gazebo,new Vector3(-3.78f,1.6f,1.01f),new Vector3(.88f,3.2f,.9f));
            }
            gazeboRacks[0]=MetalRack(gazebo,new Vector3(-2.05f,0,2.33f));
            gazeboRacks[1]=MetalRack(gazebo,new Vector3(.05f,0,2.33f));
            PlaceWardrobe(GazeboCenter+new Vector3(-3.12f,0,-.72f),90);
            PlaceWardrobe(GazeboCenter+new Vector3(3.12f,0,.78f),-90);
            HangingBulb(gazebo,new Vector3(0,4.6f,.2f),2.52f,5.6f,3.2f);
        }

        internal System.Collections.IEnumerator Build(bool playing)
        {
            Clear();
            physics=playing;
            compactModels=playing && (GameGraphics.Current!=GameGraphics.Ultra || GameGraphics.CompactActor);
            yard=Node("Болото",transform);
            Ground("8_0");
            GrassPatches();
            yield return null;
            NightHouse();
            yield return null;
            Garage();
            SpareCabinets();
            Place(9,"Кирпичное здание",brickBuilding,-90);
            yield return null;
            Fixtures();
            Kitchen();
            yield return null;
            BirthdayRoom();
            yield return null;
            YardDetails();
            Pictures();
            Benches();
            Well();
            Place(17,"Уличный туалет",new Vector3(-13,0,11.5f),155);
            var hut=yard.Find("Уличный туалет");
            hutShelf=Node("Полка туалета",hut,new Vector3(0,1.52f,-.825f));
            Block(hutShelf,Vector3.zero,new Vector3(1.28f,.04f,.39f),Surface("21_22"));
            if(physics)Box(hutShelf,Vector3.zero,new Vector3(1.28f,.04f,.39f));
            PlaceWardrobe(brickBuilding+new Vector3(-4.48f,WorkshopDeck+.004f,0),90);
            if(playing)PlaceWardrobe(cottage+new Vector3(4.16f,Down,-5.85f),-90);
            if(playing && PrototypeScreen.modeId is ("hard" or "nightmare"))
            {
                PlaceWardrobe(new Vector3(LeftFence+.36f,.02f,-1),90);
                if(PrototypeScreen.modeId=="nightmare")
                {
                    PlaceWardrobe(new Vector3(8,.02f,Entrance+.4f),0);
                    PlaceWardrobe(new Vector3(-7,.02f,Back-.4f),180);
                }
            }
            yield return null;
            BuildGazebo();
            MarshPlants();
            ScatterLitter();
            Perimeter();
            var sun=Node("Лунный свет",yard).gameObject.AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(39,-38,0);
            sun.color=new Color(.54f,.69f,1);
            sun.intensity=playing ? .26f*OutdoorLight : .13f;
            if(!playing) yield break;
            sun.shadows=GameGraphics.Shadows;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.sun=sun;
            RenderSettings.reflectionIntensity=.08f;
            RenderSettings.ambientLight=OutdoorLight*new Color(.095f,.126f,.19f)*(.55f+.09f*PlayerProfile.P.brightness);
            RenderSettings.fog=true;
            RenderSettings.fogColor=GuideMist;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=1.35f;
            RenderSettings.fogEndDistance=8.5f;
            var camera=GetComponentInChildren<Camera>();
            var sky=new Material(Resources.Load<Shader>("Swamp/NightSky"));
            owned.Add(sky);
            sky.SetVector("_MoonDir",-sun.transform.forward);
            RenderSettings.skybox=sky;
            camera.clearFlags=CameraClearFlags.Skybox;
            camera.backgroundColor=RenderSettings.fogColor;
            yield return null;
            if(PrototypeScreen.modeId is not ("free" or "ghost")) BuildEscape();
            else BuildSecrets();
            FillTrays();
            Physics.SyncTransforms();
            CacheRoomLights();
            yield return null;
            if(PrototypeScreen.modeId!="ghost")
            {
                var patrol=yard.gameObject.AddComponent<SwampPatrol>().Begin(this,GetComponent<PrototypeScreen>().finish);
                while(patrol.MoveNext())yield return patrol.Current;
            }
            else
            {
                var uploads=UploadGeometry();
                while(uploads.MoveNext())yield return null;
            }
        }

        // Upload shared meshes once, including rooms outside the starting view.
        // Retain CPU access for animated meshes and later interactions.
        internal System.Collections.IEnumerator UploadGeometry()
        {
            double deadline=Time.realtimeSinceStartupAsDouble+.003;
            foreach(var asset in owned)
            {
                if(asset is not Mesh mesh || !mesh.isReadable)continue;
                mesh.UploadMeshData(false);
                if(Time.realtimeSinceStartupAsDouble<deadline)continue;
                yield return null;
                deadline=Time.realtimeSinceStartupAsDouble+.003;
            }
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
            fineDetails.Clear();
            roomLights=null;
            partitions.Clear();
            cageDecor=null;
            gameCamera=null;
            surfaces.Clear();
            keyHead=keyBlade=null;
            tutorialCloset=null;
            wardrobes.Clear();
            drawers.Clear();
            movingDrawers.Clear();
            storage.Clear();
            trays.Clear();
            lootSites.Clear();
            lockerPin=null;
            coldShelf=null;
            coldDoor=fridgeDoor=freezerDoor=null;
            trayItems.Clear();
            looseDoors.Clear();
            cabinetItems.Clear();
            glints.Clear();
            highlightedMaterials.Clear();
            cubeMesh=null;
            sparklingItems.Clear();
            sparkleMesh=null;
            sparkleMaterial=null;
        }
    }
}
