using UnityEngine;
namespace EscapeFromSahur
{
    public sealed class MenuSettingSave : MonoBehaviour,UnityEngine.EventSystems.IPointerUpHandler
    {
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e)=>PlayerProfile.P.Save();
        void OnDisable()=>PlayerProfile.P.Save();
    }
}
