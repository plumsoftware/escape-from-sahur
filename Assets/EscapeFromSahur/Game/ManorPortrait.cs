using UnityEngine;
using UnityEngine.UI;

namespace EscapeFromSahur
{
    // Load the authored set without starting a run or consuming the player's loadout.
    public sealed class ManorPortrait : MonoBehaviour
    {
        Camera lens;
        Transform actor;
        SahurRig rig;
        Light key;
        Vector3 eye, mark;
        RawImage curtain;
        float clock;
        int sceneMask;
        bool settingsVisible,home;
        internal void SetMenuState(bool visible,bool onHome)
        {
            home=onHome;
            settingsVisible=visible;
            if(lens) lens.cullingMask=visible?0:sceneMask;
        }
        internal void Open(RawImage fallback)
        {
            curtain=fallback;
            lens=GetComponentInChildren<Camera>();
            if(lens) sceneMask=lens.cullingMask;
            if(!lens) return;
            var material=GetComponent<PrototypeScreen>().finish;
            gameObject.AddComponent<SwampMap>().Backdrop();
            actor=new GameObject("Bell").transform;
            actor.SetParent(transform,false);
            rig=actor.gameObject.AddComponent<SahurRig>();
            rig.Bind(material);
            actor.gameObject.AddComponent<SwampVoice>();
            mark=new Vector3(-1.8f,0,0);
            eye=mark+new Vector3(-.45f,1.19f,3.45f);
            lens.fieldOfView=46;
            lens.nearClipPlane=.07f;
            lens.farClipPlane=13;
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.13f,.16f,.21f);
            key=Lamp("Warm key",new Vector3(-1.25f,2.52f,1.95f),new Color(1,.88f,.74f),6);
            Lamp("Cold doorway",new Vector3(1.35f,2.25f,1.1f),new Color(.22f,.58f,1),10);
            Lamp("Face fill",new Vector3(-1.55f,1.72f,.92f),new Color(.72f,.83f,1),1.8f);
        }
        Light Lamp(string id,Vector3 offset,Color tint,float intensity)
        {
            var light=new GameObject(id).AddComponent<Light>();
            light.transform.SetParent(transform,false);
            light.transform.position=mark+offset;
            light.type=LightType.Point;
            light.range=5;
            light.color=tint;
            light.intensity=intensity;
            return light;
        }
        void LateUpdate()
        {
            if(!actor || settingsVisible) return;
            var prefs=PlayerProfile.P;
            clock+=Time.unscaledDeltaTime;
            float t=clock;
            float sway=prefs.motion?Mathf.Sin(t*.39f):0;
            lens.transform.position=eye+new Vector3(.065f*sway,.026f*sway,.055f*sway);
            float yaw=Mathf.Atan(.38f*lens.aspect*Mathf.Tan(lens.fieldOfView*Mathf.Deg2Rad*.5f))*Mathf.Rad2Deg;
            lens.transform.rotation=Quaternion.LookRotation(mark+Vector3.up*1.25f-lens.transform.position)*Quaternion.Euler(0,-yaw,0);
            float phase=t*1.35f;
            float velocity=.62f*1.35f*Mathf.Cos(phase);
            var facing=Quaternion.LookRotation(Vector3.ProjectOnPlane(eye-mark,Vector3.up));
            var position=mark+facing*Vector3.right*(.62f*Mathf.Sin(phase));
            actor.SetPositionAndRotation(position,facing*Quaternion.Euler(0,65*velocity,0));
            if(rig.Pose(Mathf.Abs(velocity),Time.unscaledDeltaTime,-1,portrait:true) && home)
                SoundStage.Play("Player.step_wood");
            key.intensity=6+(prefs.flashes?.35f*Mathf.Sin(t*3)*Mathf.Sin(t*4.3f):0);
            if(curtain.enabled)
            {
                curtain.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,t));
                if(t>=1) curtain.enabled=false;
            }
        }
    }
}

