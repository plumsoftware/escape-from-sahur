using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        static readonly Vector3 FieldCenter=new(5.525f,0,5.6f);

        void Fixtures()
        {
            var floor=Node("Настил мастерской",yard,brickBuilding+new Vector3(-2.56f,.002f,0));
            var deck=new Vector3(5.06f,.042f,3.64f);
            Block(floor,Vector3.zero,deck,Surface("21_38"));
            if(physics)Box(floor,Vector3.zero,deck);
            // The workbench faces local +X in its GLB. The workshop faces east.
            var bench=Node("Верстак с инструментами",yard,brickBuilding+new Vector3(-2.44f,.024f,1.16f),90);
            foreach(var p in Read(35)) Visual(Node(p.mat.name,bench),p.mesh,p.mat);
            var lamp=Node("Свет над верстаком",bench,new Vector3(-.21f,1.63f,.44f));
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
            if(physics)
            {
                Box(bench,new Vector3(-.04f,.4835f,0),new Vector3(.69f,.967f,2.32f));
                Box(bench,new Vector3(-.34f,1.61f,-.27f),new Vector3(.13f,1.06f,1.66f));
            }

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
            bulb.intensity=power*.85f*brightness;
            bulb.enabled=power>.005f;
            glow.SetColor("_EmissionColor",bulb.color*(power*1.35f));
        }
    }
}
