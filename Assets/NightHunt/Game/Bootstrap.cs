using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightHunt
{
    public sealed class Bootstrap : MonoBehaviour
    {
        public string frontend;
        void Start() => ScreenTransition.Open(gameObject,frontend);
    }
}
