using UnityEngine;

namespace EscapeFromSahur
{
    public sealed class SwampVoice : MonoBehaviour
    {
        AudioSource voice;
        float next;
        internal float Shout()
        {
            enabled=false;
            if(!voice || !voice.clip)return 2.4f;
            voice.Stop();
            voice.volume=PlayerProfile.P.threat*.1f;
            voice.spatialBlend=0;
            voice.pitch=.94f;
            voice.Play();
            return voice.clip.length/voice.pitch;
        }
        void Start()
        {
            var clip=Resources.Load<AudioClip>("SahurCall");
            if(!clip) { enabled=false; return; }
            voice=gameObject.AddComponent<AudioSource>();
            voice.clip=clip;
            voice.playOnAwake=false;
            // Keep a 2D layer audible even beyond the spatial range.
            voice.spatialBlend=.5f;
            voice.rolloffMode=AudioRolloffMode.Linear;
            voice.maxDistance=40f;
            voice.dopplerLevel=0;
            next=Time.time+Random.Range(10,19);
        }
        void Update()
        {
            voice.volume=PlayerProfile.P.threat*.075f;
            if(Time.timeScale==0 || AudioListener.pause || Time.time<next || voice.isPlaying) return;
            voice.Play();
            next=Time.time+Random.Range(37,76);
        }
    }
}
