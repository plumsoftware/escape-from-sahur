using System.Collections;
using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        internal Transform SupplyPreview(bool alarm)
        {
            var model=Model(alarm?73:59,yard,cottage+new Vector3(-3.9f,Up+.01f,1.58f));
            if(!alarm)
            {
                model.localRotation=Quaternion.Euler(90,90,0);
                model.localPosition+=Vector3.up*.14f;
            }
            return model;
        }

        internal bool ThrowAlarm(Vector3 feet,Vector3 forward,SwampPatrol hunter)
        {
            var start=feet+Vector3.up*Mathf.Clamp(hand.position.y-feet.y,.42f,1.32f);
            float reach=2.4f;
            if(Physics.SphereCast(start,.16f,forward,out var wall,reach,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))reach=Mathf.Max(0,wall.distance-.05f);
            for(int i=0;i<6;i++)
            {
                var probe=start+forward*(reach*(1-.18f*i));
                if(!Physics.Raycast(probe,Vector3.down,out var floor,5,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) || floor.normal.y<.7f || floor.rigidbody)continue;
                if(!Consume(Alarm))return false;
                var clock=Model(73,yard,yard.InverseTransformPoint(start));
                clock.rotation=Quaternion.LookRotation(forward);
                StartCoroutine(AlarmFlight(clock,start,floor.point+Vector3.up*.005f,hunter));
                return true;
            }
            return false;
        }

        IEnumerator AlarmFlight(Transform clock,Vector3 start,Vector3 end,SwampPatrol hunter)
        {
            float ringAt=Time.time+10;
            float duration=.1f+Mathf.Sqrt(.01f+2*Mathf.Max(0,start.y-end.y)/9.81f);
            for(float t=0;t<duration;t+=Time.deltaTime)
            {
                clock.position=Vector3.Lerp(start,end,t/duration)+Vector3.up*(4.905f*t*(duration-t));
                yield return null;
            }
            clock.position=end;
            // Landing is silent so Sahur reacts only to the delayed ring.
            while(Time.time<ringAt)yield return null;
            SoundStage.RingAlarm(clock.gameObject);
            bool attracted=false;
            while(Time.time<ringAt+5)
            {
                if(!attracted && hunter && hunter.Lure(end,ringAt+5-Time.time))
                {
                    attracted=true;
                    P.Unlock("ach14");
                    P.Save();
                }
                yield return null;
            }
            Destroy(clock.gameObject);
        }
    }

    public sealed partial class SwampWalk
    {
        bool SupplyReady(int id)=>Campaign && phase==Phase.Play && shelter==null && !Trapped && map.Available(id);
        static Rect SupplyBox(int id)=>Control(new Rect(id==Alarm?887:1041,147,144,122));

        bool TapSupply(Vector2 point)
        {
            if(SupplyReady(Alarm) && SupplyBox(Alarm).Contains(point)){UseSupply(Alarm);return true;}
            if(SupplyReady(StunGun) && SupplyBox(StunGun).Contains(point)){UseSupply(StunGun);return true;}
            return false;
        }

        void UseSupply(int id)
        {
            if(!SupplyReady(id))return;
            if(id==Alarm)
            {
                if(!map.ThrowAlarm(Feet,walker.transform.forward,hunter))
                    Say(T("Нет места для будильника","No room for the alarm"));
                return;
            }
            if(!CanStun())
            {
                Say(T("Наведитесь на Сахура с расстояния до 7 м","Aim at Sahur within 7 m"));
                return;
            }
            if(!map.Consume(StunGun))return;
            hunter.Stun();
            SoundStage.Play("World.switch_click",hunter.Actor.position);
            Say(T("Сахур оглушён • 8 с","Sahur stunned • 8 s"));
        }

        void DrawSupplies()
        {
            if(SupplyReady(Alarm))
                FieldKey(SupplyBox(Alarm),0,mobile?T("Бросить","Throw"):T("1 · Бросить","1 · Throw"),false,ActionArt.Clock);
            if(SupplyReady(StunGun))
                FieldKey(SupplyBox(StunGun),0,mobile?T("Шокер","Stun"):T("2 · Шокер","2 · Stun"),CanStun(),ActionArt.Stun);
        }
    }
}
