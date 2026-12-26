using UnityEngine;

namespace EscapeFromSahur
{
    // CharacterController sends contact messages to its own GameObject.
    public sealed class SwampContact : MonoBehaviour
    {
        internal Vector3 approach;
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if(hit.collider.TryGetComponent<SwampPicture>(out var frame)) frame.Dislodge();
            if(hit.collider.TryGetComponent<SwampDresser>(out var stand))
                stand.Bump(hit.normal,approach);
        }
    }
}
