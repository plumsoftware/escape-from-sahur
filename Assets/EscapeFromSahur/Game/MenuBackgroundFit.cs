using UnityEngine;
using UnityEngine.UI;
namespace EscapeFromSahur
{
    public sealed class MenuBackgroundFit : MonoBehaviour
    {
        RawImage image;
        void Awake()=>image=GetComponent<RawImage>();
        void Update()
        {
            if(!image.texture) return;
            var r=((RectTransform)transform).rect;
            float target=r.width/Mathf.Max(1,r.height);
            float source=(float)image.texture.width/image.texture.height;
            if(target>source) {float h=source/target;image.uvRect=new Rect(0,(1-h)/2,1,h);}
            else {float w=target/source;image.uvRect=new Rect(1-w,0,w,1);}
        }
    }
}
