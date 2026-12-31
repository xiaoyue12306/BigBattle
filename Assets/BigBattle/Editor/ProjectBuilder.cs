using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BigBattle.Editor
{
    // Build pipeline for BIGBATTLE: ZERO FRONTLINE.
    // Tools/Build.ps1 invokes BigBattle.Editor.ProjectBuilder.Build in Tuanjie batchmode.
    public static class ProjectBuilder
    {
        public const string ScenePath="Assets/BigBattle/Scenes/BananaGarden.unity";
        public const string BuildPath="Builds/Windows/BigBattle.exe";
        public const string Version="1.1.0";
        static readonly string[] AlwaysShaders=
        {
            "BigBattle/RealisticPbr","BigBattle/RealisticGround","BigBattle/DaySkybox","BigBattle/HoloShield","BigBattle/FxAdditive",
            "BigBattle/AdditiveAura","BigBattle/SoftShadow","BigBattle/CombatFX","BigBattle/SoulParticle","BigBattle/SpriteAlpha","Hidden/BigBattle/CinematicPost"
        };

        [MenuItem("Tools/BigBattle/Build Windows Player")]
        public static void Build()
        {
            Configure();
            CreateScene();
            BuildWindows();
        }
        public static void Configure()
        {
            Directory.CreateDirectory("Assets/BigBattle/Scenes");
            Directory.CreateDirectory("Builds/Windows");
            Directory.CreateDirectory("Artifacts");
            PlayerSettings.companyName="BigBattle";
            PlayerSettings.productName="BigBattle";
            PlayerSettings.bundleVersion=Version;
            PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth=1600;
            PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultIsNativeResolution=false;
            PlayerSettings.runInBackground=true;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.visibleInBackground=true;
            ConfigureShaders();
            AssetDatabase.SaveAssets();
        }
        static void ConfigureShaders()
        {
            var gsAssets=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if(gsAssets==null||gsAssets.Length==0){Debug.LogWarning("GraphicsSettings asset not found");return;}
            var so=new SerializedObject(gsAssets[0]);
            var arr=so.FindProperty("m_AlwaysIncludedShaders");
            if(arr==null){Debug.LogWarning("m_AlwaysIncludedShaders not found");return;}
            var existing=new HashSet<string>();
            for(int i=0;i<arr.arraySize;i++){var o=arr.GetArrayElementAtIndex(i).objectReferenceValue as Shader;if(o!=null)existing.Add(o.name);}
            foreach(var name in AlwaysShaders)
            {
                var sh=Shader.Find(name);
                if(sh==null){Debug.LogWarning("Shader not found for always-included list: "+name);continue;}
                if(existing.Contains(sh.name))continue;
                arr.InsertArrayElementAtIndex(arr.arraySize);
                arr.GetArrayElementAtIndex(arr.arraySize-1).objectReferenceValue=sh;
                existing.Add(sh.name);
                Debug.Log("Registered always-included shader: "+name);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void CreateScene()
        {
            Directory.CreateDirectory("Assets/BigBattle/Scenes");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("GameRoot");
            root.AddComponent<GameRoot>();
            EditorSceneManager.SaveScene(scene,ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        public static void BuildWindows()
        {
            Directory.CreateDirectory("Builds/Windows");
            Directory.CreateDirectory("Artifacts");
            var opts=new BuildPlayerOptions
            {
                scenes=new[]{ScenePath},
                locationPathName=BuildPath,
                target=BuildTarget.StandaloneWindows64,
                options=BuildOptions.None
            };
            var report=BuildPipeline.BuildPlayer(opts);
            var summary=report.summary;
            string result=summary.result.ToString();
            var lines=new List<string>
            {
                result,
                "Result: "+result,
                "Errors: "+summary.totalErrors,
                "Warnings: "+summary.totalWarnings,
                "Bytes: "+summary.totalSize,
                "Output: "+BuildPath,
                "Version: "+Version
            };
            File.WriteAllLines("Artifacts/build-result.txt",lines);
            Debug.Log("BIGBATTLE_BUILD_OK result="+result+" errors="+summary.totalErrors+" warnings="+summary.totalWarnings+" bytes="+summary.totalSize);
            if(summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("BigBattle build failed: "+result+" errors="+summary.totalErrors);
        }
    }
}
