using System.Collections.Generic;
using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        internal sealed class Drawer
        {
            public Rigidbody body;
            public bool open;
            public Transform contents;
            public Transform cabinet;
            public bool inHut,outdoor,hideout;
            public int id;
            public bool note,taken;
            public Vector3 itemPoint;
            public float progress;
            public float travel=.33f;
        }

        readonly Dictionary<Rigidbody,Drawer> drawers=new();
        readonly List<Drawer> movingDrawers=new();
        internal void SetDrawer(Drawer drawer,bool open)
        {
            if(drawer.open==open)return;
            drawer.open=open;
            if(!movingDrawers.Contains(drawer))movingDrawers.Add(drawer);
        }

        internal Drawer FindDrawer(Collider hit,Vector3 point)
        {
            if(kitchenTop.Count>0 && hit.transform.IsChildOf(kitchenRoot))
            {
                float x=kitchenRoot.InverseTransformPoint(point).x;
                Drawer nearest=kitchenTop[0];
                foreach(var tray in kitchenTop)
                    if(Mathf.Abs(tray.itemPoint.x-x)<Mathf.Abs(nearest.itemPoint.x-x))nearest=tray;
                return nearest;
            }
            if(storage.TryGetValue(hit,out var unit))return unit;
            var body=hit.attachedRigidbody;
            return body && drawers.TryGetValue(body,out var drawer)?drawer:null;
        }

        void FixedUpdate()
        {
            if(coldShelf && coldDoor)
            {
                bool visible=Mathf.Abs(coldDoor.angle)>25f;
                if(coldShelf.gameObject.activeSelf!=visible)coldShelf.gameObject.SetActive(visible);
            }
            for(int i=movingDrawers.Count-1;i>=0;i--)
            {
                var drawer=movingDrawers[i];
                float end=drawer.open?1:0;
                drawer.progress=Mathf.MoveTowards(drawer.progress,end,Time.fixedDeltaTime/.46f);
                float distance=Mathf.SmoothStep(0,drawer.travel,drawer.progress);
                if(drawer.contents && !drawer.taken && drawer.contents.gameObject.activeSelf!=(drawer.progress>.68f))
                    drawer.contents.gameObject.SetActive(drawer.progress>.68f);
                drawer.body.MovePosition(drawer.body.transform.parent.TransformPoint(0,0,-distance));
                if(drawer.progress==end)movingDrawers.RemoveAt(i);
            }
        }

        static void Box(Transform owner,Vector3 center,Vector3 size)
        {
            var box=owner.gameObject.AddComponent<BoxCollider>();
            box.center=center;
            box.size=size;
        }

        Transform kitchenRoot;
        HingeJoint fridgeDoor,freezerDoor,coldDoor;
        Transform coldShelf,hutShelf;

        static void FridgeCase(Transform body)
        {
            // Model 16 opens towards +Z. Leave both compartments accessible to the aim ray.
            Box(body,new Vector3(0,.95f,-.285f),new Vector3(.706f,1.9f,.19f));
            foreach(float x in new[]{-.325f,.325f})
                Box(body,new Vector3(x,.95f,.077f),new Vector3(.054f,1.9f,.534f));
            Box(body,new Vector3(0,.1915f,.077f),new Vector3(.596f,.383f,.534f));
            Box(body,new Vector3(0,1.866f,.077f),new Vector3(.596f,.068f,.534f));
            Box(body,new Vector3(0,1.27f,.077f),new Vector3(.596f,.076f,.534f));
            foreach(float top in new[]{.634f,.958f})
                Box(body,new Vector3(0,top-.006f,.077f),new Vector3(.596f,.012f,.534f));
        }

        bool StockFridgeWithKeyOrBattery()
        {
            const int batteryId=-1;
            var rng=new System.Random(Exploring?Random.Range(1,10000000):run.seed ^ 52837);
            int roll=rng.Next(Exploring?2:3);
            if(roll==0)return false;
            bool freezer=rng.Next(2)==0;
            coldDoor=freezer?freezerDoor:fridgeDoor;
            float top=freezer?1.308f:rng.Next(2)==0?.958f:.634f;
            var point=new Vector3(0,top,.245f);
            if(!LootSpace(coldDoor.transform.parent.TransformPoint(point)))return false;
            coldShelf=Node("Лут на полке",coldDoor.transform.parent,point);
            coldShelf.gameObject.SetActive(false);
            if(roll==2)
            {
                Item(Gear.Yellow,Gear.Blue,coldShelf,Vector3.up*.019f,
                    freezer?"Полка в морозилке":"Полка в холодильнике",
                    freezer?"Freezer shelf":"Fridge shelf");
                return true;
            }
            lootSites.Add(coldShelf.position);
            if(!Exploring && run.cells.Contains(batteryId))return false;
            var battery=new Drawer{id=batteryId,itemPoint=Vector3.up*.025f};
            FillTray(battery,coldShelf,true);
            return false;
        }
        readonly List<Drawer> kitchenTop=new();
        void Kitchen()
        {
            Place(16,"Холодильник",cottage+new Vector3(-3.08f,Down,6.65f),0);
            var crawl=Node("Закулисье",yard,cottage+new Vector3(-2.2f,Down,6.47f));
            // Painted arrow points down local -Z into the low opening beside the fridge.
            var arrow=new Mesh{name="Стрелка к проходу",
                vertices=new Vector3[]{
                    new(0,0,0),new(-.24f,0,.32f),new(.24f,0,.32f),
                    new(-.065f,0,.32f),new(-.065f,0,.76f),new(.065f,0,.76f),new(.065f,0,.32f)},
                triangles=new[]{0,1,2,3,4,5,3,5,6}};
            arrow.RecalculateNormals();
            owned.Add(arrow);
            Visual(Node("Стрелка",crawl,new Vector3(0,.009f,.62f)),arrow,Finish(new Color(.96f,.75f,.32f),.28f));
            var timber=Surface("21_22");
            Block(crawl,Vector3.up*1.98f,new Vector3(1.05f,1.42f,1.04f),timber);
            if(physics)Box(crawl,Vector3.up*1.98f,new Vector3(1.05f,1.42f,1.04f));
            // Close the other entrance to the pocket behind the appliance.
            Block(crawl,new Vector3(-1.59f,1.35f,0),new Vector3(.73f,2.7f,.77f),timber);
            if(physics)Box(crawl,new Vector3(-1.59f,1.35f,0),new Vector3(.73f,2.7f,.77f));
            kitchenTop.Clear();
            var kitchen=kitchenRoot=Node("Кухня",yard,cottage+new Vector3(-1.17f,Down,10.725f));
            foreach(var part in Read(29))
            {
                var t=Node(part.leaf==0?"Гарнитур":"Ящик "+part.leaf,kitchen);
                Visual(t,part.mesh,part.mat);
                if(!physics) continue;
                if(part.leaf==0)
                {
                    // Keep the drawers hollow. The plinth and worktop block the player.
                    Box(t,new Vector3(0,.045f,-.275f),new Vector3(5.24f,.09f,.55f));
                    Box(t,new Vector3(0,.835f,-.30f),new Vector3(5.24f,.05f,.60f));
                    Box(t,new Vector3(0,.44f,-.024f),new Vector3(5.24f,.72f,.048f));
                    Box(t,new Vector3(1.205f,.44f,-.285f),new Vector3(2.83f,.72f,.57f));
                    continue;
                }
                var b=part.mesh.bounds;
                var c=b.center;
                var size=b.size;
                TraySides(t,b.min,b.max,timber);
                Box(t,new Vector3(c.x,b.min.y+.01f,c.z),new Vector3(size.x,.02f,size.z));
                Box(t,new Vector3(c.x,c.y,b.min.z+.035f),new Vector3(size.x,size.y,.07f));
                Box(t,new Vector3(c.x,c.y,b.max.z-.01f),new Vector3(size.x,size.y,.02f));
                foreach(float side in new[]{b.min.x+.01f,b.max.x-.01f})
                    Box(t,new Vector3(side,c.y,c.z),new Vector3(.02f,size.y,size.z));
                var body=t.gameObject.AddComponent<Rigidbody>();
                body.isKinematic=true;
                body.interpolation=RigidbodyInterpolation.Interpolate;
                var drawer=new Drawer{body=body};
                if(b.min.y>.65f)
                {
                    kitchenTop.Add(drawer);
                    RegisterTray(drawer,new Vector3(c.x,b.min.y+.047f,b.min.z+.12f),false);
                }
                drawers.Add(body,drawer);
            }
            void Dish(int id,float x,float y,float z,float yaw)
            {
                var dish=Node(id==30?"Оловянная тарелка":"Половник",kitchen,new Vector3(x,y,z),yaw);
                foreach(var p in Read(id)) Visual(Node(p.mat.name,dish),p.mesh,p.mat);
            }
            Dish(30,-1.37f,.864f,-.32f,0);
            Dish(30,-1.37f,.877f,-.32f,12);
            Dish(30,-1.03f,.864f,-.34f,0);
            Dish(31,-1.79f,.864f,-.32f,57);
        }

        readonly Dictionary<Collider,Drawer> storage=new();
        internal bool BehindFridge(Vector3 feet)
        {
            var p=yard.InverseTransformPoint(feet)-cottage;
            return Mathf.Abs(p.y-Down)<.22f && p.z<6.07f && p.z>5.2f && p.x>-4.15f && p.x< -1.78f;
        }

        // A single sliding front and tray per unit. The case stays still.
        void Storage(Transform root,float width,float height,float depth,bool glazed,bool clue=false)
        {
            var wood=Surface("21_22");
            var trim=Surface("21_38");
            var front=Node("Фасад",root);
            float w=width*.5f,d=depth*.5f;
            Block(root,new Vector3(0,height*.5f,d-.02f),new Vector3(width,height,.04f),wood);
            foreach(int sign in new[]{-1,1})
            {
                Block(root,new Vector3(sign*(w-.027f),height*.5f,0),new Vector3(.054f,height,depth),wood);
                Block(root,new Vector3(0,sign<0?.035f:height-.035f,0),new Vector3(width,.07f,depth),trim);
            }
            int rows=glazed?4:3;
            float step=(height-.14f)/rows;
            for(int i=0;i<rows;i++)
            {
                var row=i==(glazed?0:rows-1)?front:root;
                float y=.07f+step*i;
                Block(row,new Vector3(0,y+.016f,0),new Vector3(width-.115f,.032f,depth-.08f),wood);
                Block(row,new Vector3(0,y+step*.5f,-d),new Vector3(width-.11f,step-.012f,.032f),
                    glazed && i>0?Surface("21_25"):wood);
                Block(row,new Vector3(0,y+.023f,-d-.014f),new Vector3(width-.095f,.046f,.041f),trim);
                if(i==0 || !glazed)Block(row,new Vector3(0,y+step*.55f,-d-.047f),new Vector3(.18f,.035f,.07f),trim);
            }
            if(glazed)foreach(int side in new[]{-1,1})
                Block(root,new Vector3(side*(w-.077f),height*.5f,-d-.014f),new Vector3(.044f,height-.12f,.044f),trim);
            if(!physics)return;
            var size=new Vector3(width,height,depth);
            Box(root,Vector3.up*(height*.5f),size);
            float baseY=.07f+step*(glazed?0:rows-1);
            TraySides(front,new Vector3(-w+.06f,baseY,-d),new Vector3(w-.06f,baseY+step,d-.044f),wood);
            BatchBlocks(root,wood);
            BatchBlocks(root,trim);
            BatchBlocks(front,wood);
            BatchBlocks(front,trim);
            Box(front,new Vector3(0,baseY+step*.5f,-d),new Vector3(width,step,.055f));
            var body=front.gameObject.AddComponent<Rigidbody>();
            body.isKinematic=true;
            var tray=new Drawer{body=body,travel=depth*.69f};
            drawers.Add(body,tray);
            RegisterTray(tray,new Vector3(0,baseY+.063f,-d+(clue?.09f:.077f)),clue);
            storage.Add(root.GetComponent<Collider>(),tray);
        }

        void TraySides(Transform root,Vector3 min,Vector3 max,Material wood)
        {
            float height=(max.y-min.y)*.71f;
            float depth=max.z-min.z-.032f;
            foreach(float x in new[]{min.x+.013f,max.x-.013f})
                Block(root,new Vector3(x,min.y+height*.5f,(min.z+max.z)*.5f),
                    new Vector3(.026f,height,depth),wood);
            Block(root,new Vector3((min.x+max.x)*.5f,min.y+height*.5f,max.z-.016f),
                new Vector3(max.x-min.x,height,.026f),wood);
        }

        readonly List<Drawer> trays=new();
        readonly Dictionary<Transform,Drawer> cabinetItems=new();
        readonly Dictionary<Collider,Drawer> trayItems=new();
        void RegisterTray(Drawer tray,Vector3 point,bool clue)
        {
            tray.id=trays.Count;
            tray.itemPoint=point;
            tray.note=clue;
            trays.Add(tray);
        }

        // Compare horizontal footprints, including closed drawers and different shelf levels.
        readonly List<Vector3> lootSites=new();
        const float LootSpacing=1.5f;
        bool LootSpace(Vector3 point)
        {
            foreach(var other in lootSites)
            {
                var d=point-other;
                if(d.x*d.x+d.z*d.z<LootSpacing*LootSpacing)return false;
            }
            return true;
        }
        static Transform TrayParent(Drawer tray)=>tray.cabinet?tray.cabinet:tray.body.transform;
        static Vector3 TrayPosition(Drawer tray)=>TrayParent(tray).TransformPoint(tray.itemPoint);

        void PlaceStorageKey(Gear key,Gear needs)
        {
            bool yellow=key==Gear.Yellow;
            var rng=new System.Random(run.seed ^ (yellow?8467:3341));
            if(rng.Next(4)==0)
            {
                int first=rng.Next(gazeboRacks.Length);
                for(int i=0;i<gazeboRacks.Length;i++)
                {
                    var rack=gazeboRacks[(first+i)%gazeboRacks.Length];
                    var point=RackPoint(rng,.022f);
                    if(!LootSpace(rack.TransformPoint(point)))continue;
                    Item(key,needs,rack,point,"На стеллаже в беседке","On a rack in the gazebo");
                    return;
                }
            }
            // The garage key must stay outside the garage. Keep the PIN drawer free.
            var options=trays.FindAll(t=>!t.note && !t.hideout && !t.contents &&
                !(t.inHut && Hard) && (!yellow || (!t.cabinet && t!=toolDrawer)) && LootSpace(TrayPosition(t)));
            if(options.Count==0)
            {
                // The worktop has three independent places outside the locked areas.
                foreach(float x in new[]{1.9f,0f,-1.9f})
                {
                    var point=new Vector3(x,.882f,-.35f);
                    if(!LootSpace(kitchenRoot.TransformPoint(point)))continue;
                    Item(key,needs,kitchenRoot,point,"Столешница на кухне","Kitchen counter");
                    return;
                }
                throw new System.InvalidOperationException("No free loot site for "+key);
            }
            var tray=options[rng.Next(options.Count)];
            var parent=TrayParent(tray);
            var slot=Node("Место ключа",parent,tray.itemPoint);
            tray.contents=slot;
            slot.gameObject.SetActive(false);
            var (ru,en)=tray.outdoor?("Шкаф у забора","Locker by the fence"):
                tray.inHut?("Шкаф в будке","Locker in the hut"):
                tray.cabinet?("Незапертый шкаф в гараже","Unlocked garage locker"):
                tray==toolDrawer?("Ящик стола в гараже","Garage table drawer"):
                kitchenTop.Contains(tray)?("Ящик на кухне","Kitchen drawer"):
                ("Ящик комода в доме","Dresser drawer in the house");
            Item(key,needs,slot,Vector3.zero,ru,en);
        }

        void FillTrays()
        {
            if(Exploring)StockFridgeWithKeyOrBattery();
            var rng=new System.Random(Exploring?Random.Range(1,10000000):run.seed ^ 12347);
            var hutPoint=new Vector3(0,.046f,.075f);
            if(LootSpace(hutShelf.TransformPoint(hutPoint)) && rng.Next(3)!=0)
            {
                lootSites.Add(hutShelf.TransformPoint(hutPoint));
                if(Exploring || !run.cells.Contains(-4))
                    FillTray(new Drawer{id=-4,itemPoint=hutPoint},hutShelf,true);
            }
            foreach(var tray in trays)
            {
                bool stock=rng.Next(3)==0;
                if(tray.contents)continue;
                tray.note&=lockerPin!=null;
                if(!tray.note)
                {
                    if(!stock || !LootSpace(TrayPosition(tray)))continue;
                    lootSites.Add(TrayPosition(tray));
                    if(!Exploring && run.cells.Contains(tray.id))continue;
                }
                FillTray(tray,TrayParent(tray),tray.hideout);
            }
            for(int i=0;i<garageRacks.Length+gazeboRacks.Length;i++)
            {
                bool garage=i<garageRacks.Length;
                int slot=garage?i:i-garageRacks.Length;
                var rack=garage?garageRacks[slot]:gazeboRacks[slot];
                var point=RackPoint(rng,.026f);
                int id=(garage?-2:-5)-slot; // -4 belongs to the outhouse.
                if(rng.Next(2)==0 || !LootSpace(rack.TransformPoint(point)))continue;
                lootSites.Add(rack.TransformPoint(point));
                if(!Exploring && run.cells.Contains(id))continue;
                FillTray(new Drawer{id=id,itemPoint=point},rack,true);
            }
        }

        internal bool TakeWardrobeBattery(Wardrobe cabinet)
        {
            var tray=cabinet.pocket;
            if(tray==null || !tray.contents || tray.taken || Charge>.5f)return false;
            UseBattery(tray);
            return true;
        }

        void UseBattery(Drawer tray)
        {
            Charge=1;
            tray.taken=true;
            if(!Exploring)run.cells.Add(tray.id);
            tray.contents.gameObject.SetActive(false);
        }

        void FillTray(Drawer tray,Transform parent,bool visible=false)
        {
            var item=Node(tray.note?"Записка":"Батарея",parent,tray.itemPoint);
            tray.contents=item;
            if(tray.note)
            {
                Block(item,Vector3.zero,new Vector3(.18f,.008f,.13f),Finish(new Color(.98f,.84f,.58f)));
                var ink=Finish(new Color(.2f,.075f,.02f));
                for(int i=0;i<4;i++)Block(item,new Vector3(0,.005f,-.04f+i*.023f),new Vector3(.14f-.012f*i,.002f,.006f),ink);
            }
            else Model(68,item,Vector3.zero);
            trayItems.Add(PickupSensor(item,new Vector3(.2f,.093f,.14f)),tray);
            item.gameObject.SetActive(visible);
        }

        internal bool TrayAction(Collider hit,bool use,out string prompt,out string message)
        {
            prompt=message=null;
            if(!hit || !trayItems.TryGetValue(hit,out var tray) || tray.taken)return false;
            prompt=tray.note?T("Прочитать","Read"):T("Взять батарею","Take battery");
            if(!use)return true;
            if(tray.note)
            {
                run.readCode=true;
                message=T("Код шкафа в гараже  •  ","Garage locker PIN  •  ")+lockerPin;
            }
            else
            {
                UseBattery(tray);
                message=T("Новая батарея • заряд 100%","New battery • 100%");
            }
            SoundStage.Play("World.switch_click",hit.transform.position);
            return true;
        }

        void Pictures()
        {
            var art=Read(18);
            for(int i=0;i<=art.Count;i++)
            {
                var part=art[i%art.Count];
                bool left=part.mat==Surface("18_0");
                var position=left?new Vector3(-6.30f,Up+1.39f,1.61f):new Vector3(4.03f,Down+1.42f,4.99f);
                if(i==art.Count)position=new Vector3(4.28f,Up+1.49f,6.83f);
                var frame=Node("Картина",yard,cottage+position,i==art.Count?180:left?-90:0);
                Visual(frame,part.mesh,part.mat);
                if(!physics) continue;
                Box(frame,part.mesh.bounds.center,part.mesh.bounds.size);
                var body=frame.gameObject.AddComponent<Rigidbody>();
                body.mass=1.6f;
                body.isKinematic=true;
                body.interpolation=RigidbodyInterpolation.Interpolate;
                frame.gameObject.AddComponent<SwampPicture>();
                frame.gameObject.AddComponent<SwampImpact>().picture=true;
            }
        }
    }
}
