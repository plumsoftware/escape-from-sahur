using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EscapeFromSahur.Editor
{
    internal static class PrototypeBuilder
    {
        const string Folder = "Assets/EscapeFromSahur/Generated/Scenes";
        static readonly string[] Names = { "Boot", "Frontend", "Manor", "Results" };
        static string SceneKey(string name) => $"{Folder}/{name}";
        static string PathFor(string name) => SceneKey(name) + ".unity";

        [MenuItem("Escape From Sahur/Build Prototype")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogWarning("Выйдите из Play и режима редактирования префаба.");
                return;
            }
            // Unity cannot add scenes while an open scene has no saved path.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var openScene = SceneManager.GetSceneAt(i);
                if (!string.IsNullOrEmpty(openScene.path)) continue;
                if (!EditorSceneManager.SaveScene(openScene))
                {
                    Debug.LogWarning("Создание прототипа отменено. Сохраните сцену Untitled и повторите Build Prototype.");
                    return;
                }
            }
            var paths = Names.Select(PathFor).ToArray();
            foreach (var path in paths)
                if (File.Exists(path) && AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    throw new IOException("Конфликт пути " + path);

            var data = ContentImport.Import();
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            foreach (var name in Names)
            {
                var path = PathFor(name);
                if (File.Exists(path))
                {
                    Debug.Log("Существующая сцена оставлена без изменений — " + path);
                    continue;
                }
                CreateScene(name, path, data);
            }

            var scenes = new List<EditorBuildSettingsScene>();
            foreach (var path in paths) scenes.Add(new EditorBuildSettingsScene(path, true));
            scenes.AddRange(EditorBuildSettings.scenes.Where(scene => !paths.Contains(scene.path)));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("M0 — откройте " + paths[0] + " и нажмите Play.");
        }

        static void CreateScene(string name, string path, ManorData data)
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                if (!scene.IsValid() || !scene.isLoaded)
                    throw new IOException("Unity не загрузила новую сцену: " + path);
                var root = new GameObject("EscapeFromSahur." + name);
                SceneManager.MoveGameObjectToScene(root, scene);
                var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
                camera.tag = "MainCamera";
                camera.transform.SetParent(root.transform, false);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(14, 29, 38, 255);
                camera.gameObject.AddComponent<AudioListener>();

                if (name == "Boot")
                    root.AddComponent<Bootstrap>().frontend = SceneKey("Frontend");
                else
                {
                    var screen = root.AddComponent<PrototypeScreen>();
                    screen.data = data;
                    var sounds=new List<AudioClip>();
                    foreach(var cue in data.catalog.cues)
                    {
                        string group=cue.key.Split('.')[0];
                        for(int i=0;i<int.Parse(cue.fields[1]);i++)
                        {
                            var pathAudio=$"Assets/EscapeFromSahur/Sound/{group}/{cue.key}_{i}.wav";
                            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(pathAudio);
                            if(!clip) throw new IOException(pathAudio);
                            sounds.Add(clip);
                        }
                    }
                    root.AddComponent<SoundStage>().clips=sounds.ToArray();
                    screen.showMap = name == "Manor";
                    screen.caption = "Играть";
                    screen.nextScene = SceneKey(screen.showMap ? "Frontend" : "Manor");
                    if (name == "Results")
                    {
                        screen.caption = "В меню";
                        screen.nextScene = SceneKey("Frontend");
                    }
                    if (screen.showMap)
                    {
                        ManorBuilder.Build(root.transform, data.catalog);
                        try { ArtBoard.Capture(screen); }
                        catch(System.Exception e) { Debug.LogWarning("Атлас интерфейса недоступен: "+e.Message); }
                        foreach (var room in data.catalog.rooms)
                        {
                            var anchor = new GameObject("Room." + room.id);
                            anchor.transform.SetParent(root.transform, false);
                            anchor.transform.localPosition = new Vector3(room.center[0], room.center[1], room.center[2]);
                            anchor.layer = LayerMask.NameToLayer("World");
                        }
                    }
                }
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException(path);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
