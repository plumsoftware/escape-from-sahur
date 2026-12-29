using UnityEngine;
using static EscapeFromSahur.PlayerProfile;

namespace EscapeFromSahur
{
    public sealed partial class SwampMap
    {
        Collider safe,chest;
        Transform safeDoor,lid;
        GameObject chestLock;
        bool padlocked,battery;
        string combination;
        static int previousWall=-1;
        bool looted,openingChest;
        GameObject cell;
        internal bool ChestOpen {get;private set;}
        internal float Charge=1;
        internal float HouseLight=>PrototypeScreen.modeId switch
        {
            "easy" or "normal"=>1.5125f,"hard"=>.85f,"nightmare"=>.65f,_=>1
        };
        readonly System.Collections.Generic.List<Renderer> glints=new();
        readonly System.Collections.Generic.Dictionary<(Material,bool),Material> highlightedMaterials=new();
        readonly System.Collections.Generic.List<Transform> sparklingItems=new();
        Mesh sparkleMesh;
        Material sparkleMaterial;
        const float GlintBoost=1.75f;
        void Highlight(Transform root,bool pickup=false)
        {
            if(pickup)sparklingItems.Add(root);
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(!pickup && cell && renderer.transform.IsChildOf(cell.transform))continue;
                var source=renderer.sharedMaterial;
                if(!highlightedMaterials.TryGetValue((source,pickup),out var m))
                {
                    m=new Material(source);
                    owned.Add(m);
                    m.EnableKeyword("_EMISSION");
                    var glow=pickup?new Color(.22f,.17f,.095f):new Color(.095f,.074f,.046f);
                    m.SetColor(EmissionColor,m.GetColor(EmissionColor)+glow*GlintBoost);
                    highlightedMaterials.Add((source,pickup),m);
                }
                renderer.sharedMaterial=m;
                glints.Add(renderer);
            }
        }
        MaterialPropertyBlock flash;
        static readonly int EmissionColor=Shader.PropertyToID("_EmissionColor");
        bool fading;
        internal void DrawSparkles(Camera camera,float pulse)
        {
            if(!sparkleMesh)
            {
                sparkleMesh=new Mesh{name="Блик предмета",
                    vertices=new[]{Vector3.up,new Vector3(.16f,.16f),Vector3.right*.72f,
                        new Vector3(.16f,-.16f),Vector3.down,new Vector3(-.16f,-.16f),
                        Vector3.left*.72f,new Vector3(-.16f,.16f),Vector3.zero},
                    triangles=new[]{8,0,1,8,1,2,8,2,3,8,3,4,8,4,5,8,5,6,8,6,7,8,7,0}};
                sparkleMesh.RecalculateNormals();
                owned.Add(sparkleMesh);
                sparkleMaterial=Finish(new Color(1,.9f,.62f),3f*GlintBoost);
            }
            var eye=camera.transform;
            var origin=eye.position;
            var offset=Vector3.up*.055f+eye.right*.025f;
            var rotation=eye.rotation;
            foreach(var item in sparklingItems)
            {
                if(!item || !item.gameObject.activeInHierarchy || hand && item.IsChildOf(hand))continue;
                if(cell && item==cell.transform && !ChestOpen)continue;
                var at=item.position+offset;
                float squared=(at-origin).sqrMagnitude;
                if(squared>81)continue;
                float distance=Mathf.Sqrt(squared);
                float radius=Mathf.Clamp(distance*.012f,.026f,.065f)*pulse*3.75f;
                var pose=Matrix4x4.TRS(at,rotation,Vector3.one*radius);
                Graphics.DrawMesh(sparkleMesh,pose,sparkleMaterial,item.gameObject.layer,camera,0,null,
                    UnityEngine.Rendering.ShadowCastingMode.Off,false);
            }
        }
        internal void Glint(Camera camera)
        {
            flash??=new MaterialPropertyBlock();
            float t=Mathf.Repeat(Time.time,5);
            if(t>1.05f && !fading)return;
            fading=t<=1.05f;
            float amount=fading?1.6f*Mathf.Pow(Mathf.Sin(t*Mathf.PI/1.05f),2):0;
            if(amount>.01f)DrawSparkles(camera,amount/1.6f);
            foreach(var r in glints)
            {
                if(!r)continue;
                if(!fading || hand && r.transform.IsChildOf(hand)){r.SetPropertyBlock(null);continue;}
                if(!r.isVisible)continue;
                flash.SetColor(EmissionColor,r.sharedMaterial.GetColor(EmissionColor)+MenuVisuals.Paper*(amount*GlintBoost));
                r.SetPropertyBlock(flash);
            }
        }
        internal bool ExtraLight=>looted && battery;
        bool Exploring=>PrototypeScreen.modeId is "free" or "ghost";

