using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        void BirthdayRoom()
        {
            // Face the entrance across the room. The model's toes point towards -Z.
            var room=Node("День рождения",yard,cottage+new Vector3(4.4f,Down,7.53f),42);
            var pivot=Node("Подвес",room,Vector3.up*2.87f);
            var dancer=Node("Балерина",pivot,Vector3.down*2.49f);
            Vector3 Pose(Vector3 v)
            {
                if(v.y>1.21f)
                {
                    var neck=new Vector3(0,1.23f,0);
                    return neck+Quaternion.Euler(-30,0,0)*(v-neck);
                }
                if(v.y<1.035f || Mathf.Abs(v.x)<.115f)return v;
                float sign=Mathf.Sign(v.x);
                var shoulder=new Vector3(.135f*sign,1.115f,0);
                return shoulder+Quaternion.Euler(0,0,sign*58)*(v-shoulder);
            }
            foreach(var p in Read(46))
            {
                var mesh=Instantiate(p.mesh);
                owned.Add(mesh);
                var points=mesh.vertices;
                for(int i=0;i<points.Length;i++)points[i]=Pose(points[i]);
                mesh.vertices=points;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                Visual(Node("Фигура",dancer),mesh,p.mat);
            }
            var lid=Node("Закрытое веко",dancer,Pose(new Vector3(.143f,1.513f,-.351f)));
            lid.localRotation=Quaternion.Euler(-30,0,0)*Quaternion.Euler(0,-22,0);
            var ball=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var skin=Node("Веко",lid);
            skin.localScale=new Vector3(.188f,.153f,.103f);
            Visual(skin,ball,Finish(new Color(.79f,.57f,.44f)));
            var lash=Finish(new Color(.04f,.016f,.012f));
            for(int i=-5;i<=5;i++)
            {
                var arc=Node("Ресницы",lid,new Vector3(i*.015f,-.02f+.00085f*i*i,-.053f+.00072f*i*i));
                arc.localScale=new Vector3(.022f,.011f,.013f);
                Visual(arc,ball,lash);
            }
            if(physics) Box(room,Vector3.up*1.3f,new Vector3(.58f,1.88f,.59f));
            var wrists=new Transform[2];
            var chains=new Transform[2];
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                var chain=Node("Цепь",room,new Vector3(side*.93f,2.88f,0));
                chains[i]=chain;
                foreach(var p in Read(47)) Visual(Node("Звено",chain),p.mesh,p.mat);
                var wrist=Node("Запястье",dancer,Pose(new Vector3(side*.574f,1.098f,0)));
                SwampBirthday.Attach(chain,wrist);
                wrists[i]=wrist;
            }
            var table=Node("Праздничный стол",yard,cottage+new Vector3(4.46f,Down,6.03f),90);
            foreach(var p in Read(48)) Visual(Node("Стол",table),p.mesh,p.mat);
            if(physics) Box(table,Vector3.up*.39f,new Vector3(.78f,.79f,1.45f));
            var cake=Node("Торт",table,new Vector3(0,.795f,-.08f),45);
            foreach(var p in Read(49)) Visual(Node("Торт",cake),p.mesh,p.mat);

            Material Wax(Color color,float emission)
            {
                var m=new Material(Surface("8_0").shader);
                m.SetColor("_BaseColor",color);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",color*emission);
                owned.Add(m);
                return m;
            }
            var wax=Wax(new Color(1,.77f,.41f),.52f);
            var fire=Wax(new Color(1,.42f,.055f),5);
            // Reuse the built-in rounded geometry without adding physics objects.
            var sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            Transform Bead(Transform parent,Vector3 pos,Vector3 scale,Material material)
            {
                var t=Node("Воск",parent,pos);
                t.localScale=scale;
                Visual(t,sphere,material);
                return t;
            }
            var candle=Node("Свеча",cake,Vector3.up*.402f);
            candle.localScale=new Vector3(.031f,.092f,.031f);
            Visual(candle,Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"),wax);
            Block(cake,Vector3.up*.503f,new Vector3(.006f,.024f,.006f),lash);
            var flames=new[]{Bead(cake,Vector3.up*.537f,new Vector3(.028f,.068f,.028f),fire)};
            var glow=Node("Свет свечи",cake,Vector3.up*.59f).gameObject.AddComponent<Light>();
            glow.type=LightType.Point;
            glow.color=new Color(1,.49f,.17f);
            glow.range=3.45f;
            glow.intensity=2.3f;
            if(physics) room.gameObject.AddComponent<SwampBirthday>().Bind(pivot,chains,wrists,flames,glow,HouseLight);
        }
    }

    public sealed class SwampBirthday : MonoBehaviour
    {
        Transform pivot;
        Transform[] chains,wrists,flames;
        Light glow;
        float brightness;

        internal void Bind(Transform p,Transform[] links,Transform[] hands,Transform[] fire,Light light,float factor)
        {
            pivot=p; chains=links; wrists=hands; flames=fire; glow=light;brightness=factor;
        }

        internal static void Attach(Transform chain,Transform wrist)
        {
            var delta=wrist.position-chain.position;
            chain.rotation=Quaternion.FromToRotation(Vector3.up,delta);
            chain.localScale=new Vector3(.7f,delta.magnitude+.016f,.7f);
        }

        void Update()
        {
            float t=Time.time;
            pivot.localRotation=Quaternion.Euler(1.65f*Mathf.Sin(t*2.12f),0,0);
            for(int i=0;i<2;i++)
            {
                Attach(chains[i],wrists[i]);

            }
            flames[0].localScale=new Vector3(.028f,.066f+.011f*Mathf.Sin(t*17),.028f);
            glow.intensity=(1.65f+Mathf.PerlinNoise(t*7,2)*1.25f)*brightness;
        }
    }
}
