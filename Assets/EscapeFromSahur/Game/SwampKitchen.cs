using System.Collections.Generic;
using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        internal sealed class Drawer
        {
            public Rigidbody body;
            public bool open;
            public float progress;
        }

        readonly Dictionary<Rigidbody,Drawer> drawers=new();

        internal Drawer FindDrawer(Collider hit)
        {
            var body=hit.attachedRigidbody;
            return body && drawers.TryGetValue(body,out var drawer)?drawer:null;
        }

        void FixedUpdate()
        {
            foreach(var drawer in drawers.Values)
            {
                float end=drawer.open?1:0;
                if(drawer.progress==end) continue;
                drawer.progress=Mathf.MoveTowards(drawer.progress,end,Time.fixedDeltaTime/.46f);
                float distance=Mathf.SmoothStep(0,.33f,drawer.progress);
                drawer.body.MovePosition(drawer.body.transform.parent.TransformPoint(0,0,-distance));
            }
        }

        static void Box(Transform owner,Vector3 center,Vector3 size)
        {
            var box=owner.gameObject.AddComponent<BoxCollider>();
            box.center=center;
            box.size=size;
        }

        void Kitchen()
        {
            var kitchen=Node("Кухня",yard,cottage+new Vector3(-1.17f,Down,10.64f));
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
                Node("Содержимое",t,new Vector3(c.x,b.min.y+.03f,c.z));
                Box(t,new Vector3(c.x,b.min.y+.01f,c.z),new Vector3(size.x,.02f,size.z));
                Box(t,new Vector3(c.x,c.y,b.min.z+.035f),new Vector3(size.x,size.y,.07f));
                Box(t,new Vector3(c.x,c.y,b.max.z-.01f),new Vector3(size.x,size.y,.02f));
                foreach(float side in new[]{b.min.x+.01f,b.max.x-.01f})
                    Box(t,new Vector3(side,c.y,c.z),new Vector3(.02f,size.y,size.z));
                var body=t.gameObject.AddComponent<Rigidbody>();
                body.isKinematic=true;
                body.interpolation=RigidbodyInterpolation.Interpolate;
                drawers.Add(body,new Drawer{body=body});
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

        void Pictures()
        {
            foreach(var part in Read(18))
            {
                bool left=part.mat==Surface("18_0");
                var position=left?new Vector3(-6.30f,Up+1.39f,1.61f):new Vector3(4.03f,Down+1.42f,4.99f);
                var frame=Node("Картина",yard,cottage+position,left?-90:0);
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
