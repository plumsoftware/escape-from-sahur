using System;
using UnityEngine;

namespace EscapeFromSahur
{
    [Serializable] internal class RunSnapshot
    {
        [Serializable] internal class ItemState
        {
            public string id;
            public Vector3 position;
            public bool active;
            public int slot;
        }
        [Serializable] internal class DoorState
        {
            public string id;
            public float angle,goal;
            public bool moving;
        }
        public string runId,mode,mapId="manor",closet;
        public RoundStats stats;
        public int attempts;
        public int schema=1,generator=3,revision,seed,frequency,lives,selected,batteries,turns,bolts;
        public string[] layout;
        public int[] digits;
        public float elapsed,boat,drain,stamina,rest,charge,pitch,yaw,protectedUntil,caught,hideYaw;
        public Vector3 position,lastSafe;
        public bool ended,waterGoal,power,coil,read,called,handle,grate,netUsed,hidden,crouched,tired,lit;
        public ItemState[] items;
        public DoorState[] doors;
        public bool hunting,leftStart,glassActive;
        public int phase,post,direction,beat,stop;
        public string inspection;
        public Vector3 hunter,known,glassPos,source;
        public float deadline,nextAttack,ready,warning,dashUntil,frozenUntil,hunterYaw,glassYaw;
    }

    internal static class RunStore
    {
        const string Prefix="EscapeFromSahur.Manor.v1.";
        internal static string message="";
        static RunSnapshot Load(int index)
        {
            string key=Prefix+index;
            if(!PlayerPrefs.HasKey(key)) return null;
            try
            {
                string json=PlayerPrefs.GetString(key);
                if(Hash128.Compute(json).ToString()!=PlayerPrefs.GetString(key+".hash")) return null;
                var s=JsonUtility.FromJson<RunSnapshot>(json);
                if(s==null || s.schema!=1 || s.generator!=3 || s.mapId!="manor" ||
                    s.layout?.Length!=4 || s.digits?.Length!=3 || s.items==null || s.doors==null) return null;
                return s;
            }
            catch(Exception e) { Debug.LogWarning(e.Message); return null; }
        }

        static int Latest(out RunSnapshot s)
        {
            var a=Load(0);
            var b=Load(1);
            if(a!=null && (b==null || a.revision>=b.revision)) { s=a; return 0; }
            s=b;
            return 1;
        }

        internal static RunSnapshot Read()
        {
            int best=Latest(out var s);
            message=s==null && (PlayerPrefs.HasKey(Prefix+0) || PlayerPrefs.HasKey(Prefix+1))?
                "Сохранение недоступно. Начните новую игру.":
                s!=null && best!=PlayerPrefs.GetInt(Prefix+"active",best)?"Восстановлена резервная копия":"";
            return s!=null && !s.ended?s:null;
        }

        internal static bool Write(RunSnapshot s)
        {
            try
            {
                int next=1-Latest(out var old);
                s.revision=(old?.revision??0)+1;
                string key=Prefix+next;
                string json=JsonUtility.ToJson(s);
                PlayerPrefs.SetString(key,json);
                PlayerPrefs.SetString(key+".hash",Hash128.Compute(json).ToString());
                PlayerPrefs.Save();
                if(Load(next)?.revision!=s.revision) return false;
                PlayerPrefs.SetInt(Prefix+"active",next);
                PlayerPrefs.Save();
                return true;
            }
            catch(Exception e) { Debug.LogWarning(e.Message); return false; }
        }
    }
}
