using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NightHunt.Editor
{
    internal static class ManorBuilder
    {
        const string Folder = "Assets/NightHunt/Generated/Materials";
        static readonly Dictionary<string, Material> palette = new();
        static Material Paint(string hex)
        {
            if (palette.TryGetValue(hex, out var mat)) return mat;
            string path = Folder + "/M" + hex + ".mat";
            mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                if (File.Exists(path)) throw new IOException(path);
                ColorUtility.TryParseHtmlString("#" + hex, out var color);
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
                mat.SetFloat("_Smoothness", .12f);
                AssetDatabase.CreateAsset(mat, path);
            }
            return palette[hex] = mat;
        }

        static Transform Group(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static GameObject Box(Transform parent, string name, float x,float y,float z,
            float w,float h,float d,string color, bool solid = true)
        {
            var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name = name;
            o.layer = LayerMask.NameToLayer("World");
            o.transform.SetParent(parent, false);
            o.transform.localPosition = new Vector3(x,y,z);
            o.transform.localScale = new Vector3(w,h,d);
            o.GetComponent<Renderer>().sharedMaterial = Paint(color);
            o.GetComponent<Collider>().enabled = solid;
            return o;
        }

        static void Wall(Transform room, Vector3 pos, bool vertical, float length, string edge, string tint)
        {
            var wall = Group(room, edge ?? "Exterior", pos);
            if (vertical) wall.localRotation = Quaternion.Euler(0,-90,0);
            if (edge == null)
            {
                Box(wall,"Wall",0,1.59f,0,length,3.18f,.25f,tint);
                return;
            }
            float side = (length - 1.25f)/2;
            foreach (int sign in new[]{-1,1})
            {
                float x = sign * (.625f + side/2);
                Box(wall,"Wall",x,1.59f,0,side,3.18f,.14f,tint);
                Box(wall,"Trim",x,.83f,0,side,.07f,.17f,"503D33");
                Box(wall,"Frame",sign*.66f,1.275f,0,.07f,2.55f,.21f,"44322B");
            }
            Box(wall,"Header",0,2.865f,0,1.25f,.63f,.14f,tint);
            var hinge = Group(wall,"Hinge",new Vector3(-.615f,1.27f,0));
            var door = Box(hinge,"Door",.61f,0,0,1.22f,2.52f,.065f,"784D34");
            door.AddComponent<Target>().kind = "door";
            foreach (int sign in new[]{-1,1})
            {
                Box(hinge,"Handle",1.04f,-.2f,sign*.066f,.2f,.055f,.08f,"F5BE59",false);
                Box(hinge,"Panel",.61f,.48f,sign*.035f,.88f,.94f,.012f,"966444",false);
            }
        }

        static void Stair(Transform room, float offset)
        {
            var s = Group(room,"Stair",new Vector3(-2.15f,0,offset));
            for (int flight=0;flight<2;flight++)
            {
                var run = Group(s,"Flight"+flight,new Vector3(flight*2.8f,flight*1.7f,flight==0 ? -.725f : .725f));
                if (flight==1) run.localRotation = Quaternion.Euler(0,180,0);
                for (int i=0;i<10;i++)
                    Box(run,"Tread",.14f+i*.28f,.17f*i+.08f,0,.28f,.18f,1.35f,"956E4A",false);
                var ramp = Box(run,"Slope",1.45f,.765f,0,3.276f,.2f,1.35f,"503D33");
                ramp.transform.localRotation = Quaternion.Euler(0,0,31.264f);
                ramp.GetComponent<Renderer>().enabled = false;
            }
            Box(s,"Landing",3.55f,1.59f,0,1.5f,.22f,2.9f,"956E4A");
            Box(s,"Divider",1.4f,1.7f,0,2.8f,3.4f,.09f,"413932");
            foreach (int sign in new[]{-1,1})
                Box(s,"Guard",2.15f,2.2f,sign*1.45f,4.3f,4.4f,.09f,"50443E");
            Box(s,"End",4.3f,2.2f,0,.09f,4.4f,2.9f,"50443E");
            Box(s,"Rail",0,3.9f,-.725f,.08f,1,1.45f,"674730");
        }

        internal static void Build(Transform root, Catalog catalog)
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            palette.Clear();
            var rooms = new Dictionary<string,Transform>();
            foreach (var r in catalog.rooms)
            {
                var c = r.center;
                var t = rooms[r.id] = Group(root,r.id+" "+r.name,new Vector3(c[0],c[1],c[2]));
                var tint = r.id[0]=='U' ? "BEA486" : r.id[0]=='G' ? "759B90" : "788496";
                const string floor = "675445";
                bool upper = r.id=="U2" || r.id=="G5";
                bool stairs = upper || r.id=="G2" || r.id=="B5";
                float z = c[2]>6 ? .8f : -.8f;
                if (upper)
                {
                    foreach (int sign in new[]{-1,1})
                    {
                        Box(t,"Floor",sign*3.075f,-.11f,0,1.85f,.22f,6,floor);
                        float width = 1.55f-sign*z;
                        Box(t,"Floor",0,-.11f,sign*(3-width/2),4.3f,.22f,width,floor);
                    }
                }
                else Box(t,"Floor",0,-.11f,0,8,.22f,6,floor);
                if (r.id[0]=='U') Box(t,"Roof",0,3.29f,0,8,.22f,6,"968777");
                if (r.id=="G2" || r.id=="B5") Stair(t,z);
                if (r.id=="G6")
                {
                    Box(t,"Sill",0,.44f,-3,8,.88f,.25f,tint);
                    Box(t,"Lintel",0,2.84f,-3,8,.68f,.25f,tint);
                    foreach (int side in new[]{-1,1})
                        Box(t,"Pier",side*3,1.69f,-3,2,1.62f,.25f,tint);
                    Box(t,"Glass",0,1.69f,-3,4,1.62f,.09f,tint).GetComponent<Renderer>().enabled=false;
                }
                else Wall(t,new Vector3(0,0,Mathf.Sign(z)*3),false,8,null,tint);
                if (c[0]!=12) Wall(t,new Vector3(c[0]<12?-4:4,0,0),true,6,null,tint);
                var lamp = Group(t,"Lamp",new Vector3(stairs?-2.9f:0,2.72f,0)).gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 6;
                lamp.intensity = 4;
                lamp.color = r.id=="G3" ? new Color(.45f,.8f,1) : new Color(1,.79f,.54f);
                if (stairs) continue;
                Box(t,"Shelf",-2.5f,.4f,1.8f,1.15f,.8f,.7f,"60412D");
                Box(t,"Chest",2.5f,.4f,-1.8f,1.15f,.8f,.7f,"60412D");
                if (System.Array.IndexOf(catalog.hides,r.id)>=0)
                    Box(t,"Wardrobe",3.28f,1.12f,2.2f,1.1f,2.24f,.82f,"48352F");
                if (r.id=="U1" || r.id=="U4")
                {
                    Box(t,"Bed",-2.5f,.24f,-1.8f,2.2f,.48f,1.1f,"887462");
                    Box(t,"Pillow",-3.22f,.55f,-1.8f,.56f,.14f,.92f,"D8CDAE");
                }
            }
            foreach (var edge in catalog.edges)
            {
                var ids = edge.Split(':');
                var a = rooms[ids[0]];
                Vector3 delta = rooms[ids[1]].position-a.position;
                if (delta.y!=0) continue;
                Wall(a,delta/2,delta.x!=0,delta.x!=0?6:8,edge,ids[0][0]=='U'?"BEA486":ids[0][0]=='G'?"759B90":"788496");
            }
            foreach (var site in catalog.sites)
            {
                if (site.id=="pump" || site.id=="lock") continue;
                var room = rooms[site.rooms[0]];
                float side = room.position.z>6 ? 1 : -1;
                var o = Box(room,site.id,site.id=="dock"?-1.25f:0,1.35f,side*2.61f,1.4f,.94f,.34f,
                    site.id=="clue"?"F6E1A3":"3589A3");
                o.AddComponent<Target>().kind = site.id;
                Box(room,"Indicator",o.transform.localPosition.x,1.6f,side*2.42f,1.07f,.11f,.05f,"F9BA49",false);
            }
            Box(root,"Water",20,-.78f,-18,60,.2f,36,"193848",false);
            var boat=Group(root,"RescueBoat",new Vector3(20,-.35f,-2));
            Box(boat,"Hull",0,0,0,3.8f,.72f,1.7f,"B15A31",false);
            Box(boat,"Cabin",.45f,.86f,0,1.7f,1.1f,1.2f,"E7CF98",false);
            Box(boat,"Windshield",.45f,1, .61f,1.42f,.52f,.05f,"294A5E",false);
            Box(boat,"Beacon",.45f,1.55f,0,.24f,.28f,.24f,"FFB126",false);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.65f,.68f,.73f);
        }
    }
}
