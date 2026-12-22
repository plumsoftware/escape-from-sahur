using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EscapeFromSahur
{
    // Keep vertical swipes available to the settings list, even over a control.
    public sealed class MenuSettingSave : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal RectTransform thumb,fill;
        internal Action<int> changed;
        internal Action preview;
        internal int min,max,value;
        ScrollRect list;
        int? pointer;
        bool vertical,dragged,dirty;
        float shown;
        public void Start()
        {
            list=GetComponentInParent<ScrollRect>();
            shown=Mathf.InverseLerp(min,max,value);
            Draw();
        }
        void Draw()
        {
            thumb.anchorMin=thumb.anchorMax=new Vector2(shown,.5f);
            fill.anchorMax=new Vector2(shown,1);
        }
        void Update()
        {
            float target=Mathf.InverseLerp(min,max,value);
            float scale=pointer.HasValue && dragged && !vertical?1.18f:1;
            if(shown==target && thumb.localScale.x==scale) return;
            float dt=Time.unscaledDeltaTime;
            if(shown!=target)
            {
                shown=Mathf.MoveTowards(shown,target,dt*9);
                Draw();
            }
            thumb.localScale=Vector3.one*Mathf.MoveTowards(thumb.localScale.x,scale,dt*3);
        }
        void Pick(PointerEventData e)
        {
            var r=(RectTransform)transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(r,e.position,e.pressEventCamera,out var point)) return;
            int next=Mathf.RoundToInt(Mathf.Lerp(min,max,Mathf.InverseLerp(r.rect.xMin,r.rect.xMax,point.x)));
            if(value==next)return;
            dirty=true; value=next; changed(next);
        }
        public void OnPointerDown(PointerEventData e)
        {
            if(pointer.HasValue)return;
            pointer=e.pointerId; vertical=dragged=false;
            list.OnInitializePotentialDrag(e);
        }
        public void OnBeginDrag(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            dragged=true;
            var delta=e.position-e.pressPosition;
            vertical=Mathf.Abs(delta.y)>Mathf.Abs(delta.x);
            if(vertical)
            {
                var current=e.position;
                e.position=e.pressPosition;
                list.OnBeginDrag(e);
                e.position=current;
            }
        }
        public void OnDrag(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            if(vertical)list.OnDrag(e);else Pick(e);
        }
        public void OnPointerUp(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            if(!dragged) Pick(e);
            if(vertical)list.OnEndDrag(e);
            Finish();
        }
        public void OnEndDrag(PointerEventData e)
        {
            if(pointer==e.pointerId) OnPointerUp(e);
        }
        void Finish()
        {
            pointer=null;
            if(!dirty) return;
            dirty=false;
            PlayerProfile.P.Save();
            if(isActiveAndEnabled && Application.isFocused) preview?.Invoke();
        }
        void OnApplicationPause(bool paused) { if(paused) Finish(); }
        void OnDisable()=>Finish();
    }
}
