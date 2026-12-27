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
            "easy" or "normal"=>1.25f,"hard"=>.85f,"nightmare"=>.65f,_=>1
        };
        readonly System.Collections.Generic.List<Renderer> glints=new();
        void Highlight(Transform root)
        {
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m=new Material(renderer.sharedMaterial);
                owned.Add(m);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor",m.GetColor("_EmissionColor")+new Color(.095f,.074f,.046f));
                renderer.sharedMaterial=m;
                glints.Add(renderer);
            }
        }
        MaterialPropertyBlock flash;
        bool fading;
        internal void Glint()
        {
            flash??=new MaterialPropertyBlock();
            float t=Mathf.Repeat(Time.time,5);
            if(t>1.05f && !fading)return;
            fading=t<=1.05f;
            float amount=fading?1.6f*Mathf.Pow(Mathf.Sin(t*Mathf.PI/1.05f),2):0;
            foreach(var r in glints)
            {
                if(!r)continue;
                if(!fading || hand && r.transform.IsChildOf(hand)){r.SetPropertyBlock(null);continue;}
                flash.SetColor("_EmissionColor",r.sharedMaterial.GetColor("_EmissionColor")+MenuVisuals.Paper*amount);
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
            lid=Node("Крышка",trunk,new Vector3(0,.01f,.27f));
            var chestParts=Read(57);
            for(int i=0;i<chestParts.Count;i++)
            {
                var piece=Node("Сундук",i<2?lid:trunk,i<2?-lid.localPosition:Vector3.zero);
                Visual(piece,chestParts[i].mesh,chestParts[i].mat);
            }
            Box(trunk,Vector3.zero,new Vector3(1.12f,.51f,.56f));
            chest=trunk.GetComponent<Collider>();
            padlocked=!Exploring && rng.Next(3)==0;
            battery=padlocked || rng.Next(4)!=0;
            looted=!Exploring && run.looted;

            if(battery)
            {
                var pack=Node("Батарея",trunk,new Vector3(0,.085f,0));
                Block(pack,Vector3.zero,new Vector3(.21f,.1f,.106f),Finish(new Color(.86f,.49f,.12f),.42f));
                Block(pack,Vector3.right*.089f,new Vector3(.047f,.108f,.11f),Finish(Color.black));

                cell=pack.gameObject;
                cell.SetActive(false);
            }
            if(padlocked && !looted)
            {
                var tag=Tinted(66,trunk,new Vector3(0,.026f,-.312f),new Color(.84f,.59f,.24f),.68f);
                tag.localRotation=Quaternion.identity;
                chestLock=tag.gameObject;
            }
            Highlight(trunk);
            if(looted)lid.localRotation=Quaternion.Euler(82,0,0);
            if(Exploring || run.mode=="easy" || rng.Next(4)==0)return;

            var vault=Node("Сейф",yard,cottage+new Vector3(2.46f,Down+.555f,.41f),180);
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
        System.Collections.IEnumerator LiftLid()
        {
            for(float t=0;t<1;t+=Time.deltaTime/.5f)
            {
                lid.localRotation=Quaternion.Euler(Mathf.SmoothStep(0,82,t),0,0);
                yield return null;
            }
            lid.localRotation=Quaternion.Euler(82,0,0);
            openingChest=false;
            ChestOpen=true;
            if(cell)cell.SetActive(true);
            else {looted=true;if(!Exploring)run.looted=true;}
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
