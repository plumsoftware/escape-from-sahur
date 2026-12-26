using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        void Fixtures()
        {
            // The workbench faces local +X in its GLB. The workshop faces east.
            var bench=Node("Верстак с инструментами",yard,brickBuilding+new Vector3(-2.44f,.024f,1.16f),90);
            foreach(var p in Read(35)) Visual(Node(p.mat.name,bench),p.mesh,p.mat);
            if(physics)
            {
                Box(bench,new Vector3(-.04f,.54f,0),new Vector3(.69f,1.08f,2.32f));
                Box(bench,new Vector3(-.34f,1.61f,-.27f),new Vector3(.13f,1.06f,1.66f));
            }

            var field=Node("Кукуруза",yard,new Vector3(-15.9f,0,-11.65f));
            var random=new System.Random(611);
            float Range(float low,float high)=>Mathf.Lerp(low,high,(float)random.NextDouble());
            var maize=Read(34)[0];
            for(int row=0;row<6;row++)
            for(int column=0;column<9;column++)
            {
                if(random.Next(18)==0) continue;
                float x=column*.65f+Range(-.1f,.1f);
                float z=row*.8f+Range(-.09f,.09f);
                var stalk=Node("Стебель",field,new Vector3(x,0,z),Range(0,360));
                stalk.localScale=Vector3.one*Range(.77f,1.02f);
                Visual(stalk,maize.mesh,maize.mat);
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
            if(physics) root.gameObject.AddComponent<SwampFixtures>().Bind(bulb,glow,offset);
        }
    }

    public sealed class SwampFixtures : MonoBehaviour
    {
        Light bulb;
        Material glow;
        float offset;

        internal void Bind(Light source,Material material,float delay)
        {
            bulb=source;
            glow=material;
            offset=delay;
        }

        void Update()
        {
            float t=Mathf.Repeat(Time.time+offset,23);
            float power=Mathf.SmoothStep(0,1,Mathf.Min(t,15-t)/1.6f);
            bulb.intensity=power*.85f;
            bulb.enabled=power>.005f;
            glow.SetColor("_EmissionColor",bulb.color*(power*1.35f));
        }
    }
}
