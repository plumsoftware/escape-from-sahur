using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        const float Down=.76f,Up=3.915f;
        internal static readonly Vector3 SofaCenter=new(6f,Down,4.18f);
        internal static Vector3 SofaSeat=>SofaCenter+Vector3.back*.51f;
        internal Vector3 BedroomStart=>cottage+new Vector3(-2.44f,Up+.06f,1.35f);
        static readonly Vector3 Porch=new(-2.19f,.542f,-1.53f);
        internal Vector3 PorchCenter=>transform.TransformPoint(cottage+Porch);
        internal Vector3 HallStart=>cottage+new Vector3(4.54f,Down+.04f,2.25f);
        // South of the two hall doors at z=-.31. The room extends to z=-6.8.
        static readonly Vector3 CageRow=new(1.25f,Down,-5.45f);
        internal Vector3 CagePatrolStop=>cottage+CageRow+Vector3.forward*1.35f;
        internal static bool InCageRoom(Vector3 p)=>p.y>.68f && p.y<4.75f &&
            p.x>-.8f && p.x<4.55f && p.z>=-6.82f && p.z<=-.3f;

        Material DoorWood()
        {
            // One small mipmapped texture for the entire house, no per-door images.
            const int w=96,h=192;
            var pixels=new Color32[w*h];
            var rng=new System.Random(184);
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                int plank=x/24;
                float dx=x-61,dy=(y-69)*.43f;
                float knot=Mathf.Sqrt(dx*dx+dy*dy);
                float grain=x+.93f*Mathf.Sin(y*.057f+plank)+.53f*Mathf.Sin(y*.13f+x*.07f)
                    +Mathf.Sign(dx)*3.3f*Mathf.Exp(-knot*.18f);
                float value=.76f+.08f*Mathf.Sin(1.8f*grain)+.075f*Mathf.Sin(.71f*grain)
                    +.09f*(float)rng.NextDouble()-.068f*(plank%2);
                if(knot<7)value=knot<2.4f?.29f:value+.16f*Mathf.Sin(3*knot);
                if(x%24==0)value=.29f;
                if(x%24==1)value+=.17f;
                pixels[y*w+x]=new Color(.61f*value,.392f*value,.237f*value);
            }
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,true){name="Доски"};
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            owned.Add(tex);
            var material=Finish(Color.white);
            material.SetTexture("_BaseMap",tex);
            material.SetFloat("_Cull",0);
            return material;
        }

        void NightHouse()
        {
            var home=Node("Старый особняк",yard,cottage);
            foreach(var part in Read(21))
            {
                if(part.leaf==1)
                {
                    var wood=DoorWood();
                    var slab=Instantiate(part.mesh);
                    owned.Add(slab);
                    var vertices=slab.vertices;
                    var uv=new Vector2[vertices.Length];
                    for(int i=0;i<uv.Length;i++)uv[i]=new Vector2(vertices[i].x+.5f,vertices[i].y);
                    slab.uv=uv;
                    // The panel is in unit coordinates. Scale only its visual child.
                    var trim=Surface("21_38");
                    void Panel(float x,float floor,float z,float yaw,float width,bool right=false,float height=2.18f,bool paired=false)
                    {
                        var frame=Node("Коробка двери",home,new Vector3(x,floor,z),yaw);
                        foreach(int side in new[]{-1,1})
                        {
                            if(paired && side!=(right?1:-1))continue;
                            Block(frame,new Vector3(side*(width*.5f+.045f),height*.5f,0),
                                new Vector3(.098f,height+.04f,.148f),trim);
                        }
                        float cap=paired?.16f:.082f;
                        float extra=paired?.095f:.19f;
                        float offset=paired?(right?.0475f:-.0475f):0;
                        Block(frame,new Vector3(offset,height+.022f+cap*.5f,0),new Vector3(width+extra,cap,.148f),trim);
                        Block(frame,new Vector3(0,.0125f,0),new Vector3(width,.025f,.11f),trim);
                        BatchBlocks(frame,trim);
                        var hinge=Node("Дверь особняка",home,new Vector3(x,floor+.025f,z),yaw);
                        var panel=Node("Полотно",hinge);
                        panel.localScale=new Vector3(width,height,1);
                        Visual(panel,slab,wood);
                        if(physics) Door(hinge,new Bounds(Vector3.up*(height*.5f),new Vector3(width-.07f,height,.055f)),21,right?3:1);
                    }
                    Panel(-2.17f,Down,-.32f,180,1.19f,false,2.28f);
                    Panel(-.07f,Down,-.31f,180,1.05f,true,2.20f,true);
                    Panel(.98f,Down,-.31f,180,1.05f,false,2.20f,true);
                    Panel(1.87f,Down,.85f,90,1.04f,true,2.20f,true);
                    Panel(1.87f,Down,1.89f,90,1.04f,false,2.20f,true);
                    Panel(1.09f,Down,3.59f,0,.98f);
                    Panel(-5.71f,Down,3.59f,0,1.02f,true);
                    Panel(2.65f,Down,5.16f,180,.99f);
                    Panel(1.87f,Down,6.39f,90,1.02f);
                    Panel(-4.23f,Down,9.10f,-90,1.01f);
                    Panel(1.87f,Down,9.28f,-90,1.05f,true);
                    Panel(1.24f,Up,3.59f,180,.98f,true);
                    Panel(-5.71f,Up,3.59f,180,1.02f);
                    Panel(2.03f,Up,4.36f,90,1.01f);
                    Panel(3.8f,Up,5.14f,0,1.01f);
                    Panel(1.22f,Up,6.66f,0,1.01f);
                    Panel(.49f,Up,9.525f,90,1.01f,true);
                    Panel(.49f,Up,5.90f,-90,1.01f);
                    Panel(8.46f,Up,1.34f,-90,1.01f);
                    Panel(-4.72f,Up,-1.74f,19,1.01f);
                    continue;
                }
                var t=Node(part.mat.name,home);
                var visible=part.mesh;
                // The trim shares the ceiling plane at 3.6314 m above the birthday room.
                // Lower both sides of the trim only, keeping the collision mesh intact.
                if(part.mat==Surface("21_7") || part.mat==Surface("21_13"))
                {
                    visible=Instantiate(part.mesh);
                    owned.Add(visible);
                    var vertices=visible.vertices;
                    for(int i=0;i<vertices.Length;i++)
                    {
                        var v=vertices[i];
                        if(v.x>1.9f && v.z>5f && v.z<8.6f && Mathf.Abs(v.y-3.6314f)<.001f)
                            vertices[i].y-=.015f;
                    }
                    visible.vertices=vertices;
                    visible.RecalculateBounds();
                }
                Visual(t,visible,part.mat);
                if(physics && part.mat!=Surface("21_25"))
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh=part.mesh;
            }
            // Landing between the two stone steps and the raised entrance.
            var porch=Node("Крыльцо",home,Porch);
            var landing=new Mesh {name="Площадка",
                vertices=new[]{new Vector3(-1.09f,0,-1.10f),new Vector3(-1.09f,0,1.11f),
                    new Vector3(1.09f,0,1.11f),new Vector3(1.09f,0,-1.10f)},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},triangles=new[]{0,1,2,0,2,3}};
            landing.RecalculateNormals();
            landing.RecalculateTangents();
            owned.Add(landing);
            Visual(porch,landing,Surface("21_38"));
            if(physics) Box(porch,Vector3.down*.27f,new Vector3(2.18f,.54f,2.2f));
            // Continue the rear landing over the gaps between the original joists.
            void Step(float x,float z,float height,float width,float depth)
            {
                var step=Node("Заднее крыльцо",home,new Vector3(x,height*.5f,z));
                var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.transform.SetParent(step,false);
                block.transform.localScale=new Vector3(width,height,depth);
                block.GetComponent<Renderer>().sharedMaterial=Surface("21_38");
                block.GetComponent<Collider>().enabled=physics;
            }
            Step(3.82f,9.72f,.713f,3.69f,2.27f);
            Step(3.82f,11.06f,.48f,1.74f,.42f);
            Step(3.82f,11.48f,.24f,1.74f,.42f);

            void Prop(int id,string label,float x,float y,float z,float yaw,Vector3 size)
            {
                var root=Node(label,home,new Vector3(x,y,z),yaw);
                if(id==22){Storage(root,size.x,size.y,size.z,true);return;}
                foreach(var p in Read(id))
                    if(p.leaf==0) Visual(Node(p.mat.name,root),p.mesh,p.mat);
                if(physics && id==25)
                {
                    // The pickup must sit outside the cushion collider.
                    Box(root,new Vector3(0,.16f,.08f),new Vector3(2.36f,.32f,1.02f));
                    Box(root,new Vector3(0,.39f,-.43f),new Vector3(2.36f,.78f,.24f));
                }
                else if(physics) Box(root,Vector3.up*(size.y*.5f),size);
                if(physics && id==23)
                    wardrobes.Add(root.GetComponent<BoxCollider>(),new Wardrobe{root=root,bed=true});
            }
            void Bed(float x,float z,float yaw)=>Prop(23,"Больничная кровать",x,Up,z,yaw,new Vector3(1.17f,.83f,1.96f));
            void Chair(float x,float z,float yaw)=>Prop(24,"Кресло",x,Down,z,yaw,new Vector3(.94f,.94f,.9f));
            Bed(-5.65f,.91f,0);
            Bed(-3.13f,8.94f,180);
            PlaceWardrobe(cottage+new Vector3(-2.88f,Up,3.1f),180);
            PlaceWardrobe(cottage+new Vector3(-1.04f,Up,10.36f),180);
            PlaceWardrobe(cottage+new Vector3(4.91f,Down,-.62f),90);
            Prop(25,"Продавленный диван",SofaCenter.x,SofaCenter.y,SofaCenter.z,180,new Vector3(2.38f,.76f,1.15f));
            Chair(7.37f,1.05f,55);
            Chair(5.58f,.52f,-16);
            Place(10,"Журнальный стол",cottage+new Vector3(6.65f,Down,2.31f),90);
            Prop(22,"Стеклянный сервант",3.42f,Down,.27f,180,new Vector3(.9f,1.65f,.65f));
            Prop(22,"Сервант в спальне",-.25f,Up,.26f,180,new Vector3(.9f,1.65f,.65f));
            Place(13,"Этажерка",cottage+new Vector3(-6.08f,Down,.58f),90);
            Place(13,"Этажерка",cottage+new Vector3(-6.08f,Down,5.8f),90);
            Dresser(home,new Vector3(-5.97f,Down,1.7f),90);
            Dresser(home,new Vector3(-3.96f,Up,.25f),0);
            Dresser(home,new Vector3(-2.09f,Up,10.44f),180);
            Dresser(home,new Vector3(7.8f,Down,3.12f),-90);
            VaseTable(home,new Vector3(3.55f,Down,1.14f));
            VaseTable(home,new Vector3(-4.42f,Up,1.36f));
            VaseTable(home,new Vector3(-4.82f,Down,6.45f));
            Place(10,"Письменный стол",cottage+new Vector3(2.69f,Up,1.94f),0);
            Place(13,"Книжный шкаф",cottage+new Vector3(4.18f,Up,.8f),0);
            foreach(var p in Read(25))
            {
                if(p.leaf!=1) continue;
                void Debris(Vector3 at,float yaw,float scale)
                {
                    var pile=Node("Обломки",yard,at,yaw);
                    pile.localScale=Vector3.one*scale;
                    var b=p.mesh.bounds;
                    Visual(Node("Старый хлам",pile,new Vector3(-b.center.x,-b.min.y,-b.center.z)),p.mesh,p.mat);
                }
                Debris(cottage+new Vector3(7.53f,Down,4.35f),12,.59f);
            }
            // Face the double doors. The entire group is in the room beyond the hall.
            var play=Node("Комната с клетками",home,CageRow,180);
            cageDecor=Node("Фигурки и шарики",play);
            HangingBulb(play,new Vector3(0,4.758f-Down,-.86f),2.79f,4.8f,2.7f);
            var wire=Finish(new Color(.23f,.18f,.12f));
            for(int i=0;i<3;i++)
            {
                float y=i==1?1.52f:1.26f;
                var cage=Model(65,play,new Vector3((i-1)*1.03f,y,0));
                const float ceiling=4.758f-Down;
                Block(cage,Vector3.up*((ceiling-y+.65f)/2),new Vector3(.014f,ceiling-y-.65f,.014f),wire);
                if(physics)Box(cage,Vector3.zero,new Vector3(.85f,1.24f,.85f));
                var toy=Model(i==0?62:i==1?64:63,cage,i==0?new Vector3(0,-.38f,0):
                    i==1?new Vector3(0,-.259f,-.21f):new Vector3(0,-.397f,0));
                if(i==2)toy.localRotation=Quaternion.Euler(0,0,90);
                toy.SetParent(cageDecor,true);
                if(physics)toy.gameObject.AddComponent<SwampToy>().Bind(i,GetComponentInChildren<Camera>().transform);
            }
            for(int i=0;i<2;i++)
            {
                var anchor=Node("Нить",cageDecor,new Vector3(-2.24f+i*.61f,0,-.96f));
                Block(anchor,Vector3.up*.69f,new Vector3(.006f,1.38f,.006f),wire);
                Model(60+i,anchor,Vector3.up*1.72f);
                if(physics)anchor.gameObject.AddComponent<SwampBalloon>().offset=i*2.7f;
            }
            Dresser(play,new Vector3(-2.79f,0,-2.80f),90);
            VaseTable(play,new Vector3(1.38f,0,-2.05f));
            Trees();
            WindowLight(home,new Vector3(-3,Up+2.25f,.6f),false);
            WindowLight(home,new Vector3(6,Down+2.1f,2.3f),true);
            WindowLight(home,new Vector3(-1.4f,Down+2.12f,8.6f),false);
        }

        void Trees()
        {
            Vector3[] places={new(-7,0,-8),new(-9,0,-9),new(-10.6f,0,6),new(-10.1f,0,8),
                new(10.9f,0,4.7f),new(1,0,16.9f),new(-6,0,16.5f)};
            foreach(var p in Read(28))
            {
                void Plant(Vector3 at,float yaw)
                {
                    var tree=Node("Дерево",yard,at,yaw);
                    Visual(tree,p.mesh,p.mat);
                    if(!physics) return;
                    var trunk=tree.gameObject.AddComponent<CapsuleCollider>();
                    trunk.radius=.19f;
                    trunk.height=2.2f;
                    trunk.center=Vector3.up*1.1f;
                }
                Plant(places[p.leaf],0);
                // Keep the last two trees clear of the gazebo and its chimney.
                var rear=p.leaf switch
                {
                    5=>new Vector3(10.7f,0,17.4f),
                    6=>new Vector3(11.9f,0,6.8f),
                    _=>new Vector3(-21+6.6f*p.leaf,0,18.3f+Mathf.Sin(p.leaf))
                };
                Plant(rear,p.leaf*47);
                Plant(new Vector3(p.leaf%2==0?21:-21,0,-15+4.5f*p.leaf),p.leaf*71);
            }
        }

        void WindowLight(Transform parent,Vector3 position,bool warm)
        {
            var light=Node(warm?"Отсвет в зале":"Свет из окна",parent,position).gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=warm?new Color(1,.62f,.34f):new Color(.44f,.64f,1);
            light.range=warm?5:4.5f;
            light.intensity=(warm?1.38f:1.01f)*HouseLight;
        }

        void Dresser(Transform home,Vector3 point,float yaw)
        {
            var stand=Node("Комод",home,point,yaw+180);
            Storage(stand,.68f,.86f,.38f,false,home.name=="Комната с клетками");
        }

        void VaseTable(Transform home,Vector3 point)
        {
            var stand=Model(72,home,point);
            stand.name="Столик с вазой";
            var pot=Model(26,home,point+Vector3.up*.865f);
            pot.name="Ваза";
            if(!physics)return;
            Box(stand,Vector3.up*.828f,new Vector3(.56f,.063f,.56f));
            foreach(float x in new[]{-.16f,.16f})
                foreach(float z in new[]{-.16f,.16f})
                    Box(stand,new Vector3(x,.4f,z),new Vector3(.055f,.8f,.055f));
            var table=stand.gameObject.AddComponent<Rigidbody>();
            table.mass=4;
            table.isKinematic=true;
            table.interpolation=RigidbodyInterpolation.Interpolate;
            stand.gameObject.AddComponent<SwampImpact>();
            var capsule=pot.gameObject.AddComponent<CapsuleCollider>();
            capsule.height=.29f;
            capsule.radius=.07f;
            capsule.center=Vector3.up*(capsule.height*.5f);
            var body=pot.gameObject.AddComponent<Rigidbody>();
            body.mass=.52f;
            body.isKinematic=true;
            pot.gameObject.AddComponent<SwampImpact>();
            stand.gameObject.AddComponent<SwampDresser>().vase=body;
        }
    }
}
