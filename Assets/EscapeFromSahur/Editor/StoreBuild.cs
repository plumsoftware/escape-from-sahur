using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EscapeFromSahur.Editor
{
    internal static class StoreBuild
    {
        [MenuItem("Escape From Sahur/Android/Build active store profile")]
        static void BuildActive()
        {
            var profile=BuildProfile.GetActiveBuildProfile();
            if(!profile || EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new BuildFailedException("Выберите профиль магазина в File > Build Profiles и нажмите Switch Profile.");

            var parts=profile.name.Split(' ');
            if(parts.Length!=3 || parts[0]!="Android" ||
               parts[1] is not ("RuStore" or "GooglePlay" or "AppGallery") ||
               parts[2] is not ("Debug" or "Release") ||
               Array.IndexOf(profile.scriptingDefines,"SAHUR_"+parts[1].ToUpperInvariant())<0)
                throw new BuildFailedException("Активируйте один из шести профилей магазина Sahur.");

            bool debug=parts[2]=="Debug";
            bool bundle=parts[1]=="GooglePlay" && !debug;
            if(EditorUserBuildSettings.development!=debug || EditorUserBuildSettings.buildAppBundle!=bundle)
                throw new BuildFailedException("Проверьте Development Build и Build App Bundle в активном профиле.");
            if(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)!="ru.plumsoftware.sahur")
                throw new BuildFailedException("Для всех магазинов нужен пакет ru.plumsoftware.sahur.");

            string directory=Path.Combine("Builds","Android",parts[1],parts[2]);
            Directory.CreateDirectory(directory);
            string output=Path.Combine(directory,$"Sahur-{parts[1]}-{parts[2]}"+(bundle?".aab":".apk"));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions
            {
                buildProfile=profile,
                locationPathName=output,
                options=debug?BuildOptions.Development:BuildOptions.None
            });
            if(report.summary.result==BuildResult.Succeeded)
                Debug.Log("Готово: "+report.summary.outputPath);
            else if(report.summary.result!=BuildResult.Cancelled)
                throw new BuildFailedException("Не удалось собрать "+output);
        }
    }
}
