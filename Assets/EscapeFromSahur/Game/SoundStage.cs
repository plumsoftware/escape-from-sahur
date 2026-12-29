using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace EscapeFromSahur
{
    public sealed class SoundStage : MonoBehaviour
    {
        public AudioClip[] clips;
        sealed class Cue
        {
            public float distance,gain;
            public bool repeat;
            public int index;
            public readonly List<AudioClip> variants=new();
        }
        sealed class Voice
        {
            public AudioSource src;
            public AudioLowPassFilter filter;
            public float gain;
            public string key;
        }
        readonly Dictionary<string,Cue> bank=new();
        readonly Voice[] voices=new Voice[24];
        int next=5,alarm=20;
        float duck=1;
        string song;
        readonly List<AudioClip> night=new();
        int track;
        float fade=1;
        Transform listener;
        int worldMask;
        static SoundStage stage;
        internal static void RingAlarm(GameObject clock)
        {
            if(!stage || !stage.bank.TryGetValue("World.alarm_ring",out var cue) || cue.variants.Count==0)return;
            var source=clock.AddComponent<AudioSource>();
            source.clip=cue.variants[Random.Range(0,cue.variants.Count)];
            source.spatialBlend=1;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.maxDistance=cue.distance;
            source.volume=cue.gain*PlayerProfile.P.effects*.1f;
            source.loop=true;
            source.Play();
        }
        public static void Play(string key,Vector3 position=default)
        {
            if(stage) stage.Trigger(key,position);
        }
        internal static void SahurStep(Vector3 position)
        {
            const float radius=4.5f;
            if(!stage || !stage.listener || (stage.listener.position-position).sqrMagnitude>=radius*radius) return;
            stage.Trigger("Player.step_wood",position,footstepRadius:radius);
        }
        public static void Music(string key,bool danger)
        {
            if(!stage) return;
            stage.duck=Mathf.MoveTowards(stage.duck,danger?.5f:1,Time.unscaledDeltaTime*(danger?3.34f:.5f));
            if(stage.song==key) return;
            stage.song=key;
            stage.Trigger("Music."+key,Vector3.zero,0);
        }

        void Awake()
        {
            var config=GetComponent<PrototypeScreen>();
            stage=this;
            worldMask=LayerMask.GetMask("World");
            listener=GetComponentInChildren<AudioListener>().transform;
            // PrototypeBuilder serializes variants in catalog order. Asset names can change on import.
            int index=0;
            foreach(var r in config.data.catalog.cues)
            {
                float db=float.Parse(r.fields[4],CultureInfo.InvariantCulture);
                float boost=r.key.StartsWith("Music.")?13:r.key.StartsWith("Amb.")?5:8;
                var cue=bank[r.key]=new Cue {distance=float.Parse(r.fields[2],CultureInfo.InvariantCulture),
                    gain=Mathf.Clamp01(Mathf.Pow(10,(db+boost)/20f)),repeat=r.fields[3]=="1"};
                int count=int.Parse(r.fields[1],CultureInfo.InvariantCulture);
                for(int i=0;i<count;i++,index++)
                    if(index<clips.Length && clips[index]) cue.variants.Add(clips[index]);
                if(cue.variants.Count==0) Debug.LogWarning("Missing audio: "+r.key);
            }
            void RegisterEffect(string key,string resource,float gain,float distance=9)
            {
                var clip=Resources.Load<AudioClip>(resource);
                if(!clip){Debug.LogError("Missing effect: "+resource);return;}
                var cue=new Cue{distance=distance,gain=gain};
                cue.variants.Add(clip);
                bank[key]=cue;
            }
            RegisterEffect("Door.Open","WoodDoorOpen",.4f);
            RegisterEffect("Door.Close","WoodDoorClose",.16f);
            RegisterEffect("Closet.Open","WoodDoorOpen",.105f);
            RegisterEffect("Closet.Close","WoodDoorClose",.065f);
            if(config.showMap && PrototypeScreen.modeId is not ("free" or "ghost"))
                RegisterEffect("World.trap_snap","BearTrapSnap",.84f,0);
            for(int i=0;i<voices.Length;i++)
            {
                var obj=new GameObject("Voice"+i);
                obj.transform.SetParent(transform,false);
                var voice=voices[i]=new Voice {src=obj.AddComponent<AudioSource>(),filter=obj.AddComponent<AudioLowPassFilter>()};
                voice.src.playOnAwake=false;
                voice.src.rolloffMode=AudioRolloffMode.Linear;
                voice.src.priority=i==0?8:i>=20?16:128;
                voice.filter.enabled=false;
            }
        }
        void Start()
        {
            var config=GetComponent<PrototypeScreen>();
            PlayerProfile.P.ApplyVolume();
            if(config.showMap)
            {
                foreach(string id in new[]{"NightDulcimer","NightPiano","NightReeds"})
                {
                    var clip=Resources.Load<AudioClip>(id);
                    if(clip) night.Add(clip);
                }
                if(night.Count>0) StartTrack();
                else Music("explore",false);
            }
            else
            {
                var menu=Resources.Load<AudioClip>("MarshMenu");
                if(menu)
                {
                    song="menu";
                    var v=voices[0];
                    v.key="Music.menu";
                    v.gain=.62f;
                    v.src.clip=menu;
                    v.src.loop=true;
                    v.src.spatialBlend=0;
                    v.src.volume=Volume(v,0);
                    v.src.Play();
                }
                else Music("menu",false);
            }
            }
        void StartTrack()
        {
            song="night";
            var music=voices[0];
            music.key="Music.night";
            // Match the three recordings near -38 dB RMS before user volume.
            music.gain=night[track].name switch { "NightPiano"=>.88f, "NightReeds"=>.16f, _=>.29f };
            music.src.loop=false;
            music.src.spatialBlend=0;
            music.src.clip=night[track];
            track=(track+1)%night.Count;
            music.src.volume=fade=0;
            music.src.Play();
        }

        void Trigger(string key,Vector3 position,int channel=-1,float footstepRadius=0)
        {
            if(!bank.TryGetValue(key,out var cue) || cue.variants.Count==0) return;
            bool threat=footstepRadius>0 || key.StartsWith("Threat.");
            if(channel<0)
            {
                if(threat) { channel=alarm++; if(alarm==24) alarm=20; }
                else { channel=next++; if(next==20) next=5; }
            }
            var v=voices[channel];
            v.key=key;
            var src=v.src;
            src.Stop();
            src.transform.position=position;
            src.ignoreListenerPause=key.StartsWith("UI.");
            float distance=footstepRadius>0?footstepRadius:cue.distance;
            src.spatialBlend=distance==0?0:1;
            src.maxDistance=Mathf.Max(2,distance);
            src.dopplerLevel=0;
            src.loop=channel<5 && cue.repeat;
            src.clip=cue.variants[cue.index++%cue.variants.Count];
            bool blocked=footstepRadius>0
                ?Physics.Linecast(listener.position,position+Vector3.up*.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                :distance>0 && Physics.Linecast(listener.position,position,worldMask);
            v.filter.enabled=blocked;
            if(blocked) v.filter.cutoffFrequency=1400;
            v.gain=cue.gain*(blocked?.47f:1)*(footstepRadius>0?1.15f:1f);
            if(key.StartsWith("Threat.capture") && (!PlayerProfile.P.flashes || !PlayerProfile.P.motion)) v.gain*=.36f;
            src.volume=Volume(v,channel);
            src.Play();
        }
        float Volume(Voice v,int channel)
        {
            var p=PlayerProfile.P;
            int group=channel==0?p.music:channel>=20?p.threat:p.effects;
            return (channel==0?1.25f:1)*v.gain*Mathf.Clamp01(group*.1f)*(channel<5?duck:1)*(channel==0&&song=="night"?fade:1);
        }
        float nextLoopCheck;
        int previousEffects=-1,previousThreat=-1;
        void Update()
        {
            if(song=="night" && !AudioListener.pause && Application.isFocused)
            {
                var src=voices[0].src;
                if(!src.isPlaying && src.clip.loadState==AudioDataLoadState.Loaded) StartTrack();
                fade=Mathf.SmoothStep(0,1,Mathf.Min(src.time/.65f,(src.clip.length-src.time)/1.8f));
            }
            bool recover=!AudioListener.pause && Application.isFocused && Time.unscaledTime>=nextLoopCheck;
            if(recover) nextLoopCheck=Time.unscaledTime+1;
            // One-shots already receive their gain in Trigger. Only refresh them
            // on a settings change; loops keep their dynamic ducking and fades.
            int effects=PlayerProfile.P.effects,threat=PlayerProfile.P.threat;
            int count=previousEffects==effects && previousThreat==threat?5:voices.Length;
            previousEffects=effects;
            previousThreat=threat;
            for(int i=0;i<count;i++)
            {
                var v=voices[i];
                if(v.key==null) continue;
                v.src.volume=Volume(v,i);
                if(recover && v.src.loop && !v.src.isPlaying && v.src.clip.loadState==AudioDataLoadState.Loaded)
                    v.src.Play();
            }
        }
        void OnDestroy() { if(stage==this) stage=null; }
    }
}
