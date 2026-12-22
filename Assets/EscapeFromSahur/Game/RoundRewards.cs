using System;
using System.Linq;
using UnityEngine;
using static EscapeFromSahur.PlayerProfile;
using static EscapeFromSahur.Texts;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        RoundStats stats=new();
        string result="";
        int attempts;
        bool restrict=>Ghost || normal.id=="nightmare";
        float MaxRun=>8*(1+.05f*stats.upgrades[0]);
        float Install=>1-.05f*stats.upgrades[3];
        float glassSurvive;
        bool quiet,alarmNoise;
        string pendingLure="";
        static readonly Rect Belt=new(12,420,94,84);
        static readonly Rect MapButton=new(12,515,94,84);
        static readonly Rect HintButton=new(12,610,94,84);

        void Equip(RunSnapshot s)
        {
            if(s?.stats?.upgrades?.Length==5 && s.stats.rooms!=null && s.stats.notes!=null && s.stats.items!=null)
            {
                stats=s.stats;
                attempts=s.attempts;
            }
            else
            {
                stats.supplies=restrict || s!=null?0:PrototypeScreen.supplies;
                if(!PrototypeScreen.noUpgrades && s==null) stats.upgrades=(int[])P.levels.Clone();
                for(int i=0;i<5;i++) if(P.stock[i]<=0) stats.Use(i);
                stats.assisted=stats.supplies!=0 || stats.upgrades.Any(v=>v>0);
                if(stats.Has(0)) batteries++;
                if(stats.Has(4)) lives++;
                attempts=normal.lives+(stats.Has(4)?1:0);
                if(s==null) stamina=MaxRun;
            }
            PrototypeScreen.supplies=0;
            if(P.skin!=0)
            {
                var body=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                body.GetComponent<Collider>().enabled=false;
                body.transform.SetParent(view.transform,false);
                body.transform.localPosition=new Vector3(.21f,-.19f,.38f);
                body.transform.localRotation=Quaternion.Euler(90,0,0);
                body.transform.localScale=new Vector3(.085f,.13f,.085f);
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color=P.skin==1?new Color(.82f,.55f,.21f):new Color(.92f,.19f,.08f);
                body.GetComponent<Renderer>().sharedMaterial=mat;
            }
            ApplySettings();
        }
        void ApplySettings()
        {
            P.Apply();
            RenderSettings.ambientLight=new Color(.65f,.68f,.73f)*(.5f+.1f*P.brightness);
        }
        void SpendSupplies()
        {
            if(P.spent==runId || stats.supplies==0 || P.settled.Contains(runId)) return;
            for(int i=0;i<5;i++) if(stats.Has(i)) P.stock[i]=Math.Max(0,P.stock[i]-1);
            P.spent=runId;
            if(!P.Save()) Say(T("Ошибка записи","Save failed"));
        }

        void Track(float dt)
        {
            RoundStats.Mark(stats.rooms,soundMap.RoomAt(Feet));
            if(stats.safeSince>=0 && elapsed-stats.safeSince>=10)
            { stats.escapes=Math.Min(3,stats.escapes+1); stats.safeSince=-1; }
            stats.hideTime=hidden?stats.hideTime+dt:0;
            if(stats.hideTime>=180) stats.longHide=true;
            if(glassSurvive>0 && elapsed>=glassSurvive) { stats.dodge=true; glassSurvive=0; }
            if(stats.signals>0 && elapsed>=stats.alarmAt)
            {
                alarmNoise=true;
                SoundStage.Play("World.alarm_ring",stats.alarmPoint);
                Target.Sound(stats.alarmPoint,20);
                alarmNoise=false;
                stats.signals--;
                stats.alarmAt+=2;
                Say(T("Будильник","Alarm"));
            }
            if(hidden || Menu) return;
            if(Pressed("Alarm") && stats.Has(1) && player.isGrounded)
            {
                stats.Use(1);
                stats.alarmAt=elapsed+3;
                stats.signals=3;
                stats.alarmPoint=Feet;
                Checkpoint();
            }
            if(Pressed("Guide") && stats.Has(3))
            {
                stats.Use(3);
                Say(WaterHint()+"   /   "+(!power?fuseRoom:!coil?coilRoom:"G3"));
                Checkpoint();
            }
            if(Pressed("Map") && stats.Has(2)) { journal=true; notesOpen=true; CursorMode(); }
        }

        void Settle()
        {
            if(P.settled.Contains(runId)) return;
            P.Calendar();
            int level=P.Level;
            int catches=attempts-lives;
            int count=(power?1:0)+(called?1:0)+(Dry?1:0)+(grate?1:0);
            int fresh=stats.notes.Count(id=>!P.notes.Contains(id));
            foreach(string id in stats.notes) RoundStats.Mark(P.notes,id);
            int basis=(won?150+(catches==0?100:0):0)+5*stats.rooms.Count+15*fresh+20*count+10*stats.escapes;
            int earned=Mathf.FloorToInt(basis*normal.reward);
            int experience=5*count+(won && !Ghost?50:0);
            P.xp+=experience;
            int bonus=50*(P.Level-level);
            int unlocked=0,waiting=P.missionCoins;
            bool record=false;
            string badges="";
            P.games++;
            if(!Ghost) P.rankedGames++;
            if(won) { P.wins++; P.exits|=waterWin?2:1; }
            if(!Ghost)
            {
                if(won)
                {
                    int key=Array.IndexOf(Modes,normal.id)*4+(stats.assisted?2:0)+(waterWin?1:0);
                    if(P.best[key]==0 || elapsed<P.best[key]) { record=true; P.best[key]=elapsed; }
                }
                P.Daily(new[]{stats.rooms.Count,stats.items.Count,stats.escapes,power?1:0,Dry?1:0,won?1:0});
                bool[] goals={stats.chase,won,won && catches>0 && lives==1,won && !stats.noticed,
                    won && normal.id=="hard",won && normal.id=="nightmare",won && !stats.assisted && catches==0 && elapsed<300,
                    P.exits==3,won && !stats.ran,won && !stats.light,stats.longHide,power,Dry,stats.alarmLure,
                    P.notes.Count==6,P.rankedGames>=10,stats.silence,stats.dodge,stats.trap,stats.rooms.Count==18,called,stats.canLure};
                foreach(var row in map.achievements)
                {
                    int i=int.Parse(row.key.Substring(3))-1;
                    if(!goals[i] || P.awards.Contains(row.key)) continue;
                    P.awards.Add(row.key);
                    P.pendingAwards.Add(row.key);
                    if(unlocked++<2) badges+="  "+Achievement(row).Split('•')[0];
                }
            }
            P.shards+=earned+bonus;
            string claim=unlocked>0 || P.missionCoins>waiting?T("Заберите награды в профиле","Collect rewards in your profile"):"";
            P.settled.Add(runId);
            result=T("Время ","Time ")+elapsed.ToString("F1")+T(" с   Поимки "," s   Captures ")+catches+
                (record?T("   Рекорд!","   Record!"):"")+"\n"+
                $"{basis} × {normal.reward} = {earned}   +   {bonus}   "+claim+"\n"+
                "\n"+T("Всего монет: ","Total coins: ")+(earned+bonus)+"   •   XP +"+experience+"\n"+
                T("Задания ","Missions ")+string.Join("   ",P.tasks.Select((id,i)=>P.progress[i]+"/"+Goals[id]))+
                "\n"+badges+(unlocked>2?" +"+(unlocked-2):"");
            if(!P.Save()) result=T("Не удалось сохранить награды","Could not save rewards");
        }
    }
}
