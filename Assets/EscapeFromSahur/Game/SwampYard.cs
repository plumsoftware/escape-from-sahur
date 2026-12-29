using System.Collections.Generic;
using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        readonly List<Transform> bushes=new();
        float eventDelay;
        int previousEvent=-1;
        AudioSource incident;
        AudioClip[] noises;
        Transform corn;
        Light yardLamp;
        SwampFixtures[] houseLights;

        void YardDetails()
        {
            bushes.Clear();
            var rng=new System.Random(2347);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            Vector2[] clusters={
                new(-22,-5),new(-22,5),new(-21,14),new(-18,20),new(-11,19),
                new(-6,16),new(1,19),new(8,19),new(16,18),new(20,12),
                new(18,6),new(12,4),new(20.8f,-9),new(18,-16),new(8,-17),
                new(-6,-17),new(-11,-9),new(-10,6),new(-16,9),new(7,-3)
            };
            for(int i=0;i<clusters.Length;i++)
            {
                var c=clusters[i];
                for(int k=0;k<3;k++)
                {
                    bool dense=!compactModels && k==0 && i%4==0;
                    var root=Node("Куст",yard,new Vector3(c.x+Range(-1,1),-.045f,c.y+Range(-1,1)),Range(0,360));
                    root.localScale=Vector3.one*Range(.63f,1.08f);
                    int variant=k==2?rng.Next(2,7):rng.Next(0,3);
                    foreach(var part in Read(dense?42:43))
                        if(dense || part.leaf==variant)
                        {
                            var branch=Node("Ветви",root);
                            Visual(branch,part.mesh,part.mat);
                            if(k!=1)Detail(branch);
                        }
                    bushes.Add(root);
                }
            }

            void Tires(float x,float z,bool stack,float yaw)
            {
                var root=Node("Покрышки",yard,new Vector3(x,0,z),yaw);
                foreach(var part in Read(44))
                    if(stack || part.leaf==0) Visual(Node("Шина",root),part.mesh,part.mat);
                if(!physics)return;
                float h=stack?.69f:.23f;
                Box(root,Vector3.up*(h/2),new Vector3(.61f,h,.61f));
                if(stack)Box(root,new Vector3(.38f,.34f,.39f),new Vector3(.53f,.68f,.53f));
            }
            Tires(15.4f,2.85f,true,25);
            Tires(16.6f,3.32f,false,112);
            Tires(17.7f,-15.1f,true,141);
            Tires(11,-12.1f,false,31);
            Tires(-16,-5.7f,false,-55);
            void Barrel(float x,float z,float yaw,bool fallen)
            {
                var t=Node("Ржавая бочка",yard,new Vector3(x,fallen?.325f:0,z),yaw);
                if(fallen)t.localRotation*=Quaternion.Euler(0,0,90);
                foreach(var p in Read(45)) Visual(Node("Металл",t),p.mesh,p.mat);
                if(physics)Box(t,Vector3.up*.445f,new Vector3(.6f,.89f,.6f));
            }
            Barrel(18.6f,2.8f,40,false);
            Barrel(17.75f,3.6f,22,true);
            Barrel(15,-14.8f,-60,false);
            Barrel(-17.5f,-5.8f,117,false);
            Barrel(-18.15f,-6.2f,20,true);
            Barrel(-9.2f,14,-56,true);
            Barrel(14.2f,14.7f,25,false);

            if(!physics)return;
            incident=Node("Звуки двора",yard).gameObject.AddComponent<AudioSource>();
            incident.playOnAwake=false;
            incident.spatialBlend=1;
            incident.minDistance=2;
            incident.maxDistance=18;
            incident.rolloffMode=AudioRolloffMode.Linear;
            noises=new[]{Noise(0),Noise(1),Noise(2)};
            houseLights=yard.GetComponentsInChildren<SwampFixtures>();
            eventDelay=Range(12,22);
        }

        AudioClip Noise(int type)
        {
            const int rate=22050;
            var data=new float[rate*2];
            var rng=new System.Random(350+type);
            float low=0;
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;
                float white=(float)rng.NextDouble()*2-1;
                low+=.35f*(white-low);
                if(type==0)
                    data[i]=(white-low)*.13f*Mathf.Sin(1.57f*t)*(.65f+.35f*Mathf.Sin(19*t+Mathf.Sin(7*t)));
                else if(type==1)
                    data[i]=low*(.85f*Mathf.Exp(-35*t)+(t>.11f?.56f*Mathf.Exp(-51*(t-.11f)):0));
                else data[i]=low*.65f*Mathf.Exp(-4*t);
            }
            if(type==2)
                for(int k=0;k<28;k++)
                {
                    int start=rng.Next(rate);
                    float hz=rng.Next(320,1250);
                    for(int i=0;i<rate/6;i++)
                    {
                        float t=(float)i/rate;
                        data[start+i]+=.11f*Mathf.Sin(2*Mathf.PI*hz*t*(1+t))*Mathf.Exp(-35*t);
                    }
                }
            var clip=AudioClip.Create(new[]{"Шорох","Треск","Всплеск"}[type],data.Length,1,rate,false);
            clip.SetData(data,0);
            owned.Add(clip);
            return clip;
        }

        internal void AmbientTick(Vector3 eye)
        {
            if((eventDelay-=Time.deltaTime)>0)return;
            eventDelay=Random.Range(19f,39f);
            var near=bushes[0];
            foreach(var b in bushes)
                if((b.position-eye).sqrMagnitude<(near.position-eye).sqrMagnitude)near=b;
            var options=new List<int>{1};
            if(Vector3.Distance(near.position,eye)<12)options.Add(0);
            if(Vector3.Distance(yard.TransformPoint(wellPosition),eye)<14)options.Add(2);
            if(Vector3.Distance(gate.position,eye)<14)options.Add(3);
            if(PlayerProfile.P.flashes && houseLights.Length>0)options.Add(4);
            if(Vector3.Distance(corn.position+new Vector3(6,0,6),eye)<14)options.Add(5);
            if(Vector3.Distance(yardLamp.transform.position,eye)<12)options.Add(6);
            if(options.Count>1)options.Remove(previousEvent);
            int kind=previousEvent=options[Random.Range(0,options.Count)];
            if(kind==3){SoundStage.Play("Amb.timber_creak",gate.position+Vector3.up);return;}
            if(kind==4)
            {
                var lamp=houseLights[0];
                foreach(var light in houseLights)
                    if((light.transform.position-eye).sqrMagnitude<(lamp.transform.position-eye).sqrMagnitude)lamp=light;
                lamp.Flicker();
                SoundStage.Play("Amb.lamp_buzz",lamp.transform.position);
                return;
            }
            if(kind==6){SoundStage.Play("Amb.loose_shutter",yardLamp.transform.position);return;}
            if(kind==5)
            {
                near=corn.GetChild(Random.Range(0,corn.childCount));
                kind=0;
            }
            if(kind==0 && PlayerProfile.P.motion)StartCoroutine(Gust(near));
            incident.transform.position=kind==2?yard.TransformPoint(wellPosition)+Vector3.up:
                kind==1?eye+Quaternion.Euler(0,Random.Range(0,360),0)*Vector3.forward*4:
                near.parent==corn?near.GetComponent<Renderer>().bounds.center:near.position;
            incident.volume=.74f*PlayerProfile.P.effects*.1f;
            incident.pitch=Random.Range(.89f,1.1f);
            incident.PlayOneShot(noises[kind]);
        }

        System.Collections.IEnumerator Gust(Transform plant)
        {
            var initial=plant.localPosition;
            for(float t=0;t<2 && plant;t+=Time.deltaTime)
            {
                plant.localPosition=initial+Vector3.right*(.054f*Mathf.Sin(t*13)*Mathf.Sin(t*1.57f));
                yield return null;
            }
            if(plant)plant.localPosition=initial;
        }
    }
}