        void BuildSecrets()
        {
            var rng=new System.Random(Exploring?Random.Range(1,10000000):run.seed ^ 71235);
            var spot=rng.Next(2)==0?corn.localPosition+FieldCenter:new Vector3(-8.2f,0,12.7f);
            var trunk=Node("Сундук",yard,spot+Vector3.up*.255f,22);
            // Same cut height as splitChest in PackEscape.cjs, at the rear hinge.
            lid=Node("Крышка",trunk,new Vector3(0,.145f,.274f));
            foreach(var part in Read(57))
            {
                bool moving=part.leaf==1;
                var piece=Node("Сундук",moving?lid:trunk,moving?-lid.localPosition:Vector3.zero);
                Visual(piece,part.mesh,part.mat);
            }
            var lining=Finish(new Color(.36f,.21f,.115f));
            Block(lid,new Vector3(0,.006f,-.268f),new Vector3(1.018f,.012f,.534f),lining);
            Block(trunk,new Vector3(0,.005f,.006f),new Vector3(.996f,.024f,.522f),lining);
            foreach(float sign in new[]{-1f,1f})
            {
                Block(trunk,new Vector3(sign*.484f,.081f,.006f),new Vector3(.04f,.128f,.524f),lining);
                Block(trunk,new Vector3(0,.081f,.006f+sign*.246f),new Vector3(.928f,.128f,.032f),lining);
            }
            Box(trunk,Vector3.zero,new Vector3(1.12f,.51f,.56f));
            chest=trunk.GetComponent<Collider>();
            padlocked=!Exploring && rng.Next(3)==0;
            battery=padlocked || rng.Next(4)!=0;
            looted=!Exploring && run.looted;
            ChestOpen=looted;
            openingChest=false;
            cell=null;

            if(battery)lootSites.Add(trunk.position);
            if(battery && !looted)
            {
                var pack=Model(68,trunk,new Vector3(0,.055f,0));
                pack.localRotation=Quaternion.Euler(90,-12,0);
                pack.localScale=Vector3.one*1.5f;
                cell=pack.gameObject;
            }
            if(padlocked && !looted)
            {
                var tag=Tinted(66,trunk,new Vector3(0,.026f,-.312f),new Color(.84f,.59f,.24f),.68f);
                tag.localRotation=Quaternion.identity;
                chestLock=tag.gameObject;
            }
            Highlight(trunk);
            if(cell)Highlight(cell.transform,true);
            if(looted)lid.localRotation=Quaternion.Euler(ChestAngle,0,0);
            if(Exploring || run.mode=="easy" || rng.Next(4)==0)return;

            // Roll once per run without changing the combination or wall sequence.
            bool inGazebo=new System.Random(run.seed ^ 53917).Next(2)==0;
            var vault=inGazebo
                ?Node("Сейф",gazebo,new Vector3(1.73f,.555f,2.06f))
                :Node("Сейф",yard,cottage+new Vector3(4.23f,Down+.555f,4.31f),-22);
            safeDoor=Node("Замок",vault,new Vector3(.28f,0,-.45f));
            var parts=Read(58);
            for(int i=0;i<parts.Count;i++)
            {
                var piece=Node("Сталь",i>=3?safeDoor:vault,i>=3?-safeDoor.localPosition:Vector3.zero);
                Visual(piece,parts[i].mesh,parts[i].mat);
            }
            Box(vault,Vector3.zero,new Vector3(.78f,1.11f,1.07f));
            safe=vault.GetComponent<Collider>();
            Highlight(vault);
            Item(Gear.Taser,Gear.None,vault,new Vector3(0,.03f,-.625f),"В сейфе","Inside the safe");
            if(run.unlocked)safeDoor.localRotation=Quaternion.Euler(0,-105,0);

            combination=rng.Next(10000).ToString("D4");
            if(run.wall<0)
            {
                run.wall=rng.Next(4);
                if(run.wall==previousWall)run.wall=(run.wall+1+rng.Next(3))%4;
                previousWall=run.wall;
            }
            Vector3[] walls={new(1.97f,2.2f,3.54f),new(-4.11f,2.2f,7.44f),
                new(6.26f,2.29f,5.069f),new(3.43f,2.62f,-.208f)};
            var mark=Node("Код от сейфа",yard,cottage+walls[run.wall],new[]{-90,-90,0,180}[run.wall]);
            Inscription(mark,combination);
        }

