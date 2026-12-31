using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace BigBattle.Editor
{
    // Import pipeline for the Blender-authored hero armor + weapon kits (v1.2.0).
    // Each kit is one FBX of separate rigid parts named "<Joint>__<Part>"; HeroRig attaches them
    // to its animated skeleton and hides the old procedural parts.
    public static class HeroAssetImporter
    {
        public const string Root="Assets/BigBattle/Resources/Heroes";
        public const string ImportLogPath="Artifacts/heroes-import.log";
        public const string VerifyLogPath="Artifacts/heroes-verify.log";
        public const string PreviewDir="Artifacts/HeroPreview";
        public static readonly string[] Heroes={"Falcon","Bulwark","Lumen","Vesper","Warden"};
        static readonly HashSet<string> AttachPoints=new HashSet<string>{
            "Hips","Torso","Head","ShoulderR","ElbowR","HandR","ShoulderL","ElbowL","HandL","WeaponRoot",
            "LegR","KneeR","FootR","LegL","KneeL","FootL","Cloth0","Cloth1","Cloth2","Cloth3","Cloth4","Cloth5","Halo","Orb"
        };

        static string Dir(string hero)=>Root+"/"+hero;
        static string FbxPath(string hero)=>Dir(hero)+"/"+hero+".fbx";
        static string MatPath(string hero)=>Dir(hero)+"/"+hero+".mat";
        static string PrefabPath(string hero)=>Dir(hero)+"/"+hero+".prefab";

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

        [MenuItem("Tools/BigBattle/Hero Assets/Import & Build Prefabs")]
        public static void Setup()
        {
            Directory.CreateDirectory("Artifacts");
            var lines=new List<string>();
            int fails=0;
            try
            {
                AssetDatabase.Refresh();
                foreach(var hero in Heroes)
                {
                    try
                    {
                        lines.Add(SetupHero(hero));
                    }
                    catch(Exception error)
                    {
                        lines.Add("HERO_IMPORT_FAIL "+hero+" "+error.Message);
                        fails++;
                    }
                }
                AssetDatabase.SaveAssets();
            }
            catch(Exception error)
            {
                lines.Add("HERO_IMPORT_FATAL "+error);
                fails++;
            }
            File.WriteAllLines(ImportLogPath,lines);
            foreach(var line in lines) Debug.Log(line);
            if(fails>0) throw new Exception("Hero import failed, see "+ImportLogPath);
        }

        static string SetupHero(string hero)
        {
            string dir=Dir(hero),fbx=FbxPath(hero),matPath=MatPath(hero),prefabPath=PrefabPath(hero);
            string basePath=dir+"/"+hero+"_BaseColor.png";
            string nrmPath=dir+"/"+hero+"_Normal.png";
            string emitPath=dir+"/"+hero+"_Emission.png";
            string maskPath=dir+"/"+hero+"_MaskMap.png";
            ConfigureTexture(basePath,"color",true,false);
            ConfigureTexture(emitPath,"color",true,false);
            ConfigureTexture(nrmPath,"normal",false,false);
            ConfigureTexture(maskPath,"color",false,true);
            var baseTex=AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            var nrmTex=AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            var emitTex=AssetDatabase.LoadAssetAtPath<Texture2D>(emitPath);
            var maskTex=AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            if(baseTex==null||nrmTex==null||emitTex==null||maskTex==null) throw new Exception("Baked textures missing for "+hero);

            var shader=Shader.Find("Standard");
            if(shader==null) throw new Exception("Standard shader not found");
            var mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            bool created=mat==null;
            if(created) mat=new Material(shader);
            else mat.shader=shader;
            mat.name=hero;
            mat.SetFloat("_Mode",0f);
            mat.SetColor("_Color",Color.white);
            mat.SetTexture("_MainTex",baseTex);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap",nrmTex);
            mat.SetFloat("_BumpScale",1.0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",emitTex);
            mat.SetColor("_EmissionColor",Color.white*2.0f);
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
            if(importer.isReadable){importer.isReadable=false;dirty=true;}
            if(importer.generateSecondaryUV){importer.generateSecondaryUV=false;dirty=true;}
            if(importer.bakeAxisConversion){importer.bakeAxisConversion=false;dirty=true;}
            if(Mathf.Abs(importer.globalScale-1f)>0.0001f){importer.globalScale=1f;dirty=true;}
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"H_"+hero),mat);
            if(dirty) importer.SaveAndReimport();

            var model=AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if(model==null) throw new Exception("FBX model not loaded: "+fbx);
            var instance=UnityEngine.Object.Instantiate(model);
            instance.name=hero;
            int parts=0;int tris=0;
            foreach(var mf in instance.GetComponentsInChildren<MeshFilter>(true))
            {
                parts++;
                if(mf.sharedMesh!=null) tris+=mf.sharedMesh.triangles.Length/3;
            }
            foreach(var r in instance.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial=mat;
            var prefab=PrefabUtility.SaveAsPrefabAsset(instance,prefabPath);
            UnityEngine.Object.DestroyImmediate(instance);
            if(prefab==null) throw new Exception("Prefab save failed: "+prefabPath);
            return "HERO_IMPORT_OK "+hero+" parts="+parts+" tris="+tris+" tex="+baseTex.width+"x"+baseTex.height;
        }

        [MenuItem("Tools/BigBattle/Hero Assets/Verify Prefabs")]
        public static void Verify()
        {
            Directory.CreateDirectory("Artifacts");
            var lines=new List<string>();
            int fails=0;
            try
            {
                AssetDatabase.Refresh();
                foreach(var hero in Heroes)
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(hero));
                    if(prefab==null){lines.Add("HERO_VERIFY_FAIL "+hero+" prefab missing");fails++;continue;}
                    var filters=prefab.GetComponentsInChildren<MeshFilter>(true);
                    int tris=0;int badAttach=0;var attaches=new HashSet<string>();
                    foreach(var mf in filters)
                    {
                        if(mf.sharedMesh!=null) tris+=mf.sharedMesh.triangles.Length/3;
                        int sep=mf.name.IndexOf("__",StringComparison.Ordinal);
                        if(sep<0||!AttachPoints.Contains(mf.name.Substring(0,sep))){badAttach++;continue;}
                        attaches.Add(mf.name.Substring(0,sep));
                    }
                    var renderer=prefab.GetComponentInChildren<MeshRenderer>(true);
                    var material=renderer!=null?renderer.sharedMaterial:null;
                    bool matOk=material!=null&&material.shader!=null&&material.shader.name=="Standard"&&
                        material.GetTexture("_MainTex")!=null&&material.GetTexture("_BumpMap")!=null&&
                        material.GetTexture("_EmissionMap")!=null&&material.GetTexture("_MetallicGlossMap")!=null&&
                        material.GetTexture("_OcclusionMap")!=null;
                    if(filters.Length<29||badAttach>0||!matOk)
                    {
                        lines.Add("HERO_VERIFY_FAIL "+hero+" parts="+filters.Length+" badAttach="+badAttach+" matOk="+matOk);
                        fails++;
                        continue;
                    }
                    lines.Add("HERO_VERIFY_OK "+hero+" parts="+filters.Length+" tris="+tris+" attaches="+attaches.Count+" mat="+material.name);
                }
            }
            catch(Exception error)
            {
                lines.Add("HERO_VERIFY_FATAL "+error);
                fails++;
            }
            lines.Add("HERO_VERIFY_SUMMARY fails="+fails+" heroes="+Heroes.Length);
            File.WriteAllLines(VerifyLogPath,lines);
            foreach(var line in lines) Debug.Log(line);
            if(fails>0) throw new Exception("Hero verification failed: "+fails);
        }

        // ---------------- editor preview renders (hero-select framing + stage lights) ----------------
        [MenuItem("Tools/BigBattle/Hero Assets/Render Previews")]
        public static void Preview()
        {
            Directory.CreateDirectory(PreviewDir);
            Directory.CreateDirectory("Artifacts");
            bool batch=Application.isBatchMode;
            var scene=batch
                ?EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single)
                :EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var lines=new List<string>();
            try
            {
                if(!batch) EditorSceneManager.SetActiveScene(scene);
                RenderSettings.ambientMode=AmbientMode.Trilight;
                RenderSettings.ambientSkyColor=new Color(0.24f,0.29f,0.44f);
                RenderSettings.ambientEquatorColor=new Color(0.20f,0.21f,0.30f);
                RenderSettings.ambientGroundColor=new Color(0.10f,0.085f,0.08f);
                RenderSettings.skybox=null;
                RenderSettings.fog=false;
                AddSpot(scene,"PreviewKey",new Vector3(2.7f,3.3f,3.4f),new Vector3(-0.15f,1.1f,0f),new Color(1f,0.955f,0.88f),3.2f,12f,52f);
                AddPoint(scene,"PreviewRim",new Vector3(-2.3f,2.5f,-2.1f),new Color(0.5f,0.78f,1f),2.0f,10f);
                AddPoint(scene,"PreviewFill",new Vector3(-0.4f,1.2f,3.8f),new Color(0.82f,0.9f,1f),0.8f,8f);
                // Soft floor disc so the silhouette reads against the night backdrop.
                var floor=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                SceneManager.MoveGameObjectToScene(floor,scene);
                floor.name="PreviewFloor";
                floor.transform.position=new Vector3(0f,-0.05f,0f);
                floor.transform.localScale=new Vector3(2.6f,0.05f,2.6f);
                var floorMat=new Material(Shader.Find("Standard"));
                floorMat.SetColor("_Color",new Color(0.10f,0.12f,0.16f));
                floorMat.SetFloat("_Glossiness",0.45f);
                floor.GetComponent<MeshRenderer>().sharedMaterial=floorMat;

                foreach(var hero in Heroes)
                {
                    HeroId id=(HeroId)Enum.Parse(typeof(HeroId),hero);
                    var holder=new GameObject("PreviewHero_"+hero);
                    SceneManager.MoveGameObjectToScene(holder,scene);
                    var rig=HeroRig.Build(holder.transform,id);
                    rig.Animate(0.016f,0f,true,0f,0f,0f,0f,0,false,0f,false,0f,false);
                    rig.Root.rotation=Quaternion.Euler(0f,id==HeroId.Warden?-24f:-30f,0f);
                    int renderers=rig.Root.GetComponentsInChildren<MeshRenderer>().Length;
                    Vector3 camPos;Vector3 look;float fov;
                    if(id==HeroId.Warden){camPos=new Vector3(1.4f,2.6f,7.4f);look=new Vector3(0f,1.55f,0f);fov=36f;}
                    else{camPos=new Vector3(0.55f,1.52f,4.35f);look=new Vector3(0.02f,1.04f,0f);fov=35f;}
                    var camGo=new GameObject("PreviewCam");
                    SceneManager.MoveGameObjectToScene(camGo,scene);
                    var cam=camGo.AddComponent<Camera>();
                    cam.clearFlags=CameraClearFlags.SolidColor;
                    cam.backgroundColor=new Color(0.020f,0.028f,0.050f);
                    cam.fieldOfView=fov;
                    cam.nearClipPlane=0.08f;
                    cam.farClipPlane=80f;
                    cam.allowHDR=true;
                    camGo.transform.position=camPos;
                    camGo.transform.LookAt(look);
                    const int width=1100,height=960;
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
                    string path=PreviewDir+"/"+hero+".png";
                    File.WriteAllBytes(path,shot.EncodeToPNG());
                    lines.Add("HERO_PREVIEW "+path+" renderers="+renderers);
                    // Motion check renders: forward jog and right strafe (root moves so the rig derives velocity).
                    AdvanceRun(rig);
                    cam.targetTexture=target;
                    cam.Render();
                    RenderTexture.active=target;
                    shot.ReadPixels(new Rect(0,0,width,height),0,0);
                    shot.Apply();
                    RenderTexture.active=previous;
                    File.WriteAllBytes(PreviewDir+"/"+hero+"_run.png",shot.EncodeToPNG());
                    lines.Add("HERO_PREVIEW "+PreviewDir+"/"+hero+"_run.png");
                    // Right-strafe banking check (root moves sideways so lateral velocity engages).
                    AdvanceStrafe(rig);
                    cam.targetTexture=target;
                    cam.Render();
                    RenderTexture.active=target;
                    shot.ReadPixels(new Rect(0,0,width,height),0,0);
                    shot.Apply();
                    RenderTexture.active=previous;
                    File.WriteAllBytes(PreviewDir+"/"+hero+"_strafe.png",shot.EncodeToPNG());
                    lines.Add("HERO_PREVIEW "+PreviewDir+"/"+hero+"_strafe.png");
                    UnityEngine.Object.DestroyImmediate(shot);
                    target.Release();
                    UnityEngine.Object.DestroyImmediate(target);
                    UnityEngine.Object.DestroyImmediate(camGo);
                    lines.Add("HERO_PREVIEW_DONE "+hero);
                    UnityEngine.Object.DestroyImmediate(holder);
                }
                UnityEngine.Object.DestroyImmediate(floorMat);
            }
            catch(Exception error)
            {
                lines.Add("HERO_PREVIEW_WARN "+error.GetType().Name+": "+error.Message+" | "+error.StackTrace);
            }
            finally
            {
                try
                {
                    PbrArt.Reset();
                    GardenArt.Reset();
                }
                catch(Exception cleanupError)
                {
                    lines.Add("HERO_PREVIEW_CLEANUP_WARN "+cleanupError.Message);
                }
                EditorSceneManager.CloseScene(scene,true);
            }
            File.WriteAllLines("Artifacts/heroes-preview.log",lines);
            foreach(var line in lines) Debug.Log(line);
        }

        // Advances the rig through a forward jog while moving its root so velocity-derived animation engages,
        // then resets the root in front of the camera for the still.
        static void AdvanceRun(HeroRig rig)
        {
            rig.ResetDeath();
            rig.Root.position=Vector3.zero;
            rig.Root.rotation=Quaternion.Euler(0f,-30f,0f);
            float dt=1f/60f;
            for(int k=0;k<30;k++)
            {
                Vector3 dir=rig.Root.rotation*Vector3.forward*5.8f*dt;
                rig.Root.position+=dir;
                rig.Animate(dt,0.93f,true,0f,0f,0f,0f,0,false,0f,false,0f,false);
            }
            rig.Root.position=Vector3.zero;
            rig.Animate(dt,0.93f,true,0f,0f,0f,0f,0,false,0f,false,0f,false);
        }

        static void AdvanceStrafe(HeroRig rig)
        {
            rig.ResetDeath();
            rig.Root.position=Vector3.zero;
            rig.Root.rotation=Quaternion.Euler(0f,-30f,0f);
            float dt=1f/60f;
            for(int k=0;k<34;k++)
            {
                Vector3 dir=rig.Root.rotation*Vector3.right*5.4f*dt;
                rig.Root.position+=dir;
                rig.Animate(dt,0.87f,true,0f,0f,0f,0f,0,false,0f,false,0f,false);
            }
            rig.Root.position=Vector3.zero;
            rig.Animate(dt,0.87f,true,0f,0f,0f,0f,0,false,0f,false,0f,false);
        }

        static void AddSpot(Scene scene,string name,Vector3 pos,Vector3 lookAt,Color color,float intensity,float range,float angle)
        {
            var go=new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,scene);
            go.transform.position=pos;
            go.transform.rotation=Quaternion.LookRotation((lookAt-pos).normalized);
            var l=go.AddComponent<Light>();
            l.type=LightType.Spot;
            l.color=color;
            l.intensity=intensity;
            l.range=range;
            l.spotAngle=angle;
            l.innerSpotAngle=angle*0.55f;
            l.shadows=LightShadows.Soft;
            l.shadowStrength=0.5f;
        }

        static void AddPoint(Scene scene,string name,Vector3 pos,Color color,float intensity,float range)
        {
            var go=new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,scene);
            go.transform.position=pos;
            var l=go.AddComponent<Light>();
            l.type=LightType.Point;
            l.color=color;
            l.intensity=intensity;
            l.range=range;
            l.shadows=LightShadows.None;
        }
    }
}
