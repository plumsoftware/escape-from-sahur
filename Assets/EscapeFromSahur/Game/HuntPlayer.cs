using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        int lives;
        bool lost,hidden,leftStart;
        float caught,protectedUntil,stepDistance,hideYaw,transition;
        Target closet;
        Vector3 lastSafe;

        static Vector3 ExitPoint(Target wardrobe,int index)
        {
            return wardrobe.transform.parent.position+(index==0?
                new Vector3(3.18f,.04f,1.08f):new Vector3(2.02f,.04f,2.1f));
        }

        bool Clear(Vector3 pos)=>!Physics.CheckCapsule(pos+Vector3.up*.3f,pos+Vector3.up*1.49f,.286f,
            LayerMask.GetMask("World","Enemy","Interactable"),QueryTriggerInteraction.Collide);

        void Enter(Target wardrobe)
        {
            bool witnessed=bell && hunting && phase!=Phase.Stunned && Visible();
            lastSafe=Feet;
            closet=wardrobe;
            Target.Sound(Feet,4);
            if(witnessed)
            {
                if(phase==Phase.Strike) inspection=wardrobe;
                else Investigate(wardrobe);
            }
            hidden=true;
            SoundStage.Play("Player.hide_enter");
            transition=.45f;
            hideYaw=0;
            pitch=0;
            player.enabled=false;
            player.transform.SetPositionAndRotation(wardrobe.transform.position+new Vector3(0,-1.08f,-.5f),
                Quaternion.Euler(0,180,0));
            view.transform.localRotation=Quaternion.identity;
            view.transform.localPosition=Vector3.up*1.25f;
            torch.enabled=lit=false;
            focus=held=null;
            ResetInput();
            velocity=Vector3.zero;
        }

        void HideInput(float dt)
        {
            transition=Mathf.Max(0,transition-dt);
            hideYaw=Mathf.Clamp(hideYaw+look.x,-35,35);
            pitch=Mathf.Clamp(pitch-look.y,-35,35);
            view.transform.localRotation=Quaternion.Euler(pitch,hideYaw,0);
            if(!Pressed("E") || transition>0) return;
            var point=ExitPoint(closet,0);
            if(!Clear(point)) point=ExitPoint(closet,1);
            if(!Clear(point)) point=lastSafe;
            if(!Clear(point)) { Say("Выход занят"); return; }
            player.transform.position=point;
            player.enabled=true;
            hidden=false;
            transition=.4f;
            SoundStage.Play("Player.hide_exit");
            Checkpoint();
            view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            view.transform.localPosition=Vector3.up*(crouched?1:1.62f);
            Target.Sound(point,4);
            ResetInput();
        }

        void Trap(Target lever)
        {
            if(netUsed || !net) return;
            netUsed=true;
            net.localPosition=Vector3.up*.05f;
            lever.Emit(12);
            SoundStage.Play("World.net_drop",net.position);
            if(!bell) return;
            var offset=Hunter-Center("G4");
            if(Mathf.Abs(offset.x)<=1 && Mathf.Abs(offset.z)<=1 && Mathf.Abs(offset.y)<1)
            {
                if(phase==Phase.Chase) stats.trap=true;
                CancelBeats();
                Change(Phase.Stunned,3);
            }
            else Say("Сетка упала мимо");
        }

        void Capture(bool byGlass=false)
        {
            if(Ghost || caught>0 || lost || won) return;
            Grab(byGlass);
            ResetGlass();
            stats.safeSince=-1;
            glassSurvive=0;
            stats.noticed=true;
            if(lives==1) RoundStats.Mark(stats.rooms,soundMap.RoomAt(Feet));
            caught=1.6f;
            lives--;
            if(lives==0) Settle();
            CancelBeats();
            Change(Phase.Search,normal.memory);
            tuning=journal=false;
            danger="";
            CursorMode();
            var origin=hidden?ExitPoint(closet,1):Feet;
            for(int i=0;i<3;i++)
            {
                var t=slots[i];
                if(!t) continue;
                slots[i]=null;
                Vector3 drop=origin+Vector3.up*.55f;
                bool placed=false;
                for(int n=0;n<12;n++)
                {
                    var offset=Quaternion.Euler(0,n*30+i*120,0)*Vector3.forward*.66f;
                    if(Physics.SphereCast(drop,.23f,offset.normalized,out _,offset.magnitude,
                        LayerMask.GetMask("World","Interactable"))) continue;
                    if(!Physics.Raycast(drop+offset,Vector3.down,out var hit,1.1f,LayerMask.GetMask("World"))) continue;
                    drop=hit.point+Vector3.up*.32f;
                    placed=true;
                    break;
                }
                t.transform.position=placed?drop:t.home;
                t.gameObject.SetActive(true);
                t.body.linearVelocity=t.body.angularVelocity=Vector3.zero;
            }
            hidden=false;
            torch.enabled=lit=false;
            player.enabled=false;
            focus=null;
            Checkpoint();
        }

        void ReturnAfterCapture(float dt)
        {
            caught=Mathf.Max(0,caught-dt);
            CaptureFrame();
            if(caught>0) return;
            if(lives<=0) { lost=true; SoundStage.Music("defeat",false); SoundStage.Play("UI.lose"); CursorMode(); Checkpoint(); return; }
            float far=-1;
            var spawn=Center("U1")+Vector3.up*.04f;
            foreach(string id in new[]{"U1","G3","U6"})
            {
                var p=Center(id)+Vector3.up*.04f;
                float d=Vector3.Distance(Hunter,p);
                if(d<=far || !Clear(p)) continue;
                if(glass && Vector3.Distance(glass.transform.position,p)<5) continue;
                if(!Physics.Linecast(Hunter+Vector3.up*1.55f,p+Vector3.up*1.5f,LayerMask.GetMask("World"))) continue;
                far=d;
                spawn=p;
            }
            if(far<0) Patrol();
            player.transform.SetPositionAndRotation(spawn,Quaternion.identity);
            player.enabled=true;
            view.transform.localRotation=Quaternion.identity;
            view.transform.localPosition=Vector3.up*(crouched?1:1.62f);
            pitch=falling=transition=contact=unseen=stepDistance=0;
            seen=false;
            protectedUntil=elapsed+6;
            CursorMode();
            Say("Защита на 6 секунд");
            Checkpoint();
        }
    }
}
