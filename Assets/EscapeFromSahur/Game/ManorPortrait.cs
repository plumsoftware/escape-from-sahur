using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EscapeFromSahur
{
    // Load the authored set without starting a run or consuming the player's loadout.
    public sealed class ManorPortrait : MonoBehaviour
    {
        internal static bool Loading { get; private set; }
        Camera lens;
        Transform actor, torso, left, right, bell;
        Light key;
        Vector3 eye, mark;
        RawImage curtain;
        float clock;
        internal void Open(RawImage fallback)
        {
            curtain=fallback;
            lens=GetComponentInChildren<Camera>();
            if(!lens || !Application.CanStreamedLevelBeLoaded("Manor")) return;
            Loading=true;
            SceneManager.sceneLoaded+=Attach;
            if(SceneManager.LoadSceneAsync("Manor",LoadSceneMode.Additive)==null) Release();
        }
        void Release()
        {
            Loading=false;
            SceneManager.sceneLoaded-=Attach;
        }
        void OnDestroy()=>Release();
        void Attach(Scene scene,LoadSceneMode mode)
        {
            if(mode!=LoadSceneMode.Additive || scene.name!="Manor") return;
            Release();
            foreach(var root in scene.GetRootGameObjects())
            {
                if(!root.TryGetComponent<PrototypeScreen>(out var preview)) continue;
                preview.enabled=false;
                root.GetComponentInChildren<Camera>().gameObject.SetActive(false);
                var model=root.transform.Find("Bell");
                Transform room=null;
                foreach(Transform child in root.transform)
                    if(child.name.StartsWith("G4 ")) room=child;
                if(!room || !model) return;
                foreach(var lamp in root.GetComponentsInChildren<Light>()) lamp.enabled=false;
                foreach(var fixture in root.GetComponentsInChildren<Target>()) fixture.enabled=false;
                actor=model;
                torso=actor.Find("Harness");
                left=actor.Find("Arm-1");
                right=actor.Find("Arm1");
                bell=actor.Find("Chest");
                left.SetParent(torso,true);
                right.SetParent(torso,true);
                bell.SetParent(torso,true);
                mark=room.position+new Vector3(.65f,0,.2f);
                eye=mark+new Vector3(-3.45f,1.19f,-.45f);
                lens.fieldOfView=46;
                lens.nearClipPlane=.07f;
                lens.farClipPlane=13;
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(.13f,.16f,.21f);
                key=Lamp("Amber sconce",new Vector3(-1.35f,2.38f,-1.25f),new Color(1,.51f,.21f),6);
                Lamp("Cold doorway",new Vector3(1.35f,2.25f,1.1f),new Color(.22f,.58f,1),10);
                Lamp("Threshold",new Vector3(-.6f,.28f,1.55f),new Color(.32f,.48f,.65f),1.6f);
                return;
            }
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
            if(!actor) return;
            var prefs=PlayerProfile.P;
            clock+=Time.unscaledDeltaTime;
            float t=clock;
            float breath=Mathf.Sin(t*1.67f);
            float listen=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.37f,.94f,Mathf.Cos(t*.65f)));
            float sway=prefs.motion?Mathf.Sin(t*.39f):0;
            lens.transform.position=eye+new Vector3(.065f*sway,.026f*sway,.055f*sway);
            float yaw=Mathf.Atan(.38f*lens.aspect*Mathf.Tan(lens.fieldOfView*Mathf.Deg2Rad*.5f))*Mathf.Rad2Deg;
            lens.transform.rotation=Quaternion.LookRotation(mark+Vector3.up*1.25f-lens.transform.position)*Quaternion.Euler(0,-yaw,0);
            actor.SetPositionAndRotation(mark,Quaternion.LookRotation(Vector3.ProjectOnPlane(eye-mark,Vector3.up)));
            torso.localPosition=new Vector3(.025f*Mathf.Sin(t*.86f),.014f*breath,0);
            torso.localRotation=Quaternion.Euler(2+breath*1.6f,27*(1-listen)+3*Mathf.Sin(t),-1.6f*listen);
            left.localRotation=Quaternion.Euler(-9+4*breath,0,-8);
            right.localRotation=Quaternion.Euler(-12-56*listen-3*breath,0,9+8*listen);
            bell.localRotation=Quaternion.Euler(6*Mathf.Sin(t*1.67f-.6f),0,4*Mathf.Sin(t*.86f));
            key.intensity=6+(prefs.flashes?.35f*Mathf.Sin(t*3)*Mathf.Sin(t*4.3f):0);
            if(curtain.enabled)
            {
                curtain.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,t));
                if(t>=1) curtain.enabled=false;
            }
        }
    }
}
