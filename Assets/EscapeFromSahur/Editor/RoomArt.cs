using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace EscapeFromSahur.Editor
{
    internal static partial class ManorBuilder
    {
        static void Dress(Transform root,Dictionary<string,Transform> rooms)
        {
            foreach(var pair in rooms)
            {
                var t=pair.Value;
                string id=pair.Key;
                int side=t.position.z>6?1:-1;
                bool stair=id=="U2" || id=="G2" || id=="B5" || id=="G5";
                var m=new Scenery();
                var lamp=t.Find("Lamp").localPosition;
                m.Turn(0,lamp.x,3.012f,0,.022f,.022f,.335f,8);
                m.Turn(6,lamp.x,2.911f,0,.264f,.069f,.187f,16);
                m.Turn(5,lamp.x,2.816f,0,.108f,.14f,.094f,12);
                for(int s=-1;s<=1;s+=2)
                {
                    if(s==side) m.Slab(14,0,.078f,s*2.868f,7.77f,.156f,.04f);
                    if(s!=side)
                    {
                        foreach(int j in new[]{-1,1})
                            m.Slab(14,j*2.32f,.082f,s*2.908f,3.32f,.164f,.035f);
                    }
                }
                if(id!="G6")
                {
                    m.Slab(id[0]=='B'?11:2,0,.68f,side*2.867f,7.73f,.045f,.017f);
                    for(int i=0;i<8;i++) m.Slab(5,-3.3f,.23f+i*.108f,side*2.846f,i%2==0?.23f:.115f,.016f,.016f);
                }
                if(!stair)
                {
                    for(int i=-3;i<=3;i++)
                        for(int j=-2;j<=2;j++)
                            m.Slab(id[0]=='B'?13:id[0]=='U'?12:6,i,.002f,j,.115f,.003f,.115f,0,45);
                    foreach(int s in new[]{-1,1})
                    {
                        for(int i=0;i<3;i++)
                        {
                            m.Slab(2,s*2.5f,.149f+i*.242f,-s*1.438f,1.072f,.208f,.029f);
                            m.Slab(4,s*2.5f,.149f+i*.242f,-s*1.41f,.242f,.03f,.032f);
                        }
                    }
                    if(t.Find("Wardrobe"))
                    {
                        for(int i=0;i<2;i++)
                        {
                            m.Slab(2,3.021f+i*.515f,1.12f,1.781f,.49f,2.13f,.023f);
                            m.Slab(14,3.021f+i*.515f,1.36f,1.761f,.397f,1.414f,.02f);
                            for(int j=0;j<5;j++) m.Slab(0,3.021f+i*.515f,1.72f+j*.059f,1.746f,.302f,.023f,.015f);
                        }
                        m.Slab(4,3.273f,1.09f,1.732f,.074f,.271f,.042f);
                        m.Slab(3,3.28f,2.227f,2.2f,1.21f,.112f,.91f);
                    }
                    if(id=="U1" || id=="U4")
                    {
                        m.Slab(6,-2.14f,.485f,-1.8f,1.44f,.055f,1.126f);
                        for(int i=0;i<6;i++) m.Slab(7,-2.61f+i*.196f,.52f,-1.8f,.028f,.018f,1.13f);
                        for(int i=0;i<5;i++) m.Slab(13,-3.61f,.48f,-2.24f+i*.22f,.035f,.94f,.035f);
                        m.Slab(13,-3.61f,.952f,-1.8f,.042f,.044f,1.052f);
                    }
                    if(id=="U5") m.Slab(11,0,.012f,0,2.42f,.018f,5.755f);
                    if(id=="U3" || id=="U6" || id=="G1" || id=="G4" || id=="B3" || id=="B6")
                    {
                        for(int row=0;row<3;row++)
                        {
                            float y=1.31f+row*.43f;
                            m.Slab(2,-2.17f,y,side*2.7f,1.65f,.052f,.34f);
                            for(int i=0;i<8;i++)
                            {
                                int c=(row*3+i*5+id[1])%14;
                                if(id[0]=='G') m.Turn(5,-2.8f+i*.18f,y+.112f,side*2.691f,.054f,.074f,.146f,8);
                                else m.Slab(c,-2.77f+i*.161f,y+.19f,side*2.715f,.134f,.284f+.034f*(c%3),.15f);
                            }
                        }
                    }
                    if(id[0]=='B')
                    {
                        for(int i=0;i<3;i++)
                            m.Turn(i==1?11:13,-2.1f+i*.23f,2.89f,0,.084f,.084f,5.76f,8,1,90);
                        if(id=="B1")
                        {
                            m.Turn(13,2.6f,1.1f,2.29f,.42f,.42f,2.16f,16);
                            for(int i=0;i<3;i++) m.Turn(11,2.6f,.37f+.68f*i,2.29f,.435f,.435f,.076f,16);
                        }
                    }
                    if(id=="G1" || id=="G4")
                    {
                        m.Slab(7,-2.63f,.535f,-2.43f,1.78f,1.07f,.71f);
                        m.Slab(5,-2.63f,1.09f,-2.43f,1.85f,.06f,.75f);
                        for(int i=0;i<3;i++) m.Turn(0,-3.18f+i*.55f,1.129f,-2.43f,.217f,.201f,.029f);
                        for(int i=0;i<4;i++) m.Turn(1,-3.16f+i*.32f,.84f,-2.062f,.059f,.059f,.062f,10,1,90);
                        var block=Group(t,"Counter",new Vector3(-2.63f,.535f,-2.43f));
                        block.gameObject.layer=LayerMask.NameToLayer("World");
                        block.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.78f,1.07f,.71f);
                    }
                }
                if(id=="G2" || id=="U5" || id=="U3")
                {
                    float z=side*2.818f;
                    m.Slab(14,1.12f,1.83f,z,1.03f,1.18f,.08f);
                    m.Slab(5,1.12f,1.83f,z-side*.051f,.921f,1.085f,.033f);
                    m.Slab(8,1.12f,1.84f,z-side*.075f,.806f,.956f,.02f);
                    m.Slab(10,1.1f,1.91f,z-side*.09f,.12f,.612f,.02f);
                    m.Slab(11,1.1f,2.19f,z-side*.103f,.233f,.114f,.02f);
                }
                if(id=="G6")
                {
                    for(int i=-2;i<=2;i++) m.Slab(0,i*.99f,1.71f,-2.92f,.047f,1.66f,.058f);
                    m.Slab(0,0,2.07f,-2.92f,4,.034f,.058f);
                }
                Furnish(m,t,id,side);
                m.Finish(t,"Fittings",Vector3.zero);
            }

            foreach(var target in root.GetComponentsInChildren<Target>())
            {
                var t=target.transform;
                if(target.kind=="door")
                {
                    var hinge=t.parent;
                    var m=new Scenery();
                    foreach(int side in new[]{-1,1})
                    {
                        m.Slab(6,.61f,.614f,side*.056f,.54f,.25f,.024f);
                        m.Slab(5,.61f,.614f,side*.071f,.436f,.028f,.01f);
                        m.Slab(4,1.04f,-.2f,side*.047f,.079f,.25f,.022f);
                        for(int j=0;j<3;j++) m.Slab(1,.31f+j*.298f,-.61f,side*.04f,.252f,.828f,.024f);
                    }
                    m.Finish(hinge,"Enamel",Vector3.zero);
                    continue;
                }
                if(target.kind=="hide" || target.kind=="note" || target.kind=="net") continue;
                var panel=new Scenery();
                bool water=target.kind=="pump" || target.kind=="lock";
                panel.Slab(0,0,0,0,1.34f,.85f,.04f);
                panel.Slab(water?15:9,0,.345f,.026f,1.23f,.093f,.015f);
                if(water)
                {
                    for(int j=0;j<8;j++)
                    {
                        float a=j*Mathf.PI/4;
                        panel.Slab(15,-.32f+.224f*Mathf.Cos(a),-.035f+.224f*Mathf.Sin(a),.079f,.056f,.212f,.078f,j*45);
                    }
                    for(int i=0;i<3;i++) panel.Slab(11,-.32f,-.035f,.063f,.45f,.045f,.042f,i*60);
                    panel.Turn(5,.294f,.042f,.056f,.193f,.193f,.053f,16,1,90);
                    panel.Slab(11,.294f,.046f,.092f,.027f,.268f,.018f,40);
                    for(int j=0;j<2;j++) panel.Turn(13,.162f+j*.294f,-.26f,.059f,.075f,.075f,.084f,6,1,90);
                }
                else
                {
                    for(int j=0;j<3;j++)
                    {
                        panel.Slab(5,-.05f+j*.213f,.074f,.041f,.171f,.26f,.055f);
                        panel.Turn(13,-.05f+j*.213f,-.228f,.067f,.065f,.065f,.115f,10,1,90);
                    }
                    panel.Slab(9,-.397f,-.05f,.057f,.034f,.432f,.041f);
                    foreach(int s in new[]{-1,1}) panel.Slab(9,-.397f+s*.084f,.084f,.057f,.032f,.255f,.042f,-s*42);
                    for(int i=0;i<14;i++) panel.Slab(9,-.581f+i*.031f,-.301f+.033f*Mathf.Sin(i*.8f),.055f,.036f,.039f,.02f);
                }
                float face=t.position.z>6?-1:1;
                var mechanism=panel.Finish(t.parent,"Console",t.localPosition+Vector3.forward*face*.194f);
                if(face<0) mechanism.localRotation=Quaternion.Euler(0,180,0);
                if(target.kind=="panel" || target.kind=="radio" || water)
                {
                    var fixture=new Scenery();
                    fixture.Slab(4,0,0,0,.135f,.062f,.042f);
                    fixture.Slab(5,0,0,.024f,.09f,.033f,.02f);
                    var indicator=fixture.Finish(mechanism,"Installed",new Vector3(.554f,.342f,.055f));
                    target.indicator=indicator.gameObject;
                    indicator.gameObject.SetActive(false);
                }
            }
            var shore=new Scenery();
            for(int i=0;i<27;i++)
            {
                float height=2.3f+Mathf.Sin(i*7.34f);
                shore.Slab(8,-18+i*1.5f,height/2,-16,1.54f,height,2);
                for(int j=0;j<5;j++)
                    shore.Slab(9,-12+i*1.53f,-.659f,-1.7f-j*2.51f+Mathf.Sin(i+j),.27f+.2f*Mathf.Sin(i*2),.012f,.026f);
            }
            shore.Finish(root,"Shore",Vector3.zero);
            var boat=root.Find("RescueBoat");
            var detail=new Scenery();
            for(int j=0;j<7;j++) detail.Slab(0,-1.7f+j*.56f,.594f,.81f,.029f,.51f,.029f);
            detail.Slab(5,0,.84f,.81f,3.55f,.038f,.04f);
            detail.Slab(5,.45f,1.42f,0,1.91f,.08f,1.4f);
            detail.Turn(13,-.78f,1.17f,0,.035f,.023f,1.69f);
            detail.Slab(11,-.54f,1.855f,0,.49f,.284f,.018f);
            detail.Finish(boat,"Launch",Vector3.zero);
            RenderSettings.fog=true;
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=new Color(.144f,.211f,.266f);
            RenderSettings.fogStartDistance=9;
            RenderSettings.fogEndDistance=26;
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>())
            {
                if(renderer.GetComponentInParent<Target>() || renderer.transform.IsChildOf(boat) ||
                    renderer.transform.parent.name=="Hinge" || renderer.transform.parent.name=="Net" ||
                    renderer.transform.parent.name=="Grate" || !renderer.enabled) continue;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.ContributeGI|StaticEditorFlags.BatchingStatic);
            }
        }

        static void Furnish(Scenery m,Transform t,string id,int side)
        {
            void Block(string name,Vector3 position,Vector3 size)
            {
                var part=Group(t,name,position);
                part.gameObject.layer=LayerMask.NameToLayer("World");
                part.gameObject.AddComponent<BoxCollider>().size=size;
            }
            if(id=="U1" || id=="U4")
            {
                m.Slab(3,-3.39f,.68f,-.864f,.52f,.06f,.47f);
                foreach(int s in new[]{-1,1}) m.Slab(2,-3.39f+.19f*s,.32f,-.864f,.05f,.65f,.38f);
                m.Turn(4,-3.39f,.89f,-.864f,.035f,.035f,.384f);
                m.Turn(5,-3.39f,1.145f,-.864f,.212f,.102f,.254f);
                Block("Nightstand",new Vector3(-3.39f,.35f,-.864f),new Vector3(.53f,.7f,.48f));
            }
            if(id=="U6" || id=="B3" || id=="U3")
            {
                float z=-1.88f;
                m.Slab(3,-2.61f,.84f,z,1.71f,.108f,.86f);
                foreach(int s in new[]{-1,1}) m.Slab(2,-2.61f+s*.763f,.402f,z,.114f,.8f,.78f);
                m.Slab(6,-2.61f,.414f,z+.66f,.638f,.146f,.62f);
                m.Slab(6,-2.61f,.83f,z+.92f,.65f,.835f,.12f);
                foreach(int s in new[]{-1,1}) m.Slab(1,-2.61f+s*.263f,.201f,z+.66f,.065f,.4f,.55f);
                Block("Desk",new Vector3(-2.61f,.44f,z),new Vector3(1.71f,.88f,.86f));
                Block("Chair",new Vector3(-2.61f,.6f,z+.66f),new Vector3(.65f,1.2f,.64f));
            }
            if(id=="G1")
            {
                m.Slab(5,3.44f,1,-2.26f,.74f,2,.75f);
                m.Slab(13,3.44f,1.4f,-1.871f,.73f,.023f,.015f);
                m.Slab(1,3.16f,1.13f,-1.85f,.044f,.307f,.057f);
                Block("Fridge",new Vector3(3.44f,1,-2.26f),new Vector3(.74f,2,.75f));
            }
            if(id=="G2")
            {
                m.Slab(1,-2.47f,1.45f,2.72f,.45f,.68f,.18f);
                m.Turn(5,-2.47f,1.41f,2.595f,.127f,.127f,.064f,10,1,90);
                m.Slab(0,-2.79f,1.46f,2.578f,.097f,.452f,.12f);
                foreach(int s in new[]{-1,1}) m.Slab(0,-2.76f,1.46f+s*.22f,2.578f,.18f,.128f,.15f);
            }
            if(id=="G3" || id=="B4")
            {
                m.Turn(1,-1.22f,2.13f,side*2.821f,.365f,.365f,.08f,16,1,90);
                m.Turn(5,-1.22f,2.13f,side*2.764f,.327f,.327f,.055f,16,1,90);
                m.Slab(1,-1.22f,2.26f,side*2.717f,.022f,.26f,.015f);
                m.Slab(1,-1.12f,2.13f,side*2.716f,.21f,.028f,.018f);
            }
        }
    }
}
