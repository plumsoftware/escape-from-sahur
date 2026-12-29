using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        static readonly Vector3 FieldCenter=new(5.525f,0,5.6f);

        Transform workshopFloor,hutFloor;
        Light[] roomLights;
        readonly System.Collections.Generic.HashSet<Collider> partitions=new();
        readonly RaycastHit[] lightHits=new RaycastHit[16];
        float nextLightCheck;
        Vector3 lastLightEye;

        void CacheRoomLights()
        {
            roomLights=yard.GetComponentsInChildren<Light>();
            foreach(var name in new[]{"Старый особняк","Гараж","Кирпичное здание","Уличный туалет","Беседка"})
            {
                var building=yard.Find(name);
                if(!building)continue;
                foreach(var c in building.GetComponentsInChildren<Collider>())
                    if(!c.isTrigger && (c.transform==building ||
                       c.transform.parent==building && (c is MeshCollider || c.GetComponent<HingeJoint>())))
                        partitions.Add(c);
            }
            nextLightCheck=0;
        }

        internal float WallDistance(Vector3 origin,Vector3 direction,float distance)
        {
            int count=Physics.RaycastNonAlloc(origin,direction,lightHits,distance,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
                if(partitions.Contains(lightHits[i].collider))
                    distance=Mathf.Min(distance,lightHits[i].distance);
            return distance;
        }

        // Mobile forward lighting has no point-light shadow maps. Cull lights
        // behind solid partitions before Unity selects the lights for each mesh.
        internal void UpdateRoomLights(Vector3 eye,bool force=false)
        {
            if(roomLights==null)return;
            if(!force && Time.time<nextLightCheck && (eye-lastLightEye).sqrMagnitude<.09f)return;
            nextLightCheck=Time.time+.1f;
            lastLightEye=eye;
            foreach(var lamp in roomLights)
            {
                if(!lamp || lamp.type!=LightType.Point)continue;
                var source=lamp.transform.position;
                float radius=lamp.range+3f;
                var delta=source-eye;
                float squared=delta.sqrMagnitude;
                if(squared>=radius*radius)
                {
                    if(lamp.enabled)lamp.enabled=false;
                    continue;
                }
                float distance=Mathf.Sqrt(squared);
                // Test both directions for single-sided walls. Furniture is not a partition.
                bool visible=distance<.01f ||
                    WallDistance(eye,delta/distance,distance)>=distance &&
                    WallDistance(source,-delta/distance,distance)>=distance;
                if(lamp.enabled!=visible)lamp.enabled=visible;
            }
        }
        // The imported workshop slab slopes from 0.004 m up to 0.039 m at the entrance.
        const float WorkshopDeck=.049f;

        internal bool InsideOutbuilding(Vector3 feet)
        {
            bool Inside(Transform floor)
            {
                if(!floor)return false;
                var p=floor.InverseTransformPoint(feet);
                return p.y>-.25f && p.y<2.5f && Mathf.Abs(p.x)<.5f && Mathf.Abs(p.z)<.5f;
            }
            if(gazebo)
            {
                var local=gazebo.InverseTransformPoint(feet);
                if(Mathf.Abs(local.x)<3.54f && local.z> -1.95f && local.z<2.7f &&
                   local.y>-.25f && local.y<2.9f)return true;
            }
            return Inside(workshopFloor) || Inside(hutFloor);
        }

        Transform TimberFloor(Transform site,Vector3 center,float width,float depth,int count)
        {
            var floor=Node("Дощатый настил",site,center);
            floor.localScale=new Vector3(width,1,depth);
            var wood=Finish(new Color(.54f,.39f,.26f));
            var pale=Finish(new Color(.61f,.46f,.32f));
            // Keep the dark backing visible between planks above both original slabs.
            Block(floor,Vector3.down*.027f,new Vector3(1,.042f,1),Finish(new Color(.22f,.15f,.1f)));
            for(int i=0;i<count;i++)
                Block(floor,new Vector3((i+.5f)/count-.5f,-.003f,0),
                    new Vector3(1f/count-.005f/width,.006f,1),i%3==1?pale:wood);
            BatchBlocks(floor,wood);
            BatchBlocks(floor,pale);
            if(physics)Box(floor,Vector3.down*.024f,new Vector3(1,.048f,1));
            return floor;
        }

        void HangingBulb(Transform site,Vector3 ceiling,float height,float range,float power)
        {
            var socket=Node("Подвесная лампа",site,new Vector3(ceiling.x,height,ceiling.z));
            var metal=Finish(new Color(.16f,.14f,.12f));
            float length=ceiling.y-height;
            Block(socket,Vector3.up*(length*.5f),new Vector3(.016f,length,.016f),metal);
            Block(socket,Vector3.up*.085f,new Vector3(.105f,.13f,.105f),metal);
            var bulb=Node("Лампочка",socket);
            bulb.localScale=new Vector3(.155f,.205f,.155f);
            var warm=new Color(1,.83f,.62f);
            Visual(bulb,Resources.GetBuiltinResource<Mesh>("Sphere.fbx"),Finish(warm,3));
            var source=Node("Свет лампы",socket,Vector3.down*.14f).gameObject.AddComponent<Light>();
            source.type=LightType.Point;
            source.shadows=LightShadows.None;
            source.color=warm;
            source.range=range;
            source.intensity=power*Mathf.Max(.85f,HouseLight);
        }

        void CeilingFixture(Transform site,Vector3 ceiling,float range,float power)
        {
            var root=Node("Потолочный светильник",site,ceiling);
            var steel=Finish(new Color(.21f,.22f,.22f));
            var warm=new Color(1,.78f,.52f);
            Block(root,Vector3.down*.06f,new Vector3(.055f,.12f,.055f),steel);
            Block(root,Vector3.down*.14f,new Vector3(.48f,.05f,.24f),steel);
            Block(root,Vector3.down*.19f,new Vector3(.4f,.06f,.18f),Finish(warm,2));
            var lamp=Node("Тёплый свет",root,Vector3.down*.36f).gameObject.AddComponent<Light>();
            lamp.type=LightType.Point;
            lamp.color=warm;
            lamp.range=range;
            lamp.intensity=power*HouseLight;
        }

        void Fixtures()
        {
            // The workbench faces local +X in its GLB. The workshop faces east.
            var bench=Node("Верстак",yard,brickBuilding+new Vector3(-2.44f,WorkshopDeck+.001f,1.16f),90);
            // Only the wooden frame and worktop, without the vise and tool sets.
            var frame=Surface("35_2");
            foreach(var p in Read(35))
                if(p.mat==frame)Visual(Node("Стол",bench),p.mesh,p.mat);
            var lamp=Node("Свет над верстаком",bench,new Vector3(-.21f,1.63f,.44f));
            Block(lamp,new Vector3(-.23f,.16f,0),new Vector3(.5f,.04f,.04f),Finish(new Color(.2f,.19f,.17f)));
            var light=lamp.gameObject.AddComponent<Light>();
            light.type=LightType.Point;
            light.color=new Color(1,.72f,.4f);
            light.range=3.1f;
            light.intensity=2.3f;
            var filament=new Material(Surface("33_0"));
            filament.EnableKeyword("_EMISSION");
            filament.SetColor("_EmissionColor",light.color*3);
            owned.Add(filament);
            foreach(var part in Read(33))
            {
                var glass=Node("Лампа верстака",lamp,Vector3.up*.14f);
                glass.localScale=Vector3.one*.55f;
                Visual(glass,part.mesh,filament);
            }
            if(physics)Box(bench,new Vector3(-.04f,.4835f,0),new Vector3(.69f,.967f,2.32f));

            var field=Node("Кукуруза",yard,new Vector3(LeftFence+.48f,0,Entrance+.48f));
            corn=field;
            var random=new System.Random(611);
            float Range(float low,float high)=>Mathf.Lerp(low,high,(float)random.NextDouble());
            var maize=Read(34)[0];
            for(int row=0;row<15;row++)
            {
                var plants=new System.Collections.Generic.List<CombineInstance>();
                for(int column=0;column<18;column++)
                {
                    if(row>0 && column>0 && random.Next(18)==0) continue;
                    float x=column*.65f+Range(-.1f,.1f);
                    float z=row*.8f+Range(-.09f,.09f);
                    // Leave 2 m of clear ground even after allowing for the longest leaves.
                    if((new Vector3(x,0,z)-FieldCenter).sqrMagnitude<2.9f*2.9f)continue;
                    plants.Add(new CombineInstance{mesh=maize.mesh,
                        transform=Matrix4x4.TRS(new Vector3(x,0,z),Quaternion.Euler(0,Range(0,360),0),Vector3.one*Range(.77f,1.02f))});
                }
                var strip=new Mesh{name="Кукуруза"};
                strip.CombineMeshes(plants.ToArray());
                owned.Add(strip);
                Visual(Node("Ряд",field),strip,maize.mat);
            }

            Bulb(-2.8f,6.79f,1.6f,0);
            Bulb(5,3.63f,2.15f,7);
            Bulb(-1.42f,3.63f,8.35f,13);
        }

        void Bulb(float x,float y,float z,float offset)
        {
            var root=Node("Потолочная лампа",yard,cottage+new Vector3(x,y-.005f,z));
            var glow=new Material(Surface("33_0"));
            glow.EnableKeyword("_EMISSION");
            owned.Add(glow);
            foreach(var p in Read(33)) Visual(Node("Колба",root),p.mesh,glow);
            var bulb=Node("Свет",root,Vector3.down*.26f).gameObject.AddComponent<Light>();
            bulb.type=LightType.Point;
            bulb.color=new Color(1,.71f,.42f);
            bulb.range=3.65f;
            bulb.intensity=.85f;
            if(physics) root.gameObject.AddComponent<SwampFixtures>().Bind(bulb,glow,offset,HouseLight);
        }
    }

    public sealed class SwampFixtures : MonoBehaviour
    {
        Light bulb;
        Material glow;
        float offset,brightness;
        float flickerUntil;
        float lastPower=-1;
        internal void Flicker()=>flickerUntil=Time.time+1.4f;

        internal void Bind(Light source,Material material,float delay,float factor)
        {
            bulb=source;
            glow=material;
            offset=delay;brightness=factor;
        }

        void Update()
        {
            float t=Mathf.Repeat(Time.time+offset,23);
            float power=Mathf.SmoothStep(0,1,Mathf.Min(t,15-t)/1.6f);
            if(Time.time<flickerUntil && PlayerProfile.P.flashes)
                power=.42f+.38f*Mathf.Sin(9*(flickerUntil-Time.time));
            if(lastPower==power)return;
            lastPower=power;
            bulb.intensity=power*.85f*brightness;
            // Visibility belongs to the room check, including during a flicker.
            glow.SetColor("_EmissionColor",bulb.color*(power*1.35f));
        }
    }
}
