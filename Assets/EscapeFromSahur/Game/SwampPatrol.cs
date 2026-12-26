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
        readonly List<HingeJoint> doors=new();
        readonly List<Vector3> tour=new();
        NavMeshPath route;
        int next;
        float pause,checkAt,stalled,doorWait;
        Vector3 last;
        HingeJoint opening;

        internal void Begin(SwampMap map,Material material)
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
            rig.Bind(material);
            actor.gameObject.AddComponent<SwampVoice>();
            foreach(var hinge in GetComponentsInChildren<HingeJoint>())
                if(hinge.transform.parent.name is "Старый особняк"
                    or "Кирпичное здание" or "Уличный туалет") doors.Add(hinge);

            var geometry=new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(transform,~0,NavMeshCollectGeometry.PhysicsColliders,0,
                new List<NavMeshBuildMarkup>(),geometry);
            geometry.RemoveAll(s=>s.component is Collider c && (c.isTrigger || c.attachedRigidbody));
            // This wall exists only in the navigation mesh. It remains in place
            // when either physical gate leaf swings open for the player.
            geometry.Add(new NavMeshBuildSource{
                shape=NavMeshBuildSourceShape.Box,
                transform=Matrix4x4.TRS(map.GateCenter+Vector3.up*1.6f,transform.rotation,Vector3.one),
                size=new Vector3(44,3.4f,.55f),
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
            data=NavMeshBuilder.BuildNavMeshData(settings,geometry,
                new Bounds(transform.TransformPoint(0,4,0),new Vector3(44,14,39)),Vector3.zero,Quaternion.identity);
            if(!data) { Debug.LogError("Не построен маршрут Сахура"); return; }
            instance=NavMesh.AddNavMeshData(data);
            if(!NavMesh.SamplePosition(walker.position,out var start,1.4f,NavMesh.AllAreas))
            {
                Debug.LogError("В зале нет доступной точки для Сахура");
                return;
            }
            walker.position=start.position;
            agent=walker.gameObject.AddComponent<NavMeshAgent>();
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
            Stop(h+new Vector3(-2,.76f,1.55f));
            Stop(h+new Vector3(-2.87f,.76f,7.36f));
            Stop(h+new Vector3(-2,3.92f,1.62f));
            Stop(h+new Vector3(-1.3f,3.92f,8));
            Stop(h+new Vector3(4,3.92f,2.4f));
            Stop(new Vector3(0,0,-10.7f));
            Stop(new Vector3(-10,0,-4));
            Stop(map.brickBuilding+new Vector3(-2.65f,0,0));
            Stop(new Vector3(-12,0,9));
            Stop(new Vector3(-8.8f,0,13.3f));
            Stop(new Vector3(.35f,0,14.2f));
            Stop(map.wellPosition+new Vector3(1.7f,.45f,-.5f));
            Stop(new Vector3(11.9f,0,-3.8f));
            Stop(h+new Vector3(2,.76f,-3.4f));
            Stop(map.HallStart);
            pause=3;
            last=walker.position;
        }

        void ChooseRoute()
        {
            for(int i=0;i<tour.Count;i++)
            {
                var destination=tour[next];
                next=(next+1)%tour.Count;
                if((agent.transform.position-destination).sqrMagnitude<1) continue;
                if(!agent.CalculatePath(destination,route)||route.status!=NavMeshPathStatus.PathComplete) continue;
                if(agent.SetPath(route)) return;
            }
            // A disconnected island can still contain a locally walkable area.
            for(int i=0;i<8;i++)
            {
                var sample=agent.transform.position+Quaternion.Euler(0,i*45,0)*Vector3.forward*3;
                if(!NavMesh.SamplePosition(sample,out var hit,1,NavMesh.AllAreas)) continue;
                if(agent.CalculatePath(hit.position,route)&&route.status==NavMeshPathStatus.PathComplete&&
                    agent.SetPath(route)) return;
            }
            pause=1;
        }

        void OpenAhead()
        {
            Vector3 position=agent.transform.position+Vector3.up;
            Vector3 direction=(agent.steeringTarget-agent.transform.position).normalized;
            foreach(var door in doors)
            {
                if(!door || door.spring.targetPosition!=0) continue;
                var center=door.transform.TransformPoint(door.GetComponent<BoxCollider>().center);
                var delta=center-position;
                float ahead=Vector3.Dot(direction,delta);
                if(Mathf.Abs(delta.y)>.95f || delta.sqrMagnitude>3.7f || ahead<.05f ||
                    Vector3.ProjectOnPlane(delta-direction*ahead,Vector3.up).sqrMagnitude>.8f) continue;
                var spring=door.spring;
                spring.targetPosition=SwampMap.OpenAngle(door);
                door.spring=spring;
                door.GetComponent<Rigidbody>().WakeUp();
                SoundStage.Play("World.door_open",center);
                opening=door;
                doorWait=1.1f;
            }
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
            if(rig.Pose(agent.velocity.magnitude,Time.deltaTime,-1))
                SoundStage.SahurStep(agent.transform.position);
            if(Hunt()) return;
            if(pause>0) { pause-=Time.deltaTime;return; }
            if(opening && Mathf.Abs(opening.angle)<68)
            {
                agent.isStopped=true;
                if((doorWait-=Time.deltaTime)<=0)
                {
                    opening=null;
                    agent.ResetPath();
                    ChooseRoute();
                }
                return;
            }
            opening=null;
            if(agent.isStopped) agent.isStopped=false;
            if(agent.pathPending) return;
            if(chasing && agent.hasPath && agent.pathStatus==NavMeshPathStatus.PathComplete &&
                agent.remainingDistance<=agent.stoppingDistance+.06f) return;
            if(!agent.hasPath || agent.pathStatus!=NavMeshPathStatus.PathComplete ||
                agent.remainingDistance<=agent.stoppingDistance+.06f)
            {
                agent.ResetPath();
                ChooseRoute();
                stalled=0;
                pause=1.1f;
                agent.isStopped=true;
                return;
            }
            if(Time.time<checkAt) return;
            checkAt=Time.time+.2f;
            OpenAhead();
            var here=agent.transform.position;
            stalled=(here-last).sqrMagnitude<.0009f?stalled+.2f:0;
            last=here;
            if(stalled>2)
            {
                agent.ResetPath();
                stalled=0;
                ChooseRoute();
            }
        }

        internal void StopAtEscape()
        {
            if(agent && agent.isOnNavMesh) agent.ResetPath();
        }

        void OnDestroy()
        {
            if(instance.valid) instance.Remove();
            if(data) Destroy(data);
        }
    }
}
