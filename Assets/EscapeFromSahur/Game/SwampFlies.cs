using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        internal Transform SeatMess()
        {
            var root=Node("На диване",yard,cottage+new Vector3(5.64f,Down+.298f,3.91f));
            foreach(var p in Read(32)) Visual(Node("Кучка",root),p.mesh,p.mat);
            root.gameObject.AddComponent<SwampFlies>();
            return root;
        }
    }

    public sealed class SwampFlies : MonoBehaviour
    {
        readonly Transform[] flies=new Transform[8];
        void Start()
        {
            var source=gameObject.AddComponent<AudioSource>();
            source.clip=Resources.Load<AudioClip>("Flies");
            source.spatialBlend=1;
            source.dopplerLevel=0;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.minDistance=.5f;
            source.maxDistance=3.2f;
            source.volume=.33f;
            source.loop=true;
            source.Play();
            var material=GetComponentInChildren<MeshRenderer>().sharedMaterial;
            for(int i=0;i<flies.Length;i++)
            {
                var body=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                body.name="Муха";
                body.GetComponent<Collider>().enabled=false;
                body.GetComponent<Renderer>().sharedMaterial=material;
                flies[i]=body.transform;
                flies[i].SetParent(transform,false);
                flies[i].localScale=new Vector3(.012f,.012f,.023f);
            }
        }

        void Update()
        {
            for(int i=0;i<flies.Length;i++)
            {
                float t=Time.time*(4+i*.52f)+i*13;
                float r=.115f+.055f*Mathf.Sin(2.4f*t);
                flies[i].localPosition=new Vector3(r*Mathf.Cos(t),.21f+.09f*Mathf.Sin(1.7f*t),r*Mathf.Sin(t));
                flies[i].localRotation=Quaternion.Euler(18*Mathf.Sin(3*t),-t*Mathf.Rad2Deg,0);
            }
        }
    }
}
