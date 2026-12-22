using UnityEngine;
using UnityEngine.EventSystems;
namespace EscapeFromSahur
{
    public sealed class MenuButtonMotion : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler,IPointerDownHandler,IPointerUpHandler
    {
        bool over,pressed;
        public void OnPointerEnter(PointerEventData e)=>over=true;
        public void OnPointerExit(PointerEventData e) { over=false; pressed=false; }
        public void OnPointerDown(PointerEventData e)=>pressed=true;
        public void OnPointerUp(PointerEventData e)=>pressed=false;
        void Update()
        {
            float s=pressed?.98f:over?1.012f:1;
            if(transform.localScale.x!=s)
                transform.localScale=Vector3.one*Mathf.MoveTowards(transform.localScale.x,s,Time.unscaledDeltaTime*.35f);
        }
    }
}
