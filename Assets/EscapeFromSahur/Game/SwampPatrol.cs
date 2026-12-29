using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace EscapeFromSahur
{
    public sealed partial class SwampPatrol : MonoBehaviour
    {
        NavMeshData data;
        NavMeshDataInstance instance;
        NavMeshAgent agent;
        SahurRig rig;
        readonly List<(HingeJoint hinge,BoxCollider box,Rigidbody body)> doors=new();
        readonly List<Vector3> tour=new();
        NavMeshPath route;
        int pathFrame=-1,patrolAttempt;
        bool PathAvailable=>pathFrame!=Time.frameCount;
        bool CompletePath(Vector3 destination)
        {
            if(!PathAvailable)return false;
            pathFrame=Time.frameCount;
            return agent.CalculatePath(destination,route) && route.status==NavMeshPathStatus.PathComplete;
        }
        int next;
        Vector3 lastRoom;
        Vector3 bedroom;
        float bedroomWait;
        float pause,checkAt,stalled,blockedSince,stunnedUntil;
        Vector3 last;

        internal System.Collections.IEnumerator Begin(SwampMap map,Material material)
        {
            route=new NavMeshPath();
            var walker=new GameObject("Сахур").transform;
            walker.SetParent(transform,false);
            walker.localPosition=map.HallStart;
            walker.localRotation=Quaternion.Euler(0,-90,0);
            var actor=new GameObject("Модель").transform;
            actor.SetParent(walker,false);
            actor.localScale=Vector3.one*.855f;
            rig=actor.gameObject.AddComponent<SahurRig>();
            bool traps=PrototypeScreen.modeId is not ("free" or "ghost");
            rig.Bind(material,SwampWalk.Night,traps);
            if(traps)trapKit=new SwampMap.TrapKit(map,rig);
            yield return null;

            foreach(var hinge in GetComponentsInChildren<HingeJoint>())
                if(hinge.transform.parent.name is "Старый особняк"
                    or "Гараж" or "Кирпичное здание" or "Уличный туалет")
                    doors.Add((hinge,hinge.GetComponent<BoxCollider>(),hinge.GetComponent<Rigidbody>()));

            var geometry=new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(transform,~0,NavMeshCollectGeometry.PhysicsColliders,0,
                new List<NavMeshBuildMarkup>(),geometry);
            geometry.RemoveAll(s=>s.component is Collider c && (c.isTrigger || c.attachedRigidbody));
            // Block the controller, but keep sight rays and the taser clear.
            var blocker=new GameObject("Граница Сахура");
            blocker.transform.SetParent(actor,false);
            blocker.layer=LayerMask.NameToLayer("Ignore Raycast");
            var solid=blocker.AddComponent<CapsuleCollider>();
            solid.center=Vector3.up*1.08f;
            solid.height=2.16f;
            solid.radius=.33f;
            blocker.AddComponent<Rigidbody>().isKinematic=true;
            foreach(var door in doors)if(door.box)Physics.IgnoreCollision(solid,door.box);
            // This wall exists only in the navigation mesh. It remains in place
            // when either physical gate leaf swings open for the player.
            geometry.Add(new NavMeshBuildSource{
                shape=NavMeshBuildSourceShape.Box,
                transform=Matrix4x4.TRS(map.GateCenter+Vector3.up*1.6f,transform.rotation,Vector3.one),
                size=new Vector3(60,3.4f,.55f),
                area=NavMesh.GetAreaFromName("Not Walkable")
            });
            var settings=NavMesh.GetSettingsByID(0);
            settings.agentRadius=.245f;
            settings.agentHeight=1.86f;
            settings.agentClimb=.32f;
            settings.agentSlope=48;
            settings.overrideVoxelSize=true;
            settings.voxelSize=.052f;
            settings.minRegionArea=.25f;
            data=new NavMeshData(settings.agentTypeID);
            var bake=NavMeshBuilder.UpdateNavMeshDataAsync(data,settings,geometry,
                new Bounds(transform.TransformPoint(-1,4,1),new Vector3(54,14,48)));
            var uploads=map.UploadGeometry();
            while(uploads.MoveNext())yield return null;
            if(!bake.isDone)yield return bake;
            instance=NavMesh.AddNavMeshData(data);
            if(!instance.valid || !NavMesh.SamplePosition(walker.position,out var start,1.4f,NavMesh.AllAreas))
            {
                throw new System.InvalidOperationException("В зале нет доступной точки для Сахура");
            }
            walker.position=start.position;
            agent=walker.gameObject.AddComponent<NavMeshAgent>();
            walker.gameObject.AddComponent<SwampVoice>();
            agent.height=1.92f;
            agent.radius=.26f;
            agent.speed=1.42f;
            agent.angularSpeed=290;
            agent.acceleration=6;
            agent.stoppingDistance=.18f;
            agent.autoRepath=true;
            void Stop(Vector3 local)
            {
                if(NavMesh.SamplePosition(transform.TransformPoint(local),out var hit,1,NavMesh.AllAreas))
                    tour.Add(hit.position);
            }
            var h=map.cottage;
            Stop(map.CagePatrolStop);
            Stop(h+new Vector3(-2.5f,.76f,1.55f));
            Stop(h+new Vector3(-2.87f,.76f,7.36f));
            Stop(map.BedroomStart);
            bedroom=transform.TransformPoint(map.BedroomStart);
            // Night one already has a scripted visit. On later nights check the
            // starting room once if the player is still standing there.
            if(SwampWalk.Night>1 && PrototypeScreen.modeId!="free")bedroomWait=Random.Range(9f,14f);
            Stop(h+new Vector3(3.43f,.76f,6.24f));
            Stop(h+new Vector3(-1.3f,3.92f,8));
            Stop(h+new Vector3(4,3.92f,2.4f));
            Stop(map.brickBuilding+new Vector3(-2.65f,0,0));
            Stop(map.wellPosition+new Vector3(1.7f,.45f,-.5f));
            Stop(new Vector3(11.9f,0,-3.8f));
            Stop(new Vector3(0,0,-16.7f));
            Stop(h+new Vector3(-1.32f,.76f,1.83f));
            Stop(map.HallStart);
            next=tour.Count;
            pause=3;
            last=walker.position;
        }

        void ChooseRoute(bool rest=false)
        {
            if(!PathAvailable)return;
            investigating=chasing=false;
            agent.speed=1.42f;
            // Advance the shuffle across frames. Never discard the rest of the
            // round just because a room is unreachable from the current floor.
            while(patrolAttempt<tour.Count+8)
            {
                int attempt=patrolAttempt++;
                Vector3 destination;
                if(attempt<tour.Count)
                {
                    if(next>=tour.Count)next=0;
                    int pick=Random.Range(next,tour.Count);
                    destination=tour[pick];
                    tour[pick]=tour[next];
                    tour[next++]=destination;
                    if(destination==lastRoom || (agent.transform.position-destination).sqrMagnitude<1)continue;
                }
                else
                {
                    var sample=agent.transform.position+Quaternion.Euler(0,(attempt-tour.Count)*45,0)*Vector3.forward*3;
                    if(!NavMesh.SamplePosition(sample,out var hit,1,NavMesh.AllAreas))continue;
                    destination=hit.position;
                }
                if(!CompletePath(destination) || !agent.SetPath(route))return;
                if(attempt<tour.Count)lastRoom=destination;
                patrolAttempt=0;
                if(rest)
                {
                    pause=3.1f;
                    agent.isStopped=true;
                    if(trapKit!=null && player && !player.Trapped && trapKit.TryBegin(Rank,player.Feet))
                        agent.updateRotation=false;
                }
                return;
            }
            patrolAttempt=0;
            pause=1;
        }

        internal bool Stunned=>Time.time<stunnedUntil;
        void CheckBedroom()
        {
            if(bedroomWait<=0 || !player || chasing || investigating || !PathAvailable)return;
            if(player.InCover || (player.Feet-bedroom).sqrMagnitude>2.25f)
            {
                bedroomWait=0;
                return;
            }
            bedroomWait-=Time.deltaTime;
            if(bedroomWait>0 || !NavMesh.SamplePosition(bedroom,out var spot,.85f,NavMesh.AllAreas) ||
               !CompletePath(spot.position))return;
            if(agent.SetPath(route))
            {
                pause=blockedSince=stalled=0;
                lastRoom=spot.position;
                patrolAttempt=0;
            }
        }
        internal void Stun()
        {
            CancelPlacement();
            stunnedUntil=Time.time+8;
            trapAlarm=pendingNoise=false;
            investigating=false;
            chasing=false;
            witnessed=false;
            if(!agent || !agent.isOnNavMesh)return;
            agent.speed=1.42f;
            agent.ResetPath();
            agent.isStopped=true;
        }

        bool OpenForSahur(HingeJoint door,Rigidbody body)
        {
            if(!body || body.constraints==RigidbodyConstraints.FreezeAll || door.spring.targetPosition!=0)return false;
            var spring=door.spring;
            spring.targetPosition=SwampMap.OpenAngle(door);
            door.spring=spring;
            body.WakeUp();
            SoundStage.Play("Door.Open",door.transform.TransformPoint(door.anchor));
            return true;
        }

        // Test the next piece of the path only. A passing hinge behind the
        // shoulders or a panel beyond the next turn must not block movement.
        bool DoorAcross(Vector3 feet,Vector3 delta)
        {
            delta=Vector3.ProjectOnPlane(delta,Vector3.up);
            float length=Mathf.Min(delta.magnitude,.58f);
            if(length<.001f)return false;
            var direction=delta.normalized;
            var origin=feet+Vector3.up;
            bool blocked=false;
            foreach(var d in doors)
            {
                var box=d.box;
                if(!d.hinge || !box || (box.transform.position-feet).sqrMagnitude>12)continue;
                var nearest=box.ClosestPoint(origin)-origin;
                if(nearest.sqrMagnitude>1)continue;
                // Always stop for a direct crossing, even near a nearly open leaf.
                bool intersects=box.Raycast(new Ray(origin,direction),out _,length);
                if(!intersects)
                {
                    if(Vector3.Dot(nearest,direction)<=0)continue;
                    float clearance=Mathf.Min(.205f,nearest.magnitude);
                    for(int i=1;i<=5;i++)
                    {
                        var point=origin+direction*(length*i/5);
                        if((box.ClosestPoint(point)-point).sqrMagnitude+1e-5f>=clearance*clearance)continue;
                        intersects=true;
                        break;
                    }
                }
                if(!intersects)continue;
                OpenForSahur(d.hinge,d.body);
                blocked=true;
            }
            return blocked;
        }

        void Update()
        {
            if(!rig || Time.deltaTime<=0 || Scripted || ScreenTransition.Busy) return;
            if(!agent) { rig.Pose(0,Time.deltaTime,-1); return; }
            if(!agent.isOnNavMesh)
            {
                if(Time.time>=checkAt)
                {
                    checkAt=Time.time+.5f;
                    if(NavMesh.SamplePosition(last,out var safe,1.5f,NavMesh.AllAreas)) agent.Warp(safe.position);
                }
                return;
            }
            if(Stunned){rig.Pose(0,Time.deltaTime,-1);Actor.localRotation=Quaternion.Euler(32,0,9);return;}
            if(stunnedUntil>0){Actor.localRotation=Quaternion.identity;stunnedUntil=0;}
            if(rig.Pose(agent.velocity.magnitude,Time.deltaTime,-1))
                SoundStage.SahurStep(agent.transform.position);
            if(Hunt()) return;
            if(pendingNoise && PathAvailable)InvestigateNoise();
            if(trapAlarm && pendingNoise)return;
            CheckBedroom();
            if(trapKit!=null && trapKit.Placing)
            {
                if(pause<=0)CancelPlacement();
                else
                {
                    if(trapKit.Animate(Time.deltaTime))agent.updateRotation=true;
                    return;
                }
            }
            if(pause>0)
            {
                pause-=Time.deltaTime;
                if(investigating)
                {
                    var face=Vector3.ProjectOnPlane(disturbance-agent.transform.position,Vector3.up);
                    if(face.sqrMagnitude>.01f)agent.transform.rotation=Quaternion.RotateTowards(
                        agent.transform.rotation,Quaternion.LookRotation(face),320*Time.deltaTime);
                    if(pause<=0)investigating=false;
                }
                else if(agent.isStopped)
                    agent.transform.Rotate(0,125f*Time.deltaTime,0);
                return;
            }
            if(agent.hasPath && DoorAcross(agent.transform.position,agent.steeringTarget-agent.transform.position))
            {
                agent.isStopped=true;
                blockedSince+=Time.deltaTime;
                if(blockedSince>2)
                {
                    agent.ResetPath();
                    trapAlarm=false;
                    ChooseRoute();
                    blockedSince=0;
                }
                return;
            }
            blockedSince=0;
            if(agent.isStopped) agent.isStopped=false;
            if(agent.pathPending) return;
            if(chasing && agent.hasPath && agent.pathStatus==NavMeshPathStatus.PathComplete &&
                agent.remainingDistance<=agent.stoppingDistance+.06f) return;
            if(!agent.hasPath || agent.pathStatus!=NavMeshPathStatus.PathComplete ||
                agent.remainingDistance<=agent.stoppingDistance+.06f)
            {
                agent.ResetPath();
                if(investigating)
                {
                    trapAlarm=false;
                    pause=3.45f;
                    agent.isStopped=true;
                    return;
                }
                ChooseRoute(true);
                stalled=0;
                return;
            }
            if(Time.time<checkAt) return;
            checkAt=Time.time+.2f;

            var here=agent.transform.position;
            stalled=(here-last).sqrMagnitude<.0009f?stalled+.2f:0;
            last=here;
            if(stalled>2)
            {
                trapAlarm=false;
                agent.ResetPath();
                stalled=0;
                ChooseRoute();
            }
        }

        internal void StopAtEscape()
        {
            CancelPlacement();
            Scripted=true;
            if(agent && agent.isOnNavMesh){agent.ResetPath();agent.isStopped=true;}
        }
        internal void ShoutPose(float amount)=>rig.Pose(0,Time.deltaTime,-1,shout:amount);

        void OnDestroy()
        {
            if(instance.valid) instance.Remove();
            else if(data)NavMeshBuilder.Cancel(data);
            if(data)Destroy(data);
        }
    }
}
