using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        AudioSource carAlarm;
        Transform garageCar;
        Vector3 garageApproach;
        readonly Transform[] garageRacks=new Transform[2];

        void GarageShelves(Transform block)
        {
            // Both backs meet the same partition (z = -.06) in the bay next to the car.
            for(int i=0;i<garageRacks.Length;i++)
                garageRacks[i]=MetalRack(block,new Vector3(-1.5f+i*2,.055f,-.336f));
        }

        Transform MetalRack(Transform parent,Vector3 position)
        {
            var rack=Model(70,parent,position);
            if(!physics)return rack;
            // Leave the spaces between boards open for pickup rays.
            for(int level=0;level<5;level++)
                Box(rack,new Vector3(0,.153f+level*.4f,0),new Vector3(1.51f,.05f,.52f));
            foreach(float x in new[]{-.76f,.76f})
                Box(rack,new Vector3(x,1,0),new Vector3(.03f,2,.55f));
            return rack;
        }

        static Vector3 RackPoint(System.Random rng,float lift)=>new Vector3(
            (float)rng.NextDouble()*.24f-.12f,.578f+.4f*rng.Next(3)+lift,-.065f);

        void PlaceGarageLoot()
        {
            var rng=new System.Random(run.seed ^ 22179);
            var spots=new System.Collections.Generic.List<(Transform parent,Vector3 point,string ru,string en)>();
            foreach(var rack in garageRacks)
                spots.Add((rack,RackPoint(rng,.022f),"Металлический стеллаж в боксе рядом с машиной",
                    "Metal rack in the bay next to the car"));
            spots.Add((yard,new Vector3(19.36f,1.083f,-11.86f),"Полка в крайнем боксе у переднего забора",
                "Shelf in the end bay nearest the front fence"));
            if(!Nightmare)
                spots.Add((yard,new Vector3(19.14f,1.052f,-7.96f),"Стол за машиной","Table behind the car"));

            void PlaceKey(Gear key,Gear needs)
            {
                spots.RemoveAll(s=>!LootSpace(s.parent.TransformPoint(s.point)));
                if(spots.Count==0)
                {
                    PlaceStorageKey(key,needs);
                    return;
                }
                int index=rng.Next(spots.Count);
                var spot=spots[index];
                spots.RemoveAt(index);
                Item(key,needs,spot.parent,spot.point,spot.ru,spot.en);
            }
            // Reserve a visible middle shelf first. No unlock or stock roll hides the fob.
            int shelf=rng.Next(garageRacks.Length);
            spots.RemoveAt(shelf);
            Item(Gear.Remote,Gear.None,garageRacks[shelf],new Vector3(0,1.001f,-.12f),
                "Средняя полка металлического стеллажа в боксе рядом с машиной",
                "Middle shelf of a metal rack in the bay next to the car");
            PlaceKey(Hard?Gear.Violet:Gear.Red,Gear.Green);
            if(Nightmare)PlaceKey(Gear.Orange,Gear.Violet);
            if(!Nightmare && rng.Next(4)==0)PlaceKey(Gear.Green,Gear.Yellow);
            else PlaceStorageKey(Gear.Green,Gear.None);
        }

        internal void TryCarAlarm(HingeJoint door,SwampPatrol hunter)
        {
            if(!carAlarm || door.transform.parent!=carAlarm.transform || carAlarm.isPlaying) return;
            carAlarm.volume=PlayerProfile.P.effects*.08f;
            carAlarm.Play();
            // The car itself is a navigation obstacle. Investigate the bay entrance.
            if(hunter) StartCoroutine(AlarmPulse(hunter));
        }

        System.Collections.IEnumerator AlarmPulse(SwampPatrol hunter)
        {
            var interval=new WaitForSeconds(1.25f);
            while(carAlarm && carAlarm.isPlaying && hunter)
            {
                hunter.Hear(garageApproach,23,true);
                yield return interval;
            }
        }

        static AudioClip AlarmClip()
        {
            const int rate=22050;
            var clip=AudioClip.Create("Car alarm",10*rate,1,rate,false);
            var samples=new float[clip.samples];
            // Twenty half-second siren sweeps with short attack and release ramps.
            for(int i=0;i<rate/2;i++)
            {
                float t=(float)i/rate;
                float angle=2*Mathf.PI*(690*t+740*t*t);
                float gain=Mathf.Clamp01(Mathf.Min(t,.46f-t)*80);
                samples[i]=gain*(.51f*Mathf.Sin(angle)+.18f*Mathf.Sin(2*angle)+.09f*Mathf.Sin(3*angle));
            }
            for(int i=1;i<20;i++) System.Array.Copy(samples,0,samples,i*(rate/2),rate/2);
            clip.SetData(samples,0);
            return clip;
        }

        void Garage()
        {
            var block=Node("Гараж",yard,new Vector3(17,0,-6),180);
            var parts=Read(36);
            if(physics)
            {
                Box(block,new Vector3(-1.59f,1.115f,-3.95f),new Vector3(1.94f,2.23f,.12f));
                Box(block,new Vector3(2.33f,1.115f,-3.95f),new Vector3(1.99f,2.23f,.12f));
            }
            foreach(var p in parts)
                if(p.mat!=Surface("36_1")) Visual(Node("Корпус",block),p.mesh,p.mat);

            if(physics)
            {
                Box(block,new Vector3(-2.56f,1.115f,0),new Vector3(.1f,2.23f,16));
                Box(block,new Vector3(.4f,2.46f,0),new Vector3(6,.46f,16));
                foreach(float z in new[]{-7.91f,0,3.95f,7.91f})
                    Box(block,new Vector3(.445f,1.115f,z),new Vector3(5.91f,2.23f,.12f));
            }

            foreach(float center in new[]{-5.93f,-1.975f,1.975f,5.93f})
            {
                foreach(var p in parts)
                {
                    if(p.mat!=Surface("36_1")) continue;
                    var leaf=Node("Ворота гаража",block,new Vector3(3.31f,0,center),90);
                    var panel=Node("Полотно ворот",leaf);
                    panel.localScale=new Vector3(.968f,1,1);
                    Visual(panel,p.mesh,p.mat);
                    if(!physics || p.leaf==0) continue;
                    float side=p.leaf==1?-1:1;
                    Door(leaf,new Bounds(new Vector3(side*.915f,1.1f,0),
                        new Vector3(1.82f,2.02f,.08f)),36,p.leaf);
                    var hinge=leaf.GetComponent<HingeJoint>();
                    var limits=hinge.limits;
                    limits.min=side<0?-90:0;
                    limits.max=side<0?0:90;
                    hinge.limits=limits;
                }
            }

            GarageCar(block,2.29f);
            GarageShelves(block);
            // Far bay, with a full partitioned bay between the closet and car.
            PlaceWardrobe(block.localPosition+block.localRotation*new Vector3(-2.16f,.055f,-5.93f),-90);
            var table=Node("Гаражный стол",block,new Vector3(-2.14f,.055f,1.96f),-90);
            foreach(var p in Read(38))
            {
                var t=Node(p.leaf==0?"Стол":"Ящик",table);
                Visual(t,p.mesh,p.mat);
                if(!physics) continue;
                var b=p.mesh.bounds;
                if(p.leaf==0)
                {
                    // Leave a clear slot for the drawer and its interaction ray.
                    Box(t,new Vector3(0,.42f,0),new Vector3(2,.84f,.69f));
                    Box(t,new Vector3(0,.961f,0),new Vector3(2,.026f,.69f));
                    Box(t,new Vector3(.39f,.894f,0),new Vector3(1.22f,.105f,.69f));
                    Box(t,new Vector3(-.905f,.894f,0),new Vector3(.19f,.105f,.69f));
                    continue;
                }
                TraySides(t,b.min,b.max,Surface("21_22"));
                Box(t,b.center,b.size);
                var body=t.gameObject.AddComponent<Rigidbody>();
                body.isKinematic=true;
                body.interpolation=RigidbodyInterpolation.Interpolate;
                drawerRoot=t;
                toolDrawer=new Drawer{body=body,travel=.23f};
                drawers.Add(body,toolDrawer);
                if(PrototypeScreen.modeId!="nightmare")RegisterTray(toolDrawer,new Vector3(-.51f,.956f,-.29f),false);
            }

            foreach(var position in new[]{new Vector3(1.75f,.06f,-1.72f),new Vector3(-1,.06f,5.64f)})
            {
                var scrap=Node("Металлолом",block,position,position.x>0?25:-32);
                foreach(var p in Read(39)) Visual(Node("Металл",scrap),p.mesh,p.mat);
                if(!physics) continue;
                Box(scrap,new Vector3(0,.35f,0),new Vector3(1.44f,.7f,1.18f));
                var body=scrap.gameObject.AddComponent<Rigidbody>();
                body.mass=12;
                body.interpolation=RigidbodyInterpolation.Interpolate;
                scrap.gameObject.AddComponent<SwampImpact>();
            }
            var lamp=Node("Свет гаража",block,new Vector3(.95f,2.1f,1.96f)).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.range=5;
            lamp.color=new Color(1,.75f,.46f);
            lamp.intensity=1.1f;
            yardLamp=lamp;
        }

        void GarageCar(Transform block,float center)
        {
            var car=Node("Брошенная машина",block,new Vector3(.99f,.055f,center),180);
            garageCar=car;
            if(physics)
            {
                garageApproach=block.TransformPoint(4.5f,0,center);
                carAlarm=car.gameObject.AddComponent<AudioSource>();
                carAlarm.playOnAwake=false;
                carAlarm.spatialBlend=1;
                carAlarm.rolloffMode=AudioRolloffMode.Linear;
                carAlarm.minDistance=3;
                carAlarm.maxDistance=23;
                carAlarm.clip=AlarmClip();
                owned.Add(carAlarm.clip);
            }
            foreach(var p in Read(37))
            {
                var t=Node(p.leaf==0?"Кузов":"Дверь машины",car);
                Visual(t,p.mesh,p.mat);
                if(!physics) continue;
                if(p.leaf==0)
                {
                    // Leave the passenger cushion accessible from the open right door.
                    Box(t,new Vector3(0,.17f,0),new Vector3(4.02f,.34f,1.34f));
                    Box(t,new Vector3(-1.205f,.428f,0),new Vector3(1.61f,.176f,1.34f));
                    Box(t,new Vector3(1.115f,.428f,0),new Vector3(1.79f,.176f,1.34f));
                    Box(t,new Vector3(-.09f,.428f,-.25f),new Vector3(.62f,.176f,.84f));
                    continue;
                }
                var b=p.mesh.bounds;
                bool left=p.leaf!=3;
                float rearEdge=p.leaf==1?.435f:b.max.x;
                float frontEdge=p.leaf==2?.485f:b.min.x;
                var pivot=new Bounds(new Vector3((frontEdge+rearEdge)*.5f,b.center.y,left?-.89f:.89f),
                    new Vector3(rearEdge-frontEdge,b.size.y,.07f));
                Door(t,pivot,37,1);
                var joint=t.GetComponent<HingeJoint>();
                var limits=joint.limits;
                limits.min=left?0:-64;
                limits.max=left?64:0;
                joint.limits=limits;
            }
        }
    }
}
