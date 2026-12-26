using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Reflection;

namespace EscapeFromSahur
{
    // Run via -batchmode -executeMethod EscapeFromSahur.NightSmoke.Run (without -quit).
    public static class NightSmoke
    {
        const string Key="EscapeFromSahur.Smoke";
        const BindingFlags Fields=BindingFlags.Instance|BindingFlags.NonPublic;
        static int step;
        static bool errors,menuMusic,nightMusic;
        static float start;
        static double deadline;
        static HingeJoint[] hinges;
        static Quaternion[] closed;
        static Transform garage;
        static object drawer;
        static Rigidbody scrap;
        static Vector3 scrapStart;
        static float physicsStart;
        static void Check(bool ok,string detail)
        {
            if(!ok) { errors=true; Debug.LogError("NightSmoke failed "+detail); }
        }
        static void Drive(bool open)
        {
            foreach(var h in hinges)
            {
                var spring=h.spring;
                var limits=h.limits;
                spring.targetPosition=!open?0:limits.max>0?Mathf.Min(93,limits.max-1):Mathf.Max(-93,limits.min+1);
                h.spring=spring;
                h.GetComponent<Rigidbody>().WakeUp();
            }
            if(drawer!=null) drawer.GetType().GetField("open").SetValue(drawer,open);
            physicsStart=Time.time;
        }
        static void PhysicsStep(SwampWalk walk)
        {
            if(step==8)
            {
                var map=walk.GetComponent<SwampMap>();
                garage=map.transform.Find("Болото/Гараж");
                hinges=map.GetComponentsInChildren<HingeJoint>();
                int locked=0;
                foreach(var h in garage.GetComponentsInChildren<HingeJoint>())
                    if(h.transform.parent==garage && h.GetComponent<Rigidbody>().constraints==RigidbodyConstraints.FreezeAll)locked++;
                Check(locked==2,"normal mode should lock two leaves of one bay, got "+locked);
                var passage=garage.TransformPoint(.37f,.4f,-4.8f);
                Check(!Physics.CapsuleCast(passage,passage+Vector3.up*1.16f,.29f,garage.forward,1.7f),"garage partition passage");
                Check(map.GetComponentsInChildren<SwampBalloon>().Length==2,"balloons");
                Check(map.GetComponentsInChildren<SwampPicture>().Length==3,"pictures");
                // Isolate hinge travel from campaign locks after checking their initial state.
                foreach(var h in hinges)h.GetComponent<Rigidbody>().constraints=RigidbodyConstraints.None;
                closed=System.Array.ConvertAll(hinges,h=>h.transform.localRotation*Quaternion.AngleAxis(-h.angle,h.axis));
                Check(garage.GetComponentsInChildren<HingeJoint>().Length==11,"garage hinge count");
                var table=garage.Find("Гаражный стол");
                var box=table.Find("Ящик").GetComponent<BoxCollider>();
                var center=box.transform.TransformPoint(box.center);
                Check(Physics.Raycast(center-table.forward*.55f,table.forward,out var hit,.6f) &&
                    hit.collider==box,"drawer ray");
                drawer=typeof(SwampMap).GetMethod("FindDrawer",Fields).Invoke(map,new object[]{box,center});
                Check(drawer!=null,"drawer binding");
                scrap=garage.Find("Металлолом").GetComponent<Rigidbody>();
                scrapStart=scrap.position;
                scrap.AddForce(Vector3.right*1.7f,ForceMode.VelocityChange);
                Drive(true);
                step++;
                return;
            }
            if(Time.time-physicsStart<2.8f) return;
            bool open=step==9;
            foreach(var h in hinges)
            {
                var expected=closed[System.Array.IndexOf(hinges,h)]*Quaternion.AngleAxis(h.spring.targetPosition,Vector3.up);
                float difference=Quaternion.Angle(expected,h.transform.localRotation);
                if(h.name=="Дверь 1" || h.name=="Дверь 3") Debug.Log($"NightSmoke {h.name} at {h.transform.position} angle={h.angle} error={difference} velocity={h.velocity}");
                Check(difference<(open?6:3),$"{h.name} at {h.transform.position} error={difference} target={h.spring.targetPosition}");
            }
            float dz=garage.Find("Гаражный стол/Ящик").localPosition.z;
            Check(Mathf.Abs(dz+(open?.23f:0))<.01f,"drawer travel "+dz);
            if(open)
            {
                Check((scrap.position-scrapStart).magnitude>.04f && scrap.position.y>-.1f,"scrap movement");
                foreach(float z in new[]{-5.93f,-1.975f,1.975f,5.93f})
                {
                    float lane=z==1.975f?.565f:z+1.395f;
                    var origin=garage.TransformPoint(5.5f,.4f,lane);
                    Check(!Physics.CapsuleCast(origin,origin+Vector3.up*1.16f,.29f,-garage.right,out var obstruction,6.6f),
                        $"bay {z} blocked by {obstruction.collider} at {obstruction.point}");
                }
                var nav=new UnityEngine.AI.NavMeshPath();
                var startPoint=garage.TransformPoint(6,0,-1.975f);
                var endPoint=garage.TransformPoint(.9f,0,-1.975f);
                Check(UnityEngine.AI.NavMesh.CalculatePath(startPoint,endPoint,UnityEngine.AI.NavMesh.AllAreas,nav)
                    && nav.status==UnityEngine.AI.NavMeshPathStatus.PathComplete,"garage navigation");
                Debug.Log($"NightSmoke opened {hinges.Length} hinges, tested four paths");
                step++;
                Drive(false);
                return;
            }
            Debug.Log($"NightSmoke closed {hinges.Length} hinges, music menu={menuMusic} night={nightMusic} errors={errors}");
            Finish(menuMusic && nightMusic && !errors);
        }
        public static void Run()
        {
            EditorApplication.delayCall+=()=>EditorApplication.delayCall+=StartRun;
        }
        static void StartRun()
        {
            EditorSceneManager.OpenScene("Assets/EscapeFromSahur/Generated/Scenes/Frontend.unity");
            SessionState.SetBool(Key,true);
            Register();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Register()
        {
            if(!Application.isBatchMode || !SessionState.GetBool(Key,false)) return;
            if(deadline>0) return;
            deadline=EditorApplication.timeSinceStartup+120;
            Application.logMessageReceived+=(message,stack,type)=>{
                if(!Application.isPlaying) return;
                if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert) errors=true;
            };
            EditorApplication.update+=Tick;
        }

