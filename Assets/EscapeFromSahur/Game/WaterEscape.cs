using System;
using System.Linq;
using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class ManorRun
    {
        bool Ghost=>normal.id=="ghost";
        string[] layout;
        bool handle,grate,waterGoal,waterWin;
        int turns,bolts;
        float drain;
        bool Dry=>turns==4 && drain<=0;
        bool InDrain=>Mathf.Abs(Feet.x-20)<.8f && Feet.z<1.6f && Feet.y< -2;

        string[] Distribute()
        {
            var rng=new System.Random(seed);
            string[] ids={"fuse","coil","handle","wrench"};
            var candidates=ids.Select(id=>map.spawns.First(x=>x.id==id).rooms.OrderBy(_=>rng.Next()).ToArray()).ToArray();
            var rooms=new string[4];
            bool Assign(int i)
            {
                if(i==rooms.Length) return true;
                foreach(var room in candidates[i])
                {
                    if(Array.IndexOf(rooms,room,0,i)>=0) continue;
                    rooms[i]=room;
                    if(Assign(i+1)) return true;
                }
                return false;
            }
            return Assign(0)?rooms:new[]{"U4","U3","G6","B3"};
        }

        string WaterHint()=>!handle && !Has("handle")?"Рукоять • "+layout[2]:
            turns<4?"Ручной насос • B4":bolts==0 && !Has("wrench")?"Ключ • "+layout[3]:
            !Dry?$"Осушение • {Mathf.CeilToInt(drain)} с":"Водосброс • B6";

        string WaterPrompt(string key)
        {
            if(key=="pump") return !handle?"Вставить рукоять":turns<4?$"Крутить насос • {turns*25}%":
                Dry?"Вода ушла":$"Осушение • {Mathf.CeilToInt(drain)} с";
            return bolts<2?$"Открутить прижим • {bolts}/2":!Dry?"Осушите канал в B4":
                !grate?"Поднять решётку":InDrain?"Спуститься":"Встаньте на люк";
        }

        void ShowGrate()
        {
            var site=Array.Find(fixtures,t=>t.kind=="lock");
            var bars=site.transform.parent.Find("Grate");
            if(bars) bars.localPosition=new Vector3(1.65f,0,-2.16f);
        }

        void WaterAction(string key,float dt)
        {
            bool pump=key=="pump";
            if(!pump && grate)
            {
                if(InDrain) Finish(true);
                else Say("Подойдите к люку в B6");
                held=null;
                return;
            }
            if(!Down("E") || (pump && turns==4) || (!pump && bolts==2 && !Dry))
            { held=null; progress=0; return; }
            string part=pump?"handle":"wrench";
            bool install=pump?!handle:bolts==0;
            int index=Array.FindIndex(slots,x=>x && x.kind==part);
            if(install && index<0) { Say("Нужна деталь • "+Item(part)); held=null; progress=0; return; }
            float duration=pump?(install?Install:1):bolts<2?1.5f:2;
            if((progress+=dt)<duration) return;
            progress-=duration;
            if(install) slots[index]=null;
            SoundStage.Play(pump?(install?"World.handle_in":"World.pump_turn"):
                bolts<2?"World.wrench_turn":"World.grate_lift",focus.transform.position);
            if(pump && !handle) { handle=true; Say("Рукоять установлена"); }
            else if(pump)
            {
                turns++;
                focus.Emit(14);
                if(turns==4) drain=12;
            }
            else if(bolts<2) { bolts++; focus.Emit(7); }
            else { grate=true; ShowGrate(); focus.Emit(16); }
            if(!pump || turns==4) { held=null; progress=0; }
            reminder=0;
            Checkpoint();
        }

        void Finish(bool water)
        {
            if(lost || won || caught>0) return;
            waterWin=water;
            SoundStage.Music(water?"ending_B":"ending_A",false);
            SoundStage.Play("UI.win");
            won=true;
            Settle();
            CursorMode();
            Checkpoint();
        }
    }
}
