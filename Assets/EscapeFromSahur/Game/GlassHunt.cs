using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        Transform glassModel;
        NavMeshAgent glass;
        Material mask;
        string glassAlert="";
        readonly string[] watch={"U6","U3","G3","G6","B3"};
        readonly Queue<(float end,float duration)> flashes=new();
        float lightTime,closeTime,dashUntil,hitAt,frozenUntil,glassPath,waitSince;
        bool warned;
        int stop;
        Vector3 source;
        NavMeshAgent stairOwner,waiting;
        bool GlassBusy=>dashUntil>elapsed || hitAt>0;

        void WakeGlass(Vector3 point)
        {
            glassModel.position=point;
            glassModel.gameObject.SetActive(true);
            glass=glassModel.gameObject.AddComponent<NavMeshAgent>();
            glass.radius=.28f;
            glass.height=1.8f;
            glass.acceleration=20;
            glass.angularSpeed=300;
            glass.stoppingDistance=.18f;
            glassModel.gameObject.layer=LayerMask.NameToLayer("Enemy");
            var capsule=glassModel.gameObject.AddComponent<CapsuleCollider>();
            capsule.center=Vector3.up*.89f;
            capsule.radius=.27f;
            capsule.height=1.78f;
            capsule.isTrigger=true;
            mask=glassModel.Find("Mask").GetComponent<Renderer>().material;
            mask.EnableKeyword("_EMISSION");
            glassPose=new Performance(glassModel,true);
            SoundStage.Play("Threat.glass_awake");
            Say("Стекло ожило");
        }

        bool CanSpawn(Vector3 point)
        {
            if(Vector3.Distance(Feet,point)<8) return false;
            var target=point+Vector3.up;
            var p=view.WorldToViewportPoint(target);
            return p.z<0 || p.x<0 || p.x>1 || p.y<0 || p.y>1 ||
                Physics.Linecast(view.transform.position,target,LayerMask.GetMask("World"));
        }

        void ResetGlass()
        {
            if(!glass) return;
            flashes.Clear();
            closeTime=lightTime=dashUntil=hitAt=0;
            frozenUntil=elapsed+4;
            warned=false;
            glassAlert="";
            mask.SetColor("_EmissionColor",Color.black);
            if(glass.isOnNavMesh) { glass.isStopped=true; glass.ResetPath(); }
        }

        void TickGlass()
        {
            glassAlert="";
            if(!normal.glass || !glassModel) return;
            if(!glass)
            {
                if(normal.id=="hard" ? !(power || coil || handle || bolts>0 || elapsed>=120) : elapsed<normal.grace) return;
                var point=Center("U6");
                if(!CanSpawn(point)) point=Center("B3");
                if(!CanSpawn(point)) return;
                WakeGlass(point);
            }
            if(!glass.isOnNavMesh || elapsed<frozenUntil) return;
            Vector3 pos=glassModel.position;
            var eye=view.transform.position;
            var ray=pos+Vector3.up*1.1f-eye;
            float distance=Vector3.Distance(pos,Feet);
            bool clear=!hidden && elapsed>=protectedUntil && !Physics.Linecast(eye,pos+Vector3.up*1.1f,LayerMask.GetMask("World"));
            if(hitAt>0)
            {
                glassAlert="Стекольщик • отойдите!";
                if(elapsed>=hitAt)
                {
                    if(clear && distance<=1.2f) Capture(true);
                    else ResetGlass();
                }
                return;
            }
            bool beam=lit && clear && ray.sqrMagnitude<=100 && Vector3.Angle(view.transform.forward,ray)<=22;
            float dt=Time.deltaTime;
            while(flashes.Count>0 && elapsed-flashes.Peek().end>=1.2f) lightTime-=flashes.Dequeue().duration;
            if(beam) { flashes.Enqueue((elapsed,dt)); lightTime+=dt; }
            closeTime=clear && distance<=1.5f?closeTime+dt:0;
            if(lightTime<.25f) warned=false;
            if(lightTime>=.25f && !warned) { warned=true; SoundStage.Play("Threat.glass_glint",pos+Vector3.up); }
            mask.SetColor("_EmissionColor",warned && PlayerProfile.P.flashes?Color.cyan*3:Color.black);
            if(warned) glassAlert="Блик • выключите свет";
            if(dashUntil>0 && elapsed>=dashUntil) { ResetGlass(); return; }
            if(!GlassBusy && (beam && lightTime>=.8f || closeTime>=.5f))
            {
                if(phase==Phase.Strike || phase==Phase.Inspect && deadline>0 ||
                    phase==Phase.Chase && soundMap.RoomAt(Hunter)==soundMap.RoomAt(pos))
                { ResetGlass(); return; }
                SoundStage.Play("Threat.glass_dash",pos+Vector3.up);
                dashUntil=elapsed+3;
                stats.noticed=true;
                glassSurvive=elapsed+7;
                source=Feet;
                glassPath=0;
            }
            if(GlassBusy)
            {
                glassAlert="Рывок!";
                if(beam || closeTime>=.5f) source=Feet;
                if(clear && distance<=1 && phase!=Phase.Strike)
                {
                    hitAt=elapsed+.55f;
                    glass.isStopped=true;
                    return;
                }
            }
            else if(Vector3.Distance(pos,Center(watch[stop]))<.6f) { stop=(stop+1)%watch.Length; glassPath=0; }
            glass.speed=GlassBusy?4.6f:1.05f;
            glass.isStopped=false;
            if(elapsed>=glassPath)
            {
                glassPath=elapsed+(GlassBusy?.12f:.65f);
                glass.SetDestination(GlassBusy?source:Center(watch[stop]));
            }
            foreach(var t in fixtures)
            {
                if(t.kind!="door" || Mathf.Abs(t.angle)>78) continue;
                var local=t.transform.parent.parent.InverseTransformPoint(pos);
                if(Mathf.Abs(local.y)>1 || Mathf.Abs(local.x)>.95f || Mathf.Abs(local.z)>1.05f) continue;
                if(!t.moving) { t.goal=local.z>0?95:-95; t.moving=true; }
                glass.isStopped=true;
            }
        }

        static int Stair(Vector3 p)
        {
            if(p.x<9.5f || p.x>14.45f) return 0;
            if(p.y>-.2f && Mathf.Abs(p.z-9.8f)<1.65f) return 1;
            return p.y<.3f && Mathf.Abs(p.z-2.2f)<1.65f?2:0;
        }

        void ReserveStairs()
        {
            if(!glass || !glass.isOnNavMesh || caught>0 || phase==Phase.Strike || phase==Phase.Stunned || hitAt>0 || frozenUntil>elapsed) return;
            int a=Stair(Hunter),b=Stair(glassModel.position);
            if(stairOwner && Stair(stairOwner.transform.position)==0) stairOwner=null;
            if(!stairOwner) stairOwner=a!=0?bell:b!=0?glass:null;
            if(!stairOwner || a!=b || a==0) { waiting=null; return; }
            var other=stairOwner==bell?glass:bell;
            if(waiting!=other) { waiting=other; waitSince=elapsed; }
            if(elapsed-waitSince<2) { other.isStopped=true; return; }
            other.isStopped=false;
            var p=other.transform.position;
            other.SetDestination(new Vector3(9,Mathf.Round(p.y/3.4f)*3.4f,p.z));
        }
    }
}
