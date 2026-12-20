using UnityEditor;
using UnityEngine;

namespace EscapeFromSahur.Editor
{
    internal static class ArtBoard
    {
        internal static void Capture(PrototypeScreen screen)
        {
            var root=screen.transform;
            var stage=new GameObject("Photo booth");
            var cam=stage.AddComponent<Camera>();
            cam.enabled=false;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.045f,.06f,.085f,0);
            cam.nearClipPlane=.025f;
            cam.fieldOfView=39;
            var item=new GameObject("Sample");
            var mf=item.AddComponent<MeshFilter>();
            item.AddComponent<MeshRenderer>().sharedMaterial=screen.finish;
            var key=new GameObject("Softbox").AddComponent<Light>();
            key.type=LightType.Directional;
            key.transform.rotation=Quaternion.Euler(38,155,0);
            key.intensity=1.35f;
            var board=new Texture2D(1024,2048,TextureFormat.RGBA32,false);
            var glass=root.Find("Glass").gameObject;
            var active=RenderTexture.active;
            bool fog=RenderSettings.fog;
            void Shot(int x,int y,int width,int height,Vector3 position,Vector3 target)
            {
                var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32);
                try
                {
                    cam.targetTexture=rt;
                    cam.aspect=(float)width/height;
                    cam.transform.position=position;
                    cam.transform.LookAt(target);
                    cam.Render();
                    RenderTexture.active=rt;
                    board.ReadPixels(new Rect(0,0,width,height),x,y,false);
                }
                finally
                {
                    RenderTexture.active=active;
                    cam.targetTexture=null;
                    RenderTexture.ReleaseTemporary(rt);
                }
            }
            try
            {
                glass.SetActive(true);
                item.SetActive(false);
                var bell=root.Find("Bell").position;
                Shot(0,0,512,512,bell+new Vector3(.49f,1.56f,1.89f),bell+Vector3.up*1.72f);
                var g=glass.transform.position;
                Shot(512,0,512,512,g+new Vector3(-.41f,1.48f,1.62f),g+Vector3.up*1.46f);
                cam.fieldOfView=63;
                Shot(0,512,960,540,new Vector3(1.05f,4.78f,7.63f),new Vector3(7.7f,4.76f,9.52f));
                item.SetActive(true);
                item.transform.position=new Vector3(0,100,0);
                item.transform.rotation=Quaternion.Euler(0,0,-24);
                RenderSettings.fog=false;
                cam.fieldOfView=36;
                for(int i=0;i<screen.props.Length;i++)
                {
                    mf.sharedMesh=screen.props[i];
                    Shot(128*i,1052,128,128,item.transform.position+new Vector3(.22f,.24f,.677f),item.transform.position);
                }
                board.Apply(false,true);
                AssetDatabase.CreateAsset(board,AssetDatabase.GenerateUniqueAssetPath("Assets/EscapeFromSahur/Generated/Interface.asset"));
                screen.data.art=board;
                EditorUtility.SetDirty(screen.data);
                AssetDatabase.SaveAssetIfDirty(screen.data);
            }
            finally
            {
                RenderSettings.fog=fog;
                glass.SetActive(false);
                Object.DestroyImmediate(key.gameObject);
                Object.DestroyImmediate(item);
                Object.DestroyImmediate(stage);
            }
        }

        [MenuItem("Escape From Sahur/Bake Manor Lighting")]
        static void Bake()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!="Assets/EscapeFromSahur/Generated/Scenes/Manor.unity" || UnityEngine.SceneManagement.SceneManager.sceneCount!=1)
            {
                Debug.LogWarning("Откройте только сцену Manor.");
                return;
            }
            if(!Lightmapping.isRunning) Lightmapping.BakeAsync();
        }
    }
}
