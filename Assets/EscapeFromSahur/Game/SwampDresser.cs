using UnityEngine;

namespace EscapeFromSahur
{
    public sealed class SwampDresser : MonoBehaviour
    {
        internal Rigidbody vase;

        internal void Bump(Vector3 normal,Vector3 velocity)
        {
            if(!vase || !vase.isKinematic || Mathf.Abs(normal.y)>.4f) return;
            float impact=-Vector3.Dot(velocity,normal);
            if(impact<3.05f) return;
            vase.isKinematic=false;
            vase.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            var outward=Vector3.ProjectOnPlane(normal,Vector3.up).normalized;
            vase.AddForce(outward*(impact*.48f)+Vector3.up*1.35f,ForceMode.VelocityChange);
            vase.AddTorque(Vector3.Cross(Vector3.up,outward)*5,ForceMode.VelocityChange);
        }
    }
}
