using UnityEngine;
namespace EscapeFromSahur
{
    public sealed class SwampBalloon : MonoBehaviour
    {
        internal float offset;
        void Update()
        {
            float t=Time.time+offset;
            transform.localRotation=Quaternion.Euler(3*Mathf.Sin(t),6*Mathf.Cos(.8f*t),3*Mathf.Sin(1.3f*t));
        }
    }
}
