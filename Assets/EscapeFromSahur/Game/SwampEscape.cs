using System.Collections.Generic;
using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    internal enum Gear { None, Blue, Hammer, Yellow, Remote, Fuse, Green, Cutters, Violet, Orange, Spare, Red, Switch, Taser }

    public sealed partial class SwampMap
    {
        // Only values survive a scene change. Never keep scene objects in this record.
        sealed class EscapeRun
        {
            internal readonly int seed=new System.Random().Next();
            internal readonly int selected=PrototypeScreen.supplies;
            internal int consumed;
            internal bool settled;
            internal readonly HashSet<Gear> collected=new();
            internal readonly HashSet<Gear> used=new();
            internal readonly Dictionary<Gear,Vector3> dropped=new();
            internal Gear held;
            internal bool unlocked,looted,spent,lockerUnlocked,readCode;
            internal readonly HashSet<int> cells=new();
            internal int wall=-1;
            internal readonly string mode=PrototypeScreen.modeId;
        }
        static EscapeRun run;
        internal int Nights=>!Exploring && run!=null && (run.selected&(1<<ExtraNight))!=0?6:5;
        internal bool Available(int id)=>!Exploring && run!=null && !run.settled &&
            (run.selected & ~run.consumed & (1<<id))!=0 && P.Stock(id)>0;

        internal bool Consume(int id)
        {
            if(!Available(id) || !P.ChangeStock(id,-1) || !P.Save())return false;
            run.consumed|=1<<id;
            GameTelemetry.Track("supply_used",item:id);
            return true;
        }

        internal int FinishCampaign(bool won)
        {
            if(Exploring || run==null || run.settled)return 0;
            int reward=won?VictoryPay(run.mode):0;
            P.Calendar();
            if(!won)
                for(int i=0;i<3;i++)
                    if(Available(i))P.ChangeStock(i,-1);
            P.games++;
            P.rankedGames++;
            if(P.rankedGames>=10)P.Unlock("ach16");
            if(won)
            {
                P.shards+=reward;
                P.wins++;
                P.Unlock("ach02");
                if(SwampWalk.Night==Nights)P.Unlock("ach03");
                if(run.mode=="hard")P.Unlock("ach05");
                if(Nightmare)P.Unlock("ach06");
            }
            if(Done(Gear.Fuse))P.Unlock("ach12");
            P.Daily(new[]{0,run.collected.Count,0,Done(Gear.Fuse)?1:0,0,won?1:0});
            run.settled=P.Save();
            return run.settled?reward:0;
        }
        readonly Dictionary<Gear,Transform> gearModels=new();
        readonly Dictionary<Collider,Gear> pickups=new();
        readonly Dictionary<Collider,Gear> controls=new();
        readonly Dictionary<HingeJoint,Gear> locks=new();
        readonly Dictionary<Gear,GameObject> seals=new();
        readonly Dictionary<Gear,Gear> requires=new();
        readonly Dictionary<Gear,string[]> clues=new();
        readonly Dictionary<Gear,Color> colors=new(){
            {Gear.Blue,new Color(.13f,.46f,1)}, {Gear.Yellow,new Color(1,.83f,.06f)},
            {Gear.Green,new Color(.13f,.94f,.33f)}, {Gear.Red,new Color(1,.09f,.08f)},
            {Gear.Violet,new Color(.72f,.24f,1)}, {Gear.Orange,new Color(1,.39f,.04f)}
        };
        Transform hand,drawerRoot;
        Drawer toolDrawer;
        GameObject cabinetDoor;
        Material statusLamp;
        readonly List<Gear> order=new();
        bool Hard=>run.mode is "hard" or "nightmare";
        bool Nightmare=>run.mode=="nightmare";
        internal bool CanEscape=>run!=null && Done(Gear.Switch);
        internal Gear Held=>run.held;
        bool Done(Gear g)=>g==Gear.None || run.used.Contains(g);
        internal static string Label(Gear g)=>g switch {
            Gear.Taser=>T("Электрошокер","Taser"),Gear.Blue=>T("Синий ключ","Blue key"),Gear.Hammer=>T("Молоток","Hammer"),
            Gear.Yellow=>T("Жёлтый ключ","Yellow key"),Gear.Remote=>T("Ключ от машины","Car key"),
            Gear.Fuse=>T("Предохранитель","Fuse"),Gear.Green=>T("Зелёный ключ","Green key"),
            Gear.Cutters=>T("Болторез","Bolt cutters"),Gear.Violet=>T("Фиолетовый ключ","Violet key"),
            Gear.Orange=>T("Оранжевый ключ","Orange key"),Gear.Spare=>T("Запасной предохранитель","Backup fuse"),
            Gear.Red=>T("Красный ключ","Red key"),Gear.Switch=>T("Включить привод","Activate drive"),
            _=>""
        };

        Material Finish(Color color,float glow=0)
        {
            var m=new Material(Surface("8_0").shader);
            owned.Add(m);
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Smoothness",.27f);
            if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*glow);}
            return m;
        }
        Mesh cubeMesh;
        Transform Block(Transform parent,Vector3 at,Vector3 size,Material finish)
        {
            var t=Node("Деталь",parent,at);
            t.localScale=size;
            if(!cubeMesh)cubeMesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Visual(t,cubeMesh,finish);
            return t;
        }
        Transform Model(int id,Transform parent,Vector3 at,float yaw=0)
        {
            var root=Node("Модель "+id,parent,at,yaw);
            foreach(var p in Read(id))Visual(Node("Деталь",root),p.mesh,p.mat);
            return root;
        }
        string panelHint;
        Transform Tinted(int id,Transform parent,Vector3 position,Color color,float scale)
        {
            var model=Model(id,parent,position,90);
            model.localScale=Vector3.one*scale;
            foreach(var r in model.GetComponentsInChildren<Renderer>())
            {
                var m=new Material(r.sharedMaterial);
                owned.Add(m);
                m.SetColor("_BaseColor",color);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",color*.24f);
                r.sharedMaterial=m;
            }
            return model;
        }
        Mesh keyHead,keyBlade;
        void DoorKey(Transform parent,Color color)
        {
            if(!keyHead)
            {
                // Asset 53 has a long wire. Keep the detailed housing for the portable key.
                keyHead=Instantiate(Read(53)[0].mesh);
                owned.Add(keyHead);
                var v=keyHead.vertices;
                var indices=keyHead.triangles;
                var keep=new List<int>();
                for(int i=0;i<indices.Length;i+=3)
                {
                    int a=indices[i],b=indices[i+1],c=indices[i+2];
                    if(Mathf.Min(v[a].y,Mathf.Min(v[b].y,v[c].y))<.185f)continue;
                    keep.Add(a);keep.Add(b);keep.Add(c);
                }
                for(int i=0;i<v.Length;i++)
                    v[i]=v[i].y<.185f?Vector3.zero:new Vector3(v[i].z*2.35f,
                        (v[i].y-.186f)*1.38f+.007f,-v[i].x*1.53f);
                keyHead.vertices=v;
                keyHead.triangles=keep.ToArray();
                keyHead.RecalculateNormals();
                keyHead.RecalculateTangents();
                keyHead.RecalculateBounds();

                // Extrude the notched blade, including the edges visible in the hand.
                var cuts=new[]{.016f,.016f,.008f,.016f,.016f,.005f,.016f,.009f,.016f,.016f,.003f};
                var points=new Vector3[cuts.Length*4];
                var faces=new List<int>();
                void Quad(int a,int b,int c,int d)
                {
                    faces.Add(a);faces.Add(b);faces.Add(c);
                    faces.Add(a);faces.Add(c);faces.Add(d);
                }
                for(int i=0;i<cuts.Length;i++)
                {
                    int j=i*4;
                    float y=.025f-i*.015f;
                    points[j]=new Vector3(-.013f,y,-.007f);
                    points[j+1]=new Vector3(cuts[i],y,-.007f);
                    points[j+2]=new Vector3(cuts[i],y,.007f);
                    points[j+3]=new Vector3(-.013f,y,.007f);
                    if(i==0)continue;
                    for(int k=0;k<4;k++)
                    {
                        int a=j+k,b=j+(k+1)%4;
                        Quad(a-4,b-4,b,a);
                    }
                }
                int last=points.Length-4;
                Quad(3,2,1,0);Quad(last,last+1,last+2,last+3);
                keyBlade=new Mesh{name="Полотно ключа",vertices=points,triangles=faces.ToArray()};
                keyBlade.RecalculateNormals();
                owned.Add(keyBlade);
            }
            Visual(Node("Головка ключа",parent),keyHead,Finish(color,.25f));
            var brass=Finish(new Color(.89f,.68f,.34f),.07f);
            brass.SetFloat("_Metallic",.54f);
            Visual(Node("Зубцы",parent),keyBlade,brass);
        }

        BoxCollider Sensor(Transform t,Vector3 size)
        {
            var c=t.gameObject.AddComponent<BoxCollider>();
            c.size=size;c.isTrigger=true;
            return c;
        }
        BoxCollider PickupSensor(Transform item,Vector3 size)
        {
            Highlight(item,true);
            // Double the projected area from every angle without scaling the model.
            return Sensor(item,size*Mathf.Sqrt(2f));
        }
        void Item(Gear g,Gear needs,Transform parent,Vector3 at,string ru,string en)
        {
            var t=Node(g.ToString(),parent,at);
            // Reserve the original site even when a previous night moved the item.
            lootSites.Add(t.position);
            gearModels.Add(g,t);
            requires.Add(g,needs);
            clues.Add(g,new[]{ru,en});
            if(colors.TryGetValue(g,out var color))DoorKey(t,color);
            else Model(g switch {Gear.Taser=>59,Gear.Hammer=>51,Gear.Cutters=>50,Gear.Remote=>56,_=>55},t,Vector3.zero);
            float length=g==Gear.Cutters?.74f:g==Gear.Hammer?.49f:.24f;
            pickups.Add(PickupSensor(t,new Vector3(.23f,length,.15f)),g);
            if(g==Gear.Remote)t.localRotation=Quaternion.identity;
            else t.localRotation=Quaternion.Euler(90,90,0);
            if(run.dropped.TryGetValue(g,out var pos))PlaceDrop(g,pos);
        }

        void BuildEscape()
        {
            if(SwampWalk.Night==1 || run==null || run.mode!=PrototypeScreen.modeId)run=new EscapeRun();
            var rng=new System.Random(run.seed);
            float Offset(float width)=>((float)rng.NextDouble()*2-1)*width;
            var metal=Finish(new Color(.18f,.22f,.24f));
            var wood=Surface("21_22");
            order.AddRange(new[]{Gear.Blue,Gear.Hammer,Gear.Yellow,Gear.Remote,Gear.Fuse,Gear.Green,Gear.Cutters});
            if(Hard)order.Add(Gear.Violet);
            if(Nightmare)order.AddRange(new[]{Gear.Orange,Gear.Spare});
            order.Add(Gear.Red);order.Add(Gear.Switch);

            Item(Gear.Blue,Gear.None,yard,cottage+SofaSeat+new Vector3(.49f,.331f,.13f),
                "На диване рядом с кучкой","Beside the mess on the sofa");
            var rack=Node("Полка инструментов",yard,brickBuilding+new Vector3(-2.87f,1.01f,-1.625f));
            Block(rack,Vector3.zero,new Vector3(1.86f,.08f,.48f),wood);
            Box(rack,Vector3.zero,new Vector3(1.86f,.08f,.48f));
            Item(Gear.Hammer,Gear.Blue,rack,new Vector3(Offset(.49f),.061f,Offset(.04f)),
                "Полка напротив верстака","Shelf opposite the workbench");
            var hooks=Node("Полка для ключей",yard,new Vector3(19.36f,1.02f,-11.86f),-90);
            Block(hooks,Vector3.zero,new Vector3(1.68f,.08f,.4f),wood);
            Box(hooks,Vector3.zero,new Vector3(1.68f,.08f,.4f));
            Item(Gear.Fuse,Gear.Remote,garageCar,new Vector3(-.08f,.371f,.49f),
                "Переднее правое сиденье машины","Front right seat of the car");

            int location=rng.Next(3);
            Vector3[] sites={new(RightFence-.42f,0,9),new(-13,0,Back-.42f),new(9,0,Back-.42f)};
            panelHint=location==0?T("У забора за гаражом","Fence beyond garage"):
                location==1?T("Задний забор за будкой","Back fence beyond outhouse"):T("Задний забор за колодцем","Back fence beyond well");
            var panel=Node("Электрощит",yard,sites[location],location==0?-90:180);
            Block(panel,new Vector3(0,.57f,0),new Vector3(.16f,1.14f,.12f),metal);
            Block(panel,new Vector3(0,1.23f,0),new Vector3(1.24f,1.33f,.09f),metal);
            Box(panel,new Vector3(0,1.23f,0),new Vector3(1.24f,1.33f,.09f));
            Model(54,panel,new Vector3(0,1.27f,.11f),180);
            controls[Sensor(Node("Питание",panel,new Vector3(0,1.32f,.11f)),new Vector3(1.23f,1.16f,.32f))]=Gear.Fuse;
            var keypad=Node("Привод",yard,new Vector3(1.43f,1.23f,Entrance+.43f));
            Block(keypad,new Vector3(0,0,-.082f),new Vector3(.29f,.83f,.11f),metal);
            Model(53,keypad,Vector3.zero,90).localScale=new Vector3(1.7f,1,1.7f);
            statusLamp=Finish(Color.red,1);
            Block(keypad,new Vector3(0,.33f,0),new Vector3(.15f,.054f,.09f),statusLamp);
            controls[Sensor(keypad,new Vector3(.45f,.85f,.28f))]=Gear.Switch;
            var boards=Node("Доски",gate);
            for(int i=-1;i<=1;i++)
            {
                var plank=Block(boards,new Vector3(0,1+i*.36f,.255f),new Vector3(2.58f,.18f,.075f),wood);
                plank.localRotation=Quaternion.Euler(0,0,7*i);
            }
            seals[Gear.Hammer]=boards.gameObject;
            var chain=Node("Цепи",gate);
            foreach(int side in new[]{-1,1})
            {
                var strand=Model(52,chain,new Vector3(side*.47f,1.34f,.134f));
                strand.localRotation=Quaternion.Euler(0,0,side*44);
                strand.localScale=new Vector3(1,.79f,.58f);
            }
            seals[Gear.Cutters]=chain.gameObject;
            var padlock=Tinted(66,gate,new Vector3(0,.89f,.19f),colors[Gear.Red],1.22f);
            padlock.localRotation=Quaternion.identity;
            seals[Gear.Red]=padlock.gameObject;
            controls[Sensor(Node("Запоры",gate,new Vector3(0,1,.29f)),new Vector3(2.4f,1.52f,.61f))]=Gear.Hammer;
            var locker=MetalCabinet(new Vector3(19.31f,.055f,-4.05f),-90,1.92f,true);
            lockerPin=Hard && rng.Next(2)==0?rng.Next(10000).ToString("D4"):null;
            if(lockerPin!=null)InstallKeypad();
            bool upper=rng.Next(2)==0;
            Item(Gear.Cutters,Gear.Green,locker,new Vector3(Offset(.045f),upper?1.34f:.84f,.115f),
                upper?"Верхняя полка зелёного шкафа":"Нижняя полка зелёного шкафа",
                upper?"Green cabinet, upper shelf":"Green cabinet, lower shelf");
            if(Hard)
            {
                int sign=rng.Next(2)==0?1:-1;
                Item(Gear.Red,Gear.Violet,hutShelf,new Vector3((.32f+Offset(.12f))*sign,.039f,.1f),"Полка в уличном туалете","Outhouse shelf");
                if(Nightmare)
                {
                    var badge=Tinted(66,drawerRoot,new Vector3(-.51f,.896f,-.373f),colors[Gear.Orange],.48f);
                    badge.localRotation=Quaternion.identity;
                    seals[Gear.Orange]=badge.gameObject;
                    Item(Gear.Spare,Gear.Orange,drawerRoot,new Vector3(-.51f+Offset(.121f),.963f,-.29f),
                        "Выдвижной ящик стола в гараже","Garage table drawer");
                }
            }
            foreach(var h in yard.GetComponentsInChildren<HingeJoint>())
            {
                var place=h.transform.parent;
                var key=place==gate?Gear.Switch:place.name switch {
                    "Кирпичное здание"=>Gear.Blue,"Гараж"=>Gear.Yellow,
                    "Брошенная машина"=>Gear.Remote,"Уличный туалет" when Hard=>Gear.Violet,
                    _=>Gear.None};
                if(key==Gear.None)continue;
                if(key==Gear.Yellow && !Hard && Mathf.Abs(h.transform.localPosition.z-1.975f)>.1f)
                {
                    OpenLeaf(h);
                    continue;
                }
                locks.Add(h,key);
                if(colors.TryGetValue(key,out var enamel))
                {
                    var b=h.GetComponent<BoxCollider>();
                    var tag=Node("Метка замка",h.transform,b.center);
                    Tinted(66,tag,Vector3.forward*(key==Gear.Blue?-.082f:.082f),enamel,1.05f).localRotation=Quaternion.identity;
                    Highlight(tag);
                }
            }
            Highlight(panel);
            Highlight(keypad);
            Highlight(cabinetDoor.transform);
            foreach(var obj in seals.Values)Highlight(obj.transform);
            BuildSecrets();
            if(lockerPin!=null)
                foreach(var tray in trays)
                    if(tray.note)lootSites.Add(TrayPosition(tray));
            if(!StockFridgeWithKeyOrBattery())PlaceStorageKey(Gear.Yellow,Gear.Blue);
            PlaceGarageLoot();
            RefreshLocks();
            if(Nightmare && Done(Gear.Orange) && !Done(Gear.Spare))SetDrawer(toolDrawer,true);
            if(CanEscape)
                foreach(var pair in locks)if(pair.Value==Gear.Switch)OpenLeaf(pair.Key);
        }

        internal void BindHand(Transform camera)
        {
            hand=Node("В руке",camera,new Vector3(.185f,-.138f,.39f));
            ShowHand();
        }
        void ShowHand()
        {
            if(!hand || Held==Gear.None)return;
            var t=gearModels[Held];
            t.SetParent(hand,false);
            t.localPosition=Vector3.zero;
            t.localRotation=Held==Gear.Remote?Quaternion.Euler(-65,0,20):Quaternion.Euler(-14,12,24);
            t.localScale=Vector3.one*(Held==Gear.Cutters?.38f:Held==Gear.Hammer?.52f:.79f);
            t.GetComponent<Collider>().enabled=false;
            t.gameObject.SetActive(true);
        }
        internal void HandVisible(bool show)
        {
            if(hand && hand.gameObject.activeSelf!=show)hand.gameObject.SetActive(show);
        }
        void RefreshLocks()
        {
            foreach(var pair in locks)
            {
                var body=pair.Key.GetComponent<Rigidbody>();
                body.constraints=Done(pair.Value)?RigidbodyConstraints.None:RigidbodyConstraints.FreezeAll;
                var tag=pair.Key.transform.Find("Метка замка");
                if(tag)tag.gameObject.SetActive(!Done(pair.Value));
            }
            foreach(var seal in seals)seal.Value.SetActive(!Done(seal.Key));
            foreach(var pair in controls)
                if(pair.Value==Gear.Hammer)pair.Key.enabled=!CanEscape;
            lockerLatch.SetActive(!Done(Gear.Green));
            if(pinPad)pinPad.SetActive(!run.lockerUnlocked);
            if(LockerReady)cabinetDoor.transform.localRotation=Quaternion.Euler(0,-108,0);
            foreach(var pair in gearModels)
                pair.Value.gameObject.SetActive((!Done(pair.Key) || pair.Key==Gear.Remote && (Held==Gear.Remote || run.dropped.ContainsKey(pair.Key))) &&
                    ((requires[pair.Key]==Gear.Green?LockerReady:Done(requires[pair.Key])) || run.dropped.ContainsKey(pair.Key) || pair.Key==Held));
            if(safe && (!run.unlocked || run.spent))gearModels[Gear.Taser].gameObject.SetActive(false);
            var color=CanEscape?Color.green:Done(Gear.Fuse)?new Color(1,.53f,.05f):Color.red;
            statusLamp.SetColor("_BaseColor",color);
            statusLamp.SetColor("_EmissionColor",color);
        }
        internal void UpdateDrawerItem()
        {
            if(!Nightmare || !Done(Gear.Orange) || Done(Gear.Spare) || Held==Gear.Spare || run.dropped.ContainsKey(Gear.Spare))return;
            var obj=gearModels[Gear.Spare].gameObject;
            if(obj.activeSelf!=(toolDrawer.progress>.75f))obj.SetActive(toolDrawer.progress>.75f);
        }
        void PlaceDrop(Gear g,Vector3 position)
        {
            var t=gearModels[g];
            t.SetParent(yard,false);
            t.localPosition=position;
            t.localScale=Vector3.one;
            t.localRotation=g==Gear.Remote?Quaternion.identity:Quaternion.Euler(90,90,0);
            t.GetComponent<Collider>().enabled=true;
        }
        internal bool Drop(Vector3 feet,Vector3 forward,SwampPatrol hunter)
        {
            if(Held==Gear.None)return false;
            var gear=Held;
            var item=gearModels[gear];
            var point=feet+Vector3.up*Mathf.Clamp(hand.position.y-feet.y,.45f,1.45f);
            const float throwRange=1.25f;
            float reach=Physics.SphereCast(point,.15f,forward,out var wall,throwRange,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)?Mathf.Max(0,wall.distance-.05f):throwRange;
            // Shorten the throw above a moving drawer, a steep edge or an open stairwell.
            var pos=feet;
            for(int i=0;i<5;i++)
            {
                var probe=point+forward*(reach*(1-.2f*i));
                if(!Physics.Raycast(probe,Vector3.down,out var ground,5f,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) || ground.normal.y<.65f || ground.rigidbody)continue;
                pos=ground.point;
                break;
            }
            var local=yard.InverseTransformPoint(pos+Vector3.up*(colors.ContainsKey(gear)?.018f:.069f));
            run.dropped[gear]=local;
            run.held=Gear.None;
            item.SetParent(yard,true);
            StartCoroutine(Toss(gear,item,local,hunter));
            return true;
        }

        System.Collections.IEnumerator Toss(Gear gear,Transform item,Vector3 end,SwampPatrol hunter)
        {
            var start=item.localPosition;
            var scale=item.localScale;
            var rotation=item.localRotation;
            var resting=gear==Gear.Remote?Quaternion.identity:Quaternion.Euler(90,90,0);
            const float gravity=9.81f,lift=1.05f;
            float duration=(lift+Mathf.Sqrt(lift*lift+2*gravity*Mathf.Max(0,start.y-end.y)))/gravity;
            bool falling=false;
            // The hand's pickup sensor stays disabled until the landing.
            for(float t=0;t<duration;t+=Time.deltaTime)
            {
                float u=t/duration;
                var next=Vector3.Lerp(start,end,u)+Vector3.up*(.5f*gravity*t*(duration-t));
                // A low railing or the edge of a desk can interrupt the arc.
                if(!falling && Physics.Linecast(item.position,yard.TransformPoint(next),out var hit,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !hit.rigidbody)
                {
                    var above=hit.point+hit.normal*.035f;
                    if(Physics.Raycast(above,Vector3.down,out var floor,5f,Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && floor.normal.y>=.65f && !floor.rigidbody)
                    {
                        end=yard.InverseTransformPoint(floor.point+Vector3.up*(colors.ContainsKey(gear)?.018f:.069f));
                        run.dropped[gear]=end;
                        if(hit.normal.y>=.65f)break;
                        falling=true;
                        start=yard.InverseTransformPoint(above);
                        duration=Mathf.Sqrt(2*Mathf.Max(.001f,start.y-end.y)/gravity);
                        t=0;
                        rotation=item.localRotation;
                        scale=item.localScale;
                        item.localPosition=start;
                        yield return null;
                        continue;
                    }
                }
                item.localPosition=next;
                item.localScale=Vector3.Lerp(scale,Vector3.one,u);
                item.localRotation=Quaternion.Slerp(rotation,resting,u);
                yield return null;
            }
            PlaceDrop(gear,end);
            SoundStage.Play("World.item_drop",item.position);
            if(hunter)hunter.Hear(item.position,float.PositiveInfinity,true);
        }

        internal readonly struct Interaction
        {
            internal readonly Gear gear;
            internal readonly bool pickup;
            internal Interaction(Gear g,bool pick=false){gear=g;pickup=pick;}
            internal bool Valid=>gear!=Gear.None;
        }
        Gear GateStep=>!Done(Gear.Hammer)?Gear.Hammer:!Done(Gear.Cutters)?Gear.Cutters:!Done(Gear.Red)?Gear.Red:Gear.Switch;
        internal Interaction Inspect(Collider c,HingeJoint hinge,Drawer drawer)
        {
            if(c && pickups.TryGetValue(c,out var g))return new Interaction(g,true);
            if(hinge && locks.TryGetValue(hinge,out var key) && !Done(key))
                return new Interaction(key==Gear.Switch?GateStep:key);
            if(drawer!=null && drawer==toolDrawer && Nightmare && !Done(Gear.Orange))return new Interaction(Gear.Orange);
            if(c && controls.TryGetValue(c,out var action))
            {
                if(action==Gear.Hammer)action=GateStep;
                else if(action==Gear.Fuse && Done(Gear.Fuse) && Nightmare)action=Gear.Spare;
                if(!Done(action))return new Interaction(action);
            }
            return default;
        }
        (Gear gear,bool pickup,Gear held,bool english) promptState;
        string promptText;
        internal string Prompt(Interaction a)
        {
            var state=(a.gear,a.pickup,Held,P.english);
            if(promptText==null || state!=promptState)
            {
                promptState=state;
                promptText=FormatPrompt(a);
            }
            return promptText;
        }
        string FormatPrompt(Interaction a)
        {
            if(a.pickup)return T("Взять • ","Take • ")+Label(a.gear);
            if(a.gear==Gear.Remote)return Held==Gear.Remote?T("Открыть ключом","Unlock quietly"):T("Открыть • сработает сигнализация","Open • triggers alarm");
            if(a.gear==Gear.Switch)return T("Привод • левый столб","Drive • left post");
            return (Held==a.gear?T("Применить • ","Use • "):T("Нужен предмет • ","Requires • "))+Label(a.gear);
        }
        internal string Act(Interaction a,Collider hit,HingeJoint door,Vector3 at,SwampPatrol hunter)
        {
            var g=a.gear;
            if(a.pickup)
            {
                if(Held!=Gear.None)return T("Сначала бросьте предмет в руке","Drop your item first");
                run.held=g;
                run.collected.Add(g);
                run.dropped.Remove(g);
                ShowHand();
                SoundStage.Play("World.switch_click",at);
                return Hard?Label(g):Label(g)+"  •  "+Destination(g);
            }
            if(g==Gear.Switch)
            {
                if(Hard && (GateStep!=Gear.Switch || !Done(Gear.Fuse) || Nightmare && !Done(Gear.Spare)))
                    return T("Привод не работает","Drive inactive");
                if(GateStep!=Gear.Switch)return T("На воротах ещё есть запоры","Gate still secured");
                if(!Done(Gear.Fuse) || Nightmare && !Done(Gear.Spare))return T("Проверьте питание в щите","Check the fuse box");
                if(!hit || !controls.TryGetValue(hit,out var panel) || panel!=Gear.Switch)
                    return T("Включите привод на левом столбе","Activate the drive on the left post");
            }
            else if(g!=Gear.Remote)
            {
                if(Held!=g)return Hard?T("Заперто","Locked"):Prompt(a);
                run.held=Gear.None;
            }
            if(g==Gear.Hammer)ReleaseBoards();
            run.used.Add(g);
            RefreshLocks();
            if(g==Gear.Green && NeedsPin)return Hard?T("Замок открыт","Unlocked"):LockerObjective;
            if(g==Gear.Orange)
            {
                SetDrawer(toolDrawer,true);
                UpdateDrawerItem();
            }
            if(g==Gear.Switch)
            {
                foreach(var pair in locks)if(pair.Value==Gear.Switch)OpenLeaf(pair.Key);
            }
            else if(door && locks.TryGetValue(door,out var key) && key==g)
            {
                OpenLeaf(door);
                if(g==Gear.Remote && Held!=Gear.Remote)TryCarAlarm(door,hunter);
            }
            bool loud=g is Gear.Hammer or Gear.Cutters or Gear.Switch;
            SoundStage.Play(g==Gear.Hammer?"Amb.timber_creak":g==Gear.Cutters?"World.item_drop":
                ((door && locks.ContainsKey(door)) || g==Gear.Switch)?"Door.Open":"World.switch_click",at);
            if(hunter && g!=Gear.Remote)hunter.Hear(at,loud?18:7,loud);
            if(Hard)return "";
            return Goal();
        }
        void ReleaseBoards()
        {
            var boards=seals[Gear.Hammer];
            seals.Remove(Gear.Hammer);
            foreach(var r in boards.GetComponentsInChildren<Renderer>()){glints.Remove(r);r.SetPropertyBlock(null);}
            foreach(Transform plank in boards.transform)
            {
                plank.gameObject.AddComponent<BoxCollider>();
                var body=plank.gameObject.AddComponent<Rigidbody>();
                body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
                body.AddForce(gate.forward*(.8f+plank.localPosition.y*.65f),ForceMode.VelocityChange);
                body.AddTorque(gate.right*4+gate.forward*(plank.localPosition.y-1)*5,ForceMode.VelocityChange);
                plank.gameObject.AddComponent<SwampImpact>();
            }
        }
        static void OpenLeaf(HingeJoint door)
        {
            var spring=door.spring;
            spring.targetPosition=OpenAngle(door);
            door.spring=spring;
            door.GetComponent<Rigidbody>().WakeUp();
        }
        internal string Destination(Gear g)=>g switch {
            Gear.Blue=>T("Откройте мастерскую","Unlock the workshop"),
            Gear.Taser=>T("Наведите на Сахура • один заряд","Aim at Sahur • one shot"),
            Gear.Hammer=>T("Сбейте доски с ворот","Pry off gate boards"),
            Gear.Yellow=>T("Откройте гараж","Unlock the garage"),
            Gear.Remote=>Done(Gear.Remote)?T("Бросьте использованный ключ","Drop the used key"):T("Откройте машину","Unlock the car"),
            Gear.Fuse or Gear.Spare=>panelHint,
            Gear.Green=>T("Шкаф в боксе ближе к колодцу","Locker in next bay towards well"),
            Gear.Cutters=>T("Перережьте цепь ворот","Cut the gate chain"),
            Gear.Violet=>T("Откройте уличную будку","Unlock the outhouse"),
            Gear.Orange=>T("Ящик стола за машиной","Drawer behind the car"),
            Gear.Red=>T("Откройте замок ворот","Unlock the gate"),
            _=>T("Привод слева от ворот","Drive left of gate")
        };
        Gear NextGear()
        {
            foreach(var g in order)if(!Done(g))return g;
            return Gear.None;
        }
        (int used,Gear held,bool unlocked,bool read,bool english) goalState;
        string goalText;
        internal string Goal()
        {
            var state=(run.used.Count,Held,run.lockerUnlocked,run.readCode,P.english);
            if(goalText==null || state!=goalState)
            {
                goalState=state;
                goalText=FormatGoal();
            }
            return goalText;
        }
        string FormatGoal()
        {
            if(CanEscape)return T("Ворота открыты","Gate open");
            if(Held!=Gear.None)return Destination(Held);
            if(NeedsPin)return LockerObjective;
            var next=NextGear();
            return next==Gear.Switch?Destination(next):T("Найти • ","Find • ")+Label(next);
        }
        internal string Hint()
        {
            var next=NextGear();
            if(NeedsPin)return LockerObjective;
            if(CanEscape || next==Gear.Switch)return Goal();
            if(Held!=Gear.None)
            {
                if(Held==Gear.Red && GateStep!=Gear.Red || Held==Gear.Cutters && !Done(Gear.Hammer))
                    return T("Освободите руки. Сначала нужен предмет • ","Drop this first. Required • ")+Label(GateStep);
                return Destination(Held);
            }
            if(run.dropped.ContainsKey(next))return Label(next)+T(" • оставлен на земле"," • dropped on the ground");
            return Label(next)+" • "+clues[next][P.english?1:0];
        }
        internal float Completion=>(float)run.used.Count/order.Count;
        internal bool DroppedTarget(out Vector3 world)
        {
            bool found=run.dropped.TryGetValue(NextGear(),out var local);
            world=yard.TransformPoint(local);
            return found && Held==Gear.None;
        }
        internal int ObjectivePages=>(order.Count+3)/4;
        internal string Objectives(int index)
        {
            string text="";
            for(int i=index*4;i<order.Count && i<index*4+4;i++)
            {
                var g=order[i];
                if(text.Length>0)text+="\n";
                text+=(Done(g)?T("Готово  ·  ","Done  ·  "):"") + Label(g)+"   —   "+Destination(g);
            }
            return text;
        }
        internal string Journal()
        {
            string note=T("На обороте схемы ворот чужой почерк. «Я спрятал синий ключ на диване в зале. Если услышишь сирену, не беги к воротам. Пережди в дальнем боксе.",
                "On the gate diagram someone wrote: “I hid the blue key on the sofa. When the alarm sounds, hide in the far bay.");
            if(!Hard)note+=Nights==6?T(" У тебя шесть ночей."," You have six nights."):T(" У тебя пять ночей."," You have five nights.");
            note+=T("».","”");
            if(Done(Gear.Remote))note+=T("\nНа брелоке нацарапано: «Щит у забора питает ворота. Зелёный ключ открывает шкаф в гараже».",
                "\nScratched into the fob: “The fuse box by the fence powers the gate. The green key opens the garage locker.”");
            if(Hard && Done(Gear.Green))note+=T("\nНа дверце шкафа вырезан силуэт будки. Под ним видны следы фиолетовой краски.",
                "\nAn outhouse is carved into the cabinet door. Flecks of violet paint remain.");
            if(lockerPin!=null && (NeedsPin || run.readCode))note+="\n"+LockerObjective;
            return note;
        }
    }
}
