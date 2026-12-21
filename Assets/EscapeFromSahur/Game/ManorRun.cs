using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun : MonoBehaviour
    {
        CharacterController player;
        Camera view;
        Light torch;
        Catalog map;
        Texture2D icons;
        int seed, frequency, selected, batteries;
        string fuseRoom, coilRoom;
        Target focus, held, exchange;
        readonly Target[] slots = new Target[3];
        bool power, coil, read, called, crouched, tired, lit, paused, tuning, won, journal;
        float boat, elapsed, stamina=8, rest, charge=100, pitch, progress, dropTime, noticeTime, reminder;
        string notice;
        Vector3 velocity;
        readonly int[] digits = {1,0,0};
        readonly Target[] markers = new Target[6];
        readonly string[] markerTitles = {"Щит питания", "Радиостанция", "Частота", "Причал","Насос","Водосброс"};
        Transform boatModel;
        float falling;
        bool Menu => paused || tuning || won || lost || journal;
        static string Item(string kind) => kind switch {
            "fuse"=>"Предохранитель","coil"=>"Катушка","handle"=>"Рукоять","wrench"=>"Ключ",_=>"Банка"
        };

        public void Begin(ManorData data)
        {
            map = data.catalog;
            icons=data.art;
            foreach (var target in GetComponentsInChildren<Target>())
            {
                int index = target.kind switch { "panel"=>0, "radio"=>1, "clue"=>2, "dock"=>3,"pump"=>4,"lock"=>5, _=>-1 };
                if (index >= 0) markers[index]=target;
            }
            boatModel=transform.Find("RescueBoat");
            if (boatModel) boatModel.gameObject.SetActive(false);
            var snapshot=PrototypeScreen.resume;
            PrototypeScreen.resume=null;
            normal=map.modes.First(m=>m.id==PrototypeScreen.modeId);
            seed=snapshot?.seed ?? Environment.TickCount;
            layout=snapshot?.layout ?? Distribute();
            fuseRoom=layout[0];
            coilRoom=layout[1];
            frequency=snapshot?.frequency ?? new System.Random(seed ^ 721).Next(101,990);
            Debug.Log($"M1 v1 seed={seed} fuse={fuseRoom} coil={coilRoom}");
            view = Camera.main;
            view.nearClipPlane = .035f;
            view.fieldOfView = 65;
            var actor = new GameObject("Player");
            actor.layer = LayerMask.NameToLayer("Player");
            actor.transform.SetPositionAndRotation(Center("U1")+new Vector3(-2.8f,.04f,0),Quaternion.Euler(0,90,0));
            player = actor.AddComponent<CharacterController>();
            player.radius=.29f;
            player.height=1.78f;
            player.center=Vector3.up*.89f;
            player.stepOffset=.25f;
            player.skinWidth=.03f;
            view.transform.SetParent(actor.transform,false);
            view.transform.localPosition=Vector3.up*1.62f;
            view.transform.localRotation=Quaternion.identity;
            torch=view.gameObject.AddComponent<Light>();
            torch.type=LightType.Spot;
            torch.range=9;
            torch.innerSpotAngle=27;
            torch.shadows=PlayerProfile.P.eco?LightShadows.None:LightShadows.Soft;
            torch.spotAngle=52;
            torch.intensity=11;
            torch.enabled=false;
            Spawn("fuse",fuseRoom,true);
            Spawn("coil",coilRoom,true);
            Spawn("handle",layout[2],true);
            Spawn("wrench",layout[3],true);
            foreach(var room in new[]{"U4","U3","B1","G4","B6"}.Take(normal.batteries)) Spawn("battery",room,false);
            foreach(var room in new[]{"U2","G1","B3","G6"}) Spawn("can",room,false);
            BeginHunt();
            if(snapshot!=null) Restore(snapshot);
            Equip(snapshot);
            Track(0);
            CursorMode();
            started=true;
            Checkpoint();
        }

        Vector3 Center(string id)
        {
            var c=map.rooms.First(x=>x.id==id).center;
            return new Vector3(c[0],c[1],c[2]);
        }

        void Spawn(string kind,string room,bool important)
        {
            var o=new GameObject(kind);
            var design=GetComponent<PrototypeScreen>();
            int model=kind switch {"fuse"=>0,"coil"=>1,"handle"=>2,"wrench"=>3,"battery"=>4,_=>5};
            o.AddComponent<MeshFilter>().sharedMesh=design.props[model];
            o.AddComponent<MeshRenderer>().sharedMaterial=design.finish;
            o.AddComponent<BoxCollider>().size=design.props[model].bounds.size;
            o.name=kind;
            o.layer=LayerMask.NameToLayer("Interactable");
            var t=o.AddComponent<Target>();
            loot.Add(kind+"."+room,t);
            t.kind=kind;
            t.home=Center(room)+(room=="U2" ? new Vector3(-3,.25f,1.9f) :
                new Vector3(important?-2.5f:2.5f,1.05f,important?1.8f:-1.8f));
            o.transform.position=t.home;
            if(important && normal.id=="easy")
            {
                var material=o.GetComponent<Renderer>().material;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",new Color(.25f,.18f,.06f));
            }
            t.body=o.AddComponent<Rigidbody>();
            t.body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        }

        void Say(string text) { notice=text; noticeTime=3; }
        void CursorMode()
        {
            bool capture=!Menu && !Application.isMobilePlatform && Touchscreen.current==null;
            Cursor.lockState=capture?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!capture;
            progress=dropTime=0;
            held=exchange=null;
            ResetInput();
            Time.timeScale=paused || won || lost ? 0 : 1;
            AudioListener.pause=paused;
        }
        void OnDestroy()
        {
            Target.Noise-=Hear;
            if(navigation.valid) navigation.Remove();
            Time.timeScale=1;
            AudioListener.pause=false;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }
        void OnApplicationFocus(bool active)
        {
            if (!active && player && !won && !lost) { paused=true; CursorMode(); Checkpoint(); }
        }

        bool ReplaceCell()
        {
            if(batteries<=0) return false;
            batteries--;
            charge=Mathf.Min(100,charge+60);
            SoundStage.Play("World.cell_insert",Feet);
            Checkpoint();
            return true;
        }

        void Move(float dt)
        {
            look*=PlayerProfile.P.sensitivity*.2f;
            if(PlayerProfile.P.invert) look.y=-look.y;
            player.transform.Rotate(0,look.x,0);
            pitch=Mathf.Clamp(pitch-look.y,-80,80);
            view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            if (Pressed("C") && (!crouched || !Physics.CheckCapsule(player.transform.position+Vector3.up*.86f,
                player.transform.position+Vector3.up*1.49f,.286f,LayerMask.GetMask("World"))))
            {
                crouched=!crouched;
                player.height=crouched?1.12f:1.78f;
                player.center=Vector3.up*(player.height/2);
            }
            bool running=Down("Shift") && !crouched && !tired && move.sqrMagnitude>.01f;
            if (running) { stamina=Mathf.Max(0,stamina-dt); rest=0; if(stamina==0)tired=true; }
            else if ((rest+=dt)>1.5f) { stamina=Mathf.Min(MaxRun,stamina+dt*1.4f*(1+.05f*stats.upgrades[4])); if(stamina>=2)tired=false; }
            if(running) stats.ran=true;
            float speed=crouched?1.1f:running?4.2f:2.2f;
            var desired=player.transform.TransformDirection(new Vector3(move.x,0,move.y))*speed;
            velocity=Vector3.MoveTowards(velocity,desired,dt*(desired==Vector3.zero?35:speed/.15f));
            falling=player.isGrounded ? 3 : Mathf.Min(12,falling+18*dt);
            var before=Feet;
            player.Move((velocity+Vector3.down*falling)*dt);
            stepDistance+=Vector3.ProjectOnPlane(Feet-before,Vector3.up).magnitude;
            float stride=crouched?1.6f:running?1.15f:1.45f;
            if(stepDistance>=stride)
            {
                stepDistance-=stride;
                SoundStage.Play(Feet.y< -1?"Player.step_metal":Feet.y>1?"Player.step_wood":"Player.step_stone");
                Target.Sound(Feet,crouched?1:running?12:4*(1-.05f*stats.upgrades[1]));
            }
            view.transform.localPosition=Vector3.up*(crouched?1:1.62f);
            view.fieldOfView=Mathf.MoveTowards(view.fieldOfView,running && PlayerProfile.P.motion?69:65,dt*16);
        }

        void Update()
        {
            if(ScreenTransition.Busy) return;
            if (DisplayPolicy.Portrait && !paused && !won && !lost) { paused=true; CursorMode(); }
            if(!Menu && !Application.isMobilePlatform && Touchscreen.current==null &&
                Cursor.lockState!=CursorLockMode.Locked && Keyboard.current?.escapeKey.wasPressedThisFrame!=true)
            { paused=true; CursorMode(); }
            Poll();
            if (won || lost || DisplayPolicy.Portrait) return;
            if (Pressed("Esc"))
            {
                if(pausePage!=0) pausePage=0;
                else if(paused) paused=false;
                else if(tuning || journal) { tuning=journal=notesOpen=false; }
                else paused=!paused;
                CursorMode();
                return;
            }
            if (paused) return;
            float dt=Time.deltaTime;
            if(caught>0) { ReturnAfterCapture(dt); return; }
            elapsed+=dt;
            Track(dt);
            Atmosphere(dt);
            if(elapsed>=nextSave) Checkpoint();
            if(drain>0 && (drain-=dt)<=0) { drain=0; SoundStage.Play("World.drain_done",Center("B4")); Say("Водосброс осушен • B6"); Checkpoint(); }
            noticeTime-=dt;
            if(called && boat>0 && (boat-=dt)<=0) { SoundStage.Play("World.boat_arrive",Center("G6")); Say("Лодка у причала G6"); }
            if(called && boatModel && boat<6)
            {
                boatModel.gameObject.SetActive(true);
                boatModel.localPosition=new Vector3(20,-.35f,-2-Mathf.Max(boat,0)*2);
            }
            if(lit && !Ghost)
            {
                float old=charge;
                charge=Mathf.Max(0,charge-dt*(1-.1f*stats.upgrades[2]));
                if(old>15 && charge<=15 || old>5 && charge<=5) { SoundStage.Play("World.lamp_low",Feet); Say("Низкий заряд фонаря"); }
                if(charge==0 && !ReplaceCell()) torch.enabled=lit=false;
            }
            if(hidden) { HideInput(dt); return; }
            if(transition>0) { transition-=dt; return; }
            if (!tuning && Pressed("Tab")) { journal=!journal; notesOpen=false; CursorMode(); return; }
            if (Menu) return;
            if(Pressed("F") && charge<=0) ReplaceCell();
            if (Pressed("F") && charge>0) { torch.enabled=lit=!lit; SoundStage.Play("World.switch_click",Feet); }
            stats.light|=lit;
            if(Pressed("B") && charge<100) ReplaceCell();
            if (Pressed("H") || (reminder+=dt)>90) { Say(Hint()); reminder=0; }
            for(int i=0;i<3;i++) if(Pressed((i+1).ToString())) { selected=i; exchange=null; progress=0; }
            Move(dt);
            if(Down("G")) dropTime+=dt;
            if(Released("G") && slots[selected]) Drop(dropTime>=.45f);
            if(!Down("G")) dropTime=0;
            Interact(dt);
        }

        void Drop(bool thrown)
        {
            var item=slots[selected];
            var eye=view.transform;
            var dir=thrown?eye.forward:player.transform.forward;
            if(Physics.SphereCast(eye.position,.22f,dir,out _,.62f,LayerMask.GetMask("World","Interactable")))
            { Say("Нет места"); return; }
            slots[selected]=null;
            item.transform.position=eye.position+dir*.62f;
            item.gameObject.SetActive(true);
            item.body.linearVelocity=thrown?dir*6:Vector3.down;
            item.airborne=true;
            Checkpoint();
        }

        bool Has(string id) => Array.Exists(slots,x=>x && x.kind==id);
        string Hint() => waterGoal ? WaterHint() : !power ? Has("fuse")?"Щит питания • B2":"Предохранитель • "+fuseRoom :
            !coil ? Has("coil")?"Радиостанция • G3":"Катушка • "+coilRoom :
            !read?"Табличка частоты • U6":!called?"Вызовите лодку • G3":"Причал • G6";

        void Take(Target item)
        {
            if(item.kind=="battery") batteries++;
            else
            {
                int index=Array.FindIndex(slots,x=>!x);
                if(index<0)
                {
                    if(exchange!=item) { exchange=item; Say("Руки заняты. Повторите действие для обмена"); return; }
                    index=selected;
                    var old=slots[index];
                    old.transform.position=item.transform.position;
                    old.gameObject.SetActive(true);
                    old.body.linearVelocity=Vector3.zero;
                }
                slots[index]=item;
                selected=index;
            }
            RoundStats.Mark(stats.items,item.kind);
            SoundStage.Play("World.item_pick",item.transform.position);
            item.gameObject.SetActive(false);
            exchange=null;
            reminder=0;
        }

        string Prompt() => focus.kind switch {
            "note"=>"Прочитать записку",
            "pump" or "lock" => WaterPrompt(focus.kind),
            "hide" => "Спрятаться",
            "net" => netUsed?"Сетка использована":"Сбросить сетку",
            "door" => "Дверь • удерживать для тихого хода",
            "panel" => power?"Питание включено":"Установить предохранитель",
            "radio" => called?"Сигнал отправлен":coil?"Настроить радио":"Установить катушку",
            "dock" => "Уйти на лодке",
            "clue" => "Прочитать частоту",
            "battery" => "Взять батарейку",
            _ => (exchange==focus?"Обменять • ":"Взять • ")+Item(focus.kind)
        };

        Target Aim()
        {
            var eye=view.transform;
            if (Physics.Raycast(eye.position,eye.forward,out var hit,2.1f,~LayerMask.GetMask("Player")))
                if (hit.collider.TryGetComponent<Target>(out var direct)) return direct;
            if (Touchscreen.current==null) return null;
            Target best=null;
            float angle=4.01f;
            foreach(var col in Physics.OverlapSphere(eye.position,2.1f,LayerMask.GetMask("Interactable")))
            {
                var dir=col.bounds.center-eye.position;
                float a=Vector3.Angle(dir,eye.forward);
                if(a<angle && Physics.Raycast(eye.position,dir,out hit,2.1f,~LayerMask.GetMask("Player")) && hit.collider==col)
                { angle=a; best=col.GetComponent<Target>(); }
            }
            return best;
        }

        void Interact(float dt)
        {
            var target=Aim();
            if(target!=focus) { progress=0; held=exchange=null; focus=target; }
            if(!focus) return;
            if(Pressed("E")) { held=focus; progress=0; }
            if(!held) return;
            var key=held.kind;
            if(key=="pump" || key=="lock") { WaterAction(key,dt); return; }
            if(key=="door")
            {
                if(Pressed("E"))
                {
                    held.moving=false;
                    held.goal=Mathf.Abs(held.angle)>45?0:
                        held.transform.parent.parent.InverseTransformPoint(player.transform.position).z>0?95:-95;
                }
                if(Down("E") && (progress+=dt)>=.3f) held.Swing(dt,true);
                if(Released("E"))
                {
                    if(progress<.3f) { held.moving=true; held.Emit(5); SoundStage.Play(held.goal==0?"World.door_close":"World.door_open",held.transform.position); }
                    else { held.Emit(2); SoundStage.Play("World.door_slow",held.transform.position); }
                    held=null;
                    progress=0;
                }
                return;
            }
            float duration=key=="panel" && !power || key=="dock"?1:key=="radio" && !coil?1.3f:0;
            if(key=="panel" || key=="radio") duration*=Install;
            if(duration>0 && !Down("E")) { held=null; progress=0; return; }
            if((progress+=dt)<duration) return;
            progress=0;
            held=null;
            if(key=="note")
            {
                string room=focus.transform.parent.name.Substring(0,2);
                SoundStage.Play("World.page_turn",focus.transform.position);
                RoundStats.Mark(stats.notes,room);
                Say(Texts.Note(room));
            }
            else if(key=="hide") Enter(focus);
            else if(key=="net") Trap(focus);
            else if(key=="clue") { read=true; RoundStats.Mark(stats.notes,"U6"); Say("Частота • "+frequency); }
            else if(key=="dock")
            {
                if(!called || boat>0) { Say(called?"Дождитесь лодки":Hint()); return; }
                Finish(false);
            }
            else if(key=="radio" && coil)
            {
                if(!called && power && read) { tuning=true; CursorMode(); }
                else Say(called?"Сигнал уже отправлен":Hint());
            }
            else if(key=="panel" || key=="radio")
            {
                if(key=="panel" && power) return;
                string part=key=="panel"?"fuse":"coil";
                int index=Array.FindIndex(slots,x=>x && x.kind==part);
                if(index<0) { Say("Нужна деталь • "+Item(part)); return; }
                slots[index]=null;
                if(key=="panel") power=true; else coil=true;
                focus.Emit(key=="panel"?12:4);
                SoundStage.Play(key=="panel"?"World.power_on":"World.coil_in",focus.transform.position);
                focus.GetComponent<Renderer>().material.color=Color.green;
                Say(Hint());
            }
            else Take(focus);
            reminder=0;
            Checkpoint();
        }
    }
}
