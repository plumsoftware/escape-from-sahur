using UnityEngine;

namespace EscapeFromSahur
{
    public sealed class SwampVoice : MonoBehaviour
    {
        AudioSource voice;
        float next;
        void Start()
        {
            var clip=Resources.Load<AudioClip>("SahurCall");
            if(!clip) { enabled=false; return; }
            voice=gameObject.AddComponent<AudioSource>();
            voice.clip=clip;
            voice.playOnAwake=false;
            voice.spatialBlend=.86f;
            voice.rolloffMode=AudioRolloffMode.Linear;
            voice.maxDistance=23;
            voice.dopplerLevel=0;
            next=Time.time+Random.Range(10,19);
        }
        void Update()
        {
            voice.volume=PlayerProfile.P.threat*.075f;
            if(Time.timeScale==0 || Time.time<next || voice.isPlaying) return;
            voice.Play();
            next=Time.time+Random.Range(37,76);
        }
    }
}
