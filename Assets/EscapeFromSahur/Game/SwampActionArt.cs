using UnityEngine;

namespace EscapeFromSahur
{
    public sealed partial class SwampWalk
    {
        // Draw in a 64-unit square inside the actual touch target.
        static void ActionSymbol(Rect box,ActionArt art)
        {
            var original=GUI.matrix;
            GUI.matrix=original*Matrix4x4.TRS(new Vector3(box.x,box.y,0),Quaternion.identity,Vector3.one*(box.width/64));
            var ink=MenuVisuals.Paper;
            var gold=MenuVisuals.Gold;
            void Bar(float x,float y,float w,float h)=>Fill(new Rect(x,y,w,h),ink);
            void Dot(float x,float y,float d)
            {
                GUI.color=ink;
                GUI.DrawTexture(new Rect(x-d/2,y-d/2,d,d),MenuVisuals.Disc.texture);
                GUI.color=Color.white;
            }
            void Stroke(float x,float y,float dx,float dy,bool accent=false)
            {
                var old=GUI.matrix;
                GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.Euler(0,0,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg),Vector3.one);
                Fill(new Rect(0,-2.1f,Mathf.Sqrt(dx*dx+dy*dy),4.2f),accent?gold:ink);
                GUI.matrix=old;
            }
            void Arrow(float x,float y,int sign)
            {
                Stroke(x,y,sign*20,0,true);
                Stroke(x+sign*20,y,-sign*8,-8,true);
                Stroke(x+sign*20,y,-sign*8,8,true);
            }
            switch(art)
            {
                case ActionArt.Standing:
                    Dot(32,9,13);
                    Bar(28,18,8,19);
                    Stroke(29,20,-11,15);Stroke(35,20,11,15);
                    Stroke(31,35,-8,23);Stroke(33,35,8,23);
                    break;
                case ActionArt.Crouching:
                    Dot(39,16,13);
                    Stroke(33,24,-13,15);Stroke(36,26,-13,15);
                    Stroke(33,25,7,9);Stroke(39,34,14,-4);
                    Stroke(21,40,19,3);Stroke(40,42,-5,14);
                    Stroke(20,39,7,15);Stroke(28,54,-15,0);
                    Stroke(34,56,11,0);
                    break;
                case ActionArt.Enter:
                case ActionArt.Exit:
                    Bar(4,6,4,52);Bar(4,6,23,4);Bar(4,54,23,4);Bar(23,6,4,13);
                    Dot(35,16,11);Stroke(35,24,-3,15);Stroke(32,39,-10,15);
                    Stroke(32,39,12,5);Stroke(44,44,4,12);Stroke(34,26,-11,6);
                    Arrow(art==ActionArt.Exit?40:60,29,art==ActionArt.Exit?1:-1);
                    break;
                case ActionArt.Pin:
                    Bar(12,5,40,5);Bar(12,5,4,54);Bar(48,5,4,54);Bar(12,55,40,4);
                    Fill(new Rect(21,14,22,6),gold);
                    for(int i=0;i<9;i++)Dot(22+i%3*10,28+i/3*10,5);
                    break;
                case ActionArt.Key:
                    Dot(18,30,26);GUI.color=MenuVisuals.Crimson;
                    GUI.DrawTexture(new Rect(12,24,12,12),MenuVisuals.Disc.texture);GUI.color=Color.white;
                    Bar(28,27,32,6);Bar(53,32,6,11);Bar(42,32,5,7);
                    break;
                case ActionArt.Read:
                    Bar(12,6,40,4);Bar(12,6,4,52);Bar(48,6,4,52);Bar(12,54,40,4);
                    for(int i=0;i<4;i++)Bar(21,17+i*9,i==3?12:22,3);
                    break;
                case ActionArt.Clock:
                    Dot(32,34,46);
                    ink=MenuVisuals.Surface;
                    Dot(32,34,37);
                    ink=MenuVisuals.Paper;
                    Stroke(32,35,0,-13);Stroke(31,34,10,5);
                    Stroke(6,15,13,-10,true);Stroke(45,5,13,10,true);
                    Stroke(20,52,-5,8);Stroke(44,52,5,8);
                    break;
                case ActionArt.Stun:
                    Stroke(40,4,-21,29,true);Stroke(18,33,26,-5,true);Stroke(44,28,-20,31,true);
                    break;
                case ActionArt.Take:
                case ActionArt.Drawer:
                    Bar(7,40,50,4);Bar(7,40,4,17);Bar(53,40,4,17);Bar(7,54,50,4);
                    Stroke(9,40,8,-14);Stroke(55,40,-8,-14);Bar(25,46,14,4);
                    int s=art==ActionArt.Take?-1:1;
                    Stroke(32,7,0,25,true);Stroke(32,s<0?7:32,10,-10*s,true);Stroke(32,s<0?7:32,-10,-10*s,true);
                    break;
                default:
                    Bar(8,5,4,54);Bar(8,5,30,4);Bar(8,55,30,4);
                    Stroke(11,8,17,6);Stroke(11,56,17,-6);Bar(26,13,4,38);Dot(21,33,5);
                    Arrow(art==ActionArt.Open?38:58,32,art==ActionArt.Open?1:-1);
                    break;
            }
            GUI.matrix=original;
        }
    }
}
