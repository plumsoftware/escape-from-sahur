using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        internal Transform SeatMess()
        {
            var root=Node("На диване",yard,cottage+new Vector3(5.64f,Down+.298f,3.91f));
            var parts=Read(32);
            foreach(var p in parts) Visual(Node("Кучка",root),p.mesh,p.mat);
            if(parts.Count==0) return root;
            var mesh=new Mesh { name="Муха",
                vertices=new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.forward,Vector3.right,Vector3.back},
                triangles=new[]{0,2,3,0,3,4,0,4,5,0,5,2,1,3,2,1,4,3,1,5,4,1,2,5} };
            mesh.RecalculateNormals();
            owned.Add(mesh);
            var bodies=new Transform[8];
            for(int i=0;i<bodies.Length;i++)
            {
                var body=bodies[i]=Node("Муха",root);
                Visual(body,mesh,parts[0].mat);
                body.localScale=new Vector3(.006f,.006f,.0115f);
            }
            root.gameObject.AddComponent<SwampFlies>().Initialize(bodies);
            return root;
        }
    }

    public sealed class SwampFlies : MonoBehaviour
    {
        Transform[] flies;
        internal void Initialize(Transform[] bodies)
        {
            flies=bodies;
            }

        void Update()
        {
            if(flies==null) return;
            for(int i=0;i<flies.Length;i++)
            {
                if(!flies[i]) continue;
                float t=Time.time*(4+i*.52f)+i*13;
                float r=.115f+.055f*Mathf.Sin(2.4f*t);
                flies[i].localPosition=new Vector3(r*Mathf.Cos(t),.21f+.09f*Mathf.Sin(1.7f*t),r*Mathf.Sin(t));
                flies[i].localRotation=Quaternion.Euler(18*Mathf.Sin(3*t),-t*Mathf.Rad2Deg,0);
            }
        }
    }
}
