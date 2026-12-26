using UnityEngine;

namespace EscapeFromSahur
{
    public sealed class SwampPicture : MonoBehaviour
    {
        public void Dislodge()
        {
            var body=GetComponent<Rigidbody>();
            if(!body.isKinematic) return;
            body.isKinematic=false;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.AddForceAtPosition(-transform.forward*.55f,transform.position+transform.up*.21f,ForceMode.Impulse);
        }
    }
}
