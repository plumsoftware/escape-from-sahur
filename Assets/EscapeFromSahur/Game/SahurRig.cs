using System.IO;
using UnityEngine;

namespace EscapeFromSahur
{
    // Source coordinates are in metres before fitting to the existing agent capsule.
    public sealed class SahurRig : MonoBehaviour
    {
        readonly Transform[] joints=new Transform[8];
        Mesh mesh;
        Material wood;
        Vector3 rest;
        float clock,cycle,move;
        int step;
        static Vector3 Fit(float x,float y,float z)=>new Vector3(x-.02f,y,z+.04f)*2;
        // Hip to knee is .36 rig units. At 80 degrees the hips sit .378 m
        // above the floor at patrol scale, just above the .315 m cushion.
        const float SeatedBend=80f,Thigh=.36f;
        internal static float SeatReach=>Thigh*Mathf.Sin(SeatedBend*Mathf.Deg2Rad);

        internal Material Bind(Material template=null)
        {
            wood=new Material(template?template:transform.Find("Harness").GetComponent<Renderer>().sharedMaterial);
            var albedo=Resources.Load<Texture2D>("SahurWood");
            wood.SetTexture("_BaseMap",albedo);
            wood.SetTextureScale("_BaseMap",Vector2.one);
            wood.SetTextureOffset("_BaseMap",Vector2.zero);
            wood.SetTexture("_EmissionMap",albedo);
            wood.SetColor("_EmissionColor",Color.black);
            wood.SetColor("_BaseColor",Color.white);
            wood.DisableKeyword("_NORMALMAP");
            wood.SetFloat("_Metallic",0);
            wood.SetFloat("_Smoothness",.34f);
            wood.EnableKeyword("_EMISSION");
            foreach(var part in GetComponentsInChildren<Renderer>()) part.enabled=false;
            void Joint(int i,string id,int parent,Vector3 position)
            {
                var bone=joints[i]=new GameObject(id).transform;
                bone.SetParent(transform,false);
                bone.localPosition=position;
                if(parent>=0) bone.SetParent(joints[parent],true);
            }
            Joint(0,"Sahur",-1,Fit(.02f,.37f,-.04f));
            Joint(1,"Shoulder • bat",0,Fit(-.09f,.635f,-.074f));
            Joint(2,"Bat grip",1,Fit(-.133f,.401f,-.055f));
            Joint(3,"Free arm",0,Fit(.135f,.635f,-.035f));
            Joint(4,"Hip L",0,Fit(-.033f,.37f,-.06f));
            Joint(5,"Hip R",0,Fit(.077f,.37f,-.03f));
            Joint(6,"Knee L",4,Fit(-.033f,.19f,-.06f));
            Joint(7,"Knee R",5,Fit(.077f,.19f,-.03f));
            rest=joints[0].localPosition;
            using var input=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Sahur").bytes));
            int count=input.ReadInt32(),length=input.ReadInt32();
            var arms=Resources.Load<TextAsset>("SahurArms").bytes;
            if(arms.Length!=count) throw new InvalidDataException("Rebuild SahurArms with Tools/BindSahur.cjs");
            var vertices=new Vector3[count];
            var normals=new Vector3[count];
            var uv=new Vector2[count];
            var skin=new BoneWeight[count];
            var triangles=new int[length];
            var poses=new Matrix4x4[joints.Length];
            for(int i=0;i<poses.Length;i++) poses[i]=joints[i].worldToLocalMatrix*transform.localToWorldMatrix;
            float Read()=>input.ReadSingle();
            for(int i=0;i<count;i++)
            {
                float x=Read(),y=Read(),z=Read();
                vertices[i]=Fit(x,y,z);
                normals[i]=new Vector3(Read(),Read(),Read()).normalized;
                uv[i]=new Vector2(Read(),Read());
                skin[i]=Weights(x,y,arms[i]);
            }
            for(int i=0;i<length;i++) triangles[i]=input.ReadInt32();
            // Set the index format before assigning triangles: the detailed mesh exceeds 65,535 vertices.
            mesh=new Mesh {name="Tung Tung Tung Sahur",
                indexFormat=count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16,
                vertices=vertices,normals=normals,uv=uv,
                triangles=triangles,bindposes=poses,boneWeights=skin};
            mesh.UploadMeshData(true);
            var body=gameObject.AddComponent<SkinnedMeshRenderer>();
            body.sharedMesh=mesh;
            body.bones=joints;
            body.rootBone=transform;
            body.sharedMaterial=wood;
            body.localBounds=new Bounds(Vector3.up*1.35f,new Vector3(3.6f,3.8f,3.8f));
            return wood;
        }

