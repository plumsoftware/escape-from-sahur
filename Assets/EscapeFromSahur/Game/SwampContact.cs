using UnityEngine;

namespace EscapeFromSahur
{
    // CharacterController sends contact messages to its own GameObject.
    public sealed class SwampContact : MonoBehaviour
    {
        internal Vector3 approach;
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var body=hit.collider.attachedRigidbody;
            if(body && !body.isKinematic && body.TryGetComponent<SwampImpact>(out var metal) && !metal.picture)
            {
                var push=Vector3.ProjectOnPlane(approach,Vector3.up);
                body.AddForceAtPosition(push*26,hit.point,ForceMode.Force);
            }
            if(hit.collider.TryGetComponent<SwampPicture>(out var frame)) frame.Dislodge();
            if(hit.collider.TryGetComponent<SwampDresser>(out var stand))
                stand.Bump(hit.normal,approach);
        }
    }
}
