using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        internal sealed class Finale
        {
            internal const float Shot=8.15f;
            readonly SwampMap map;
            readonly SwampBirthday room;
            readonly Transform stage,gun,flash;
            readonly SahurRig rig;
            readonly Transform[] original,wrists=new Transform[2],sleeves=new Transform[2];
            readonly Transform[] grips=new Transform[2];
            readonly BentArm[] arms=new BentArm[2];

            // Continuous tapered skin from the existing shoulder cut to the wrist.
            internal sealed class BentArm
            {
                const int Sides=12;
                static readonly float[] radius={.036f,.04f,.035f,.032f,.034f,.038f,.032f,.028f,.03f};
                readonly Vector3[] points=new Vector3[radius.Length*Sides];
                internal readonly Mesh mesh=new Mesh{name="Рука Сахура"};

                internal BentArm()
                {
                    var indices=new int[(radius.Length-1)*Sides*6];
                    var uv=new Vector2[points.Length];
                    int n=0;
                    for(int i=0;i<points.Length;i++)
                    {
                        float angle=i%Sides*2*Mathf.PI/Sides;
                        uv[i]=new Vector2(.164f+.009f*Mathf.Cos(angle),.159f+.002f*(i/Sides));
                        if(i<Sides)continue;
                        int j=i%Sides==Sides-1?i-Sides+1:i+1;
                        indices[n++]=i-Sides;indices[n++]=j-Sides;indices[n++]=i;
                        indices[n++]=i;indices[n++]=j-Sides;indices[n++]=j;
                    }
                    mesh.MarkDynamic();
                    mesh.vertices=points;
                    mesh.uv=uv;
                    mesh.triangles=indices;
                }

                internal void Bend(Vector3 start,Vector3 elbow,Vector3 end)
                {
                    var upper=(elbow-start).normalized;
                    var lower=(end-elbow).normalized;
                    var axis=Vector3.Cross(upper,lower).normalized;
                    if(axis.sqrMagnitude<.01f)axis=Vector3.right;
                    for(int i=0;i<radius.Length;i++)
                    {
                        var centre=i<4?Vector3.Lerp(start,elbow,i*.25f):Vector3.Lerp(elbow,end,(i-4)*.25f);
                        var along=Vector3.Slerp(upper,lower,(i-2)*.25f);
                        var across=Vector3.Cross(along,axis).normalized;
                        for(int j=0;j<Sides;j++)
                        {
                            float angle=j*2*Mathf.PI/Sides;
                            points[i*Sides+j]=centre+radius[i]*(axis*Mathf.Cos(angle)+across*Mathf.Sin(angle));
                        }
                    }
                    mesh.vertices=points;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                }
            }
            readonly AudioClip blast;
            readonly Mesh sphere=Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            int rattles;
            bool fired;

            Transform Oval(Transform parent,Vector3 position,Vector3 size,Material material)
            {
                var t=map.Node("Деталь",parent,position);
                t.localScale=size;
                map.Visual(t,sphere,material);
                return t;
            }

            static void Segment(Transform t,Vector3 a,Vector3 b,float width)
            {
                t.SetPositionAndRotation((a+b)*.5f,Quaternion.FromToRotation(Vector3.up,b-a));
                t.localScale=new Vector3(width,Vector3.Distance(a,b)+width*.56f,width);
            }

            internal Finale(SwampMap owner,Transform actor)
            {
                map=owner;
                room=map.GetComponentInChildren<SwampBirthday>();
                stage=map.Node("Пятая ночь",room.transform);
                rig=actor.GetComponent<SahurRig>();
                var skin=map.Finish(new Color(.69f,.43f,.31f));
                var cloth=map.Finish(new Color(.16f,.19f,.21f));
                var iron=map.Finish(new Color(.24f,.235f,.21f));
                iron.SetFloat("_Metallic",.58f);
                var edge=map.Finish(new Color(.46f,.41f,.33f));
                var wood=map.Finish(new Color(.48f,.265f,.14f));
                var fist=rig.GripMesh();
                map.owned.Add(fist);
                var anchors=new Transform[2];
                for(int i=0;i<2;i++)
                {
                    int side=i==0?-1:1;
                    sleeves[i]=Oval(stage,Vector3.zero,Vector3.one,cloth);
                    var hand=wrists[i]=map.Node("Запястье",stage);
                    hand.localRotation=Quaternion.Euler(-22,side*16,-side*24);
                    Oval(hand,new Vector3(0,.067f,0),new Vector3(.094f,.147f,.066f),skin);
                    for(int j=0;j<4;j++)
                    {
                        float x=side*(j-1.5f)*.021f;
                        float length=j==3?.056f:j==1?.081f:.073f;
                        var finger=Oval(hand,new Vector3(x,.119f+length*.32f,-.009f),
                            new Vector3(.023f,length,.026f),skin);
                        finger.localRotation=Quaternion.Euler(-24,0,(1.5f-j)*side*5);
                        Oval(hand,new Vector3(x,.119f+length*.59f,-.031f),new Vector3(.022f,.032f,.037f),skin);
                    }
                    Oval(hand,new Vector3(-side*.045f,.084f,-.014f),new Vector3(.034f,.077f,.036f),skin)
                        .localRotation=Quaternion.Euler(-27,0,side*26);
                    // The cuff and its locking pin follow the wrist, not the camera.
                    var cylinder=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
                    for(int band=-1;band<=1;band++)
                    {
                        var ring=map.Node("Кандалы",hand,Vector3.up*(band*.032f));
                        float diameter=band==0?.106f:.114f;
                        ring.localScale=new Vector3(diameter,band==0?.032f:.004f,diameter);
                        map.Visual(ring,cylinder,band==0?iron:edge);
                    }
                    map.Block(hand,new Vector3(0,0,.053f),new Vector3(.045f,.044f,.017f),iron);
                    Oval(hand,new Vector3(0,0,.063f),new Vector3(.016f,.016f,.009f),edge);
                    anchors[i]=map.Node("Крепление цепи",hand,new Vector3(side*.061f,.012f,0));
                    map.Block(anchors[i],Vector3.zero,new Vector3(.032f,.037f,.029f),edge);
                    arms[i]=new BentArm();
                    map.owned.Add(arms[i].mesh);
                    map.Visual(map.Node("Рука",stage),arms[i].mesh,rig.Wood);
                    grips[i]=map.Node("Кисть",stage);
                    grips[i].localScale=new Vector3(side,1,1);
                    map.Visual(grips[i],fist,rig.Wood);
                }
                gun=map.Node("Дробовик",stage);
                var model=Resources.Load<GameObject>("shotgun1/shotgun1");
                var filter=model?model.GetComponentInChildren<MeshFilter>(true):null;
                var finish=Resources.Load<Material>("shotgun1/ShotgunFinish");
                if(filter && filter.sharedMesh && finish)
                {
                    var visual=map.Node("shotgun1",gun);
                    var bounds=filter.sharedMesh.bounds;
                    float scale=1.04f/bounds.size.z;
                    visual.localScale=Vector3.one*scale;
                    // Gun origin is the centre of the muzzle. The imported barrel points along +Z.
                    visual.localPosition=-scale*new Vector3(bounds.center.x,bounds.max.y-.091f*bounds.size.y,bounds.max.z);
                    map.Visual(visual,filter.sharedMesh,finish);
                }
                else
                {
                    Debug.LogWarning("Missing shotgun1 mesh or material");
                    map.Block(gun,new Vector3(0,-.074f,-.84f),new Vector3(.07f,.12f,.4f),wood);
                    map.Block(gun,new Vector3(0,-.035f,-.54f),new Vector3(.067f,.09f,.34f),iron);
                    var tube=map.Node("Ствол",gun,Vector3.back*.32f);
                    tube.localRotation=Quaternion.Euler(90,0,0);
                    tube.localScale=new Vector3(.04f,.32f,.04f);
                    map.Visual(tube,Resources.GetBuiltinResource<Mesh>("Cylinder.fbx"),iron);
                }
                flash=Oval(gun,Vector3.forward*.078f,new Vector3(.125f,.125f,.205f),
                    map.Finish(new Color(1,.52f,.12f),5));
                var muzzle=flash.gameObject.AddComponent<Light>();
                muzzle.type=LightType.Point;
                muzzle.color=new Color(1,.6f,.24f);
                muzzle.range=3.6f;
                muzzle.intensity=6;
                flash.gameObject.SetActive(false);
                blast=Blast();
                map.owned.Add(blast);
                rig.HoldShotgun(true);
                original=room.SwapWrists(anchors,false);
            }

            static AudioClip Blast()
            {
                const int rate=24000;
                var data=new float[rate];
                var random=new System.Random(528);
                float low=0;
                for(int i=0;i<data.Length;i++)
                {
                    float t=(float)i/rate;
                    float noise=(float)random.NextDouble()*2-1;
                    low+=.16f*(noise-low);
                    float thump=Mathf.Sin(2*Mathf.PI*(66*t+2*(1-Mathf.Exp(-36*t))));
                    float sample=.67f*noise*Mathf.Exp(-52*t)+(.48f*thump+low)*Mathf.Exp(-14*t);
                    if(i>=1776)sample+=.29f*data[i-1776];
                    if(i>=3096)sample+=.18f*data[i-3096];
                    data[i]=Mathf.Clamp(sample,-.96f,.96f);
                }
                var clip=AudioClip.Create("Выстрел",rate,1,rate,false);
                clip.SetData(data,0);
                return clip;
            }

            internal void Restore()
            {
                room.SwapWrists(original,true);
                rig.HoldShotgun(false);
                Object.Destroy(stage.gameObject);
            }

            internal void Animate(float t,Camera camera,AudioSource audio)
            {
                float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
                float wake=Ease(.25f,1.56f),left=Ease(2.42f,3.54f),front=Ease(4.2f,5.25f);
                float recoil=Ease(Shot,Shot+.08f)*(1-Ease(Shot+.08f,Shot+.4f));
                float slump=Ease(Shot,Shot+.52f);
                float sway=P.motion?.014f*Mathf.Sin(t*2.7f):0;
                var eye=stage.TransformPoint(sway,1.56f+.13f*wake-.13f*slump,-.07f);
                for(int i=0;i<2;i++)
                {
                    int side=i==0?-1:1;
                    float pull=Ease(1.55f+2*i,1.74f+2*i)*(1-Ease(1.74f+2*i,2.1f+2*i));
                    var hand=wrists[i];
                    hand.localPosition=new Vector3(side*(.555f-.032f*pull),1.96f-.036f*pull,-.335f);
                    Segment(sleeves[i],stage.TransformPoint(side*.2f,1.43f,0),hand.position,.096f);
                    if(rattles==i && t>=1.55f+2*i)
                    {
                        SoundStage.Play("Threat.chain_drag",hand.position);
                        rattles++;
                    }
                }
                float walk=Mathf.Clamp01((t-4.42f)/1.95f);
                var actor=rig.transform;
                actor.position=stage.TransformPoint(-.06f-.1f*walk,0,-2.86f+1.32f*walk);
                actor.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(eye-actor.position,Vector3.up));
                bool step=rig.Pose(walk>0 && walk<1?1.32f/1.95f:0,Time.deltaTime,-1);
                if(step)SoundStage.SahurStep(actor.position);
                float aim=Ease(6.42f,7.58f);
                var stock=actor.TransformPoint(-.15f,1.03f+.25f*aim,.085f);
                var low=actor.rotation*Quaternion.Euler(32,26,0);
                gun.rotation=Quaternion.Slerp(low,Quaternion.LookRotation(eye-stock-Vector3.up*.082f),aim)
                    *Quaternion.Euler(-12*recoil,0,0);
                gun.position=stock+gun.forward*(1.04f-.085f*recoil)+gun.up*.082f;
                for(int i=0;i<2;i++)
                {
                    int side=i==0?-1:1;
                    var shoulder=rig.Sleeve(side);
                    var hand=gun.TransformPoint(side*.014f,i==0?-.086f:-.068f,i==0?-.705f:-.548f);
                    var reach=hand-shoulder;
                    var pole=actor.rotation*new Vector3(side*.58f,-1,0);
                    var bend=Vector3.ProjectOnPlane(pole,reach).normalized;
                    float depth=Mathf.Sqrt(Mathf.Max(.0064f,.335f*.335f-reach.sqrMagnitude*.25f));
                    var elbow=shoulder+reach*.46f+bend*depth;
                    var cross=Vector3.Cross(hand-elbow,gun.right).normalized;
                    var hold=Quaternion.LookRotation(i==0?cross:-cross,elbow-hand);
                    grips[i].SetPositionAndRotation(hand,hold);
                    var wrist=grips[i].TransformPoint(.016f,.083f,-.015f);
                    arms[i].Bend(stage.InverseTransformPoint(shoulder),
                        stage.InverseTransformPoint(elbow),stage.InverseTransformPoint(wrist));
                }
                var rightLook=Quaternion.LookRotation(wrists[0].position+Vector3.up*.053f-eye);
                var leftLook=Quaternion.LookRotation(wrists[1].position+Vector3.up*.053f-eye);
                var down=Quaternion.LookRotation(-stage.forward-Vector3.up*1.35f);
                var look=Quaternion.Slerp(down,Quaternion.Slerp(rightLook,leftLook,left),wake);
                var target=Vector3.Lerp(actor.position+Vector3.up*1.5f,gun.position,.36f*aim);
                look=Quaternion.Slerp(look,Quaternion.LookRotation(target-eye),front);
                if(P.motion)look*=Quaternion.Euler(24*slump,0,8*(1-wake)+14*slump);
                camera.transform.SetPositionAndRotation(eye,look);
                camera.fieldOfView=69-7*aim;
                bool first=t>=Shot && !fired;
                flash.gameObject.SetActive(P.flashes && (first || t>=Shot && t<Shot+.065f));
                if(first)
                {
                    fired=true;
                    audio.PlayOneShot(blast,.9f);
                }
            }
        }
    }
}
