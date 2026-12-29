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
            if(impact<.15f)return;
            var push=-Vector3.ProjectOnPlane(normal,Vector3.up).normalized;
            var tilt=Vector3.Cross(Vector3.up,push);
            var table=GetComponent<Rigidbody>();
            table.isKinematic=false;
            table.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            table.AddForce(push*(.65f+.22f*impact),ForceMode.VelocityChange);
            table.AddTorque(tilt*4.8f,ForceMode.VelocityChange);
            vase.isKinematic=false;
            vase.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            vase.AddForce(push*(1.4f+impact*.45f)+Vector3.up*.8f,ForceMode.VelocityChange);
            vase.AddTorque(tilt*6,ForceMode.VelocityChange);
        }
    }
}
