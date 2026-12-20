using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EscapeFromSahur.Editor
{
    [InitializeOnLoad]
    internal static class AndroidJavaEnvironment
    {
        static AndroidJavaEnvironment() => Configure();

        [MenuItem("Escape From Sahur/Configure Android Java")]
        static void Configure()
        {
            if (Application.platform != RuntimePlatform.WindowsEditor) return;
            string configured = Environment.GetEnvironmentVariable("JAVA_HOME");
            if (!string.IsNullOrEmpty(configured) &&
                File.Exists(Path.Combine(configured, "bin", "java.exe"))) return;

            string bundled = Path.Combine(EditorApplication.applicationContentsPath,
                "PlaybackEngines", "AndroidPlayer", "OpenJDK");
            if (!File.Exists(Path.Combine(bundled, "bin", "java.exe")))
            {
                Debug.LogWarning("Unity OpenJDK не найден. Проверьте путь JDK в Edit > Preferences > External Tools.");
                return;
            }

            // Child Gradle processes inherit this setting from the running editor.
            Environment.SetEnvironmentVariable("JAVA_HOME", bundled, EnvironmentVariableTarget.Process);
            Debug.Log("JAVA_HOME для текущего редактора настроен на встроенный Unity OpenJDK.");
        }
    }
}
