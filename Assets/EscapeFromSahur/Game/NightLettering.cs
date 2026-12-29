using UnityEngine;

namespace EscapeFromSahur
{
    // Title.png is a hand-painted logo. Draw the missing Cyrillic letters and
    // numerals with tapered, dry strokes once per scene.
    internal static class NightLettering
    {
        static Texture2D gameLabel,adLabel;
        internal static Texture2D Loading(bool ad)
        {
            if(ad)return adLabel?adLabel:adLabel=Make(0,"ЗАГРУЗКА РЕКЛАМЫ");
            return gameLabel?gameLabel:gameLabel=Make(0,"ЗАГРУЗКА ИГРЫ");
        }

        internal static Texture2D Make(int night,string caption=null,int total=5)
        {
            int width=caption==null?924:caption.Length*77+40;
            const int height=190;
            var pixels=new Color32[width*height];
            var random=new System.Random(179);
            int x=106;
            float scale=.79f;
            void Stroke(params int[] points)
            {
                for(int i=2;i<points.Length;i+=2)
                {
                    Vector2 a=new(points[i-2],points[i-1]),b=new(points[i],points[i+1]);
                    int length=Mathf.CeilToInt(Vector2.Distance(a,b));
                    for(int j=0;j<=length;j++)
                    {
                        float t=j/(float)length;
                        var p=Vector2.Lerp(a,b,t)*scale+Vector2.up*(70*(1-scale));
                        float r=5.8f+Mathf.Sin((x+p.y)*.083f)+.6f*Mathf.Cos(p.x*.31f);
                        if(i==points.Length-2) r*=1-.76f*Mathf.Pow(t,7);
                        int cx=x+Mathf.RoundToInt(p.x+5-.07f*p.y),cy=height-25-Mathf.RoundToInt(p.y);
                        for(int v=-8;v<=8;v++)
                        for(int u=-8;u<=8;u++)
                        {
                            if(u*u+v*v>r*r+random.Next(-12,10)) continue;
                            int index=(cy+v)*width+cx+u;
                            byte ink=(byte)random.Next(184,250);
                            pixels[index]=new Color32(ink,ink,ink,255);
                        }
                    }
                }
            }
            void Digit(int n)
            {
                switch(n)
                {
                    case 1:Stroke(6,34,44,0,45,144);break;
                    case 2:Stroke(0,30,10,9,33,0,58,8,66,29,59,54,1,137,72,134);break;
                    case 3:Stroke(0,12,25,1,52,5,64,22,57,51,28,66,53,70,68,91,64,119,42,137,16,134,-2,119);break;
                    case 4:Stroke(48,0,0,94,75,92);Stroke(55,23,56,145);break;
                    case 5:Stroke(71,0,7,3,4,64,26,54,50,59,66,81,62,116,43,137,14,134,-1,118);break;
                    case 6:Stroke(62,1,29,18,8,52,2,95,11,126,34,140,58,129,69,101,58,76,35,67,5,85);break;
                }
            }
            Texture2D Finish()
            {
                var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
                texture.wrapMode=TextureWrapMode.Clamp;
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                return texture;
            }
            if(caption!=null)
            {
                x=23;
                scale=.86f;
                foreach(char ch in caption)
                {
                    switch(ch)
                    {
                        case 'З':Digit(3);break;
                        case 'А':Stroke(0,144,31,2,68,144);Stroke(13,93,56,90);break;
                        case 'Г':Stroke(2,144,4,0,70,2);break;
                        case 'Р':Stroke(3,144,4,0,44,0,66,16,63,53,43,72,3,73);break;
                        case 'У':Stroke(0,1,34,81);Stroke(69,0,12,145);break;
                        case 'К':Stroke(4,0,3,146);Stroke(69,0,6,79);Stroke(28,55,70,143);break;
                        case 'И':Stroke(1,0,3,138,67,0,67,141);break;
                        case 'Ы':Stroke(2,0,2,142,31,142,45,129,46,93,34,76,2,73);Stroke(68,0,68,144);break;
                        case 'Е':Stroke(68,1,5,0,2,141,68,143);Stroke(4,69,55,66);break;
                        case 'Л':Stroke(0,143,12,131,20,2,64,0,68,145);break;
                        case 'М':Stroke(0,144,4,0,34,86,67,0,69,145);break;
                    }
                    x+=77;
                }
                return Finish();
            }
            Stroke(3,0,1,144);Stroke(68,-3,66,141);Stroke(-3,68,73,63);
            x+=75;
            Stroke(37,0,16,6,3,34,0,80,7,117,24,137,45,135,63,111,70,63,64,19,51,3,29,0);
            x+=77;
            Stroke(1,1,2,47,14,67,39,69,66,51);Stroke(67,-2,65,146);
            x+=76;
            Stroke(2,-4,1,138,39,135,63,120,67,91,54,73,30,67,1,70);
            x+=108;
            scale=1;
            Digit(night);
            x+=121;
            scale=.79f;
            Stroke(1,0,3,138,67,0,67,141);
            x+=76;
            Digit(3);
            x+=108;
            scale=1;
            Digit(total);
            return Finish();
        }
    }
}
