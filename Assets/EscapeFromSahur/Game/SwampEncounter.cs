using UnityEngine;
using UnityEngine.AI;

namespace EscapeFromSahur
{
    public sealed partial class SwampPatrol
    {
        internal bool Scripted=true;
        internal SwampWalk player;
        internal Transform Actor=>rig.transform;
        bool chasing;
        float trackAt;
        int waypoint;
        float inspecting,waitDoor;

        bool Hunt()
        {
            if(!player || PrototypeScreen.modeId=="free" || Time.time<trackAt) return false;
            trackAt=Time.time+.15f;
            int rank=PrototypeScreen.modeId switch {"easy"=>0,"hard"=>2,"nightmare"=>3,_=>1};
            var eyes=Actor.position+Vector3.up*1.52f;
            var target=player.Eyes;
            var delta=target-eyes;
            bool seen=!player.InCover && delta.magnitude<7+rank*2 &&
                (delta.magnitude<2.1f || Vector3.Dot(Actor.forward,delta.normalized)>.25f) &&
                !Physics.Linecast(eyes,target,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(!seen)
            {
                if(chasing) agent.speed=1.42f;
                chasing=false;
                return false;
            }
            if(delta.sqrMagnitude<1.1f)
            {
                agent.isStopped=true;
                agent.ResetPath();
                Scripted=true;
                player.Capture();
                return true;
            }
            if(!NavMesh.SamplePosition(player.Feet,out var hit,.8f,NavMesh.AllAreas)) return false;
            chasing=true;
            pause=0;
            agent.speed=2.1f+rank*.5f;
            agent.SetDestination(hit.position);
            return false;
        }

        // Local positions along the measured stair treads. The normal agent waits at the hall.
        static readonly Vector3[] approach={
            new(4.54f,.76f,2.25f),new(3.35f,.76f,1.42f),new(2.94f,.76f,1.42f),
            new(.65f,.76f,1.42f),new(-3.68f,.76f,1.75f),new(-3.68f,.76f,2.38f),
            new(-3.68f,1.6f,4.38f),new(.84f,3.915f,4.38f),new(1.24f,3.915f,4.34f),
            new(1.24f,3.915f,2.28f),new(-2.87f,3.915f,1.5f)
        };
        bool returning;
        internal void Sit(Vector3 home,float rise)
        {
            Actor.SetPositionAndRotation(home+new Vector3(5.64f,.76f,3.91f-.59f*rise),Quaternion.Euler(0,180,0));
            rig.Pose(0,Time.deltaTime,-1,seated:1-rise);
        }

        void OpenAt(Vector3 where)
        {
            foreach(var d in doors)
            {
                if(!d || d.spring.targetPosition!=0 || Vector3.Distance(where,d.transform.position)>.84f) continue;
                var spring=d.spring;
                spring.targetPosition=SwampMap.OpenAngle(d);
                d.spring=spring;
                d.GetComponent<Rigidbody>().WakeUp();
                SoundStage.Play("World.door_open",d.transform.position);
                waitDoor=.85f;
            }
        }

        internal bool Visit(Vector3 home,bool hidden)
        {
            float dt=Time.deltaTime;
            if(waypoint==approach.Length)
            {
                inspecting+=dt;
                Actor.rotation=Quaternion.Euler(0,-38+65*Mathf.Sin(inspecting*2-1.1f),0);
                rig.Pose(0,dt,-1);
                if(inspecting>3.75f) { returning=true; waypoint=approach.Length-2; }
                return false;
            }
            waitDoor-=dt;
            if((waypoint==9 && !hidden && !returning) || waitDoor>0)
            {
                rig.Pose(0,dt,-1);
                return false;
            }
            if(!returning && waypoint==9) OpenAt(home+new Vector3(1.24f,3.915f,3.59f));
            if(waitDoor>0) return false;
            var goal=home+approach[waypoint];
            var flat=Vector3.ProjectOnPlane(goal-Actor.position,Vector3.up);
            if(flat.sqrMagnitude>.0001f)
                Actor.rotation=Quaternion.RotateTowards(Actor.rotation,Quaternion.LookRotation(flat),320*dt);
            float speed=returning?2.32f:1.88f;
            Actor.position=Vector3.MoveTowards(Actor.position,goal,speed*dt);
            if(rig.Pose(speed,dt,-1)) SoundStage.SahurStep(Actor.position);
            if(Actor.position!=goal) return false;
            if(waypoint==2 && !returning) OpenAt(home+new Vector3(1.87f,.76f,1.37f));
            // Resume the patrol just outside the bedroom. If the upper landing
            // is not walkable, follow the measured steps back to the hall.
            if(returning && (waypoint==0 || waypoint==8 && agent && agent.isOnNavMesh &&
                NavMesh.SamplePosition(goal,out var landing,.42f,NavMesh.AllAreas) &&
                agent.CalculatePath(landing.position,route) && route.status==NavMeshPathStatus.PathComplete &&
                agent.Warp(landing.position)))
            {
                Actor.parent.rotation=Actor.rotation;
                Actor.localPosition=Vector3.zero;
                Actor.localRotation=Quaternion.identity;
                next=0;
                pause=0;
                last=Actor.position;
                Scripted=false;
                return true;
            }
            waypoint+=returning?-1:1;
            return false;
        }
    }
}
