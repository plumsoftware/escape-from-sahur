using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeFromSahur
{
    public sealed class Bootstrap : MonoBehaviour
    {
        public string frontend;
        void Start() => ScreenTransition.Open(gameObject,frontend);
    }
}
