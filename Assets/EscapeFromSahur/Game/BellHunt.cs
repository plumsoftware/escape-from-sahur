using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        enum Phase { Patrol, Listen, Chase, Search, Inspect, Strike, Stunned }
        Phase phase;
        Mode normal;
        AcousticMap soundMap;
        Target[] fixtures;
        NavMeshDataInstance navigation;
        NavMeshAgent bell;
        Transform net;
        Material chest;
        System.Random huntRandom;
        readonly string[] route={"B1","B2","B5","G5","G4","G1","G2","U2","U3","U6","U5","U2"};
        readonly Dictionary<Target,float> inspected=new();
        int post, direction=1,beat;
        float contact,unseen,scan,deadline,nextAttack,listenUntil,score=-1,ready,warning=-1;
        float pathAt,stuck,walk,doorDelay;
        Vector3 known,signal,lastGoal;
        Target inspection;
        bool hunting,seen,netUsed;
        string danger="";
        Vector3 Feet=>player.transform.position;
        Vector3 Hunter=>bell.transform.position;
        bool Boost=>warning>=0 && elapsed-warning>=2 && elapsed-warning<7;

        void BeginHunt()
        {
            lives=normal.lives;
            fixtures=GetComponentsInChildren<Target>();
            soundMap=new AcousticMap(map,fixtures);
            huntRandom=new System.Random(seed^943);
            var mesh=GetComponent<PrototypeScreen>().navigation;
            var model=transform.Find("Bell");
            if(Ghost) { if(model) model.gameObject.SetActive(false); return; }
            if(!mesh || !model)
            {
                Debug.LogError("Для M2 требуется сцена Manor с навигацией Build Prototype.");
                return;
            }
            navigation=NavMesh.AddNavMeshData(mesh);
            glassModel=transform.Find("Glass");
            bell=model.gameObject.AddComponent<NavMeshAgent>();
            bell.radius=.29f;
            bell.height=2.3f;
            bell.angularSpeed=180;
            bell.acceleration=12;
            bell.stoppingDistance=.18f;
            bell.autoBraking=true;
            model.gameObject.layer=LayerMask.NameToLayer("Enemy");
            var capsule=model.gameObject.AddComponent<CapsuleCollider>();
            capsule.center=Vector3.up*1.14f;
            capsule.radius=.28f;
            capsule.height=2.28f;
            capsule.isTrigger=true;
            bellPose=model.gameObject.AddComponent<SahurRig>();
            model.gameObject.AddComponent<SwampVoice>();
            chest=bellPose.Bind();
            chest.EnableKeyword("_EMISSION");
            var lever=System.Array.Find(fixtures,t=>t.kind=="net");
            if(lever) net=lever.transform.parent.Find("Net");
            ready=normal.cooldown;
            Target.Noise+=Hear;
        }

        void Hear(Vector3 point,float radius)
        {
            if(normal.id=="easy")
            {
                noiseSpot=point;
                noiseRadius=radius;
                noiseUntil=elapsed+1.25f;
            }
            if(!hunting || paused || won || lost || caught>0 || phase==Phase.Chase ||
                phase==Phase.Strike || phase==Phase.Stunned || phase==Phase.Inspect) return;
            float limit=radius*normal.hearing*(Boost?1.8f:1);
            float strength=limit-soundMap.Distance(point,Hunter,limit);
            if(strength<0) return;
            if(Boost) quiet=false;
            if(strength<=score) return;
            pendingLure=alarmNoise?"alarm":Target.CanImpact && soundMap.RoomAt(point)=="G4" && soundMap.RoomAt(Hunter)!="G4"?"can":"";
            if(score<0) listenUntil=elapsed+.3f;
            score=strength;
            signal=point;
        }

        bool Visible()
        {
            if(hidden || elapsed<protectedUntil || soundMap.RoomAt(Feet)=="U1" && !leftStart) return false;
            var eye=Hunter+Vector3.up*2.01f;
            for(int i=0;i<2;i++)
            {
                var ray=Feet+Vector3.up*(i==0?view.transform.localPosition.y:player.height*.61f)-eye;
                var flat=new Vector3(ray.x,0,ray.z);
                if(ray.sqrMagnitude>normal.vision*normal.vision || Mathf.Abs(ray.y)>flat.magnitude ||
                    Vector3.Angle(bell.transform.forward,flat)>50) continue;
                if(!Physics.Raycast(eye,ray,ray.magnitude,LayerMask.GetMask("World"))) return true;
            }
            return false;
        }

        void Change(Phase next,float duration=0)
        {
            if(next==Phase.Chase) { stats.chase=stats.noticed=true; stats.safeSince=-1; }
            if(phase==Phase.Chase && next==Phase.Listen) stats.safeSince=elapsed;
            string cue=next switch {
                Phase.Chase=>"notice",Phase.Listen when phase==Phase.Chase=>"lost",
                Phase.Search=>"search",Phase.Stunned=>"net_stun",Phase.Strike=>"swing",
                Phase.Inspect when duration>0=>"hide_check",_=>null
            };
            if(cue!=null) SoundStage.Play("Threat."+cue,Hunter+Vector3.up);
            phase=next;
            deadline=elapsed+duration;
            pathAt=stuck=0;
            score=-1;
            if(bell.isOnNavMesh) { bell.isStopped=true; bell.ResetPath(); }
        }

        void Patrol()
        {
            if(post==route.Length-1) direction=-1;
            else if(post==0) direction=1;
            post+=direction;
            Change(Phase.Patrol);
            string id=route[post];
            known=Center(id);
            if(id=="B5" || id=="G5" || id=="G2" || id=="U2") known+=Vector3.left*2.9f;
        }

        void Investigate(Target closet)
        {
            inspection=closet;
            known=ExitPoint(closet,0);
            Change(Phase.Inspect);
            deadline=0;
        }

        void Search()
        {
            Change(Phase.Search,normal.memory);
            var room=soundMap.RoomAt(Hunter);
            if(huntRandom.NextDouble()>=normal.checkChance) return;
            foreach(var t in fixtures)
                if(t.kind=="hide" && soundMap.RoomAt(t.transform.parent.position)==room &&
                    (!inspected.TryGetValue(t,out var when) || elapsed-when>=20))
                { Investigate(t); break; }
        }

        bool Approach(float speed)
        {
            if(elapsed>=pathAt || (lastGoal-known).sqrMagnitude>.25f)
            {
                lastGoal=known;
                pathAt=elapsed+.6f;
                if(NavMesh.SamplePosition(known,out var hit,1.6f,NavMesh.AllAreas))
                    bell.SetDestination(hit.position);
            }
            bell.speed=speed;
            bell.isStopped=false;
            foreach(var t in fixtures)
            {
                if(t.kind!="door" || Mathf.Abs(t.angle)>78) continue;
                var wall=t.transform.parent.parent;
                var local=wall.InverseTransformPoint(Hunter);
                if(Mathf.Abs(local.y)>1 || Mathf.Abs(local.x)>.95f || Mathf.Abs(local.z)>1.05f) continue;
                if(!t.moving)
                {
                    t.goal=local.z>0?95:-95;
                    t.moving=true;
                }
                bell.isStopped=true;
                doorDelay=elapsed+.15f;
            }
            if(elapsed<doorDelay) bell.isStopped=true;
            if(bell.pathPending) return false;
            if((Hunter-known).sqrMagnitude<.25f ||
                bell.hasPath && bell.pathStatus==NavMeshPathStatus.PathComplete && bell.remainingDistance<.36f)
                return true;
            if(bell.velocity.sqrMagnitude>.01f) stuck=0;
            else if((stuck+=Time.deltaTime)>3)
            {
                Debug.LogWarning("Звонарь меняет недоступный маршрут "+known);
                Patrol();
            }
            return false;
        }

        void Beats()
        {
            if(warning<0 && elapsed>=ready && phase!=Phase.Chase && phase!=Phase.Strike)
            { warning=elapsed; beat=0; quiet=true; }
            if(warning<0) return;
            float age=elapsed-warning;
            if(beat<3 && age>=beat) { beat++; SoundStage.Play("Threat.strike_"+beat); }
            chest.SetColor("_EmissionColor",PlayerProfile.P.flashes?Color.red*.12f*(1+Mathf.Cos(age*Mathf.PI*2)):Color.black);
            if(age>=7) { if(quiet) stats.silence=true; CancelBeats(); }
        }

        void CancelBeats()
        {
            warning=-1;
            ready=elapsed+normal.cooldown;
            chest.SetColor("_EmissionColor",Color.black);
        }

        void LateUpdate()
        {
            if(!bell || !bell.isOnNavMesh || paused || won || lost || caught>0) return;
            if(GlassBusy && phase==Phase.Chase && Vector3.Distance(Hunter,Feet)<1.55f)
            {
                nextAttack=elapsed+4;
                Patrol();
            }
            TickBell();
            if(caught<=0) TickGlass();
            ReserveStairs();
            Perform();
        }

        void TickBell()
        {
            float dt=Time.deltaTime;
            if(!leftStart && soundMap.RoomAt(Feet)!="U1") leftStart=true;
            if(!hunting)
            {
                if(elapsed<normal.grace || !leftStart) return;
                hunting=true;
                SoundStage.Play("Threat.strike_1");
                Patrol();
            }
            danger="";
            if(phase==Phase.Stunned)
            {
                danger="Звонарь оглушён";
                if(elapsed>=deadline) Patrol();
                return;
            }
            Beats();
            if(phase==Phase.Strike)
            {
                danger="Замах! Отойдите";
                var toward=Vector3.ProjectOnPlane(Feet-Hunter,Vector3.up);
                if(toward.sqrMagnitude>.001f)
                    bell.transform.rotation=Quaternion.RotateTowards(bell.transform.rotation,Quaternion.LookRotation(toward),dt*260);
                if(elapsed>=deadline)
                {
                    if(Vector3.Distance(Feet,Hunter)<=1.55f && Visible()) Capture();
                    else
                    {
                        recovery=.34f;
                        nextAttack=elapsed+1.3f;
                        if(hidden && inspection==closet) Investigate(inspection);
                        else Change(Phase.Chase);
                    }
                }
                return;
            }

            if((scan-=dt)<=0)
            {
                scan=.125f;
                seen=Visible();
                if(seen)
                {
                    contact+=.125f;
                    unseen=0;
                    if(phase==Phase.Chase || contact>=(Vector3.Distance(Hunter,Feet)<=2?.12f:.35f))
                    {
                        if(phase!=Phase.Chase) Change(Phase.Chase);
                        known=Feet;
                    }
                }
                else { contact=0; unseen+=.125f; }
            }
            if(phase==Phase.Chase && unseen>=.6f) Change(Phase.Listen);
            if(score>=0 && elapsed>=listenUntil)
            {
                stats.canLure|=pendingLure=="can";
                stats.alarmLure|=pendingLure=="alarm";
                known=signal;
                Change(Phase.Listen);
            }
            switch(phase)
            {
                case Phase.Chase:
                    danger="Погоня";
                    if(seen && !GlassBusy && elapsed>=nextAttack && Vector3.Distance(Hunter,Feet)<=1.35f && Visible())
                        Change(Phase.Strike,SwingTime);
                    else Approach(4.2f*normal.speed);
                    break;
                case Phase.Listen:
                    if(Approach(2.1f)) Search();
                    break;
                case Phase.Search:
                    bell.transform.Rotate(0,dt*95,0);
                    if(elapsed>=deadline) Patrol();
                    break;
                case Phase.Patrol:
                    if(deadline>0)
                    {
                        bell.transform.Rotate(0,dt*70,0);
                        if(elapsed>=deadline) Patrol();
                    }
                    else if(Approach(1.35f)) Change(Phase.Patrol,.7f+(float)huntRandom.NextDouble()*1.4f);
                    break;
                case Phase.Inspect:
                    if(deadline==0)
                    {
                        if(Approach(2.1f)) Change(Phase.Inspect,.8f);
                    }
                    else
                    {
                        danger="Открывает шкаф!";
                        if(elapsed<deadline) break;
                        inspected[inspection]=elapsed;
                        if(hidden && closet==inspection && Vector3.Distance(Hunter,known)<1.15f) Capture();
                        else Patrol();
                    }
                    break;
            }
        }
    }
}

