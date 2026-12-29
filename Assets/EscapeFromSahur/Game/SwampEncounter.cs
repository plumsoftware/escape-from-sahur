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
        float trackAt,pursueUntil;
        Vector3 lastSeen;
        float trailUntil;
        void RememberPlayer()
        {
            lastSeen=player.Feet;
            pursueUntil=Time.time+PursuitSeconds;
            trailUntil=pursueUntil+2;
        }
        float PursuitSeconds=>Rank switch {0=>2f,1=>3f,_=>4f};
        float SearchSeconds=>2*(3+Rank);
        Quaternion searchFacing;
        int waypoint;
        float inspecting,waitDoor;

        internal void FallPose()=>rig.Pose(0,Time.deltaTime,-1);
        internal Vector3 EyeCenter=>rig.EyeCenter;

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
        Vector3 disturbance,noiseDestination;
        readonly Vector3[] soundCorners=new Vector3[128];
        bool pendingNoise,loudNoise;
        int noiseSample,coverSample;
        float noiseRadius;
        Vector3 noiseSource,pursuitGoal;
        bool trackingCover;
        float lureUntil;
        internal bool Lure(Vector3 source,float seconds)
        {
            if(Stunned || Scripted || !agent || !agent.isOnNavMesh || trapAlarm)return false;
            CancelPlacement();
            ForgetPursuit();
            investigating=false;
            pause=0;
            agent.isStopped=false;
            lureUntil=Time.time+seconds;
            pendingNoise=loudNoise=true;
            noiseSource=source;
            noiseRadius=float.PositiveInfinity;
            noiseSample=0;
            return true;
        }
        internal void Hear(Vector3 source,float radius,bool alarm=false)
        {
            if(Time.time<lureUntil)return;
            if(trapAlarm || Stunned || Scripted || !agent || !agent.isOnNavMesh ||
               PrototypeScreen.modeId is "free" or "ghost" ||
               (!alarm && (investigating || pendingNoise && loudNoise || PrototypeScreen.modeId=="easy")) ||
               (source-Actor.position).sqrMagnitude>radius*radius)return;
            if(crossingDoor || chasing && (Time.time<pursueUntil || trackingCover ||
                player && !player.InCover && Visible(player.Eyes,true)))return;
            // Coalesce a burst of impacts and repeated pulses from the same alarm.
            if(alarm && investigating && (source-disturbance).sqrMagnitude<.16f &&
               (agent.hasPath || pause>0))return;
            if(pendingNoise && alarm==loudNoise && (source-noiseSource).sqrMagnitude<.16f)return;
            pendingNoise=true;
            noiseSource=source;
            noiseRadius=radius;
            loudNoise=alarm;
            noiseSample=0;
        }

        void InvestigateNoise()
        {
            // Impacts often land on furniture, just off the walkable surface.
            while(noiseSample<=8)
            {
                int i=noiseSample++;
                var sample=i==0?noiseSource:noiseSource+Quaternion.Euler(0,45*i,0)*Vector3.forward*.85f;
                if(!NavMesh.SamplePosition(sample,out var hit,1.7f,NavMesh.AllAreas))continue;
                if(!CompletePath(hit.position))return;
                if(!loudNoise)
                {
                    int count=route.GetCornersNonAlloc(soundCorners);
                    float length=0;
                    for(int j=1;j<count;j++)length+=Vector3.Distance(soundCorners[j-1],soundCorners[j]);
                    if(count>=soundCorners.Length || length>noiseRadius*1.25f)break;
                }
                if(!agent.SetPath(route))return;
                crossingDoor=chasing=false;
                investigating=loudNoise;
                disturbance=noiseSource;
                noiseDestination=hit.position;
                patrolAttempt=0;
                pause=blockedSince=stalled=0;
                agent.speed=loudNoise?DifficultyStats.Chase(PrototypeScreen.modeId):1.42f;
                pendingNoise=false;
                return;
            }
            trapAlarm=false;
            pendingNoise=false;
        }

        bool searchCover,checkedCover,witnessedEntry;
        float inspectingCover;

        int Rank=>DifficultyStats.Rank(PrototypeScreen.modeId);

        bool Visible(Vector3 target,bool allowBehind)
        {
            var eyes=Actor.position+Vector3.up*1.52f;
            var delta=target-eyes;
            float sight=DifficultyStats.Sight(PrototypeScreen.modeId);
            if(player.IsCrouched)sight*=.5f+.1f*Rank;
            return delta.magnitude<sight &&
               ((allowBehind && delta.magnitude<3.2f) || Vector3.Dot(Actor.forward,delta.normalized)>.25f) &&
                !Physics.Linecast(eyes,target,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        }

        internal void WitnessEntry(Vector3 eyes)
        {
            if(PrototypeScreen.modeId=="free")return;
            trackAt=0;
            coverSample=0;
            checkedCover=false;
            inspectingCover=0;
            bool nearby=Time.time<trailUntil && (player.Feet-lastSeen).sqrMagnitude<25;
            // A recent trail leads to the shelter but does not reveal the player.
            witnessedEntry=!Stunned && Visible(eyes,false);
            searchCover=witnessedEntry || (!Stunned && (nearby || Time.time<pursueUntil));
            if(searchCover)
            {
                pendingNoise=investigating=false;
                CancelPlacement();
                pause=0;
            }
            trailUntil=pursueUntil=0;
        }

        void ForgetPursuit()
        {
            crossingDoor=false;
            trailUntil=pursueUntil=inspectingCover=trackAt=0;
            witnessedEntry=searchCover=trackingCover=chasing=false;
            coverSample=0;
        }

        bool InspectShelter()
        {
            if(inspectingCover==0)
            {
                CancelPlacement();
                inspectingCover=Time.time+SearchSeconds;
                pendingNoise=investigating=trapAlarm=false;
                pause=blockedSince=stalled=0;
                agent.ResetPath();
                agent.isStopped=true;
                var toward=Vector3.ProjectOnPlane(player.Feet-agent.transform.position,Vector3.up);
                searchFacing=toward.sqrMagnitude>.01f?Quaternion.LookRotation(toward):agent.transform.rotation;
            }
            float t=1-(inspectingCover-Time.time)/SearchSeconds;
            agent.transform.rotation=searchFacing*Quaternion.Euler(0,68*Mathf.Sin(2*Mathf.PI*t),0);
            if(t<1)return true;
            agent.transform.rotation=searchFacing;
            checkedCover=true;
            ForgetPursuit();
            agent.speed=1.42f;
            agent.isStopped=false;
            ChooseRoute();
            return true;
        }

        bool Catch()
        {
            CancelPlacement();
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
            if(trapAlarm && player.Trapped)return false;
            if(player.Exiting && CatchAtExit(player.Entrance))return true;
            if(Time.time<lureUntil)return false;
            if(inspectingCover>0)
            {
                if(player.IsHidden && !player.Exiting)return InspectShelter();
                inspectingCover=trackAt=0;
                agent.isStopped=false;
            }
            if(Time.time<trackAt)return false;
            trackAt=Time.time+.15f;
            bool seen=false;
            if(!player.InCover)
            {
                witnessedEntry=searchCover=checkedCover=false;
                coverSample=0;
                // Only real visual contact extends the pursuit, never a path update.
                seen=Visible(player.Eyes,true);
                if(seen)RememberPlayer();
            }
            else if(!player.IsHidden && !player.Exiting && Visible(player.Eyes,false))
                witnessedEntry=searchCover=true;
            bool searching=player.InCover && !checkedCover && searchCover;
            if(player.InCover)crossingDoor=false;
            if(crossingDoor)
            {
                if(agent.pathPending || agent.hasPath && agent.pathStatus==NavMeshPathStatus.PathComplete &&
                   agent.remainingDistance>agent.stoppingDistance+.06f)return false;
                if(doorExit.HasValue)
                {
                    var exit=doorExit.Value;
                    doorExit=null;
                    if(CompletePath(exit) && agent.SetPath(route))return false;
                }
                crossingDoor=false;
                if(!seen && Time.time>=pursueUntil)
                {
                    // Finish the route recorded during pursuit, without tracking through walls indefinitely.
                    agent.speed=1.42f;
                    chasing=false;
                    if((pursuitGoal-agent.transform.position).sqrMagnitude>.36f &&
                       !InDoorway(pursuitGoal) && CompletePath(pursuitGoal))agent.SetPath(route);
                    return false;
                }
            }
            if(!searching && (player.InCover || Time.time>=pursueUntil))
            {
                if(chasing)
                {
                    agent.speed=1.42f;
                    chasing=trackingCover=false;
                }
                return false;
            }
            var goal=searching?player.SearchPoint:player.Feet;
            if(!searching && !seen)goal=BeyondThreshold(goal);
            if(searching && !player.Exiting && (goal-Actor.position).sqrMagnitude<.81f &&
               !InDoorway(Actor.position) &&
               !Physics.Linecast(Actor.position+Vector3.up,goal+Vector3.up,
                   Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                if(player.IsHidden)return witnessedEntry ? Catch() : InspectShelter();
                // Don't walk into the player or select another patrol during the entry animation.
                CancelPlacement();
                trackAt=0;
                agent.isStopped=true;
                return true;
            }
            trapAlarm=pendingNoise=false;
            // Keep checking visibility and capture even while reusing a valid path.
            if(agent.pathPending)return false;
            if(chasing && trackingCover==searching && (pursuitGoal-goal).sqrMagnitude<.0625f &&
               agent.hasPath && !agent.isPathStale && agent.pathStatus==NavMeshPathStatus.PathComplete)return false;
            if(searching)
            {
                // A cupboard can border a disconnected floor or the opposite side of a wall.
                bool found=false;
                while(coverSample<17)
                {
                    int i=coverSample++;
                    var sample=i==0?goal:goal+Quaternion.Euler(0,45*i,0)*Vector3.forward*(i<=8?.36f:.64f);
                    if(!NavMesh.SamplePosition(sample,out var hit,.68f,NavMesh.AllAreas) ||
                       (hit.position-goal).sqrMagnitude>.41f || InDoorway(hit.position,1.08f) ||
                       Physics.Linecast(hit.position+Vector3.up,goal+Vector3.up,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                    if(!CompletePath(hit.position) || !agent.SetPath(route))
                    {
                        trackAt=0;
                        return false;
                    }
                    found=true;
                    break;
                }
                coverSample=0;
                if(!found)
                {
                    checkedCover=true;
                    ForgetPursuit();
                    agent.speed=1.42f;
                    return false;
                }
            }
            else
            {
                // Keep the previous path if a sample near the jamb is unreachable.
                if(!NavMesh.SamplePosition(goal,out var target,.8f,NavMesh.AllAreas))return false;
                if(seen)
                {
                    if(!agent.SetDestination(target.position))return false;
                }
                else if(!CompletePath(target.position) || !agent.SetPath(route))return false;
                goal=target.position;
            }
            pursuitGoal=goal;
            if(searching)
            {
                CancelPlacement();
                blockedSince=stalled=0;
            }
            trackingCover=searching;
            patrolAttempt=0;
            investigating=false;
            chasing=true;
            pause=0;
            agent.speed=DifficultyStats.Chase(PrototypeScreen.modeId);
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
                if(d.hinge && Vector3.Distance(where,d.hinge.transform.position)<.84f && OpenForSahur(d.hinge,d.body))
                    waitDoor=.45f;
        }

        bool ResumePatrol(Vector3? reachable=null)
        {
            if(reachable.HasValue)agent.Warp(reachable.Value);
            else if(agent && agent.isOnNavMesh &&
                NavMesh.SamplePosition(Actor.position,out var near,.65f,NavMesh.AllAreas) &&
                CompletePath(near.position))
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
                bool seen=waypoint>=10 && Visible(player.Eyes,true);
                if(seen)RememberPlayer();
                if(seen || Time.time<pursueUntil)
                {
                    var delta=Vector3.ProjectOnPlane(player.Feet-Actor.position,Vector3.up);
                    if(seen && delta.sqrMagnitude>.01f && Mathf.Abs(player.Feet.y-Actor.position.y)<.55f &&
                       !Physics.SphereCast(Actor.position+Vector3.up,.22f,delta.normalized,out _,
                           Mathf.Min(.45f,delta.magnitude),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {
                        Actor.rotation=Quaternion.RotateTowards(Actor.rotation,Quaternion.LookRotation(delta),480*dt);
                        float chase=DifficultyStats.Chase(PrototypeScreen.modeId);
                        Actor.position+=delta.normalized*Mathf.Min(chase*dt,delta.magnitude);
                        if(rig.Pose(chase,dt,-1))SoundStage.SahurStep(Actor.position);
                        return false;
                    }
                    if(Time.time>=checkAt && agent && agent.isOnNavMesh)
                    {
                        checkAt=Time.time+.15f;
                        if(NavMesh.SamplePosition(Actor.position,out var here,.55f,NavMesh.AllAreas) &&
                           CompletePath(here.position))return ResumePatrol(here.position);
                    }
                }
            }
            if(waypoint==approach.Length)
            {
                if(player.InCover && searchCover && agent && agent.isOnNavMesh &&
                    NavMesh.SamplePosition(Actor.position,out var room,.55f,NavMesh.AllAreas) &&
                    CompletePath(room.position))return ResumePatrol(room.position);
                inspecting+=dt;
                Actor.rotation=Quaternion.Euler(0,-38+65*Mathf.Sin(inspecting*2-1.1f),0);
                rig.Pose(0,dt,-1);
                if(inspecting>Mathf.Max(5.75f,SearchSeconds))
                {
                    if(player.InCover)
                    {
                        ForgetPursuit();
                        checkedCover=true;
                    }
                    returning=true;
                    waypoint=approach.Length-2;
                }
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
            if(returning && waypoint==0)return ResumePatrol();
            if(returning && waypoint==8 && agent && agent.isOnNavMesh &&
                NavMesh.SamplePosition(goal,out var landing,.42f,NavMesh.AllAreas) &&
                CompletePath(landing.position))return ResumePatrol(landing.position);
            waypoint+=returning?-1:1;
            return false;
        }
    }
}
