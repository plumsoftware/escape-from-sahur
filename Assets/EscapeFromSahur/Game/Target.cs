using UnityEngine;

namespace EscapeFromSahur
{
    public sealed class Target : MonoBehaviour
    {
        public string kind;
        public GameObject indicator;
        public float angle, goal;
        public bool moving;
        public Vector3 home;
        public Rigidbody body;
        public bool airborne;

        public void Swing(float dt, bool quiet)
        {
            float next = Mathf.MoveTowards(angle, goal, 95 * dt / (quiet ? 1.6f : .55f));
            var hinge = transform.parent;
            var rotation = hinge.parent.rotation * Quaternion.Euler(0, next, 0);
            if (Physics.CheckBox(hinge.position + rotation * Vector3.right * .61f,
                new Vector3(.61f, 1.24f, .05f), rotation, LayerMask.GetMask("Player", "Interactable", "Enemy")))
            {
                moving = false;
                return;
            }
            angle = next;
            hinge.localRotation = Quaternion.Euler(0, angle, 0);
            moving = angle != goal && !quiet;
        }

        void Update()
        {
            if (moving) Swing(Time.deltaTime, false);
            if (body && transform.position.y < -5)
            {
                body.linearVelocity = body.angularVelocity = Vector3.zero;
                body.position = home;
                Debug.Log("Возврат предмета " + kind);
            }
        }

        public static event System.Action<Vector3,float> Noise;
        internal static bool CanImpact { get; private set; }
        public static void Sound(Vector3 point,float radius) => Noise?.Invoke(point,radius);
        public void Emit(float radius) => Sound(transform.position, radius);
        void OnCollisionEnter(Collision collision)
        {
            if (!airborne) return;
            airborne = false;
            CanImpact=kind=="can";
            SoundStage.Play(CanImpact?"World.can_bounce":"World.item_drop",transform.position);
            try { Emit(CanImpact?12:8); }
            finally { CanImpact=false; }
        }
    }
}
