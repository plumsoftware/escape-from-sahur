using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EscapeFromSahur
{
    internal static class DifficultyStats
    {
        internal const float BatterySeconds=300f;
        internal static int Rank(string mode)=>mode switch {"easy"=>0,"hard"=>2,"nightmare"=>3,_=>1};
        internal static float Run(string mode)=>mode=="easy"?3.7f:3.2f;
        internal static float Chase(string mode)=>Rank(mode) switch {0=>2.65f,1=>3.2f,2=>4f,_=>4.48f};
        internal static int Sight(string mode)=>7+Rank(mode)*2;
        internal static float Drain(string mode)=>mode switch {"normal"=>1,"hard"=>1.25f,"nightmare"=>1.5f,_=>0};
    }

    [Serializable] internal sealed class PlayerProfile
    {
        const string Key="EscapeFromSahur.Profile.v1.";
        static PlayerProfile live;
        internal static PlayerProfile P=>live??=Load();
        internal static string T(string ru,string en)=>P.english?en:ru;
        public int revision,shards=100,xp,games,rankedGames,wins,exits,skin,gift,day,lastGift;
        public int stunCharges;
        public bool english,configured,subtitles=true,flashes=true,invert,left,large,eco,motion=true;
        public bool showFps;
        public bool survivalGuideRead;
        public int graphicsMode;
        public int volume=8,sensitivity=5,brightness=5,alpha=8;
        public int music=7,effects=9,threat=4;
        public bool threatDefaultUpdated;
        public string spent="";
        public int missionCoins;
        public List<string> pendingAwards=new();
        public int[] stock=new int[5],levels=new int[5],tasks=new int[3],progress=new int[3];
        public bool[] skins={true,false,false};
        public float[] best=new float[20];
        public List<string> awards=new(),notes=new(),settled=new();
        internal int Level=>Math.Min(50,1+xp/200);
        internal const int Alarm=0,ExtraNight=1,StunGun=2;
        internal static readonly int[] Prices={150,300,500};
        internal static readonly int[] Gifts={2,3,4,5,6,8,10};
        internal static readonly int[] MissionPay={3,5,7};
        internal static int VictoryPay(string mode)=>mode switch
        {
            "easy"=>34,"normal"=>36,"hard"=>39,"nightmare"=>42,_=>0
        };
        internal static int BadgePay(string original)=>Mathf.Clamp(int.Parse(original)/30,5,15);
        internal static readonly int[] Goals={8,4,1,1,1,1};
        internal static readonly string[] Modes={"ghost","easy","normal","hard","nightmare"};
        internal static int Today=>(int)(DateTime.UtcNow.Date-new DateTime(1970,1,1)).TotalDays;
        internal static bool error;
        static PlayerProfile Load()
        {
            PlayerProfile result=null;
            for(int i=0;i<2;i++)
            {
                string key=Key+i;
                var json=PlayerPrefs.GetString(key,"");
                if(json.Length==0) continue;
                try
                {
                    if(Hash128.Compute(json).ToString()!=PlayerPrefs.GetString(key+".hash")) continue;
                    var p=JsonUtility.FromJson<PlayerProfile>(json);
                    if(p!=null && (result==null || p.revision>result.revision)) result=p;
                }
                catch(Exception e) { Debug.LogWarning(e.Message); }
            }
            result??=new PlayerProfile();
            if(result.graphicsMode<0 || result.graphicsMode>3)result.graphicsMode=0;
            result.pendingAwards??=new List<string>();
            // Migrate only the old default. Preserve quieter settings and subsequent edits.
            if(!result.threatDefaultUpdated && result.threat==9)result.threat=4;
            result.threatDefaultUpdated=true;
            return result;
        }
        internal bool Save()
        {
            try
            {
                revision++;
                var json=JsonUtility.ToJson(this);
                string key=Key+(revision%2);
                PlayerPrefs.SetString(key,json);
                PlayerPrefs.SetString(key+".hash",Hash128.Compute(json).ToString());
                PlayerPrefs.Save();
                if(PlayerPrefs.GetString(key)!=json) throw new InvalidOperationException(key);
                error=false;
                return true;
            }
            catch(Exception e) { Debug.LogWarning(e.Message); error=true; live=Load(); return false; }
        }
        internal void ApplyVolume()=>AudioListener.volume=Mathf.Clamp01(volume*.1f);
        internal void Apply()
        {
            ApplyVolume();
            Application.targetFrameRate=eco?30:60;
            GameGraphics.Apply(graphicsMode,eco);
        }
        internal void Calendar()
        {
            int today=Today;
            if(today<=day) return;
            day=today;
            var random=new System.Random(day);
            tasks=Enumerable.Range(0,6).OrderBy(_=>random.Next()).Take(3).ToArray();
            progress=new int[3];
            Save();
        }
        internal void Claim()
        {
            Calendar();
            if(lastGift>=Today || Today<day) return;
            lastGift=day;
            shards+=Gifts[gift];
            gift=(gift+1)%7;
            Save();
        }
        // Keep the legacy alarm and extra-life slots. Other old purchases stay in the save.
        internal int Stock(int id)=>id switch {Alarm=>stock[1],ExtraNight=>stock[4],StunGun=>stunCharges,_=>0};
        internal bool HasSupplies=>Stock(Alarm)>0 || Stock(ExtraNight)>0 || Stock(StunGun)>0;
        internal int Price(int i)=>Prices[i];
        internal bool ChangeStock(int id,int delta)
        {
            if(Stock(id)+delta<0)return false;
            switch(id)
            {
                case Alarm: stock[1]+=delta;break;
                case ExtraNight: stock[4]+=delta;break;
                case StunGun: stunCharges+=delta;break;
                default:return false;
            }
            return true;
        }
        internal bool Buy(int i)
        {
            if(i<0 || i>=Prices.Length || shards<Price(i))return false;
            shards-=Price(i);
            ChangeStock(i,1);
            if(!Save())return false;
            GameTelemetry.Track("supply_bought",item:i);
            return true;
        }
        internal void Unlock(string id)
        {
            if(awards.Contains(id))return;
            awards.Add(id);
            pendingAwards.Add(id);
        }
        internal void Daily(int[] values)
        {
            Calendar();
            int bonus=0;
            for(int i=0;i<3;i++)
            {
                int id=tasks[i], max=Goals[id];
                if(progress[i]>=max) continue;
                progress[i]=Math.Min(max,progress[i]+values[id]);
                if(progress[i]==max) bonus+=MissionPay[i];
            }
            missionCoins+=bonus;
        }
    }

    [Serializable] internal sealed class RoundStats
    {
        public List<string> rooms=new(),items=new(),notes=new();
        public int[] upgrades=new int[5];
        public int supplies,escapes;
        public bool ran,light,chase,noticed,alarmLure,canLure,silence,dodge,trap,longHide,assisted;
        public float safeSince=-1,hideTime,alarmAt;
        public int signals;
        public Vector3 alarmPoint;
        public bool Has(int i)=>(supplies&(1<<i))!=0;
        public void Use(int i)=>supplies&=~(1<<i);
        public static void Mark(List<string> list,string id) { if(!list.Contains(id)) list.Add(id); }
    }
}