        // Raised red strokes use the scene depth buffer, so walls hide the hint.
        void Inscription(Transform mark,string digits)
        {
            const string symbols="0123456789КОДТСЕЙФА ";
            string[] glyphs={"75557","26227","71747","71717","55711","74717","74757","71111","75757","75717",
                "55655","75557","25575","72222","74447","74647","20575","27572","25755","00000"};
            var pieces=new System.Collections.Generic.List<CombineInstance>();
            var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            void Stroke(float x,float y,float w,float h)
            {
                pieces.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS(new Vector3(x,y,0),
                    Quaternion.identity,new Vector3(w,h,.006f))});
            }
            void Line(string text,float scale,float y)
            {
                for(int i=0;i<text.Length;i++)
                {
                    var rows=glyphs[symbols.IndexOf(text[i])];
                    for(int r=0;r<5;r++)for(int c=0;c<3;c++)
                        if(((rows[r]-'0') & (4>>c))!=0)
                            Stroke((i*4+c-text.Length*2+1)*scale,y-r*scale,scale,scale);
                }
            }
            Line("КОД ОТ СЕЙФА",.022f,.29f);
            Stroke(0,.095f,.018f,.108f);
            for(int i=1;i<=4;i++)foreach(int sign in new[]{-1,1})
                Stroke(sign*i*.014f,.04f+i*.014f,.022f,.022f);
            Line(digits,.053f,-.032f);
            var mesh=new Mesh{name="Код от сейфа"};
            mesh.CombineMeshes(pieces.ToArray());
            owned.Add(mesh);
            Visual(mark,mesh,Finish(new Color(1,.014f,.008f),1.85f));
        }

        internal bool SafeAt(Collider c)=>safe && c==safe && !run.unlocked;
        internal bool ChestAt(Collider c)=>chest && c==chest && !looted && !openingChest;
        internal bool Unlock(string value)
        {
            if(value!=combination)return false;
            run.unlocked=true;
            StartCoroutine(Reveal());
            SoundStage.Play("World.door_open",safe.transform.position);
            return true;
        }
        System.Collections.IEnumerator Reveal()
        {
            for(float t=0;t<1;t+=Time.deltaTime/.55f)
            {
                safeDoor.localRotation=Quaternion.Euler(0,Mathf.SmoothStep(0,-105,t),0);
                yield return null;
            }
            safeDoor.localRotation=Quaternion.Euler(0,-105,0);
            gearModels[Gear.Taser].gameObject.SetActive(true);
        }
        internal string Loot(SwampPatrol hunter)
        {
            if(ChestOpen)
            {
                looted=true;
                if(!Exploring)run.looted=true;
                cell.SetActive(false);
                Charge=1;
                return T("Батарея установлена • заряд 100%","Battery fitted • 100%");
            }
            if(padlocked && Held!=Gear.Hammer && !Done(Gear.Hammer))
                return !Exploring && Hard?T("Заперто","Locked"):T("Заперто • нужен молоток","Locked • find the hammer");
            if(chestLock)chestLock.SetActive(false);
            openingChest=true;
            StartCoroutine(LiftLid());
            SoundStage.Play("World.door_open",chest.transform.position);
            if(hunter)hunter.Hear(chest.transform.position,6);
            return battery?T("Внутри батарея","Battery inside"):T("Сундук пуст","Empty chest");
        }
        const float ChestAngle=102f;
        System.Collections.IEnumerator LiftLid()
        {
            for(float t=0;t<1;t+=Time.deltaTime/.8f)
            {
                lid.localRotation=Quaternion.Euler(Mathf.SmoothStep(0,ChestAngle,t),0,0);
                yield return null;
            }
            lid.localRotation=Quaternion.Euler(ChestAngle,0,0);
            openingChest=false;
            ChestOpen=true;
            if(!cell){looted=true;if(!Exploring)run.looted=true;}
        }
        internal void Fire(SwampPatrol hunter)
        {
            hunter.Stun();
            run.spent=true;
            gearModels[Gear.Taser].gameObject.SetActive(false);
            run.held=Gear.None;
            SoundStage.Play("World.switch_click",hunter.Actor.position);
        }
    }
}
