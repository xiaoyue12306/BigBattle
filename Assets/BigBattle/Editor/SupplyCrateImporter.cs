using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BigBattle.Editor
{
    // Import pipeline for the Blender-authored BB-07 supply crate:
    // configures the baked texture/model importers, builds the Standard material and prefab,
    // and renders a verification still under Artifacts/ when run in batchmode.
    // Tools/Build.ps1 invokes BigBattle.Editor.SupplyCrateImporter.Setup only when asked explicitly.
    public static class SupplyCrateImporter
    {
        public const string Dir="Assets/BigBattle/Models/SupplyCrate";
        public const string FbxPath=Dir+"/BB_SupplyCrate.fbx";
        public const string MatPath=Dir+"/BB_SupplyCrate.mat";
        public const string PrefabPath=Dir+"/BB_SupplyCrate.prefab";
        public const string BaseColorPath=Dir+"/BB_SupplyCrate_BaseColor.png";
        public const string NormalPath=Dir+"/BB_SupplyCrate_Normal.png";
        public const string EmissionPath=Dir+"/BB_SupplyCrate_Emission.png";
        public const string MaskPath=Dir+"/BB_SupplyCrate_MaskMap.png";
        public const string PreviewPath="Artifacts/BlenderDemo/SupplyCrate_UnityPreview.png";
        public const string ImportLogPath="Artifacts/supplycrate-import.log";
        public const string VerifyLogPath="Artifacts/supplycrate-verify.log";

        [MenuItem("Tools/BigBattle/Verify Supply Crate Asset")]
        public static void Verify()
        {
            Directory.CreateDirectory("Artifacts");
            var lines=new List<string>();
            try
            {
                AssetDatabase.Refresh();
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if(prefab==null) throw new Exception("Prefab missing: "+PrefabPath);
                var filter=prefab.GetComponentInChildren<MeshFilter>(true);
                var renderer=prefab.GetComponentInChildren<MeshRenderer>(true);
                var mesh=filter!=null?filter.sharedMesh:null;
                var material=renderer!=null?renderer.sharedMaterial:null;
                if(mesh==null) throw new Exception("Prefab mesh reference is broken");
                if(material==null) throw new Exception("Prefab material reference is broken");
                var baseTex=material.GetTexture("_MainTex");
                var normalTex=material.GetTexture("_BumpMap");
                var emitTex=material.GetTexture("_EmissionMap");
                var maskTex=material.GetTexture("_MetallicGlossMap");
                if(baseTex==null||normalTex==null||emitTex==null||maskTex==null)
                    throw new Exception("Material textures are not all assigned");
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
                var modelRenderer=model!=null?model.GetComponentInChildren<MeshRenderer>(true):null;
                var modelMaterial=modelRenderer!=null?modelRenderer.sharedMaterial:null;
                lines.Add("BB_SUPPLYCRATE_VERIFY_OK prefab="+prefab.name+" verts="+mesh.vertexCount+" tris="+(mesh.triangles.Length/3)+
                    " bounds="+mesh.bounds.size.ToString("F3")+" rootRot="+prefab.transform.localEulerAngles.ToString("F1")+
                    " mat="+material.name+" shader="+material.shader.name+" fbxMat="+(modelMaterial!=null?modelMaterial.name:"NULL")+
                    " textures="+baseTex.name+","+normalTex.name+","+emitTex.name+","+maskTex.name);
            }
            catch(Exception error)
            {
                lines.Add("BB_SUPPLYCRATE_VERIFY_FAIL "+error);
                File.WriteAllLines(VerifyLogPath,lines);
                foreach(var line in lines) Debug.Log(line);
                throw;
            }
            File.WriteAllLines(VerifyLogPath,lines);
            foreach(var line in lines) Debug.Log(line);
        }

        [MenuItem("Tools/BigBattle/Import Supply Crate Asset")]
        public static void Setup()
        {
            Directory.CreateDirectory("Artifacts");
            Directory.CreateDirectory(Path.GetDirectoryName(PreviewPath));
            var lines=new List<string>();
            try
            {
                AssetDatabase.Refresh();
                ConfigureTexture(BaseColorPath,TextureImporterType.Default,true,true);
                ConfigureTexture(EmissionPath,TextureImporterType.Default,true,true);
                ConfigureTexture(NormalPath,TextureImporterType.NormalMap,false,false);
                ConfigureTexture(MaskPath,TextureImporterType.Default,false,true);

                var material=BuildMaterial();
                ConfigureModel(material);
                var prefab=BuildPrefab(material);

                var filter=prefab.GetComponentInChildren<MeshFilter>(true);
                var renderer=prefab.GetComponentInChildren<MeshRenderer>(true);
                var mesh=filter!=null?filter.sharedMesh:null;
                if(mesh==null) throw new Exception("Imported prefab has no mesh");
                var shared=renderer!=null?renderer.sharedMaterial:null;
                lines.Add("BB_SUPPLYCRATE_OK verts="+mesh.vertexCount+" tris="+(mesh.triangles.Length/3)+
                    " submeshes="+mesh.subMeshCount+" bounds="+mesh.bounds.size.ToString("F3")+
                    " mat="+(shared!=null?shared.name:"NULL")+" shader="+(shared!=null&&shared.shader!=null?shared.shader.name:"NULL")+
                    " baseTex="+TexName(shared,"_MainTex")+" normalTex="+TexName(shared,"_BumpMap")+
                    " emissionTex="+TexName(shared,"_EmissionMap")+" maskTex="+TexName(shared,"_MetallicGlossMap"));
                lines.Add("BB_SUPPLYCRATE_SOURCE texture_size="+TextureSize(BaseColorPath)+" normal_type="+TextureType(NormalPath)+
                    " mask_linear="+(!IsSrgb(MaskPath))+" fbx_normals="+ImportNormals(FbxPath)+" fbx_tangents="+ImportTangents(FbxPath));
                lines.Add("BB_SUPPLYCRATE_TRANSFORM rootRot="+prefab.transform.localEulerAngles.ToString("F1")+
                    " rootScale="+prefab.transform.localScale.ToString("F2")+
                    " rendererRot="+(renderer!=null?renderer.transform.localEulerAngles.ToString("F1"):"NULL")+
                    " meshCenter="+mesh.bounds.center.ToString("F3"));
                try
                {
                    RenderPreview(prefab);
                    lines.Add("BB_SUPPLYCRATE_PREVIEW "+PreviewPath+" bytes="+(File.Exists(PreviewPath)?new FileInfo(PreviewPath).Length:0));
                }
                catch(Exception previewError)
                {
                    lines.Add("BB_SUPPLYCRATE_PREVIEW_WARN "+previewError.GetType().Name+": "+previewError.Message);
                }
                AssetDatabase.SaveAssets();
            }
            catch(Exception error)
            {
                lines.Add("BB_SUPPLYCRATE_FAIL "+error);
                File.WriteAllLines(ImportLogPath,lines);
                foreach(var line in lines) Debug.Log(line);
                throw;
            }
            File.WriteAllLines(ImportLogPath,lines);
            foreach(var line in lines) Debug.Log(line);
        }

        static string TexName(Material material,string property)
        {
            if(material==null) return "NULL";
            var texture=material.GetTexture(property);
            return texture!=null?texture.name:"NULL";
        }

        static string TextureSize(string path)
        {
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return texture!=null?texture.width+"x"+texture.height:"NULL";
        }

        static string TextureType(string path)
        {
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            return importer!=null?importer.textureType.ToString():"NULL";
        }

        static bool IsSrgb(string path)
        {
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            return importer!=null&&importer.sRGBTexture;
        }

        static string ImportNormals(string path)
        {
            var importer=AssetImporter.GetAtPath(path) as ModelImporter;
            return importer!=null?importer.importNormals.ToString():"NULL";
        }

        static string ImportTangents(string path)
        {
            var importer=AssetImporter.GetAtPath(path) as ModelImporter;
            return importer!=null?importer.importTangents.ToString():"NULL";
        }

        static void ConfigureTexture(string path,TextureImporterType type,bool srgb,bool alpha)
        {
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null) throw new Exception("Texture importer not found: "+path);
            bool dirty=false;
            if(importer.textureType!=type){importer.textureType=type;dirty=true;}
            if(importer.sRGBTexture!=srgb){importer.sRGBTexture=srgb;dirty=true;}
            var wantedAlpha=alpha?TextureImporterAlphaSource.FromInput:TextureImporterAlphaSource.None;
            if(importer.alphaSource!=wantedAlpha){importer.alphaSource=wantedAlpha;dirty=true;}
            if(importer.mipmapEnabled!=true){importer.mipmapEnabled=true;dirty=true;}
            if(importer.anisoLevel<4){importer.anisoLevel=4;dirty=true;}
            if(importer.wrapMode!=TextureWrapMode.Clamp){importer.wrapMode=TextureWrapMode.Clamp;dirty=true;}
            if(importer.maxTextureSize<2048){importer.maxTextureSize=2048;dirty=true;}
            if(dirty) importer.SaveAndReimport();
        }

        static Material BuildMaterial()
        {
            var shader=Shader.Find("Standard");
            if(shader==null) throw new Exception("Standard shader not found");
            var baseColor=AssetDatabase.LoadAssetAtPath<Texture2D>(BaseColorPath);
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);
            var emission=AssetDatabase.LoadAssetAtPath<Texture2D>(EmissionPath);
            var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath);
            if(baseColor==null||normal==null||emission==null||mask==null)
                throw new Exception("Baked supply-crate textures are missing");
            var material=AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            bool created=material==null;
            if(created) material=new Material(shader);
            else material.shader=shader;
            material.name="BB_SupplyCrate";
            material.SetFloat("_Mode",0f);
            material.SetColor("_Color",Color.white);
            material.SetTexture("_MainTex",baseColor);
            material.SetTextureScale("_MainTex",Vector2.one);
            material.SetTextureOffset("_MainTex",Vector2.zero);
            material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_BumpMap",normal);
            material.SetFloat("_BumpScale",1.0f);
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap",emission);
            material.SetColor("_EmissionColor",Color.white*1.4f);
            material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.EnableKeyword("_METALLICGLOSSMAP");
            material.SetTexture("_MetallicGlossMap",mask);
            material.SetFloat("_Metallic",1.0f);
            material.SetFloat("_Glossiness",1.0f);
            material.SetFloat("_GlossMapScale",1.0f);
            material.SetFloat("_SmoothnessTextureChannel",0f);
            material.SetTexture("_OcclusionMap",mask);
            material.SetFloat("_OcclusionStrength",1.0f);
            if(created) AssetDatabase.CreateAsset(material,MatPath);
            else EditorUtility.SetDirty(material);
            return material;
        }

        static void ConfigureModel(Material material)
        {
            var importer=AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if(importer==null) throw new Exception("FBX model importer not found: "+FbxPath);
            bool dirty=false;
            if(importer.materialImportMode!=ModelImporterMaterialImportMode.ImportStandard){importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;dirty=true;}
            if(importer.animationType!=ModelImporterAnimationType.None){importer.animationType=ModelImporterAnimationType.None;dirty=true;}
            if(importer.importAnimation){importer.importAnimation=false;dirty=true;}
            if(importer.importNormals!=ModelImporterNormals.Import){importer.importNormals=ModelImporterNormals.Import;dirty=true;}
            if(importer.importTangents!=ModelImporterTangents.CalculateMikk){importer.importTangents=ModelImporterTangents.CalculateMikk;dirty=true;}
            if(importer.meshCompression!=ModelImporterMeshCompression.Off){importer.meshCompression=ModelImporterMeshCompression.Off;dirty=true;}
            if(importer.isReadable){importer.isReadable=false;dirty=true;}
            if(importer.generateSecondaryUV){importer.generateSecondaryUV=false;dirty=true;}
            if(importer.bakeAxisConversion){importer.bakeAxisConversion=false;dirty=true;}
            if(Mathf.Abs(importer.globalScale-1f)>0.0001f){importer.globalScale=1f;dirty=true;}
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"BB_SupplyCrate"),material);
            if(dirty) importer.SaveAndReimport();
        }

        static GameObject BuildPrefab(Material material)
        {
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if(model==null) throw new Exception("Imported FBX GameObject not found: "+FbxPath);
            var instance=UnityEngine.Object.Instantiate(model);
            instance.name="BB_SupplyCrate";
            foreach(var renderer in instance.GetComponentsInChildren<MeshRenderer>(true)) renderer.sharedMaterial=material;
            var prefab=PrefabUtility.SaveAsPrefabAsset(instance,PrefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            if(prefab==null) throw new Exception("Failed to save prefab: "+PrefabPath);
            return prefab;
        }

        static void RenderPreview(GameObject prefab)
        {
            bool batch=Application.isBatchMode;
            var scene=batch
                ?EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single)
                :EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                if(!batch) EditorSceneManager.SetActiveScene(scene);
                RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(0.10f,0.13f,0.18f);
                RenderSettings.skybox=null;
                RenderSettings.fog=false;

                var instance=PrefabUtility.InstantiatePrefab(prefab,scene) as GameObject;
                if(instance==null) throw new Exception("Prefab instantiate failed");

                var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name="PreviewGround";
                ground.transform.position=Vector3.zero;
                ground.transform.localScale=new Vector3(3f,1f,3f);
                var groundMaterial=new Material(Shader.Find("Standard"));
                groundMaterial.SetColor("_Color",new Color(0.070f,0.110f,0.160f));
                groundMaterial.SetFloat("_Glossiness",0.30f);
                ground.GetComponent<MeshRenderer>().sharedMaterial=groundMaterial;

                AddDirectionalLight(scene,"PreviewKey",new Vector3(3.0f,3.8f,3.2f),new Color(0.82f,0.90f,1.0f),1.70f,true);
                AddDirectionalLight(scene,"PreviewRim",new Vector3(-2.0f,3.0f,-3.4f),new Color(1.0f,0.64f,0.38f),0.50f,false);
                AddDirectionalLight(scene,"PreviewFill",new Vector3(-3.6f,2.4f,2.0f),new Color(0.55f,0.72f,1.0f),0.45f,false);

                var cameraObject=new GameObject("PreviewCamera");
                SceneManager.MoveGameObjectToScene(cameraObject,scene);
                var camera=cameraObject.AddComponent<Camera>();
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(0.020f,0.030f,0.050f);
                camera.fieldOfView=26.2f;
                camera.nearClipPlane=0.1f;
                camera.farClipPlane=60f;
                camera.allowHDR=true;
                cameraObject.transform.position=new Vector3(2.80f,1.90f,3.50f);
                cameraObject.transform.LookAt(new Vector3(0f,0.63f,0f));

                const int width=1280;
                const int height=960;
                var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                var previous=RenderTexture.active;
                camera.targetTexture=target;
                camera.Render();
                RenderTexture.active=target;
                var shot=new Texture2D(width,height,TextureFormat.RGB24,false);
                shot.ReadPixels(new Rect(0,0,width,height),0,0);
                shot.Apply();
                RenderTexture.active=previous;
                camera.targetTexture=null;
                File.WriteAllBytes(PreviewPath,shot.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(shot);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(groundMaterial);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene,true);
            }
        }

        static void AddDirectionalLight(Scene scene,string name,Vector3 fromPosition,Color color,float intensity,bool shadows)
        {
            var lightObject=new GameObject(name);
            SceneManager.MoveGameObjectToScene(lightObject,scene);
            lightObject.transform.position=fromPosition;
            lightObject.transform.LookAt(Vector3.zero);
            var light=lightObject.AddComponent<Light>();
            light.type=LightType.Directional;
            light.color=color;
            light.intensity=intensity;
            light.shadows=shadows?LightShadows.Soft:LightShadows.None;
            light.shadowStrength=0.75f;
        }
    }
}