        static void Finish(bool ok)
        {
            SessionState.SetBool(Key,false);
            EditorApplication.update-=Tick;
            Debug.Log("NightSmoke result "+ok);
            EditorApplication.Exit(ok?0:1);
        }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup>deadline) { Finish(false); return; }
            if(!Application.isPlaying || Time.frameCount<8) return;
            var screen=Object.FindAnyObjectByType<PrototypeScreen>();
            if(!screen) return;
            if(!menuMusic || screen.showMap && !nightMusic)
            {
                foreach(var source in screen.GetComponentsInChildren<AudioSource>())
                {
                    if(!source.clip || !source.isPlaying) continue;
                    if(source.clip.name=="MarshMenu") menuMusic=true;
                    if(source.clip.name=="NightDulcimer") nightMusic=true;
                }
            }
            if(step==0)
            {
                foreach(string id in new[]{"Faces","Marsh1","Marsh2","Marsh3","Marsh4","Marsh5"})
                    Check(Resources.Load<Texture2D>("MenuArt/"+id),"image "+id);
                foreach(string id in new[]{"Manrope","Oswald"}) Check(Resources.Load<Font>("MenuArt/"+id),"font "+id);
                foreach(string id in new[]{"MarshMenu","NightDulcimer","NightPiano","NightReeds","NightCapture","BatImpact","WoodDoorOpen","WoodDoorClose"})
                    Check(Resources.Load<AudioClip>(id),"audio "+id);
                var page=typeof(PrototypeScreen).GetField("page",Fields);
                page.SetValue(screen,System.Enum.Parse(page.FieldType,"Setup"));
                step++;
            }
            if(step<=6)
            {
                if(Time.realtimeSinceStartup-start<.45f) return;
                string mode=new[]{"ghost","easy","hard","nightmare","free","normal"}[step-1];
                typeof(PrototypeScreen).GetField("modeId",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,mode);
                try { typeof(PrototypeScreen).GetMethod("Render",Fields).Invoke(screen,null); }
                catch(System.Exception e) { Debug.LogException(e); errors=true; }
                Debug.Log("NightSmoke portrait "+mode);
                start=Time.realtimeSinceStartup;
                step++;
                return;
            }
            if(step==7)
            {
                if(Time.realtimeSinceStartup-start<.5f) return;
                step++;
                SceneManager.LoadScene("Manor");
                return;
            }
            var walk=Object.FindAnyObjectByType<SwampWalk>();
            if(!walk) return;
            var phase=typeof(SwampWalk).GetField("phase",Fields).GetValue(walk).ToString();
            if(phase!="Hide") return;
            if(step==8) Check(Object.FindAnyObjectByType<SwampFlies>(),"flies missing");
            try { PhysicsStep(walk); }
            catch(System.Exception e) { Debug.LogException(e); Finish(false); }
        }
    }
}
