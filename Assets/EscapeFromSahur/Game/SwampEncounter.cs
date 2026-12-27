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

        internal void FallPose()=>rig.Pose(0,Time.deltaTime,-1);

        internal void Strike(Vector3 eye,float progress)
        {
            var toward=Vector3.ProjectOnPlane(eye-Actor.position,Vector3.up);
            if(toward.sqrMagnitude>.0001f)
                Actor.rotation=Quaternion.RotateTowards(Actor.rotation,Quaternion.LookRotation(toward),Time.deltaTime*960);
            rig.Pose(0,Time.deltaTime,progress);
        }

        internal void ResumeAfterCapture()
        {
            Actor.localRotation=Quaternion.identity;
            if(agent && agent.isOnNavMesh) agent.isStopped=false;
            Scripted=false;
        }

        bool investigating;
        Vector3 disturbance;
        internal void Hear(Vector3 source,float radius,bool alarm=false)
        {
            if(Stunned || Scripted || !agent || !agent.isOnNavMesh ||
               PrototypeScreen.modeId is "free" or "ghost" ||
               (chasing && player && !player.InCover && Visible(player.Eyes,true)) ||
               (!alarm && (investigating || PrototypeScreen.modeId=="easy"))) return;
            if((source-Actor.position).sqrMagnitude>radius*radius) return;
            // Impacts often land on furniture, just off the walkable surface.
            for(int i=0;i<=8;i++)
            {
                var sample=i==0?source:source+Quaternion.Euler(0,45*i,0)*Vector3.forward*.85f;
                if(!NavMesh.SamplePosition(sample,out var hit,1.7f,NavMesh.AllAreas) ||
                   !agent.CalculatePath(hit.position,route) || route.status!=NavMeshPathStatus.PathComplete)continue;
                if(!alarm)
                {
                    var corners=route.corners;
                    float length=0;
                    for(int j=1;j<corners.Length;j++)length+=Vector3.Distance(corners[j-1],corners[j]);
                    if(length>radius*1.25f)return;
                }
                if(!agent.SetPath(route))continue;
                chasing=false;
                investigating=alarm;
                disturbance=source;
                pause=blockedSince=stalled=0;
                agent.speed=alarm?DifficultyStats.Chase(PrototypeScreen.modeId):1.42f;
                agent.isStopped=DoorAcross(agent.transform.position,agent.steeringTarget-agent.transform.position);
                return;
            }
        }

        bool witnessed,checkedCover;
        float inspectingCover;

        int Rank=>DifficultyStats.Rank(PrototypeScreen.modeId);

        bool Visible(Vector3 target,bool allowBehind)
        {
            var eyes=Actor.position+Vector3.up*1.52f;
            var delta=target-eyes;
            return delta.magnitude<DifficultyStats.Sight(PrototypeScreen.modeId) &&
               ((allowBehind && delta.magnitude<3.2f) || Vector3.Dot(Actor.forward,delta.normalized)>.25f) &&
                !Physics.Linecast(eyes,target,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        internal void WitnessEntry(Vector3 eyes)
        {
            checkedCover=false;
            inspectingCover=0;
            witnessed=!Stunned && Visible(eyes,false);
        }

        bool Catch()
        {
            if(agent && agent.isOnNavMesh)
            {
                agent.isStopped=true;
                agent.ResetPath();
            }
            Scripted=true;
            player.Capture();
            return true;
        }

        internal bool CatchAtExit(Vector3 entrance)
        {
            if(Stunned)return false;
            var origin=Actor.position+Vector3.up*1.25f;
            var target=entrance+Vector3.up*1.25f;
            if((origin-target).sqrMagnitude>2.1f*2.1f ||
                Physics.Linecast(origin,target,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return false;
            return Catch();
        }

        bool Hunt()
        {
            if(!player || PrototypeScreen.modeId=="free") return false;
            if(!player.InCover && WithinReach())return Catch();
            if(Time.time<trackAt) return false;
            trackAt=Time.time+.15f;
            if(!player.InCover){witnessed=false;checkedCover=false;inspectingCover=0;}
            else if(!player.IsHidden && !player.Exiting && Visible(player.Eyes,false)) witnessed=true;
            bool searching=player.InCover && (witnessed || Rank==3 && !checkedCover);
            if(player.Exiting && CatchAtExit(player.Entrance)) return true;
            if(!searching && (player.InCover || !Visible(player.Eyes,true)))
            {
                if(chasing) agent.speed=1.42f;
                chasing=false;
                return false;
            }
            var goal=searching?player.Entrance:player.Feet;
            if(searching)
            {
                if(!witnessed && player.IsHidden && (goal-Actor.position).sqrMagnitude<2.25f)
                {
                    if(inspectingCover==0)inspectingCover=Time.time+3;
                    if(Time.time>=inspectingCover)
                    {
                        checkedCover=true;
                        chasing=false;
                        agent.speed=1.42f;
                        agent.ResetPath();
                        return false;
                    }
                }
                if(witnessed && player.IsHidden && (goal-Actor.position).sqrMagnitude<1.44f &&
                    !Physics.Linecast(Actor.position+Vector3.up,goal+Vector3.up,
                        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return Catch();
            }
            if(!NavMesh.SamplePosition(goal,out var hit,searching?1.6f:.8f,NavMesh.AllAreas)) return false;
            if(searching)
            {
                // A cupboard can border a disconnected floor or the opposite side of a wall.
                bool found=false;
                for(int i=0;i<9;i++)
                {
                    var sample=i==0?goal:goal+Quaternion.Euler(0,45*i,0)*Vector3.forward*.78f;
                    if(!NavMesh.SamplePosition(sample,out hit,.75f,NavMesh.AllAreas) ||
                       Physics.Linecast(hit.position+Vector3.up,goal+Vector3.up,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                       !agent.CalculatePath(hit.position,route) || route.status!=NavMeshPathStatus.PathComplete)continue;
                    found=true;
                    break;
                }
                if(!found)return false;
            }
            investigating=false;
            chasing=true;
            pause=0;
            agent.speed=DifficultyStats.Chase(PrototypeScreen.modeId);
            if(searching)agent.SetPath(route);
            else agent.SetDestination(hit.position);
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
            // Keep the feet fixed in front of the cushion as the hips rise.
            var feet=home+SwampMap.SofaSeat+Vector3.back*(SahurRig.SeatReach*Actor.localScale.z);
            Actor.SetPositionAndRotation(feet,Quaternion.Euler(0,180,0));
            rig.Pose(0,Time.deltaTime,-1,seated:1-rise);
        }

        float introBlocked;
        void OpenAt(Vector3 where)
        {
            foreach(var d in doors)
                if(d && Vector3.Distance(where,d.transform.position)<.84f && OpenForSahur(d))
                    waitDoor=.45f;
        }

        bool ResumePatrol()
        {
            if(agent && agent.isOnNavMesh &&
                NavMesh.SamplePosition(Actor.position,out var near,.65f,NavMesh.AllAreas) &&
                agent.CalculatePath(near.position,route) && route.status==NavMeshPathStatus.PathComplete)
                agent.Warp(near.position);
            Actor.parent.rotation=Actor.rotation;
            Actor.localPosition=Vector3.zero;
            Actor.localRotation=Quaternion.identity;
            next=0;
            pause=blockedSince=stalled=0;
            last=Actor.position;
            Scripted=false;
            return true;
        }

        bool WithinReach()
        {
            var delta=player.Feet-Actor.position;
            return Mathf.Abs(delta.y)<.9f && delta.x*delta.x+delta.z*delta.z<1.16f &&
                !Physics.Linecast(Actor.position+Vector3.up*1.42f,player.Eyes,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        internal bool Visit(Vector3 home,bool interactive)
        {
            float dt=Time.deltaTime;
            if(interactive && !player.InCover)
            {
                if(WithinReach())return Catch();
                // Clear the jamb before turning towards the bed or the wardrobe.
                if(waypoint>=10 && Visible(player.Eyes,true))
                {
                    var delta=Vector3.ProjectOnPlane(player.Feet-Actor.position,Vector3.up);
                    if(delta.sqrMagnitude>.01f && Mathf.Abs(player.Feet.y-Actor.position.y)<.55f &&
                       !Physics.SphereCast(Actor.position+Vector3.up,.22f,delta.normalized,out _,
                           Mathf.Min(.45f,delta.magnitude),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {
                        Actor.rotation=Quaternion.RotateTowards(Actor.rotation,Quaternion.LookRotation(delta),480*dt);
                        float chase=DifficultyStats.Chase(PrototypeScreen.modeId);
                        Actor.position+=delta.normalized*Mathf.Min(chase*dt,delta.magnitude);
                        if(rig.Pose(chase,dt,-1))SoundStage.SahurStep(Actor.position);
                        return false;
                    }
                    if(agent && agent.isOnNavMesh &&
                       NavMesh.SamplePosition(Actor.position,out var here,.55f,NavMesh.AllAreas) &&
                       agent.CalculatePath(here.position,route) && route.status==NavMeshPathStatus.PathComplete)
                        return ResumePatrol();
                }
            }
            if(waypoint==approach.Length)
            {
                inspecting+=dt;
                Actor.rotation=Quaternion.Euler(0,-38+65*Mathf.Sin(inspecting*2-1.1f),0);
                rig.Pose(0,dt,-1);
                if(inspecting>3.75f) { returning=true; waypoint=approach.Length-2; }
                return false;
            }
            waitDoor-=dt;
            if(waitDoor>0)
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
            if(DoorAcross(Actor.position,flat))
            {
                rig.Pose(0,dt,-1);
                introBlocked+=dt;
                if(introBlocked<2.5f)return false;
                introBlocked=0;
                // If a real obstruction persists, retreat on the same side of
                // the door instead of walking through it or trapping the player.
                if(returning || waypoint==0)return ResumePatrol();
                returning=true;
                waypoint--;
                return false;
            }
            introBlocked=0;
            float speed=returning?2.32f:1.88f;
            Actor.position=Vector3.MoveTowards(Actor.position,goal,speed*dt);
            if(rig.Pose(speed,dt,-1)) SoundStage.SahurStep(Actor.position);
            if(Actor.position!=goal) return false;
            if(waypoint==2 && !returning) OpenAt(home+new Vector3(1.87f,.76f,1.37f));
            // Resume the patrol just outside the bedroom. If the upper landing
            // is not walkable, follow the measured steps back to the hall.
            if(returning && (waypoint==0 || waypoint==8 && agent && agent.isOnNavMesh &&
                NavMesh.SamplePosition(goal,out var landing,.42f,NavMesh.AllAreas) &&
                agent.CalculatePath(landing.position,route) && route.status==NavMeshPathStatus.PathComplete))return ResumePatrol();
            waypoint+=returning?-1:1;
            return false;
        }
    }
}
