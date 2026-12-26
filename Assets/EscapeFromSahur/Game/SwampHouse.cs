using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        const float Down=.76f,Up=3.915f;
        internal Vector3 BedroomStart=>cottage+new Vector3(-2.44f,Up+.06f,1.35f);
        internal Vector3 HallStart=>cottage+new Vector3(4.54f,Down+.04f,2.25f);
        internal Rigidbody bedroomDoor;

        void NightHouse()
        {
            var home=Node("Старый особняк",yard,cottage);
            foreach(var part in Read(21))
            {
                if(part.leaf==1)
                {
                    // The panel is in unit coordinates. Scale only its visual child.
                    Transform Panel(float x,float floor,float z,float yaw,float width,bool right=false,float height=2.18f)
                    {
                        var hinge=Node("Дверь особняка",home,new Vector3(x,floor+.025f,z),yaw);
                        var panel=Node("Полотно",hinge);
                        panel.localScale=new Vector3(width,height,1);
                        Visual(panel,part.mesh,part.mat);
                        if(physics) Door(hinge,new Bounds(Vector3.up*(height*.5f),new Vector3(width-.07f,height,.055f)),21,right?3:1);
                        return hinge;
                    }
                    Panel(-2.17f,Down,-.32f,180,1.19f,false,2.28f);
                    Panel(-.07f,Down,-.31f,180,1.01f,true,2.48f);
                    Panel(.98f,Down,-.31f,180,1.01f,false,2.48f);
                    Panel(1.87f,Down,.85f,90,1.01f,true);
                    Panel(1.87f,Down,1.89f,90,1.01f);
                    Panel(1.09f,Down,3.59f,0,.98f);
                    Panel(-5.71f,Down,3.59f,0,1.02f,true);
                    Panel(2.65f,Down,5.16f,180,.99f);
                    Panel(1.87f,Down,6.39f,90,1.02f);
                    bedroomDoor=Panel(1.24f,Up,3.59f,180,.98f,true).GetComponent<Rigidbody>();
                    Panel(-5.71f,Up,3.59f,180,1.02f);
                    Panel(2.03f,Up,4.36f,90,1.01f);
                    Panel(3.8f,Up,5.14f,0,1.01f);
                    Panel(1.22f,Up,6.66f,0,1.01f);
                    Panel(.49f,Up,9.525f,90,1.01f,true);
                    continue;
                }
                var t=Node(part.mat.name,home);
                Visual(t,part.mesh,part.mat);
                if(physics && part.mat!=Surface("21_25"))
                    t.gameObject.AddComponent<MeshCollider>().sharedMesh=part.mesh;
            }
            // Landing between the two stone steps and the raised entrance.
            var porch=Node("Крыльцо",home,new Vector3(-2.19f,.542f,-1.53f));
            var landing=new Mesh {name="Площадка",
                vertices=new[]{new Vector3(-1.09f,0,-1.10f),new Vector3(-1.09f,0,1.11f),
                    new Vector3(1.09f,0,1.11f),new Vector3(1.09f,0,-1.10f)},
                uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right},triangles=new[]{0,1,2,0,2,3}};
            landing.RecalculateNormals();
            landing.RecalculateTangents();
            owned.Add(landing);
            Visual(porch,landing,Surface("21_38"));
            if(physics) Box(porch,Vector3.down*.27f,new Vector3(2.18f,.54f,2.2f));

            void Prop(int id,string label,float x,float y,float z,float yaw,Vector3 size)
            {
                var root=Node(label,home,new Vector3(x,y,z),yaw);
                foreach(var p in Read(id))
                    if(p.leaf==0) Visual(Node(p.mat.name,root),p.mesh,p.mat);
                if(physics) Box(root,Vector3.up*(size.y*.5f),size);
                if(physics && id==23)
                    wardrobes.Add(root.GetComponent<BoxCollider>(),new Wardrobe{root=root,bed=true});
            }
            void Bed(float x,float z,float yaw)=>Prop(23,"Больничная кровать",x,Up,z,yaw,new Vector3(1.17f,.83f,1.96f));
            void Chair(float x,float z,float yaw)=>Prop(24,"Кресло",x,Down,z,yaw,new Vector3(.94f,.94f,.9f));
            Bed(-4.99f,1.38f,0);
            Bed(-3.13f,8.94f,180);
            PlaceWardrobe(cottage+new Vector3(-2.88f,Up,3.1f),180);
            PlaceWardrobe(cottage+new Vector3(-1.04f,Up,10.36f),180);
            PlaceWardrobe(cottage+new Vector3(7.5f,Down,-1.88f),0);
            Prop(25,"Продавленный диван",6f,Down,4.18f,180,new Vector3(2.38f,.76f,1.15f));
            Chair(7.37f,1.05f,55);
            Chair(5.58f,.52f,-16);
            Place(10,"Журнальный стол",cottage+new Vector3(6.65f,Down,2.31f),90);
            Prop(22,"Запертый сервант",3.42f,Down,.27f,180,new Vector3(.9f,1.65f,.65f));
            Prop(22,"Сервант в спальне",-.25f,Up,.26f,180,new Vector3(.9f,1.65f,.65f));
            Place(13,"Этажерка",cottage+new Vector3(-5.96f,Down,.58f),90);
            Place(13,"Этажерка",cottage+new Vector3(-5.96f,Down,2.83f),90);
            Dresser(home,new Vector3(-5.97f,Down,1.7f),90,27);
            Dresser(home,new Vector3(-3.96f,Up,.25f),0,26);
            Dresser(home,new Vector3(-2.09f,Up,10.44f),180,27);
            Dresser(home,new Vector3(7.8f,Down,3.12f),-90,26);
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
                Debris(new Vector3(-11,0,1.7f),-28,.88f);
                Debris(new Vector3(9.4f,0,-6.8f),69,.68f);
                Debris(new Vector3(-4.8f,0,-5.5f),108,.45f);
            }
            Trees();
            WindowLight(home,new Vector3(-3,Up+2.25f,.6f),false);
            WindowLight(home,new Vector3(6,Down+2.1f,2.3f),true);
            WindowLight(home,new Vector3(-1.4f,Down+2.12f,8.6f),false);
            WindowLight(yard,brickBuilding+new Vector3(-2.55f,1.96f,0),false);
        }

        void Trees()
        {
            Vector3[] places={new(-7,0,-8),new(-9,0,-9),new(-9,0,6),new(-8,0,8),
                new(11,0,2),new(2,0,14),new(-6,0,13.8f)};
            foreach(var p in Read(28))
            {
                var tree=Node("Дерево",yard,places[p.leaf]);
                Visual(tree,p.mesh,p.mat);
                if(physics)
                {
                    // Only the trunk blocks walking. Low branches must not catch the controller.
                    var trunk=tree.gameObject.AddComponent<CapsuleCollider>();
                    trunk.radius=.19f;
                    trunk.height=2.2f;
                    trunk.center=Vector3.up*1.1f;
                }
            }
        }

        void WindowLight(Transform parent,Vector3 position,bool warm)
        {
            var light=Node(warm?"Отсвет в зале":"Свет из окна",parent,position).gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=warm?new Color(1,.62f,.34f):new Color(.44f,.64f,1);
            light.range=warm?5:4.5f;
            light.intensity=parent==yard?.84f:warm?1.38f:1.01f;
        }

        void Dresser(Transform home,Vector3 point,float yaw,int vase)
        {
            var stand=Node("Комод",home,point,yaw);
            var part=Read(12)[0];
            Visual(stand,part.mesh,part.mat);
            var pot=Node("Ваза",home,point+Vector3.up*(part.mesh.bounds.max.y+.012f),yaw);
            foreach(var p in Read(vase)) Visual(Node(p.mat.name,pot),p.mesh,p.mat);
            if(!physics) return;
            Box(stand,part.mesh.bounds.center,part.mesh.bounds.size);
            float radius=vase==26?.07f:.073f;
            var capsule=pot.gameObject.AddComponent<CapsuleCollider>();
            capsule.height=vase==26?.29f:.16f;
            capsule.radius=radius;
            capsule.center=Vector3.up*(capsule.height*.5f);
            var body=pot.gameObject.AddComponent<Rigidbody>();
            body.mass=.52f;
            body.isKinematic=true;
            pot.gameObject.AddComponent<SwampImpact>();
            stand.gameObject.AddComponent<SwampDresser>().vase=body;
        }
    }
}
