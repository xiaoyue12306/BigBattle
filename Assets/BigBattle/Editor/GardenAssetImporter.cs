using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BigBattle.Editor
{
    // Import pipeline for the Blender-authored JADE TERRACE garden prop pack.
    // Builds Standard materials + prefabs under Resources/Garden/<Name>/, verifies on-disk
    // references and renders editor previews of the restyled arena.
    // Menu: Tools/BigBattle/Garden Assets/...
    public static class GardenAssetImporter
    {
        public const string Root="Assets/BigBattle/Resources/Garden";
        public const string ImportLogPath="Artifacts/garden-import.log";
        public const string VerifyLogPath="Artifacts/garden-verify.log";
        public const string PreviewDir="Artifacts/GardenPreview";
        public static readonly string[] Props={
            "PalaceWall","StoneBalustrade","StoneLantern","GiftCrates","ScholarRock","LanternPost",
            "GardenWallLong","GardenWallShort","MoonGate","PaifangGate","PagodaTower","Pavilion",
            "KoiBridge","BambooCluster","KarstPeak"
        };

        [MenuItem("Tools/BigBattle/Garden Assets/Import & Build Prefabs")]
        public static void Setup()
        {
            Directory.CreateDirectory("Artifacts");
            var lines=new List<string>();
            try
            {
                AssetDatabase.Refresh();
                foreach(var name in Props)
                {
                    try
                    {
                        lines.Add(SetupProp(name));
                    }
                    catch(Exception error)
                    {
                        lines.Add("GARDEN_IMPORT_FAIL "+name+" "+error.Message);
                    }
                }
                lines.Add(SetupSupplyCratePrefab());
                AssetDatabase.SaveAssets();
            }
            catch(Exception error)
            {
                lines.Add("GARDEN_IMPORT_FATAL "+error);
                File.WriteAllLines(ImportLogPath,lines);
                foreach(var line in lines) Debug.Log(line);
                throw;
            }
            File.WriteAllLines(ImportLogPath,lines);
            foreach(var line in lines) Debug.Log(line);
            if(lines.Exists(l=>l.StartsWith("GARDEN_IMPORT_FAIL")||l.StartsWith("GARDEN_IMPORT_FATAL")))
                throw new Exception("Garden import reported failures, see "+ImportLogPath);
        }

        static string PropDir(string name)=>Root+"/"+name;
        static string FbxPath(string name)=>PropDir(name)+"/"+name+".fbx";
        static string MatPath(string name)=>PropDir(name)+"/"+name+".mat";
        static string PrefabPath(string name)=>PropDir(name)+"/"+name+".prefab";

        static void ConfigureTexture(string path,string type,bool srgb,bool alpha)
        {
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null) throw new Exception("Texture importer not found: "+path);
            bool dirty=false;
            TextureImporterType wanted=type=="normal"?TextureImporterType.NormalMap:TextureImporterType.Default;
            if(importer.textureType!=wanted){importer.textureType=wanted;dirty=true;}
            if(importer.sRGBTexture!=srgb){importer.sRGBTexture=srgb;dirty=true;}
            var wantedAlpha=alpha?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
            if(importer.alphaSource!=wantedAlpha){importer.alphaSource=wantedAlpha;dirty=true;}
            if(!importer.mipmapEnabled){importer.mipmapEnabled=true;dirty=true;}
            if(importer.anisoLevel<4){importer.anisoLevel=4;dirty=true;}
            if(importer.wrapMode!=TextureWrapMode.Clamp){importer.wrapMode=TextureWrapMode.Clamp;dirty=true;}
            if(importer.maxTextureSize<2048){importer.maxTextureSize=2048;dirty=true;}
            if(dirty) importer.SaveAndReimport();
        }

        static string SetupProp(string name)
        {
            string dir=PropDir(name),fbx=FbxPath(name),matPath=MatPath(name),prefabPath=PrefabPath(name);
            string basePath=dir+"/"+name+"_BaseColor.png";
            string nrmPath=dir+"/"+name+"_Normal.png";
            string emitPath=dir+"/"+name+"_Emission.png";
            string maskPath=dir+"/"+name+"_MaskMap.png";
            ConfigureTexture(basePath,"color",true,false);
            ConfigureTexture(emitPath,"color",true,false);
            ConfigureTexture(nrmPath,"normal",false,false);
            ConfigureTexture(maskPath,"color",false,true);

            var baseTex=AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            var nrmTex=AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            var emitTex=AssetDatabase.LoadAssetAtPath<Texture2D>(emitPath);
            var maskTex=AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            if(baseTex==null||nrmTex==null||emitTex==null||maskTex==null)
                throw new Exception("Baked textures missing for "+name);

            var shader=Shader.Find("Standard");
            if(shader==null) throw new Exception("Standard shader not found");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool created=mat==null;
            if(created) mat=new Material(shader);
            else mat.shader=shader;
            mat.name=name;
            mat.SetFloat("_Mode",0f);
            mat.SetColor("_Color",Color.white);
            mat.SetTexture("_MainTex",baseTex);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap",nrmTex);
            mat.SetFloat("_BumpScale",1.0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",emitTex);
            mat.SetColor("_EmissionColor",Color.white*1.5f);
            mat.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.EnableKeyword("_METALLICGLOSSMAP");
            mat.SetTexture("_MetallicGlossMap",maskTex);
            mat.SetFloat("_Metallic",1.0f);
            mat.SetFloat("_Glossiness",1.0f);
            mat.SetFloat("_GlossMapScale",1.0f);
            mat.SetFloat("_SmoothnessTextureChannel",0f);
            mat.SetTexture("_OcclusionMap",maskTex);
            mat.SetFloat("_OcclusionStrength",1.0f);
            if(created) AssetDatabase.CreateAsset(mat,matPath);
            else EditorUtility.SetDirty(mat);

            var importer=AssetImporter.GetAtPath(fbx) as ModelImporter;
            if(importer==null) throw new Exception("FBX importer missing: "+fbx);
            bool dirty=false;
            if(importer.materialImportMode!=ModelImporterMaterialImportMode.ImportStandard){importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;dirty=true;}
            if(importer.animationType!=ModelImporterAnimationType.None){importer.animationType=ModelImporterAnimationType.None;dirty=true;}
            if(importer.importAnimation){importer.importAnimation=false;dirty=true;}
            if(importer.importNormals!=ModelImporterNormals.Import){importer.importNormals=ModelImporterNormals.Import;dirty=true;}
            if(importer.importTangents!=ModelImporterTangents.CalculateMikk){importer.importTangents=ModelImporterTangents.CalculateMikk;dirty=true;}
            if(importer.meshCompression!=ModelImporterMeshCompression.Off){importer.meshCompression=ModelImporterMeshCompression.Off;dirty=true;}
            if(importer.isReadable!=true){importer.isReadable=true;dirty=true;}
            if(importer.generateSecondaryUV){importer.generateSecondaryUV=false;dirty=true;}
            if(importer.bakeAxisConversion){importer.bakeAxisConversion=false;dirty=true;}
            if(Mathf.Abs(importer.globalScale-1f)>0.0001f){importer.globalScale=1f;dirty=true;}
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"G_"+name),mat);
            if(dirty) importer.SaveAndReimport();

            var model=AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if(model==null) throw new Exception("FBX model not loaded: "+fbx);
            var instance=UnityEngine.Object.Instantiate(model);
            instance.name=name;
            foreach(var r in instance.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial=mat;
            var prefab=PrefabUtility.SaveAsPrefabAsset(instance,prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            if(prefab==null) throw new Exception("Prefab save failed: "+prefabPath);
            var filter=prefab.GetComponentInChildren<MeshFilter>(true);
            var mesh=filter!=null?filter.sharedMesh:null;
            if(mesh==null) throw new Exception("Prefab mesh missing: "+name);
            return "GARDEN_IMPORT_OK "+name+" verts="+mesh.vertexCount+" tris="+(mesh.triangles.Length/3)+
                " bounds="+mesh.bounds.size.ToString("F2")+" tex="+baseTex.width+"x"+baseTex.height;
        }

        static string SetupSupplyCratePrefab()
        {
            string dir=Root+"/SupplyCrate";
            Directory.CreateDirectory(dir);
            string source="Assets/BigBattle/Models/SupplyCrate/BB_SupplyCrate.prefab";
            string prefabPath=dir+"/SupplyCrate.prefab";
            var sourcePrefab=AssetDatabase.LoadAssetAtPath<GameObject>(source);
            if(sourcePrefab==null) return "GARDEN_IMPORT_SKIP SupplyCrate source prefab missing";
            var instance=UnityEngine.Object.Instantiate(sourcePrefab);
            instance.name="SupplyCrate";
            var prefab=PrefabUtility.SaveAsPrefabAsset(instance,prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            AssetDatabase.Refresh();
            return "GARDEN_IMPORT_OK SupplyCrate prefab="+(prefab!=null?prefabPath:"NULL");
        }

        [MenuItem("Tools/BigBattle/Garden Assets/Verify Prefabs")]
        public static void Verify()
        {
            Directory.CreateDirectory("Artifacts");
            var lines=new List<string>();
            int fails=0;
            try
            {
                AssetDatabase.Refresh();
                foreach(var name in Props)
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(name));
                    if(prefab==null){lines.Add("GARDEN_VERIFY_FAIL "+name+" prefab missing");fails++;continue;}
                    var filter=prefab.GetComponentInChildren<MeshFilter>(true);
                    var renderer=prefab.GetComponentInChildren<MeshRenderer>(true);
                    var mesh=filter!=null?filter.sharedMesh:null;
                    var material=renderer!=null?renderer.sharedMaterial:null;
                    if(mesh==null||material==null||material.shader==null||material.shader.name!="Standard"||
                       material.GetTexture("_MainTex")==null||material.GetTexture("_BumpMap")==null||
                       material.GetTexture("_EmissionMap")==null||material.GetTexture("_MetallicGlossMap")==null||
                       material.GetTexture("_OcclusionMap")==null||prefab.transform.localEulerAngles.sqrMagnitude>0.01f)
                    {
                        lines.Add("GARDEN_VERIFY_FAIL "+name+" broken references");
                        fails++;
                        continue;
                    }
                    lines.Add("GARDEN_VERIFY_OK "+name+" verts="+mesh.vertexCount+" tris="+(mesh.triangles.Length/3)+
                        " bounds="+mesh.bounds.size.ToString("F2")+" mat="+material.name+" tex="+material.GetTexture("_MainTex").name);
                }
                var crate=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/SupplyCrate/SupplyCrate.prefab");
                if(crate==null){lines.Add("GARDEN_VERIFY_FAIL SupplyCrate prefab missing");fails++;}
                else lines.Add("GARDEN_VERIFY_OK SupplyCrate prefab");
            }
            catch(Exception error)
            {
                lines.Add("GARDEN_VERIFY_FATAL "+error);
                fails++;
            }
            lines.Add("GARDEN_VERIFY_SUMMARY fails="+fails+" props="+Props.Length);
            File.WriteAllLines(VerifyLogPath,lines);
            foreach(var line in lines) Debug.Log(line);
            if(fails>0) throw new Exception("Garden verification failed: "+fails);
        }

        // ---------------- editor preview renders of the restyled arena ----------------
        public static void Preview()
        {
            Directory.CreateDirectory(PreviewDir);
            Directory.CreateDirectory("Artifacts");
            bool batch=Application.isBatchMode;
            var scene=batch
                ?EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single)
                :EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var lines=new List<string>();
            ArcticStationMap map=null;
            try
            {
                if(!batch) EditorSceneManager.SetActiveScene(scene);
                map=new ArcticStationMap();
                map.Build();
                map.Tick(0.016f,1.5f);
                var views=new (string name,Vector3 pos,Vector3 look,float fov)[]{
                    ("view1_heroselect",new Vector3(0.55f,1.52f,4.35f),new Vector3(0.02f,1.04f,0f),35f),
                    ("view2_overview",new Vector3(23f,15f,30f),new Vector3(0f,1.5f,-3f),46f),
                    ("view3_lane",new Vector3(0f,2.4f,25f),new Vector3(0f,2.6f,-12f),60f),
                    ("view4_center",new Vector3(-10.5f,2.6f,10.5f),new Vector3(0f,3.2f,0f),58f),
                    ("view5_gate",new Vector3(4.5f,2.0f,-22f),new Vector3(0f,2.6f,-38f),52f),
                };
                foreach(var view in views)
                {
                    var go=new GameObject("PreviewCam");
                    SceneManager.MoveGameObjectToScene(go,scene);
                    var cam=go.AddComponent<Camera>();
                    cam.clearFlags=CameraClearFlags.Skybox;
                    cam.fieldOfView=view.fov;
                    cam.nearClipPlane=0.08f;
                    cam.farClipPlane=700f;
                    cam.allowHDR=true;
                    go.transform.position=view.pos;
                    go.transform.LookAt(view.look);
                    const int width=1280,height=960;
                    var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                    var previous=RenderTexture.active;
                    cam.targetTexture=target;
                    cam.Render();
                    RenderTexture.active=target;
                    var shot=new Texture2D(width,height,TextureFormat.RGB24,false);
                    shot.ReadPixels(new Rect(0,0,width,height),0,0);
                    shot.Apply();
                    RenderTexture.active=previous;
                    cam.targetTexture=null;
                    string path=PreviewDir+"/"+view.name+".png";
                    File.WriteAllBytes(path,shot.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(shot);
                    target.Release();
                    UnityEngine.Object.DestroyImmediate(target);
                    UnityEngine.Object.DestroyImmediate(go);
                    lines.Add("GARDEN_PREVIEW "+path+" "+view.name);
                }
            }
            catch(Exception error)
            {
                lines.Add("GARDEN_PREVIEW_WARN "+error.GetType().Name+": "+error.Message+" | "+error.StackTrace);
            }
            finally
            {
                if(map!=null&&map.Root!=null) UnityEngine.Object.DestroyImmediate(map.Root.gameObject);
                try
                {
                    PbrArt.Reset();
                    GardenArt.Reset();
                }
                catch(Exception cleanupError)
                {
                    lines.Add("GARDEN_PREVIEW_CLEANUP_WARN "+cleanupError.Message);
                }
                EditorSceneManager.CloseScene(scene,true);
            }
            File.WriteAllLines("Artifacts/garden-preview.log",lines);
            foreach(var line in lines) Debug.Log(line);
        }
    }
}
