using System.Collections.Generic;
using UnityEngine;

namespace EscapeFromSahur
{
    // One two-bone skin per figurine. Keep paws on the bars and feet on the floor.
    public sealed class SwampToy : MonoBehaviour
    {
        Transform head,viewer;
        int pose;
        readonly List<Mesh> skins=new();
        internal void Bind(int index,Transform camera)
        {
            pose=index;
            viewer=camera;
            head=new GameObject("Голова").transform;
            head.SetParent(transform,false);
            float neck=index==1?-.01f:-.042f;
            head.localPosition=Vector3.up*neck;
            var bones=new[]{transform,head};
            foreach(var filter in GetComponentsInChildren<MeshFilter>())
            {
                var old=filter.GetComponent<MeshRenderer>();
                var mesh=Instantiate(filter.sharedMesh);
                skins.Add(mesh);
                var points=mesh.vertices;
                var weights=new BoneWeight[points.Length];
                for(int i=0;i<points.Length;i++)
                {
                    float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(neck-.035f,neck+.045f,points[i].y));
                    if(index==1 && Mathf.Abs(points[i].x)>.102f && points[i].y<.075f)blend=0;
                    weights[i]=new BoneWeight{boneIndex0=0,boneIndex1=1,weight0=1-blend,weight1=blend};
                }
                mesh.bindposes=new[]{transform.worldToLocalMatrix*filter.transform.localToWorldMatrix,
                    head.worldToLocalMatrix*filter.transform.localToWorldMatrix};
                mesh.boneWeights=weights;
                mesh.UploadMeshData(true);
                old.enabled=false;
                var skin=new GameObject("Фигурка").AddComponent<SkinnedMeshRenderer>();
                skin.transform.SetParent(filter.transform,false);
                skin.sharedMesh=mesh;
                skin.sharedMaterial=old.sharedMaterial;
                skin.bones=bones;
                skin.rootBone=transform;
                skin.localBounds=new Bounds(Vector3.zero,Vector3.one);
            }
        }
        void LateUpdate()
        {
            if(!viewer || !head)return;
            var v=transform.InverseTransformDirection(viewer.position-head.position);
            float t=Time.time+pose*2.7f;
            bool looking=v.sqrMagnitude<25 && v.z<0;
            float yaw=looking?Mathf.Clamp(Mathf.Atan2(-v.x,-v.z)*Mathf.Rad2Deg,-32,32):0;
            float pitch=looking?Mathf.Clamp(Mathf.Atan2(v.y,-v.z)*Mathf.Rad2Deg,-18,18):0;
            if(pose==0)pitch-=12;
            if(pose==2){pitch*=.48f;yaw*=.48f;}
            var aim=Quaternion.Euler(pitch+2*Mathf.Sin(2*t),yaw,3*Mathf.Sin(1.3f*t));
            head.localRotation=Quaternion.Slerp(head.localRotation,aim,1-Mathf.Exp(-3*Time.deltaTime));
        }
        void OnDestroy(){foreach(var mesh in skins)if(mesh)Destroy(mesh);}
    }
}