        static BoneWeight Weights(float x,float y,byte arm)
        {
            BoneWeight Blend(int a,int b,float t)
            {
                t=Mathf.SmoothStep(0,1,t);
                return new BoneWeight {boneIndex0=t>.5f?b:a,boneIndex1=t>.5f?a:b,
                    weight0=Mathf.Max(t,1-t),weight1=Mathf.Min(t,1-t)};
            }
            if(arm==1) return Blend(2,1,(y-.468f)/.066f);
            if(arm==3) return Blend(3,0,0);
            if(y>=.54f && y<.70f)
            {
                float outwards=Mathf.InverseLerp(.088f,.112f,Mathf.Abs(x-.02f));
                return Blend(0,x<.02f?1:3,outwards*(1-Mathf.InverseLerp(.56f,.67f,y)));
            }
            if(y<.39f)
            {
                int hip=x<.02f?4:5;
                if(y<.26f) return Blend(hip+2,hip,(y-.156f)/.073f);
                return Blend(hip,0,(y-.316f)/.065f);
            }
            return Blend(0,0,0);
        }

        internal bool Pose(float speed,float dt,float swing,bool stunned=false,bool portrait=false,float recovery=0,float seated=0)
        {
            clock+=portrait?Mathf.Min(dt,.05f):dt;
            move=Mathf.MoveTowards(move,Mathf.Clamp01(speed*2),dt*8);
            cycle+=dt*speed*Mathf.PI/Mathf.Lerp(.48f,.78f,Mathf.Clamp01(speed/4));
            float stride=Mathf.Sin(cycle)*move;
            float breath=Mathf.Sin(clock*1.8f);
            float watch=portrait?.45f+.38f*Mathf.Sin(clock*1.35f)+.14f*Mathf.Sin(clock*2.1f):0;
            float grip=portrait?.48f+.42f*Mathf.Sin(clock*1.35f-.48f):0;
            float raise=swing<0?0:Mathf.SmoothStep(0,1,swing/.64f);
            float hit=swing<0?0:Mathf.SmoothStep(0,1,(swing-.64f)/.36f);
            if(swing<0 && recovery>0) raise=hit=Mathf.SmoothStep(0,1,recovery);
            float angle=24+10*Mathf.Clamp01(speed/4);
            float flex=SeatedBend*seated;
            float radians=flex*Mathf.Deg2Rad;
            float drop=Thigh*(1-Mathf.Cos(radians));
            float lean=12*Mathf.Sin(Mathf.PI*seated);
            float idle=breath*(1-seated);
            joints[0].localPosition=rest+Vector3.up*(.008f*idle-drop+.038f*stride*stride)
                -Vector3.forward*(Thigh*Mathf.Sin(radians));
            joints[0].localRotation=Quaternion.Euler(stunned?19:move*4+lean+idle-6*raise+12*hit,
                watch*24+stride*4-22*raise+28*hit,2*stride);
            for(int i=0;i<2;i++)
            {
                float phase=cycle+i*Mathf.PI;
                float bend=Mathf.Max(0,Mathf.Cos(phase))*move*32;
                joints[4+i].localRotation=Quaternion.Euler(-angle*Mathf.Sin(phase)*move-bend*.45f-flex-lean,0,0);
                joints[6+i].localRotation=Quaternion.Euler(bend+flex,0,0);
            }
            joints[1].localRotation=Quaternion.Euler(13*stride-4-36*seated+2*breath-34*grip-151*raise+51*hit,
                16*hit,-9-16*raise+41*hit);
            joints[2].localRotation=Quaternion.Euler(9*breath-12*grip-38*raise+85*hit,0,0);
            joints[3].localRotation=Quaternion.Euler(-22*stride-6-40*seated-9*watch-2*breath-39*raise+48*hit,0,7);
            int now=Mathf.FloorToInt(cycle/Mathf.PI+.5f);
            bool foot=now!=step && move>.15f;
            step=now;
            return foot;
        }
        Material red;
        internal void NightEyes(int night)
        {
            if(night<3)return;
            bool neon=night>=4;
            red=new Material(wood.shader);
            red.SetColor("_BaseColor",new Color(.88f,.006f,.002f));
            red.EnableKeyword("_EMISSION");
            red.SetColor("_EmissionColor",Color.red*(neon?5:.6f));
            foreach(int side in new[]{-1,1})
            {
                var eye=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name="Красный глаз";
                eye.GetComponent<Collider>().enabled=false;
                eye.transform.SetParent(joints[0],false);
                eye.transform.localPosition=Fit(.021f+side*.056f,.948f,.076f)-rest;
                eye.transform.localRotation=Quaternion.Euler(0,side*21,0);
                eye.transform.localScale=neon?new Vector3(.131f,.101f,.045f):new Vector3(.052f,.055f,.031f);
                eye.GetComponent<Renderer>().sharedMaterial=red;
                // HDR emission keeps the neon eyes visible without two additional real-time lights.
            }
        }
        void OnDestroy() { if(red) Destroy(red); if(mesh) Destroy(mesh); if(wood) Destroy(wood); }
    }
}

