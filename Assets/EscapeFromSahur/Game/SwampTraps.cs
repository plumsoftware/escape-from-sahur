using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        internal sealed class TrapKit
        {
            readonly SahurRig rig;
            readonly Transform arms;
            readonly Transform[] hands=new Transform[2];
            readonly Finale.BentArm[] sleeves=new Finale.BentArm[2];
            readonly Transform[] traps=new Transform[5],beams=new Transform[5];
            int slot=-1;
            float time,nextAttempt;
            Vector3 floor;
            Quaternion facing,initial;
            internal bool Placing=>slot>=0;

            internal TrapKit(SwampMap map,SahurRig actor)
            {
                rig=actor;
                var glow=map.Finish(new Color(1,.08f,.015f),2);
                var beamMaterial=map.Surface("69_1");
                for(int i=0;i<traps.Length;i++)
                {
                    var root=traps[i]=map.Node("Капкан",map.yard);
                    foreach(var part in map.Read(69))
                    {
                        bool laser=part.mat==beamMaterial;
                        var piece=map.Node(laser?"Лазер":"Корпус",root);
                        if(laser)beams[i]=piece;
                        map.Visual(piece,part.mesh,laser?glow:part.mat);
                    }
                    root.gameObject.SetActive(false);
                }
                arms=map.Node("Взведение капкана",map.yard);
                var fist=rig.GripMesh();
                map.owned.Add(fist);
                for(int i=0;i<2;i++)
                {
                    var arm=sleeves[i]=new Finale.BentArm();
                    map.owned.Add(arm.mesh);
                    map.Visual(map.Node("Рука",arms),arm.mesh,rig.Wood);
                    hands[i]=map.Node("Кисть",arms);
                    hands[i].localScale=new Vector3(i==0?-1:1,1,1);
                    map.Visual(hands[i],fist,rig.Wood);
                }
                arms.gameObject.SetActive(false);
            }

            internal bool TryBegin(int rank,Vector3 player)
            {
                if(Time.time<nextAttempt)return false;
                nextAttempt=Time.time+5;
                float chance=rank switch {0=>.15f,1=>.25f,2=>.4f,_=>.55f};
                if(Random.value>=chance)return false;
                initial=rig.transform.rotation;
                float yaw=Random.Range(-50f,50f);
                for(int i=0;i<3;i++)
                {
                    facing=initial*Quaternion.Euler(0,yaw+120*i,0);
                    if(TrySpot(player))return true;
                }
                return false;
            }

            bool TrySpot(Vector3 player)
            {
                var actor=rig.transform;
                var target=actor.position+facing*Vector3.forward*.59f;
                if((target-player).sqrMagnitude<4 ||
                   Physics.Linecast(actor.position+Vector3.up*.35f,target+Vector3.up*.35f,
                       Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                   !NavMesh.SamplePosition(target,out var nav,.16f,NavMesh.AllAreas) ||
                   !Physics.Raycast(nav.position+Vector3.up*.27f,Vector3.down,out var hit,.5f,
                       Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ||
                   hit.normal.y<.97f || hit.rigidbody ||
                   Physics.CheckBox(hit.point+Vector3.up*.19f,new Vector3(.3f,.16f,.3f),facing,
                       Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return false;
                floor=hit.point+Vector3.up*.051f;
                int free=-1;
                for(int i=0;i<traps.Length;i++)
                    if(!traps[i].gameObject.activeSelf)free=i;
                    else if((floor-traps[i].position).sqrMagnitude<4)return false;
                if(free<0)return false;
                slot=free;
                time=0;
                arms.gameObject.SetActive(true);
                beams[slot].gameObject.SetActive(false);
                traps[slot].gameObject.SetActive(true);
                rig.HoldShotgun(true);
                Animate(0);
                return true;
            }

            internal bool Animate(float dt)
            {
                time+=dt;
                float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,time));
                float bend=Ease(0,.84f)-Ease(2.6f,3.35f);
                float reach=Ease(1.25f,1.98f)-Ease(2.55f,3.24f);
                rig.Kneel(bend,reach);
                var actor=rig.transform;
                actor.parent.rotation=Quaternion.Slerp(initial,facing,Ease(0,.62f));
                var trap=traps[slot];
                var back=actor.position+actor.rotation*new Vector3(0,1.06f-.27f*bend,-.32f);
                var around=actor.position+actor.rotation*new Vector3(-.59f,.78f,.02f);
                var front=actor.position+actor.rotation*new Vector3(0,.66f,.49f);
                var carry=Vector3.Lerp(Vector3.Lerp(back,around,Ease(.62f,1)),front,Ease(1,1.46f));
                trap.position=Vector3.Lerp(carry,floor,Ease(1.46f,1.98f));
                trap.rotation=actor.rotation*Quaternion.Euler(82*(1-Ease(.9f,1.65f)),0,0);
                trap.localScale=Vector3.one*Mathf.Lerp(.48f,1,Ease(.82f,1.8f));
                float pull=Ease(2,2.4f);
                for(int i=0;i<2;i++)
                {
                    int side=i==0?-1:1;
                    var shoulder=rig.TrapShoulder(side);
                    var rest=shoulder+actor.rotation*new Vector3(side*.1f,-.5f,.07f);
                    var grip=trap.TransformPoint(side*Mathf.Lerp(.1f,.225f,pull),.068f,0);
                    float hold=Ease(i==0?.12f:1f,i==0?.62f:1.46f)-Ease(2.48f,3.28f);
                    var hand=Vector3.Lerp(rest,grip,hold);
                    var delta=hand-shoulder;
                    var pole=Vector3.ProjectOnPlane(actor.rotation*new Vector3(side,-.45f,-.6f),delta).normalized;
                    var elbow=shoulder+delta*.5f+pole*Mathf.Sqrt(Mathf.Max(.004f,.32f*.32f-delta.sqrMagnitude*.25f));
                    hands[i].SetPositionAndRotation(hand,Quaternion.LookRotation(Vector3.Cross(hand-elbow,actor.right),elbow-hand));
                    sleeves[i].Bend(arms.InverseTransformPoint(shoulder),arms.InverseTransformPoint(elbow),
                        arms.InverseTransformPoint(hands[i].TransformPoint(.016f,.083f,-.015f)));
                }
                if(time>=2.4f && !beams[slot].gameObject.activeSelf)
                {
                    beams[slot].gameObject.SetActive(true);
                    SoundStage.Play("World.switch_click",floor);
                }
                if(time<3.35f)return false;
                FinishPlacement();
                return true;
            }

            internal void FinishPlacement()
            {
                if(!Placing)return;
                if(time<2.4f)traps[slot].gameObject.SetActive(false);
                arms.gameObject.SetActive(false);
                slot=-1;
                rig.HoldShotgun(false);
                rig.Pose(0,0,-1);
            }

            internal Transform Trigger(Vector3 feet)
            {
                for(int i=0;i<traps.Length;i++)
                {
                    if(i==slot || !traps[i].gameObject.activeSelf)continue;
                    var d=feet-traps[i].position;
                    if(Mathf.Abs(d.y)<.2f && d.x*d.x+d.z*d.z<.13f)return traps[i];
                }
                return null;
            }
        }
    }

    public sealed partial class SwampWalk
    {
        Transform caughtTrap;
        internal bool Trapped=>caughtTrap;
        float releaseProgress;
        bool LookingDown=>pitch>=58;
        void Struggle(Keyboard keyboard,Mouse mouse)
        {
            int taps=0;
            float vertical=0;
            if(mobile)
            {
                foreach(var touch in Touchscreen.current.touches)
                {
                    if(touch.press.wasPressedThisFrame)
                    {
                        if(Control(Keys[0].box).Contains(Point(touch.position.ReadValue())))
                        {
                            SetPage(Page.Pause);
                            return;
                        }
                        taps++;
                    }
                    else if(touch.press.isPressed)vertical+=touch.delta.ReadValue().y*.16f/Scale;
                }
            }
            else if(mouse!=null)
            {
                vertical=mouse.delta.ReadValue().y*.105f;
                if(mouse.leftButton.wasPressedThisFrame)taps++;
            }
            if(keyboard?.eKey.wasPressedThisFrame==true)taps++;
            pitch=Mathf.Clamp(pitch+vertical*P.sensitivity*.2f*(P.invert?1:-1),-80,80);
            view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            releaseProgress=Mathf.Max(0,releaseProgress-Time.deltaTime*.16f);
            if(!LookingDown || taps==0)return;
            releaseProgress+=.135f*taps;
            if(releaseProgress<1)return;
            SoundStage.Play("World.switch_click",Feet);
            caughtTrap.gameObject.SetActive(false);
            caughtTrap=null;
        }

        void DrawTrap()
        {
            ActionKey(Control(Keys[0].box),GlyphIds[0],"",false);
            var panel=new Rect(368,480,544,126);
            Fill(panel,new Color(.055f,.025f,.019f,.9f));
            Letter(new Rect(380,487,520,46),LookingDown?
                (mobile?T("Быстро нажимайте на экран","Tap rapidly"):T("Быстро нажимайте ЛКМ или E","Click or press E rapidly")):
                T("Капкан! Посмотрите вниз ↓","Trapped! Look down ↓"),30,MenuVisuals.Paper);
            Fill(new Rect(399,548,482,24),new Color(.25f,.12f,.09f));
            Fill(new Rect(402,551,476*releaseProgress,18),LookingDown?MenuVisuals.Gold:MenuVisuals.Crimson);
        }
    }

    public sealed partial class SwampPatrol
    {
        SwampMap.TrapKit trapKit;
        bool trapAlarm;
        void CancelPlacement()
        {
            if(trapKit==null || !trapKit.Placing)return;
            trapKit.FinishPlacement();
            agent.updateRotation=true;
        }
        internal Transform CheckTrap(Vector3 feet)
        {
            var caught=trapKit?.Trigger(feet);
            if(!caught)return null;
            CancelPlacement();
            chasing=false;
            investigating=false;
            inspectingCover=0;
            noiseSource=feet;
            noiseSample=0;
            pause=0;
            trapAlarm=pendingNoise=loudNoise=true;
            SoundStage.Play("World.item_drop",feet);
            SoundStage.Play("World.switch_click",feet);
            return caught;
        }
    }
}
