using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace EscapeFromSahur
{
    // Source coordinates are in metres before fitting to the existing agent capsule.
    public sealed class SahurRig : MonoBehaviour
    {
        readonly Transform[] joints=new Transform[9];
        Mesh mesh;
        byte[] armMask;
        Material wood;
        Vector3 rest;
        float clock,cycle,move;
        int step;
        static Vector3 Fit(float x,float y,float z)=>new Vector3(x-.02f,y,z+.04f)*2;
        // Midpoint of the eye sockets in the bind pose, relative to the torso joint.
        internal Vector3 EyeCenter=>joints[0].TransformPoint(Fit(.016f,.945f,.06f)-rest);
        // Hip to knee is .36 rig units. At 80 degrees the hips sit .378 m
        // above the floor at patrol scale, just above the .315 m cushion.
        const float SeatedBend=80f,Thigh=.36f;
        internal static float SeatReach=>Thigh*Mathf.Sin(SeatedBend*Mathf.Deg2Rad);

        internal Material Bind(Material template=null,int night=1,bool canSetTraps=false)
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
            Joint(8,"Jaw",0,Fit(.016f,.794f,.024f));
            rest=joints[0].localPosition;
            var lite=GameGraphics.CompactActor;
            using var input=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(lite?"SahurLite":"Sahur").bytes));
            int count=input.ReadInt32(),length=input.ReadInt32();
            var arms=armMask=Resources.Load<TextAsset>(lite?"SahurArmsLite":"SahurArms").bytes;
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
                skin[i]=Weights(x,y,z,arms[i]);
            }
            for(int i=0;i<length;i++) triangles[i]=input.ReadInt32();
            // Set the index format before assigning triangles: the detailed mesh exceeds 65,535 vertices.
            mesh=new Mesh {name="Tung Tung Tung Sahur",
                indexFormat=count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16,
                vertices=vertices,normals=normals,uv=uv,
                triangles=triangles,bindposes=poses,boneWeights=skin};
            // Keep the eye material on separate faces when switching weapons.
            var body=gameObject.AddComponent<SkinnedMeshRenderer>();
            body.sharedMesh=mesh;
            body.bones=joints;
            body.rootBone=transform;
            body.sharedMaterial=wood;
            if(night>=3)NightEyes(body,vertices,triangles,night>=4);
            if(canSetTraps)PrepareArms(arms);
            mesh.UploadMeshData(!canSetTraps && night!=5);
            body.localBounds=new Bounds(Vector3.up*1.35f,new Vector3(3.6f,3.8f,3.8f));
            return wood;
        }

        int[] patrolFaces,bodyFaces;
        void PrepareArms(byte[] mask)
        {
            patrolFaces=mesh.GetTriangles(0);
            var body=new System.Collections.Generic.List<int>(patrolFaces.Length);
            for(int i=0;i<patrolFaces.Length;i+=3)
            {
                int a=patrolFaces[i],b=patrolFaces[i+1],c=patrolFaces[i+2];
                if(mask[a]!=0 || mask[b]!=0 || mask[c]!=0)continue;
                body.Add(a);body.Add(b);body.Add(c);
            }
            bodyFaces=body.ToArray();
        }
        internal void HoldShotgun(bool armed)
        {
            if(bodyFaces==null)PrepareArms(armMask);
            mesh.SetTriangles(armed?bodyFaces:patrolFaces,0,false);
        }

        internal Vector3 TrapShoulder(int side)=>joints[side<0?1:3].position;
        internal void Kneel(float bend,float reach)
        {
            float lean=22*bend+34*reach;
            joints[0].localPosition=rest+new Vector3(-.045f,-.35f,-.045f)*bend;
            joints[0].localRotation=Quaternion.Euler(lean,0,0);
            joints[4].localRotation=Quaternion.Euler(-lean,0,0);
            joints[5].localRotation=Quaternion.Euler(-lean-86*bend,0,0);
            joints[6].localRotation=Quaternion.Euler(88*bend,0,0);
            joints[7].localRotation=Quaternion.Euler(86*bend,0,0);
        }

        internal Material Wood=>wood;

        // Reuse the sculpted free hand for both grips, with its original UVs.
        internal Mesh GripMesh()
        {
            var mask=armMask;
            var source=mesh.vertices;
            var tex=mesh.uv;
            var normals=mesh.normals;
            var points=new List<Vector3>();
            var uv=new List<Vector2>();
            var dirs=new List<Vector3>();
            var remap=new int[mask.Length];
            var centre=Fit(.135f,.403f,-.009f);
            for(int i=0;i<mask.Length;i++)
            {
                if(mask[i]!=3 || source[i].y>.938f)continue;
                points.Add((source[i]-centre)*.78f);
                uv.Add(tex[i]);
                dirs.Add(normals[i]);
                remap[i]=points.Count;
            }
            var triangles=mesh.GetTriangles(0);
            var grip=new List<int>();
            for(int i=0;i<triangles.Length;i+=3)
            {
                int a=remap[triangles[i]],b=remap[triangles[i+1]],c=remap[triangles[i+2]];
                if(a==0 || b==0 || c==0)continue;
                grip.Add(a-1);grip.Add(b-1);grip.Add(c-1);
            }
            var hand=new Mesh{name="Кисть Сахура"};
            hand.SetVertices(points);
            hand.SetUVs(0,uv);
            hand.SetNormals(dirs);
            hand.SetTriangles(grip,0);
            return hand;
        }

        internal Vector3 Sleeve(int side)
        {
            int bone=side<0?1:3;
            joints[bone].localRotation=Quaternion.Euler(-49,0,side*12);
            return joints[bone].TransformPoint(side<0?new Vector3(-.064f,-.17f,-.048f):
                new Vector3(.038f,-.17f,-.077f));
        }

        static BoneWeight Weights(float x,float y,float z,byte arm)
        {
            BoneWeight Blend(int a,int b,float t)
            {
                t=Mathf.SmoothStep(0,1,t);
                return new BoneWeight {boneIndex0=t>.5f?b:a,boneIndex1=t>.5f?a:b,
                    weight0=Mathf.Max(t,1-t),weight1=Mathf.Min(t,1-t)};
            }
            if(arm==1) return Blend(2,1,(y-.468f)/.066f);
            if(arm==3) return Blend(3,0,0);
            if(y>.70f && y<.80f && z>.036f)
            {
                float jaw=Mathf.InverseLerp(.80f,.777f,y)*Mathf.InverseLerp(.70f,.753f,y);
                jaw*=Mathf.InverseLerp(.073f,.032f,Mathf.Abs(x-.016f))*Mathf.InverseLerp(.036f,.077f,z);
                return Blend(0,8,jaw);
            }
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

        internal bool Pose(float speed,float dt,float swing,bool stunned=false,bool portrait=false,float recovery=0,float seated=0,float shout=0)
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
            joints[8].localRotation=Quaternion.Euler(shout*(21+3*Mathf.Sin(clock*14)),0,0);
            if(shout>0)
            {
                float heave=Mathf.Sin(clock*11)*shout;
                joints[0].localRotation*=Quaternion.Euler(-11*shout+2*heave,0,0);
                joints[1].localRotation*=Quaternion.Euler(-58*shout,0,-34*shout);
                joints[2].localRotation*=Quaternion.Euler(-29*shout,0,0);
                joints[3].localRotation*=Quaternion.Euler(-36*shout,0,53*shout+3*heave);
            }
            int now=Mathf.FloorToInt(cycle/Mathf.PI+.5f);
            bool foot=now!=step && move>.15f;
            step=now;
            return foot;
        }
        Material red;
        void NightEyes(SkinnedMeshRenderer body,Vector3[] vertices,int[] triangles,bool neon)
        {
            // Trace the eye sockets in the original bind pose. Leave the dark pupils intact.
            var plain=new System.Collections.Generic.List<int>(triangles.Length);
            var eyes=new System.Collections.Generic.List<int>();
            for(int i=0;i<triangles.Length;i+=3)
            {
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                var p=(vertices[a]+vertices[b]+vertices[c])/6f+new Vector3(.02f,0,-.04f);
                bool right=p.x>.016f;
                float dx=p.x-(right?.076f:-.044f);
                float dy=p.y-.945f;
                float r=dx*dx+dy*dy;
                bool iris=r<.0215f*.0215f;
                bool white=dx*dx/(.034f*.034f)+dy*dy/(.031f*.031f)<1;
                var group=p.z>.042f && r>.0105f*.0105f && (neon?white:iris)?eyes:plain;
                group.Add(a);group.Add(b);group.Add(c);
            }
            red=new Material(wood);
            red.SetColor("_BaseColor",new Color(1,.012f,.008f));
            red.SetColor("_EmissionColor",Color.red*(neon?9f:1.55f));
            mesh.subMeshCount=2;
            mesh.SetTriangles(plain,0);
            mesh.SetTriangles(eyes,1);
            body.sharedMaterials=new[]{wood,red};
            if(!neon)return;
            var glow=new GameObject("Отсвет глаз").AddComponent<Light>();
            glow.transform.SetParent(joints[0],false);
            glow.transform.localPosition=Fit(.016f,.945f,.142f)-rest;
            glow.type=LightType.Point;
            glow.range=.47f;
            glow.color=new Color(1,.012f,.005f);
            glow.intensity=.32f;
            glow.shadows=LightShadows.None;
        }
        void OnDestroy() { if(red) Destroy(red); if(mesh) Destroy(mesh); if(wood) Destroy(wood); }
    }
}

