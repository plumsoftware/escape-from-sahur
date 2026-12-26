using UnityEngine;
using UnityEngine.AI;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        sealed class Performance
        {
            readonly Transform left,right,legL,legR,body;
            readonly bool glass;
            float stride,weight;
            int foot;
            public Performance(Transform model,bool isGlass)
            {
                glass=isGlass;
                left=model.Find("Arm-1"); right=model.Find("Arm1");
                legL=model.Find("Leg-1"); legR=model.Find("Leg1");
                body=model.Find(glass?"Mantle":"Harness");
            }
            public bool Pose(float speed,float dt,float attack,float strike,bool rush,bool stunned)
            {
                weight=Mathf.MoveTowards(weight,Mathf.Clamp01(speed),dt/.12f);
                float rate=glass?1.05f:1.35f;
                stride+=dt*Mathf.Min(2.6f,speed/rate)*Mathf.PI*2/(glass?1.5f:1.1f);
                float swing=Mathf.Sin(stride)*weight*(glass?13:24);
                legL.localRotation=Quaternion.Euler(swing,0,0);
                legR.localRotation=Quaternion.Euler(-swing,0,0);
                body.localRotation=Quaternion.Euler(stunned?18:rush?8:weight*3,swing*.16f,Mathf.Sin(stride*2)*weight*2);
                float raise=attack>=0?Mathf.Lerp(-137,-60,Mathf.SmoothStep(0,1,attack)):
                    strike>=0?-77*(.5f+.5f*Mathf.Cos(strike*Mathf.PI*2)):swing*.75f;
                float alpha=1-Mathf.Exp(-dt/(attack>=0?.05f:.12f));
                right.localRotation=Quaternion.Slerp(right.localRotation,Quaternion.Euler(raise,0,rush?0:8),alpha);
                left.localRotation=Quaternion.Slerp(left.localRotation,Quaternion.Euler(rush?-58:-Mathf.Sin(stride-.36f)*weight*21,0,rush?0:-9),alpha);
                int now=Mathf.FloorToInt(stride/Mathf.PI+.5f);
                bool hit=now!=foot && weight>.15f;
                foot=now;
                return hit;
            }
        }

        Performance glassPose;
        SahurRig bellPose;
        const float SwingTime=.62f;
        float recovery;
        float musicUntil,ambientAt=45,captionUntil;
        int incidents;
        string subtitle="";
        readonly string[] incidentRooms={"U5","U3","G2","G3","B1"};
        readonly string[] incidentSounds={"portrait_fall","loose_shutter","phone_ring","radio_whisper","pipe_tick"};
        Vector3 grabTarget,grabOrigin;
        Quaternion grabRotation;

        void Caption(string label,Vector3 position)
        {
            if(!P.subtitles || Vector3.Distance(position,Feet)>19) return;
            Vector3 local=player.transform.InverseTransformDirection(position-Feet);
            string dir=Mathf.Abs(local.x)>Mathf.Abs(local.z)?
                (local.x>0?T("справа →","right →"):T("← слева","← left")):
                local.z>0?T("впереди ↑","ahead ↑"):T("позади ↓","behind ↓");
            if(local.y>2.5f) dir+=T(" • выше"," • upstairs");
            if(local.y< -2.5f) dir+=T(" • ниже"," • downstairs");
            subtitle=label+"   "+dir;
            captionUntil=elapsed+1.25f;
        }

        void Perform()
        {
            if(!bell || caught>0) return;
            float dt=Time.deltaTime;
            float swing=phase==Phase.Strike ? Mathf.Clamp01(1-(deadline-elapsed)/SwingTime) :
                phase==Phase.Inspect && hidden && inspection==closet && deadline>0 && deadline-elapsed<SwingTime ?
                    Mathf.Clamp01(1-(deadline-elapsed)/SwingTime) : -1;
            if(recovery>0) recovery=Mathf.Max(0,recovery-dt);
            if(bellPose.Pose(bell.velocity.magnitude,dt,swing,phase==Phase.Stunned,recovery:recovery/.34f))
            {
                SoundStage.Play(phase==Phase.Chase?"Threat.bell_sprint":"Threat.bell_step",Hunter+Vector3.up);
                Caption(T("Шаги Звонаря","Bell footsteps"),Hunter);
            }
            if(glass && glassPose.Pose(glass.velocity.magnitude,dt,hitAt>0?1-(hitAt-elapsed)/.55f:-1,-1,GlassBusy,false))
            {
                SoundStage.Play("Threat.glass_step",glassModel.position+Vector3.up);
                Caption(T("Скрежет стекла","Glass scraping"),glassModel.position);
            }
        }

        void Atmosphere(float dt)
        {
            for(int i=0;i<markers.Length;i++)
            {
                var marker=markers[i];
                if(!marker || !marker.indicator) continue;
                bool active=i switch {0=>power,1=>coil,4=>handle,5=>bolts==2,_=>false};
                if(marker.indicator.activeSelf!=active) marker.indicator.SetActive(active);
            }
            bool chase=phase==Phase.Chase || phase==Phase.Strike || GlassBusy;
            if(chase) musicUntil=elapsed+4;
            bool danger=elapsed<musicUntil;
            bool near=bell && hunting && soundMap.Distance(Hunter,Feet,8)<8;
            SoundStage.Music(danger?"chase":near?"near":"explore",danger);
            if(elapsed<ambientAt || danger || warning>=0 || incidents>=2+(seed&1)) return;
            for(int i=0;i<incidentRooms.Length;i++)
            {
                if(incidentRooms[i]==null) continue;
                var point=Center(incidentRooms[i]);
                if(Vector3.Distance(Feet,point)>6 || Mathf.Abs(point.y-Feet.y)>2) continue;
                SoundStage.Play("Amb."+incidentSounds[i],point+Vector3.up);
                Caption(T("Звук в пансионате","Noise in the manor"),point);
                incidentRooms[i]=null;
                incidents++;
                ambientAt=elapsed+60;
                break;
            }
        }

        void Grab(bool byGlass)
        {
            if(!byGlass)
            {
                bellPose.Pose(0,0,1);
                recovery=.34f;
            }
            var owner=byGlass?glassModel:bell.transform;
            grabTarget=owner.Find("Eyes").position;
            grabOrigin=view.transform.position;
            grabRotation=view.transform.rotation;
            SoundStage.Play(byGlass?"Threat.capture_glass":"Threat.capture_bell",owner.position+Vector3.up);
            if(!byGlass)
            {
                var hit=Resources.Load<AudioClip>("NightCapture");
                if(hit) AudioSource.PlayClipAtPoint(hit,view.transform.position,PlayerProfile.P.threat*.055f);
            }
        }

        void CaptureFrame()
        {
            if(recovery>0)
            {
                recovery=Mathf.Max(0,recovery-Time.deltaTime);
                bellPose.Pose(0,Time.deltaTime,-1,recovery:recovery/.34f);
            }
            if(!P.motion || !P.flashes) return;
            float alpha=Mathf.SmoothStep(0,1,(1.6f-caught)/.34f);
            var toward=grabTarget-grabOrigin;
            if(toward.sqrMagnitude<.01f) return;
            var destination=grabTarget-toward.normalized*.65f;
            if(!Physics.Linecast(grabOrigin,destination,LayerMask.GetMask("World")))
                view.transform.position=Vector3.Lerp(grabOrigin,destination,alpha);
            view.transform.rotation=Quaternion.Slerp(grabRotation,Quaternion.LookRotation(toward),alpha);
            float impact=Mathf.Clamp01((1.6f-caught)/.33f);
            float kick=Mathf.Sin(Mathf.PI*impact);
            view.transform.rotation*=Quaternion.Euler(-9*kick,0,7*kick);
        }
    }
}

