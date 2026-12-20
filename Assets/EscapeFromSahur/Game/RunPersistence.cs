using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        readonly Dictionary<string,Target> loot=new();
        string runId=Guid.NewGuid().ToString("N");
        bool started;
        float nextSave;

        void OnApplicationQuit()=>Checkpoint();
        void OnApplicationPause(bool background)
        {
            if(background && started) { OnApplicationFocus(false); Checkpoint(); }
        }

        void Checkpoint()
        {
            if(!started) return;
            nextSave=elapsed+20;
            var s=new RunSnapshot {
                stats=stats,attempts=attempts,
                runId=runId,mode=normal.id,ended=lost || won || !Ghost && lives<=0,
                seed=seed,layout=layout,frequency=frequency,digits=digits,lives=lives,selected=selected,
                batteries=batteries,turns=turns,bolts=bolts,elapsed=elapsed,boat=boat,drain=drain,
                stamina=stamina,rest=rest,charge=charge,pitch=pitch,yaw=player.transform.eulerAngles.y,
                protectedUntil=protectedUntil,caught=caught,position=Feet,lastSafe=lastSafe,
                waterGoal=waterGoal,power=power,coil=coil,read=read,called=called,handle=handle,
                grate=grate,netUsed=netUsed,hidden=hidden,crouched=crouched,tired=tired,lit=lit,
                hideYaw=hideYaw,closet=closet?closet.transform.parent.name:null,
                items=loot.Select(pair=>new RunSnapshot.ItemState {
                    id=pair.Key,position=pair.Value.transform.position,
                    active=pair.Value.gameObject.activeSelf,slot=Array.IndexOf(slots,pair.Value)
                }).ToArray(),
                doors=fixtures.Where(t=>t.kind=="door").Select(t=>new RunSnapshot.DoorState {
                    id=t.transform.parent.parent.name,angle=t.angle,goal=t.goal,moving=t.moving
                }).ToArray(),
                hunting=hunting,leftStart=leftStart,phase=(int)phase,post=post,direction=direction,
                beat=beat,stop=stop,inspection=inspection?inspection.transform.parent.name:null,
                known=known,deadline=deadline,nextAttack=nextAttack,ready=ready,warning=warning,
                glassActive=glass!=null,source=source,dashUntil=dashUntil,frozenUntil=frozenUntil
            };
            if(bell) { s.hunter=Hunter; s.hunterYaw=bell.transform.eulerAngles.y; }
            if(glass) { s.glassPos=glassModel.position; s.glassYaw=glassModel.eulerAngles.y; }
            if(!RunStore.Write(s)) Say("Не удалось сохранить партию");
            else SpendSupplies();
        }

        void Restore(RunSnapshot s)
        {
            runId=s.runId;
            elapsed=s.elapsed;
            lives=s.lives;
            batteries=s.batteries;
            selected=s.selected;
            turns=s.turns;
            bolts=s.bolts;
            boat=s.boat;
            drain=s.drain;
            stamina=s.stamina;
            rest=s.rest;
            charge=s.charge;
            pitch=s.pitch;
            protectedUntil=s.protectedUntil;
            caught=s.caught;
            lastSafe=s.lastSafe;
            waterGoal=s.waterGoal;
            power=s.power;
            coil=s.coil;
            read=s.read;
            called=s.called;
            handle=s.handle;
            grate=s.grate;
            netUsed=s.netUsed;
            hidden=s.hidden;
            crouched=s.crouched;
            tired=s.tired;
            torch.enabled=lit=s.lit;
            hideYaw=s.hideYaw;
            Array.Copy(s.digits,digits,3);
            Target Wardrobe(string id)=>Array.Find(fixtures,t=>t.kind=="hide" && t.transform.parent.name==id);
            closet=Wardrobe(s.closet);
            player.enabled=false;
            player.height=crouched?1.12f:1.78f;
            player.center=Vector3.up*player.height*.5f;
            player.transform.SetPositionAndRotation(s.position,Quaternion.Euler(0,s.yaw,0));
            view.transform.localRotation=Quaternion.Euler(pitch,hidden?hideYaw:0,0);
            view.transform.localPosition=Vector3.up*(hidden?1.25f:crouched?1:1.62f);
            player.enabled=!hidden && caught<=0;
            foreach(var item in s.items)
            {
                if(!loot.TryGetValue(item.id,out var t)) continue;
                t.transform.position=item.position;
                t.gameObject.SetActive(item.active);
                if(item.slot>=0) slots[item.slot]=t;
            }
            foreach(var door in s.doors)
            {
                var t=Array.Find(fixtures,x=>x.kind=="door" && x.transform.parent.parent.name==door.id);
                if(!t) continue;
                t.angle=door.angle;
                t.goal=door.goal;
                t.moving=door.moving;
                t.transform.parent.localRotation=Quaternion.Euler(0,t.angle,0);
            }
            if(grate) ShowGrate();
            if(power) markers[0].GetComponent<Renderer>().material.color=Color.green;
            if(coil) markers[1].GetComponent<Renderer>().material.color=Color.green;
            if(!bell) return;
            if(netUsed && net) net.localPosition=Vector3.up*.05f;
            bell.Warp(s.hunter);
            bell.transform.rotation=Quaternion.Euler(0,s.hunterYaw,0);
            hunting=s.hunting;
            leftStart=s.leftStart;
            phase=(Phase)s.phase;
            if(phase==Phase.Strike) phase=Phase.Chase;
            post=s.post;
            direction=s.direction;
            beat=s.beat;
            stop=s.stop;
            inspection=Wardrobe(s.inspection);
            known=s.known;
            deadline=s.deadline;
            nextAttack=Mathf.Max(s.nextAttack,elapsed+.55f);
            ready=s.ready;
            warning=s.warning;
            if(s.glassActive && glassModel)
            {
                WakeGlass(s.glassPos);
                glassModel.rotation=Quaternion.Euler(0,s.glassYaw,0);
                source=s.source;
                dashUntil=s.dashUntil;
                frozenUntil=s.frozenUntil;
            }
        }
    }
}
