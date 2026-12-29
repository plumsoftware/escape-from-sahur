using UnityEngine;

namespace EscapeFromSahur
{
    public sealed class SwampImpact : MonoBehaviour
    {
        internal bool picture;
        float nextImpact;
        void OnCollisionEnter(Collision collision)
        {
            if(Time.time<nextImpact || collision.contactCount==0 || collision.relativeVelocity.sqrMagnitude<.49f) return;
            var hit=collision.GetContact(0);
            if(Mathf.Abs(Vector3.Dot(collision.relativeVelocity,hit.normal))<.45f) return;
            nextImpact=Time.time+.45f;
            var patrol=GetComponentInParent<SwampPatrol>();
            if(patrol) patrol.Hear(hit.point,picture?18:14,true);
            SoundStage.Play(picture?"Amb.portrait_fall":"World.item_drop",hit.point);
            if(picture || (!TryGetComponent<SwampDresser>(out _) && collision.relativeVelocity.sqrMagnitude>6.25f))
                SoundStage.Play("Amb.glass_rattle",hit.point);
        }
    }
}
