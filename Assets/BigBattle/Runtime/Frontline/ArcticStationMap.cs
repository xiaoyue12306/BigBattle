using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigBattle
{
    public sealed class Obstacle
    {
        public float x,z,hx,hz,height;public int style;
        public float MinX=>x-hx;public float MaxX=>x+hx;public float MinZ=>z-hz;public float MaxZ=>z+hz;
    }

    // FROSTLINE STATION: an original arctic research outpost arena with symmetric cover,
    // central reactor control pad, team spawn gates and realistic PBR lighting.
    public sealed class ArcticStationMap
    {
        public Transform Root, StaticRoot, DynamicRoot;
        public readonly List<Obstacle> Obstacles=new List<Obstacle>();
        public const float BoundX=21.1f, BoundZ=32.5f, SpawnZ=29.3f;
        public static readonly float[] SpawnX={-4.4f,-2.2f,0f,2.2f,4.4f};
        public Light Sun,Fill;
        public Material SkyMat;
        Material ringBlue,ringRed,ringNeutral,auraBlue,auraRed,auraNeutral;
        Renderer pointRingRenderer,pointRing2Renderer,pointAuraRenderer;
        ParticleSystem snowPs; ParticleSystemRenderer snowRenderer;
        Transform reactorRoot; readonly List<Transform> reactorRings=new List<Transform>();
        readonly List<Material> localMats=new List<Material>();
        readonly List<ParticleSystem> particles=new List<ParticleSystem>();
        Material snowParticleMat;
        public int CurrentOwner=-1,CurrentCaptureTeam=-1;float captureProgress=0f;
        float time;
        Material _concrete,_concreteDark,_steel,_steelDark,_whitePanel,_orange,_bluePanel,_tealPanel,_snowCap,_hazard,_ice,_iceCore,_windowLit,_windowWarm,_rock;

        public static Vector3 SpawnPoint(Team team,int index)
        {
            float z=(team==Team.Blue?-1f:1f)*SpawnZ;
            int idx=((index%5)+5)%5;
            return new Vector3(SpawnX[idx],0f,z);
        }
        public static float SpawnYaw(Team team)=>team==Team.Blue?0f:180f;

        static Transform Node(string n,Transform p,Vector3 pos,Vector3? e=null)
        {
            var go=new GameObject(n);var t=go.transform;t.SetParent(p,false);t.localPosition=pos;t.localRotation=Quaternion.Euler(e??Vector3.zero);return t;
        }
        static Transform Part(Transform p,string n,Mesh mesh,Material m,Vector3 pos,Vector3? e=null,bool shadows=true)
        {
            var t=Node(n,p,pos,e);var mf=t.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
            var mr=t.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=m;mr.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;mr.receiveShadows=true;return t;
        }
        static Transform Box(Transform p,string n,Vector3 size,float round,Material m,Vector3 pos,Vector3? e=null,int seg=3,bool shadows=true)=>Part(p,n,PbrArt.RoundBox(size,round,seg),m,pos,e,shadows);
        static Transform Ell(Transform p,string n,Vector3 rad,Material m,Vector3 pos,Vector3? e=null,bool shadows=true)=>Part(p,n,PbrArt.Ellipsoid(rad,18,12),m,pos,e,shadows);
        static Transform Cyl(Transform p,string n,float rT,float rB,float h,Material m,Vector3 pos,Vector3? e=null,int seg=18,bool shadows=true)=>Part(p,n,PbrArt.Cylinder(rT,rB,h,seg,true),m,pos,e,shadows);
        static Transform Cone(Transform p,string n,float r,float h,Material m,Vector3 pos,Vector3? e=null,int seg=8,bool shadows=true)=>Part(p,n,PbrArt.Cylinder(.01f,r,h,seg,true),m,pos,e,shadows);
        static Transform Tor(Transform p,string n,float R,float r,Material m,Vector3 pos,Vector3? e=null,bool shadows=true)=>Part(p,n,PbrArt.Torus(R,r,32,8),m,pos,e,shadows);
        static Transform Quad(Transform p,string n,Mesh mesh,Material m,Vector3 pos,Vector3? e=null,bool shadows=false)=>Part(p,n,mesh,m,pos,e,shadows);

        Material LocalMat(Shader s,Color c,float metallic,float smooth,float emission=0,Color? emit=null,float detail=6,float snow=0,float wear=.16f,float roughNoise=.22f,float stripes=0)
        {
            var m=PbrArt.Pbr(c,metallic,smooth,snow,stripes,emission,emit,detail,wear,roughNoise);
            localMats.Add(m);return m;
        }

        public void Build()
        {
            Clear();
            time=0f;
            Root=new GameObject("ArcticStation").transform;
            StaticRoot=Node("StaticWorld",Root,Vector3.zero);
            DynamicRoot=Node("DynamicWorld",Root,Vector3.zero);
            _concrete=PbrArt.Pbr(new Color(.36f,.4f,.46f),.18f,.42f,0,0,0,null,3.2f,.28f,.26f);
            _concreteDark=PbrArt.Pbr(new Color(.19f,.22f,.27f),.22f,.36f,0,0,0,null,3.5f,.3f,.26f);
            _steel=PbrArt.Steel(false);_steelDark=PbrArt.Steel(true);
            _whitePanel=PbrArt.Pbr(new Color(.78f,.82f,.87f),.45f,.55f,0,0,0,null,3f,.22f,.2f);
            _orange=PbrArt.Pbr(new Color(.85f,.4f,.09f),.4f,.5f,0,0,0,null,3.5f,.24f,.22f);
            _bluePanel=PbrArt.Pbr(new Color(.08f,.24f,.46f),.45f,.52f,0,0,0,null,3.5f,.24f,.22f);
            _tealPanel=PbrArt.Pbr(new Color(.06f,.34f,.38f),.45f,.52f,0,0,0,null,3.5f,.24f,.22f);
            _snowCap=PbrArt.Pbr(new Color(.72f,.78f,.88f),.0f,.26f,1f,0,0,null,2.6f,.03f,.14f);
            _hazard=PbrArt.Hazard(new Color(.82f,.36f,.06f),.35f,.46f);
            _ice=PbrArt.Pbr(new Color(.55f,.78f,.94f),.3f,.88f,.45f,0,.32f,new Color(.22f,.6f,.95f),2.4f,.06f,.12f);
            _iceCore=PbrArt.Pbr(new Color(.72f,.9f,1f),.25f,.94f,0,0,1.4f,new Color(.35f,.8f,1f),3f,.03f,.08f);
            _windowLit=PbrArt.Glow(new Color(.35f,.82f,1f),1.15f);
            _windowWarm=PbrArt.Glow(new Color(1f,.72f,.34f),1.1f);
            _rock=PbrArt.Pbr(new Color(.3f,.36f,.46f),.1f,.32f,1f,0,0,null,1.6f,.22f,.2f);
            BuildEnvironment();
            BuildArenaFloorAndSnow();
            BuildWalls();
            BuildObstacles();
            BuildReactorAndPoint();
            BuildSpawns();
            BuildBackdropStructures();
            BuildWeather();
            try{StaticBatchingUtility.Combine(StaticRoot.gameObject);}catch(System.Exception e){Debug.LogWarning("[Frontline] Static batching skipped: "+e.Message);}
            SetPointState(-1,-1,0f);
            ApplyModifier(Roguelike.Modifier(RoundModifier.Standard));
        }
        public void Clear()
        {
            if(Root!=null){Object.Destroy(Root.gameObject);Root=null;}
            Obstacles.Clear();reactorRings.Clear();localMats.Clear();particles.Clear();
            pointRingRenderer=null;pointRing2Renderer=null;pointAuraRenderer=null;reactorRoot=null;snowPs=null;snowRenderer=null;
            Sun=null;Fill=null;SkyMat=null;
        }

        void BuildEnvironment()
        {
            PbrArt.EnsureShaders();
            var skyShader=Shader.Find("BigBattle/DaySkybox");
            SkyMat=new Material(skyShader);localMats.Add(SkyMat);
            Vector3 sunDir=new Vector3(.42f,.5f,.56f).normalized;
            SkyMat.SetVector("_SunDir",sunDir);SkyMat.SetFloat("_Exposure",.98f);SkyMat.SetFloat("_Clouds",.5f);SkyMat.SetFloat("_Aurora",.36f);
            RenderSettings.skybox=SkyMat;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.38f,.5f,.7f);
            RenderSettings.ambientEquatorColor=new Color(.3f,.35f,.45f);
            RenderSettings.ambientGroundColor=new Color(.18f,.19f,.24f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.6f,.73f,.88f);RenderSettings.fogDensity=.0015f;
            PbrArt.ApplySkyReflection(sunDir.y);
            var sunGo=new GameObject("ArcticSun");sunGo.transform.SetParent(Root,false);sunGo.transform.rotation=Quaternion.LookRotation(-sunDir);
            Sun=sunGo.AddComponent<Light>();Sun.type=LightType.Directional;Sun.color=new Color(1f,.95f,.86f);Sun.intensity=1.02f;Sun.shadows=LightShadows.Soft;Sun.shadowStrength=.82f;Sun.shadowBias=.05f;Sun.shadowNormalBias=.5f;
            var fillGo=new GameObject("ArcticFill");fillGo.transform.SetParent(Root,false);fillGo.transform.rotation=Quaternion.LookRotation(new Vector3(.18f,-.38f,.9f));
            Fill=fillGo.AddComponent<Light>();Fill.type=LightType.Directional;Fill.color=new Color(.6f,.74f,1f);Fill.intensity=.32f;Fill.shadows=LightShadows.None;
            RenderSettings.sun=Sun;
        }

        void BuildArenaFloorAndSnow()
        {
            var groundMat=PbrArt.GroundMat(1f);localMats.Add(groundMat);
            Quad(StaticRoot,"ArenaDeck",PbrArt.GroundQuad(48f,74f),groundMat,new Vector3(0,0,0));
            // Outer snowfield and drifts.
            var snowPlain=PbrArt.Pbr(new Color(.68f,.75f,.86f),.0f,.3f,1f,0,0,null,.32f,.03f,.16f);localMats.Add(snowPlain);
            Quad(StaticRoot,"SnowField",PbrArt.GroundQuad(420f,420f),snowPlain,new Vector3(0,-.07f,0));
            float[,] drifts={{-28,0,-18,9,2.2f,13},{28,0,18,9,2.2f,13},{-28,0,14,7,1.8f,10},{28,0,-14,7,1.8f,10},{-27,0,32,8,2.6f,10},{27,0,-32,8,2.6f,10},{0,0,-36,10,2.4f,8},{0,0,36,10,2.4f,8}};
            for(int i=0;i<drifts.GetLength(0);i++)
                Ell(StaticRoot,"SnowDrift"+i,new Vector3(drifts[i,3],drifts[i,4],drifts[i,5]),_snowCap,new Vector3(drifts[i,0],-.3f,drifts[i,2]));
            // Mountain ring (low-poly faceted peaks with snow reading on upward faces).
            var peaks=new (float x,float z,float r,float h)[]{
                (-62,58,24,40),(8,78,30,52),(58,66,26,44),(96,12,27,46),(84,-44,25,40),(42,-78,24,38),(-8,-86,27,44),(-56,-70,25,40),(-98,-18,28,48),(-88,34,23,38),
                (-40,96,22,36),(44,104,25,42),(118,-24,26,40),(-112,64,28,42),(-30,-118,26,38),(72,-106,24,36)};
            for(int i=0;i<peaks.Length;i++)
            {
                var p=peaks[i];Material m=PbrArt.Pbr(new Color(.27f,.33f,.44f),.05f,.3f,1f,0,0,null,1.2f,.25f,.22f);localMats.Add(m);
                Cone(StaticRoot,"Peak"+i,p.r,p.h,m,new Vector3(p.x,p.h*.5f-.6f,p.z),new Vector3(0,i*37f%360,0),6);
                Cone(StaticRoot,"PeakSub"+i,p.r*.62f,p.h*.8f,m,new Vector3(p.x+p.r*.45f,p.h*.4f-.6f,p.z-p.r*.25f),new Vector3(0,i*61f+22,0),5);
            }
            // Near icy cliffs flanking the base.
            for(int s=-1;s<=1;s+=2)
            {
                Cone(StaticRoot,"IceCliffA"+s,8f,17f,_ice,new Vector3(s*37f,8f,-12f),new Vector3(0,20,0),6);
                Cone(StaticRoot,"IceCliffB"+s,6.5f,12f,_ice,new Vector3(s*42f,5.2f,10f),new Vector3(0,52,0),6);
                Cone(StaticRoot,"IceCliffC"+s,7f,15f,_ice,new Vector3(s*36f,6.8f,26f),new Vector3(0,-16,0),6);
                Cone(StaticRoot,"IceCliffD"+s,6f,13f,_ice,new Vector3(s*40f,5.8f,-28f),new Vector3(0,34,0),6);
            }
            // Scattered ice shards outside the walls.
            for(int i=0;i<14;i++)
            {
                float sx=(i%2==0?-1f:1f)*(24.5f+(i%4)*2.4f);float sz=-30f+i*4.8f;
                Cone(StaticRoot,"IceShard"+i,1.1f+(i%3)*.5f,3f+(i%4)*1.8f,i%3==0?_iceCore:_ice,new Vector3(sx,1.6f,sz),new Vector3((i%3-1)*12f,i*41f,(i%2)*9f),5);
            }
        }

        void BuildWalls()
        {
            // Side walls.
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*22.85f;
                for(int i=0;i<9;i++)
                {
                    float z=-34f+i*8.5f;
                    Box(StaticRoot,"SideWallConcrete",new Vector3(.9f,3.6f,8.35f),.05f,_concrete,new Vector3(x,1.8f,z),null,2);
                    Box(StaticRoot,"SideWallBase",new Vector3(1.1f,.7f,8.4f),.04f,_concreteDark,new Vector3(x-s*.08f,.35f,z),null,2);
                    Box(StaticRoot,"SideWallCap",new Vector3(1.25f,.32f,8.5f),.04f,_steelDark,new Vector3(x,3.72f,z),null,2);
                    Box(StaticRoot,"SideWallSnow",new Vector3(1.4f,.18f,8.5f),.06f,_snowCap,new Vector3(x,3.96f,z),null,2);
                    // Inner accent stripe and light strip.
                    Box(StaticRoot,"SideStripe",new Vector3(.08f,.34f,8.0f),.02f,_orange,new Vector3(x-s*.46f,1.05f,z),null,2);
                    Box(StaticRoot,"SideLight",new Vector3(.06f,.12f,2.6f),.02f,_windowLit,new Vector3(x-s*.47f,2.7f,z),null,2,false);
                    if(i%2==0)Box(StaticRoot,"SideLightWarm",new Vector3(.06f,.12f,1.8f),.02f,_windowWarm,new Vector3(x-s*.47f,2.7f,z),null,2,false);
                }
                // Pilasters, pipes and antennae along blocks.
                for(int i=0;i<=9;i++)
                {
                    float z=-38.25f+i*8.5f;
                    if(z<-34.2f||z>34.2f)continue;
                    Box(StaticRoot,"Pilaster",new Vector3(1.35f,4.4f,.85f),.05f,_concreteDark,new Vector3(x,2.2f,z),null,2);
                    Box(StaticRoot,"PilasterTrim",new Vector3(.12f,1.1f,.5f),.02f,_steel,new Vector3(x-s*.7f,2.5f,z),null,2);
                    Box(StaticRoot,"PilasterLight",new Vector3(.07f,1.5f,.16f),.02f,_windowLit,new Vector3(x-s*.72f,2.5f,z),null,2,false);
                }
                Cyl(StaticRoot,"WallPipeTop",.11f,.11f,68f,_steel,new Vector3(x-s*.72f,3.25f,0),new Vector3(90,0,0),12);
                Cyl(StaticRoot,"WallPipeMid",.07f,.07f,68f,_orange,new Vector3(x-s*.8f,2.2f,0),new Vector3(90,0,0),10);
                for(int k=0;k<4;k++)
                {
                    float z=-24f+k*16f;
                    Box(StaticRoot,"PipeBracket",new Vector3(.22f,.75f,.25f),.03f,_steelDark,new Vector3(x-s*.68f,2.75f,z),null,2);
                    Box(StaticRoot,"WallSign",new Vector3(.06f,.5f,2.2f),.02f,k%2==0?_bluePanel:_whitePanel,new Vector3(x-s*.48f,2.15f,z+4f),null,2);
                }
                // Upper gantry rail and lamps.
                Box(StaticRoot,"WallRail",new Vector3(.16f,.16f,68f),.03f,_steelDark,new Vector3(x-s*.5f,4.25f,0),null,2);
                for(int k=0;k<5;k++)
                {
                    float z=-28f+k*14f;
                    Box(StaticRoot,"LampPost",new Vector3(.14f,2.8f,.14f),.03f,_steelDark,new Vector3(x-s*1.2f,4.4f,z),null,2);
                    Box(StaticRoot,"LampArm",new Vector3(1.1f,.1f,.12f),.02f,_steelDark,new Vector3(x-s*1.65f,5.7f,z),null,2);
                    Box(StaticRoot,"LampHead",new Vector3(.55f,.16f,.32f),.05f,_steelDark,new Vector3(x-s*2.1f,5.62f,z),new Vector3(0,0,-s*12),2);
                    Box(StaticRoot,"LampGlow",new Vector3(.4f,.04f,.24f),.01f,_windowLit,new Vector3(x-s*2.12f,5.52f,z),new Vector3(0,0,-s*12),2,false);
                }
            }
            // Back walls with centre spawn gate.
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*34.3f;
                float sign=s; // +1 red side, -1 blue side
                Material teamPanel=sign<0?_bluePanel:_orange;
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=0;i<3;i++)
                    {
                        float x=side*(4.6f+2.85f+i*5.7f);
                        Box(StaticRoot,"BackWall",new Vector3(5.62f,4.4f,.95f),.05f,_concrete,new Vector3(x,2.2f,z),null,2);
                        Box(StaticRoot,"BackWallCap",new Vector3(5.7f,.32f,1.25f),.04f,_steelDark,new Vector3(x,4.5f,z),null,2);
                        Box(StaticRoot,"BackWallSnow",new Vector3(5.7f,.18f,1.4f),.05f,_snowCap,new Vector3(x,4.72f,z),null,2);
                        Box(StaticRoot,"BackPanel",new Vector3(3.6f,1.4f,.08f),.03f,i==1?teamPanel:_whitePanel,new Vector3(x,2.7f,-s*.5f),null,2);
                        Box(StaticRoot,"BackLight",new Vector3(2.4f,.1f,.06f),.02f,_windowLit,new Vector3(x,3.72f,-s*.52f),null,2,false);
                    }
                }
                // Gate columns + header + hazard bumper.
                for(int gx=-1;gx<=1;gx+=2)
                {
                    Box(StaticRoot,"GateColumn",new Vector3(1.2f,5.1f,1.35f),.06f,_steelDark,new Vector3(gx*3.75f,2.55f,z),null,2);
                    Box(StaticRoot,"GateColumnTrim",new Vector3(.22f,3.6f,.12f),.03f,sign<0?_windowLit:GlowWarm,new Vector3(gx*3.16f,2.4f,z-s*.72f),null,2,false);
                    Box(StaticRoot,"GateColumnBase",new Vector3(1.5f,.7f,1.7f),.05f,_hazard,new Vector3(gx*3.75f,.35f,z-s*.05f),null,2);
                    Box(StaticRoot,"GateColumnSnow",new Vector3(1.4f,.2f,1.6f),.06f,_snowCap,new Vector3(gx*3.75f,5.15f,z),null,2);
                }
                Box(StaticRoot,"GateHeader",new Vector3(9.2f,1.25f,1.35f),.06f,_steelDark,new Vector3(0,4.75f,z),null,2);
                Box(StaticRoot,"GateHeaderTrim",new Vector3(6.8f,.34f,.1f),.03f,teamPanel,new Vector3(0,4.75f,z-s*.72f),null,2);
                Box(StaticRoot,"GateHeaderSnow",new Vector3(9.2f,.18f,1.6f),.06f,_snowCap,new Vector3(0,5.46f,z),null,2);
                Box(StaticRoot,"GateLamp",new Vector3(5.2f,.1f,.1f),.02f,sign<0?_windowLit:GlowWarm,new Vector3(0,4.42f,z-s*.72f),null,2,false);
                // Energy gate hologram (not static-batched so it can animate as a local material).
                var gateMat=PbrArt.Holo(sign<0?new Color(.18f,.55f,1f):new Color(1f,.32f,.22f),.85f);localMats.Add(gateMat);
                var gate=Quad(DynamicRoot,"SpawnGate",PbrArt.Panel(6.4f,4.0f,.28f,8,1),gateMat,new Vector3(0,2.15f,z-s*.62f));gate.localRotation=Quaternion.Euler(0,s==1?180f:0f,0);
            }
        }
        Material GlowWarm=>_windowWarm;

        void AddObstacle(float x,float z,float hx,float hz,float h,int style)
        {
            Obstacles.Add(new Obstacle{x=x,z=z,hx=hx,hz=hz,height=h,style=style});
            switch(style)
            {
                case 0:Cargo(x,z,hx,hz,h);break;
                case 1:Barrier(x,z,hx,hz,h);break;
                case 2:Generator(x,z,hx,hz,h);break;
                case 3:Crates(x,z,hx,hz,h);break;
                default:IceRock(x,z,hx,hz,h);break;
            }
        }
        void SnowCap(float x,float z,float hx,float hz,float top)
        {
            Box(StaticRoot,"CoverSnow",new Vector3(hx*2f+.1f,.14f,hz*2f+.1f),.06f,_snowCap,new Vector3(x,top+.05f,z),null,2);
        }
        void Cargo(float x,float z,float hx,float hz,float h)
        {
            bool alongX=hx>=hz;float w=hx*2-.08f,d=hz*2-.08f;
            Material body=PbrArt.Pbr(new Color(.72f,.33f,.1f),.45f,.48f,0,0,0,null,3.2f,.34f,.24f);
            var second=PbrArt.Pbr(new Color(.1f,.26f,.42f),.45f,.5f,0,0,0,null,3.2f,.32f,.24f);
            if((Mathf.RoundToInt(x*3+z*2))%2==0)body=second;
            localMats.Add(body);
            Box(StaticRoot,"CargoBody",new Vector3(w,h-.18f,d),.04f,body,new Vector3(x,(h-.18f)*.5f,z),null,2);
            // Corner posts.
            for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2)
                Box(StaticRoot,"CargoPost",new Vector3(.16f,h-.12f,.16f),.02f,_steelDark,new Vector3(x+sx*(hx-.12f),(h-.12f)*.5f,z+sz*(hz-.12f)),null,2);
            // Ribs along the long faces.
            if(alongX)
            {
                for(int i=-2;i<=2;i++)
                {
                    Box(StaticRoot,"CargoRibFront",new Vector3(.08f,h*.7f,d+.05f),.02f,_steel,new Vector3(x+i*hx*.36f,h*.52f,z),null,2);
                }
                Box(StaticRoot,"CargoHazard",new Vector3(w,.26f,.06f),.02f,_hazard,new Vector3(x,h*.26f,z-hz+.0f),null,2);
                Box(StaticRoot,"CargoDoor",new Vector3(.07f,h*.72f,d*.86f),.02f,_steelDark,new Vector3(x+hx-.03f,h*.52f,z),null,2);
                Box(StaticRoot,"CargoDoorR",new Vector3(.07f,h*.72f,d*.86f),.02f,_steelDark,new Vector3(x-hx+.03f,h*.52f,z),null,2);
            }
            else
            {
                for(int i=-2;i<=2;i++)
                    Box(StaticRoot,"CargoRibSide",new Vector3(w+.05f,h*.7f,.08f),.02f,_steel,new Vector3(x,h*.52f,z+i*hz*.36f),null,2);
                Box(StaticRoot,"CargoHazard",new Vector3(.06f,.26f,w),.02f,_hazard,new Vector3(x+hx-.0f,h*.26f,z),null,2);
            }
            Box(StaticRoot,"CargoTopFrame",new Vector3(w+.08f,.12f,d+.08f),.03f,_steelDark,new Vector3(x,h-.2f,z),null,2);
            Box(StaticRoot,"CargoTopBox",new Vector3(w*.32f,.2f,d*.4f),.03f,_steel,new Vector3(x-w*.2f,h-.05f,z+d*.1f),null,2);
            SnowCap(x,z,hx,hz,h);
        }
        void Barrier(float x,float z,float hx,float hz,float h)
        {
            Material concrete=PbrArt.Pbr(new Color(.55f,.58f,.62f),.12f,.42f,0,0,0,null,4f,.3f,.26f);localMats.Add(concrete);
            Box(StaticRoot,"BarrierBase",new Vector3(hx*2f,h*.62f,hz*2f),.07f,concrete,new Vector3(x,h*.31f,z),null,2);
            Box(StaticRoot,"BarrierTop",new Vector3(hx*2f-.24f,h*.42f,hz*1.25f),.06f,concrete,new Vector3(x,h*.79f,z),null,2);
            Box(StaticRoot,"BarrierStripe",new Vector3(hx*2f-.3f,.16f,hz*1.28f+.02f),.02f,_hazard,new Vector3(x,h*.84f,z),null,2);
            Box(StaticRoot,"BarrierStripeLow",new Vector3(hx*2f+.02f,.1f,hz*2f+.02f),.02f,_hazard,new Vector3(x,h*.18f,z),null,2);
            SnowCap(x,z,hx,hz,h);
        }
        void Generator(float x,float z,float hx,float hz,float h)
        {
            Box(StaticRoot,"GenBase",new Vector3(hx*2f,.45f,hz*2f),.05f,_steelDark,new Vector3(x,.225f,z),null,2);
            Box(StaticRoot,"GenBody",new Vector3(hx*2f-.3f,h-1.0f,hz*2f-.3f),.07f,_steel,new Vector3(x,.45f+(h-1.0f)*.5f,z),null,2);
            Box(StaticRoot,"GenCore",new Vector3(hx*2f-.62f,h*.42f,hz*2f-.62f),.05f,_windowLit,new Vector3(x,h*.5f,z),null,2,false);
            Box(StaticRoot,"GenBand1",new Vector3(hx*2f-.2f,.14f,hz*2f-.2f),.04f,_bluePanel,new Vector3(x,h*.33f,z),null,2);
            Box(StaticRoot,"GenBand2",new Vector3(hx*2f-.2f,.14f,hz*2f-.2f),.04f,_bluePanel,new Vector3(x,h*.68f,z),null,2);
            Box(StaticRoot,"GenTop",new Vector3(hx*2f-.1f,.25f,hz*2f-.1f),.06f,_steelDark,new Vector3(x,h-.25f,z),null,2);
            Box(StaticRoot,"GenTopBox",new Vector3(hx*2f*.55f,.26f,hz*2f*.55f),.04f,_hazard,new Vector3(x,h-.06f,z),null,2);
            Cyl(StaticRoot,"GenPipeR",.1f,.1f,h*.78f,_orange,new Vector3(x+hx-.1f,h*.5f,z-hz*.55f),null,12);
            Cyl(StaticRoot,"GenPipeL",.08f,.08f,h*.7f,_steelDark,new Vector3(x-hx+.08f,h*.5f,z+hz*.55f),null,12);
            Cyl(StaticRoot,"GenAntenna",.025f,.035f,1.5f,_steelDark,new Vector3(x+hx*.4f,h+.72f,z-hz*.35f),null,8);
            Ell(StaticRoot,"GenSensor",new Vector3(.16f,.13f,.16f),_windowLit,new Vector3(x+hx*.4f,h+1.4f,z-hz*.35f),null,false);
            SnowCap(x,z,hx,hz,h);
        }
        void Crates(float x,float z,float hx,float hz,float h)
        {
            Material crate=PbrArt.Pbr(new Color(.28f,.38f,.36f),.45f,.45f,0,0,0,null,4f,.3f,.24f);localMats.Add(crate);
            Material crate2=PbrArt.Pbr(new Color(.45f,.44f,.38f),.5f,.45f,0,0,0,null,4f,.3f,.24f);localMats.Add(crate2);
            Box(StaticRoot,"CrateA",new Vector3(hx*1.75f,h*.58f,hz*1.7f),.045f,crate,new Vector3(x-hx*.1f,h*.29f,z-hz*.1f),null,2);
            Box(StaticRoot,"CrateB",new Vector3(hx*1.15f,h*.46f,hz*1.15f),.045f,crate2,new Vector3(x+hx*.28f,h*.23f,z+hz*.3f),null,2);
            Box(StaticRoot,"CrateC",new Vector3(hx*1.05f,h*.42f,hz*1.05f),.045f,crate2,new Vector3(x-hx*.15f,h*.79f,z-hz*.05f),new Vector3(0,8,0),2);
            Box(StaticRoot,"CrateStrapA",new Vector3(hx*1.78f,.08f,hz*1.72f),.02f,_steelDark,new Vector3(x-hx*.1f,h*.55f,z-hz*.1f),null,2);
            Box(StaticRoot,"CrateGlow",new Vector3(.2f,.08f,.03f),.02f,_windowLit,new Vector3(x-hx*.1f,h*.42f,z-hz*.1f-hz*.86f),null,2,false);
            SnowCap(x,z,hx,hz,h);
        }
        void IceRock(float x,float z,float hx,float hz,float h)
        {
            Ell(StaticRoot,"IceRockBase",new Vector3(hx*1.1f,.6f,hz*1.1f),_snowCap,new Vector3(x,0f,z));
            var shards=new (float ox,float oz,float r,float hh,float tilt,float yaw)[]{
                (0,0,.62f,1.0f,0,10),(-.48f,.3f,.42f,.78f,-14,45),(.45f,-.25f,.46f,.72f,12,-30),(.1f,.45f,.36f,.55f,18,90),(-.3f,-.4f,.34f,.5f,-16,-70)};
            for(int i=0;i<shards.Length;i++)
            {
                var s=shards[i];
                Cone(StaticRoot,"IceShardRock"+i,hx*s.r*1.25f,h*s.hh,i%2==0?_ice:_iceCore,new Vector3(x+s.ox*hx,h*s.hh*.42f,z+s.oz*hz),new Vector3(s.tilt*1f,s.yaw,s.tilt*.6f),5);
            }
        }

        void BuildObstacles()
        {
            // Cargo containers (180-degree symmetric).
            AddObstacle(-12.6f,-11.2f,1.75f,1.1f,2.55f,0);
            AddObstacle(12.6f,11.2f,1.75f,1.1f,2.55f,0);
            AddObstacle(13.3f,-5.8f,1.15f,1.95f,2.7f,0);
            AddObstacle(-13.3f,5.8f,1.15f,1.95f,2.7f,0);
            // Jersey barriers around the control point.
            AddObstacle(8.4f,4.5f,1.95f,.42f,1.25f,1);
            AddObstacle(-8.4f,-4.5f,1.95f,.42f,1.25f,1);
            AddObstacle(-8.4f,4.5f,1.95f,.42f,1.25f,1);
            AddObstacle(8.4f,-4.5f,1.95f,.42f,1.25f,1);
            // Generator pylons on the approaches.
            AddObstacle(-5.4f,-16.8f,.95f,.95f,3.35f,2);
            AddObstacle(5.4f,16.8f,.95f,.95f,3.35f,2);
            // Crate stacks.
            AddObstacle(4.9f,-20.6f,1.0f,1.0f,1.55f,3);
            AddObstacle(-4.9f,20.6f,1.0f,1.0f,1.55f,3);
            // Spawn-side low walls.
            AddObstacle(-9.8f,-22.6f,2.15f,.45f,1.35f,1);
            AddObstacle(9.8f,22.6f,2.15f,.45f,1.35f,1);
            // Corner frozen boulders.
            AddObstacle(-17.2f,-16.6f,1.45f,1.45f,2.5f,4);
            AddObstacle(17.2f,16.6f,1.45f,1.45f,2.5f,4);
            AddObstacle(17.2f,-16.6f,1.45f,1.45f,2.5f,4);
            AddObstacle(-17.2f,16.6f,1.45f,1.45f,2.5f,4);
            // Decorative pylons marking the 6.2m capture radius (outside obstacle footprint).
            for(int i=0;i<4;i++)
            {
                float a=45f+i*90f;Vector3 p=new Vector3(Mathf.Cos(a*Mathf.Deg2Rad)*8.5f,0,Mathf.Sin(a*Mathf.Deg2Rad)*8.5f);
                Cyl(StaticRoot,"PointBollard",.26f,.34f,1.15f,_steelDark,p+new Vector3(0,.575f,0),null,12);
                Cyl(StaticRoot,"PointBollardGlow",.28f,.28f,.12f,i%2==0?_windowLit:_windowWarm,p+new Vector3(0,.92f,0),null,12,false);
                Box(StaticRoot,"PointBollardCap",new Vector3(.5f,.16f,.5f),.06f,_snowCap,p+new Vector3(0,1.2f,0),null,2);
            }
            // Non-colliding edge crates & props near walls for scenery.
            for(int s=-1;s<=1;s+=2)
            {
                Box(StaticRoot,"EdgeCrate",new Vector3(1.1f,1.05f,1.1f),.05f,_steel,new Vector3(s*20.0f,.525f,-6f),new Vector3(0,12*s,0),2);
                Box(StaticRoot,"EdgeCrate2",new Vector3(1.1f,1.05f,1.1f),.05f,_steel,new Vector3(s*20.1f,1.58f,-6.1f),new Vector3(0,26*s,0),2);
                Box(StaticRoot,"EdgeCrate3",new Vector3(1.2f,1.0f,1.2f),.05f,_tealPanel,new Vector3(s*20.1f,.5f,7.2f),new Vector3(0,-8*s,0),2);
                SnowCap(s*20.1f,7.2f,.6f,.6f,1.02f);
                Cyl(StaticRoot,"EdgeTank",.45f,.45f,1.4f,_orange,new Vector3(s*20.2f,.7f,-20f),null,14);
                Cyl(StaticRoot,"EdgeTankTop",.47f,.47f,.14f,_steelDark,new Vector3(s*20.2f,1.47f,-20f),null,14);
                Cyl(StaticRoot,"EdgeTank2",.34f,.34f,1.1f,_whitePanel,new Vector3(s*20.3f,.55f,19.5f),null,14);
            }
        }

        void BuildReactorAndPoint()
        {
            // Ground guide ring (dynamic, team coloured).
            var baseRing=PbrArt.Pbr(new Color(.7f,.76f,.82f),.4f,.6f,0,0,0,null,4f,.05f,.1f);
            Cyl(DynamicRoot,"PointBase",6.32f,6.32f,.05f,_concreteDark,new Vector3(0,.03f,0),null,48,false);
            pointRingRenderer=Quad(DynamicRoot,"PointRing",PbrArt.Torus(6.28f,.075f,56,8),null,new Vector3(0,.075f,0)).GetComponent<Renderer>();
            pointRingRenderer.shadowCastingMode=ShadowCastingMode.Off;
            pointRing2Renderer=Quad(DynamicRoot,"PointRingInner",PbrArt.Torus(2.35f,.045f,40,8),null,new Vector3(0,.07f,0)).GetComponent<Renderer>();
            pointRing2Renderer.shadowCastingMode=ShadowCastingMode.Off;
            pointAuraRenderer=Quad(DynamicRoot,"PointAura",PbrArt.GroundQuad(18.2f,18.2f),null,new Vector3(0,.045f,0)).GetComponent<Renderer>();
            pointAuraRenderer.shadowCastingMode=ShadowCastingMode.Off;
            ringBlue=PbrArt.Pbr(new Color(.12f,.45f,1f),.3f,.65f,0,0,.95f,new Color(.15f,.55f,1f),4f,.02f,.06f);
            ringRed=PbrArt.Pbr(new Color(1f,.24f,.24f),.3f,.65f,0,0,.95f,new Color(1f,.22f,.22f),4f,.02f,.06f);
            ringNeutral=PbrArt.Pbr(new Color(.82f,.87f,.94f),.35f,.65f,0,0,.85f,new Color(.75f,.85f,1f),4f,.02f,.06f);
            auraBlue=PbrArt.Aura(new Color(.16f,.55f,1.2f),.26f,3,.7f,1.1f,.5f);
            auraRed=PbrArt.Aura(new Color(1.25f,.3f,.28f),.26f,3,.7f,1.1f,.5f);
            auraNeutral=PbrArt.Aura(new Color(.7f,.88f,1.1f),.18f,3,.7f,1.1f,.35f);
            // Floating reactor above the pad.
            reactorRoot=Node("ReactorCore",DynamicRoot,new Vector3(0,8.1f,0));
            Ell(reactorRoot,"ReactorOrb",new Vector3(.85f,.85f,.85f),PbrArt.Glow(new Color(.55f,.86f,1f),1.5f),Vector3.zero,null,false);
            Tor(reactorRoot,"ReactorCageA",1.25f,.07f,_steel,Vector3.zero,new Vector3(24,0,0));
            Tor(reactorRoot,"ReactorCageB",1.25f,.07f,_steel,Vector3.zero,new Vector3(-24,0,90));
            Tor(reactorRoot,"ReactorCageC",1.25f,.05f,_steelDark,Vector3.zero,new Vector3(0,0,0));
            Ell(reactorRoot,"ReactorInner",new Vector3(.42f,.42f,.42f),PbrArt.Glow(new Color(.9f,.97f,1f),1.9f),Vector3.zero,null,false);
            // Slowly rotating outer rings.
            for(int i=0;i<3;i++)
            {
                var rotor=Node("ReactorRotor"+i,DynamicRoot,new Vector3(0,8.1f,0),new Vector3(68+i*24,i*35,i*50));
                Part(rotor,"RotorRing",PbrArt.Torus(1.95f+i*.32f,.06f,44,8),_steelDark,Vector3.zero,null,true);
                for(int k=0;k<3;k++)Box(rotor,"RotorClamp",new Vector3(.24f,.18f,.3f),.04f,i==0?_windowLit:_windowWarm,new Vector3(Mathf.Cos(k*2.094f)*(1.95f+i*.32f),Mathf.Sin(k*2.094f)*(1.95f+i*.32f),0),new Vector3(0,0,k*120f),2,false);
                reactorRings.Add(rotor);
            }
            // Vertical soft energy column connecting orb and pad.
            var beamMat=PbrArt.Aura(new Color(.45f,.8f,1.15f),.4f,1,.65f,1.3f,.5f);
            for(int i=0;i<2;i++)
            {
                var beam=Quad(DynamicRoot,"ReactorBeam",PbrArt.Panel(2.4f,7.4f,0,1,1),beamMat,new Vector3(0,4.1f,0));beam.localRotation=Quaternion.Euler(0,i*90f,0);
            }
        }

        void BuildSpawns()
        {
            var ringB=PbrArt.Glow(new Color(.15f,.55f,1f),1.25f);
            var ringR=PbrArt.Glow(new Color(1f,.26f,.26f),1.25f);
            for(int team=0;team<2;team++)
            {
                Team t=team==0?Team.Blue:Team.Red;Material ring=team==0?ringB:ringR;
                float z=(team==0?-1f:1f)*SpawnZ;
                for(int i=0;i<5;i++)
                {
                    Vector3 p=new Vector3(SpawnX[i],0,z);
                    Cyl(StaticRoot,"SpawnPad",.82f,.82f,.035f,_steelDark,p+new Vector3(0,.02f,0),null,22,false);
                    Quad(StaticRoot,"SpawnPadRing",PbrArt.Torus(.68f,.035f,28,7),ring,p+new Vector3(0,.045f,0),null,false);
                    Box(StaticRoot,"SpawnPadArrow",new Vector3(.16f,.02f,.5f),.02f,ring,p+new Vector3(0,.05f,(team==0?.15f:-.15f)),null,2,false);
                }
                // Two supply racks beside each gate.
                for(int s=-1;s<=1;s+=2)
                {
                    Box(StaticRoot,"SpawnTerminal",new Vector3(.8f,1.25f,.5f),.05f,_steelDark,new Vector3(s*9.6f,.625f,z+(team==0?1.7f:-1.7f)),null,2);
                    Box(StaticRoot,"SpawnTerminalGlow",new Vector3(.52f,.4f,.05f),.02f,ring,new Vector3(s*9.6f,.86f,z+(team==0?1.43f:-1.43f)),null,2,false);
                    Box(StaticRoot,"SpawnTerminalSnow",new Vector3(.9f,.12f,.6f),.04f,_snowCap,new Vector3(s*9.6f,1.31f,z+(team==0?1.7f:-1.7f)),null,2);
                }
            }
            // Team-coloured sign over each side approach.
            Box(StaticRoot,"SpawnArchL",new Vector3(.34f,3.3f,.34f),.05f,_steelDark,new Vector3(-6.9f,1.65f,-24.5f),null,2);
            Box(StaticRoot,"SpawnArchR",new Vector3(.34f,3.3f,.34f),.05f,_steelDark,new Vector3(6.9f,1.65f,-24.5f),null,2);
            Box(StaticRoot,"SpawnArchTop",new Vector3(14.2f,.34f,.34f),.05f,_steelDark,new Vector3(0,3.3f,-24.5f),null,2);
            Box(StaticRoot,"SpawnArchSign",new Vector3(3.6f,.7f,.16f),.03f,_bluePanel,new Vector3(0,3.28f,-24.5f),null,2);
            Box(StaticRoot,"SpawnArchGlow",new Vector3(2.6f,.1f,.08f),.02f,_windowLit,new Vector3(0,3.28f,-24.4f),null,2,false);
            Box(StaticRoot,"SpawnArchL2",new Vector3(.34f,3.3f,.34f),.05f,_steelDark,new Vector3(-6.9f,1.65f,24.5f),null,2);
            Box(StaticRoot,"SpawnArchR2",new Vector3(.34f,3.3f,.34f),.05f,_steelDark,new Vector3(6.9f,1.65f,24.5f),null,2);
            Box(StaticRoot,"SpawnArchTop2",new Vector3(14.2f,.34f,.34f),.05f,_steelDark,new Vector3(0,3.3f,24.5f),null,2);
            Box(StaticRoot,"SpawnArchSign2",new Vector3(3.6f,.7f,.16f),.03f,_orange,new Vector3(0,3.28f,24.5f),null,2);
            Box(StaticRoot,"SpawnArchGlow2",new Vector3(2.6f,.1f,.08f),.02f,_windowWarm,new Vector3(0,3.28f,24.4f),null,2,false);
        }

        void BuildBackdropStructures()
        {
            // Hangar module on the west side.
            Box(StaticRoot,"HangarBase",new Vector3(13f,5.2f,22f),.25f,_whitePanel,new Vector3(-34.5f,2.6f,-6f));
            Box(StaticRoot,"HangarStripe",new Vector3(13.2f,1.1f,22.2f),.1f,_orange,new Vector3(-34.5f,4.0f,-6f));
            Cyl(StaticRoot,"HangarRoof",6.8f,6.8f,22.5f,_whitePanel,new Vector3(-35f,5.6f,-6f),new Vector3(90,0,0),20);
            Box(StaticRoot,"HangarDoor",new Vector3(.2f,4.4f,7.5f),.08f,_steelDark,new Vector3(-27.4f,2.2f,-4f));
            Box(StaticRoot,"HangarDoorGlow",new Vector3(.12f,.22f,6.4f),.03f,_windowLit,new Vector3(-27.25f,3.6f,-4f),null,2,false);
            Box(StaticRoot,"HangarWindows",new Vector3(.12f,.55f,12f),.02f,_windowWarm,new Vector3(-27.35f,5.1f,-8f),null,2,false);
            Ell(StaticRoot,"HangarDome",new Vector3(3.2f,2.4f,3.2f),_whitePanel,new Vector3(-31f,13f,-2f));
            Cyl(StaticRoot,"HangarMast",.14f,.22f,9f,_steelDark,new Vector3(-33f,17f,6f),null,10);
            Tor(StaticRoot,"HangarRadar",2.2f,.16f,_steel,new Vector3(-33f,19f,6f),new Vector3(55,20,0));
            // East-side lab module.
            Box(StaticRoot,"LabBase",new Vector3(11f,5.2f,18f),.22f,_concreteDark,new Vector3(34.5f,2.6f,8f));
            Box(StaticRoot,"LabPanel",new Vector3(11.2f,1.4f,18.2f),.12f,_tealPanel,new Vector3(34.5f,3.5f,8f));
            Box(StaticRoot,"LabRoof",new Vector3(10f,.3f,17f),.1f,_steelDark,new Vector3(34.5f,5.3f,8f));
            Box(StaticRoot,"LabWindows",new Vector3(.12f,.8f,9f),.02f,_windowLit,new Vector3(28.95f,3.3f,8f),null,2,false);
            Box(StaticRoot,"LabRoofUnit",new Vector3(3.2f,1.3f,4.2f),.12f,_whitePanel,new Vector3(35f,6.0f,10f));
            Cyl(StaticRoot,"LabTank",1.5f,1.5f,5.5f,_orange,new Vector3(37f,2.75f,-2f),null,18);
            Ell(StaticRoot,"LabTankCap",new Vector3(1.6f,1f,1.6f),_whitePanel,new Vector3(37f,5.6f,-2f));
            // North comms tower behind red spawn.
            Box(StaticRoot,"CommsBase",new Vector3(9f,3.2f,4f),.15f,_concreteDark,new Vector3(0,1.6f,42f));
            Cyl(StaticRoot,"CommsMast",.16f,.32f,17f,_steelDark,new Vector3(-4f,11.7f,42f),null,10);
            Ell(StaticRoot,"CommsDish",new Vector3(2.6f,.45f,2.6f),_whitePanel,new Vector3(-4f,15.5f,41.4f),new Vector3(48,20,0));
            Ell(StaticRoot,"CommsBeacon",new Vector3(.2f,.2f,.2f),_windowWarm,new Vector3(-4f,20.4f,42f),null,false);
            Box(StaticRoot,"CommsHut",new Vector3(4.5f,2.6f,3f),.1f,_bluePanel,new Vector3(5f,1.3f,43f));
            Box(StaticRoot,"CommsHutGlow",new Vector3(2.6f,.25f,.06f),.02f,_windowLit,new Vector3(5f,2f,41.46f),null,2,false);
            SnowCap(0f,42f,4.5f,2f,3.25f);
            // South radar shed behind blue spawn.
            Box(StaticRoot,"SouthHut",new Vector3(10f,3.8f,3.4f),.2f,_whitePanel,new Vector3(6f,1.9f,-42f));
            Box(StaticRoot,"SouthHutStripe",new Vector3(10.1f,.6f,3.5f),.06f,_orange,new Vector3(6f,2.7f,-42f));
            Box(StaticRoot,"SouthHutGlow",new Vector3(4.2f,.3f,.06f),.02f,_windowLit,new Vector3(6f,2.1f,-40.28f),null,2,false);
            Cyl(StaticRoot,"SouthMast",.14f,.26f,12f,_steelDark,new Vector3(-6f,8.5f,-42f),null,10);
            Tor(StaticRoot,"SouthDish",1.8f,.14f,_steel,new Vector3(-6f,12.4f,-41.6f),new Vector3(-50,15,0));
            // Cargo stacks outside walls for silhouette.
            for(int i=0;i<4;i++)
            {
                float sx=(i%2==0?-1f:1f)*(26.5f+i*.6f);float sz=-22f+i*9f;
                Box(StaticRoot,"OuterCargo",new Vector3(3.2f,2.5f,2.2f),.08f,i%2==0?_orange:_tealPanel,new Vector3(sx,1.25f,sz),new Vector3(0,i*7f,0),2);
                SnowCap(sx,sz,1.6f,1.1f,2.52f);
            }
            // Snow-covered perimeter poles with hazard lights.
            for(int s=-1;s<=1;s+=2)for(int k=0;k<4;k++)
            {
                float x=s*24.4f,z=-30f+k*20f;
                Cyl(StaticRoot,"PerimeterPole",.07f,.1f,5.5f,_steelDark,new Vector3(x,2.75f,z),null,8);
                Ell(StaticRoot,"PerimeterLamp",new Vector3(.18f,.14f,.18f),_windowWarm,new Vector3(x,5.58f,z),null,false);
            }
        }

        void BuildWeather()
        {
            snowParticleMat=PbrArt.SpriteAlpha("circle_02",new Color(.95f,.97f,1f,.85f),1f);localMats.Add(snowParticleMat);
            var dustMat=PbrArt.SpriteAlpha("smoke_04",new Color(.86f,.91f,.98f,.3f),1f);localMats.Add(dustMat);
            var go=new GameObject("Snowfall");go.transform.SetParent(DynamicRoot,false);go.transform.localPosition=new Vector3(0,13f,0);
            snowPs=go.AddComponent<ParticleSystem>();particles.Add(snowPs);
            var main=snowPs.main;main.loop=true;main.prewarm=true;main.startLifetime=new ParticleSystem.MinMaxCurve(7f,11f);main.startSpeed=new ParticleSystem.MinMaxCurve(.2f,.8f);main.startSize=new ParticleSystem.MinMaxCurve(.028f,.058f);
            main.startColor=new ParticleSystem.MinMaxGradient(new Color(1,1,1,.85f),new Color(.9f,.95f,1f,.55f));main.maxParticles=900;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=.06f;main.startRotation=new ParticleSystem.MinMaxCurve(0f,6.28f);
            var em=snowPs.emission;em.enabled=true;em.rateOverTime=new ParticleSystem.MinMaxCurve(160f);
            var shape=snowPs.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(54f,1.5f,82f);
            var vel=snowPs.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;vel.x=new ParticleSystem.MinMaxCurve(1.1f,1.8f);vel.y=new ParticleSystem.MinMaxCurve(-1.9f,-1.2f);vel.z=new ParticleSystem.MinMaxCurve(.3f,.9f);
            var col=snowPs.colorOverLifetime;col.enabled=true;col.color=new ParticleSystem.MinMaxGradient(new Gradient{alphaKeys=new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.12f),new GradientAlphaKey(1f,.8f),new GradientAlphaKey(0f,1f)},colorKeys=new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)}});
            var noise=snowPs.noise;noise.enabled=true;noise.strength=.55f;noise.frequency=.24f;noise.scrollSpeed=.3f;
            snowRenderer=go.GetComponent<ParticleSystemRenderer>();snowRenderer.sharedMaterial=snowParticleMat;snowRenderer.renderMode=ParticleSystemRenderMode.Billboard;snowRenderer.maxParticleSize=.017f;snowRenderer.shadowCastingMode=ShadowCastingMode.Off;snowRenderer.receiveShadows=false;
            snowRenderer.sortMode=ParticleSystemSortMode.Distance;
            snowPs.Play();
            // Low drifting snow spindrift near the deck.
            var gustGo=new GameObject("SnowDust");gustGo.transform.SetParent(DynamicRoot,false);gustGo.transform.localPosition=new Vector3(0,1.1f,0);
            var gust=gustGo.AddComponent<ParticleSystem>();particles.Add(gust);
            var gm=gust.main;gm.loop=true;gm.prewarm=true;gm.startLifetime=new ParticleSystem.MinMaxCurve(3.5f,6f);gm.startSpeed=new ParticleSystem.MinMaxCurve(.4f,1.2f);gm.startSize=new ParticleSystem.MinMaxCurve(.5f,1.2f);gm.maxParticles=90;gm.simulationSpace=ParticleSystemSimulationSpace.World;
            gm.startColor=new ParticleSystem.MinMaxGradient(new Color(.95f,.97f,1f,.2f),new Color(.9f,.95f,1f,.08f));gm.startRotation=new ParticleSystem.MinMaxCurve(0f,6.28f);
            var ge=gust.emission;ge.rateOverTime=11f;var gs=gust.shape;gs.shapeType=ParticleSystemShapeType.Box;gs.scale=new Vector3(50f,.5f,76f);
            var gv=gust.velocityOverLifetime;gv.enabled=true;gv.space=ParticleSystemSimulationSpace.World;gv.x=new ParticleSystem.MinMaxCurve(1.6f,3.2f);gv.y=new ParticleSystem.MinMaxCurve(-.1f,.35f);gv.z=new ParticleSystem.MinMaxCurve(-.4f,.7f);
            var gr=gustGo.GetComponent<ParticleSystemRenderer>();gr.sharedMaterial=dustMat;gr.maxParticleSize=.06f;gr.renderMode=ParticleSystemRenderMode.Billboard;gr.shadowCastingMode=ShadowCastingMode.Off;
            gust.Play();
        }

        public void ApplyModifier(ModifierDef mod)
        {
            if(mod==null||Sun==null)return;
            float fog=.0015f;Color fogCol=new Color(.6f,.73f,.88f);float sunI=1.02f;float snowRate=160f;float snowFall=-1.5f;float fill=.32f;Color sunCol=new Color(1f,.95f,.86f);
            switch(mod.Id)
            {
                case RoundModifier.Blizzard:fog=.0085f;fogCol=new Color(.66f,.74f,.84f);sunI=1.0f;snowRate=460f;snowFall=-2.7f;fill=.34f;sunCol=new Color(.8f,.88f,1f);break;
                case RoundModifier.SupplyStorm:fog=.0014f;fogCol=new Color(.68f,.74f,.84f);sunI=1.08f;snowRate=150f;break;
                case RoundModifier.Overclock:fog=.0015f;fogCol=new Color(.56f,.76f,.86f);sunI=1.02f;fill=.24f;break;
                case RoundModifier.Storm:fog=.0024f;fogCol=new Color(.46f,.4f,.68f);sunI=.9f;fill=.2f;sunCol=new Color(.88f,.88f,1f);break;
                case RoundModifier.EliteHunt:fog=.0018f;fogCol=new Color(.7f,.66f,.62f);sunI=1f;sunCol=new Color(1f,.9f,.78f);break;
                case RoundModifier.FinalBoss:fog=.0024f;fogCol=new Color(.46f,.5f,.7f);sunI=.86f;fill=.24f;snowRate=250f;sunCol=new Color(.86f,.9f,1f);break;
            }
            RenderSettings.fogDensity=fog;RenderSettings.fogColor=fogCol;Sun.intensity=sunI;Sun.color=sunCol;Fill.intensity=fill;
            if(snowPs!=null)
            {
                var em=snowPs.emission;em.rateOverTime=snowRate;
                var vel=snowPs.velocityOverLifetime;vel.y=new ParticleSystem.MinMaxCurve(snowFall-.5f,snowFall+.2f);
                var main=snowPs.main;main.startSize=new ParticleSystem.MinMaxCurve(mod.Id==RoundModifier.Blizzard?.06f:.035f,mod.Id==RoundModifier.Blizzard?.12f:.075f);
            }
        }

        public void SetPointState(int owner,int captureTeam,float progress)
        {
            CurrentOwner=owner;CurrentCaptureTeam=captureTeam;captureProgress=progress;
            if(pointRingRenderer==null)return;
            Material ring=owner==0?ringBlue:owner==1?ringRed:ringNeutral;
            Material aura=owner==0?auraBlue:owner==1?auraRed:auraNeutral;
            pointRingRenderer.sharedMaterial=ring;pointRing2Renderer.sharedMaterial=ring;
            pointAuraRenderer.sharedMaterial=aura;
        }

        public void Tick(float dt,float elapsed)
        {
            time+=dt;
            if(reactorRoot!=null)reactorRoot.Rotate(0,18f*dt,0,Space.World);
            for(int i=0;i<reactorRings.Count;i++)
            {
                reactorRings[i].Rotate((i==1?-14f:11f+i*3f)*dt,(i==0?18f:(-12f+i*6f))*dt,(i==2?9f:4f)*dt,Space.World);
                float s=1f+Mathf.Sin(time*1.5f+i*1.3f)*.035f;reactorRings[i].localScale=new Vector3(s,s,s);
            }
            if(pointRingRenderer!=null)
            {
                float pulse=1f+.06f*Mathf.Sin(time*4f);
                pointRingRenderer.transform.localScale=new Vector3(pulse,1f,pulse);
                // Capture pulse on rings while someone is capturing.
                float cs=captureProgress/100f;
                if(CurrentCaptureTeam>=0&&cs>0f)
                {
                    Material ring=CurrentCaptureTeam==0?ringBlue:ringRed;
                    if(CurrentOwner!=CurrentCaptureTeam){pointRingRenderer.sharedMaterial=ring;pointRing2Renderer.sharedMaterial=ring;pointAuraRenderer.sharedMaterial=CurrentCaptureTeam==0?auraBlue:auraRed;}
                    pointRing2Renderer.transform.localScale=new Vector3(1f+cs*.45f,1f,1f+cs*.45f);
                }
                else pointRing2Renderer.transform.localScale=Vector3.one;
            }
            if(snowPs!=null)
            {
                var main=snowPs.emission;
                // Keep weather centred near the action (camera target is roughly arena centre).
                snowPs.transform.position=new Vector3(0,13f,0);
            }
        }

        // ---- Collision & ray queries ----
        public bool ResolveMove(ref Vector3 pos,float radius,float height=1.8f)
        {
            bool hit=false;
            pos.x=Mathf.Clamp(pos.x,-BoundX,BoundX);pos.z=Mathf.Clamp(pos.z,-BoundZ,BoundZ);
            for(int iter=0;iter<2;iter++)
            {
                for(int i=0;i<Obstacles.Count;i++)
                {
                    var o=Obstacles[i];
                    float nx=Mathf.Clamp(pos.x,o.MinX,o.MaxX),nz=Mathf.Clamp(pos.z,o.MinZ,o.MaxZ);
                    float dx=pos.x-nx,dz=pos.z-nz;float d2=dx*dx+dz*dz;
                    if(d2>=radius*radius)continue;
                    hit=true;
                    if(d2>1e-7f)
                    {
                        float d=Mathf.Sqrt(d2);float push=radius-d;pos.x+=dx/d*push;pos.z+=dz/d*push;
                    }
                    else
                    {
                        // Centre inside footprint: push out through the nearest edge.
                        float left=pos.x-(o.MinX-radius),right=(o.MaxX+radius)-pos.x;
                        float bottom=pos.z-(o.MinZ-radius),top=(o.MaxZ+radius)-pos.z;
                        float m=Mathf.Min(Mathf.Min(left,right),Mathf.Min(bottom,top));
                        if(m==left)pos.x=o.MinX-radius;else if(m==right)pos.x=o.MaxX+radius;
                        else if(m==bottom)pos.z=o.MinZ-radius;else pos.z=o.MaxZ+radius;
                    }
                }
                pos.x=Mathf.Clamp(pos.x,-BoundX,BoundX);pos.z=Mathf.Clamp(pos.z,-BoundZ,BoundZ);
            }
            return hit;
        }
        public bool IsInsideObstacle(float x,float z,float radius)
        {
            if(Mathf.Abs(x)>BoundX-radius||Mathf.Abs(z)>BoundZ-radius)return true;
            for(int i=0;i<Obstacles.Count;i++)
            {
                var o=Obstacles[i];
                float nx=Mathf.Clamp(x,o.MinX,o.MaxX),nz=Mathf.Clamp(z,o.MinZ,o.MaxZ);
                float dx=x-nx,dz=z-nz;if(dx*dx+dz*dz<radius*radius)return true;
            }
            return false;
        }
        public static bool RayAabb(Vector3 origin,Vector3 dir,float minX,float maxX,float minY,float maxY,float minZ,float maxZ,out float t,out Vector3 normal)
        {
            t=0f;normal=Vector3.zero;float tmin=0f,tmax=float.MaxValue;Vector3 n=Vector3.zero;
            for(int axis=0;axis<3;axis++)
            {
                float o=origin[axis],d=dir[axis];float lo=axis==0?minX:axis==1?minY:minZ;float hi=axis==0?maxX:axis==1?maxY:maxZ;
                if(Mathf.Abs(d)<1e-6f){if(o<lo||o>hi)return false;continue;}
                float inv=1f/d;float t1=(lo-o)*inv,t2=(hi-o)*inv;Vector3 nn=Vector3.zero;
                if(t1>t2){float tmp=t1;t1=t2;t2=tmp;}
                if(t1>tmin){tmin=t1;nn=Vector3.zero;nn[axis]=d>0?-1f:1f;}
                if(t2<tmax)tmax=t2;
                if(tmin>tmax)return false;
                if(nn!=Vector3.zero)n=nn;
            }
            t=tmin;normal=n;return true;
        }
        public bool RaycastWorld(Vector3 origin,Vector3 dir,float maxDist,out float hitDist,out Vector3 hitNormal)
        {
            dir.Normalize();float best=maxDist;Vector3 bn=Vector3.zero;bool found=false;
            if(dir.y<-1e-5f&&origin.y>0f){float tg=-origin.y/dir.y;if(tg>=0f&&tg<best){best=tg;bn=Vector3.up;found=true;}}
            // Invisible arena boundary planes stop shots.
            if(dir.x>1e-5f){float tx=(22.0f-origin.x)/dir.x;if(tx>=0f&&tx<best){best=tx;bn=Vector3.left;found=true;}}
            else if(dir.x<-1e-5f){float tx=(-22.0f-origin.x)/dir.x;if(tx>=0f&&tx<best){best=tx;bn=Vector3.right;found=true;}}
            if(dir.z>1e-5f){float tz=(34.1f-origin.z)/dir.z;if(tz>=0f&&tz<best){best=tz;bn=Vector3.back;found=true;}}
            else if(dir.z<-1e-5f){float tz=(-34.1f-origin.z)/dir.z;if(tz>=0f&&tz<best){best=tz;bn=Vector3.forward;found=true;}}
            for(int i=0;i<Obstacles.Count;i++)
            {
                var o=Obstacles[i];
                if(RayAabb(origin,dir,o.MinX,o.MaxX,0f,o.height,o.MinZ,o.MaxZ,out float t,out Vector3 n)&&t>=0f&&t<best){best=t;bn=n;found=true;}
            }
            hitDist=found?best:maxDist;hitNormal=bn;
            // Check boundary hits have reasonable heights; walls/obstacles are tall enough for gameplay rays.
            return found;
        }
        public bool HasLineOfSight(Vector3 from,Vector3 to)
        {
            Vector3 d=to-from;float dist=d.magnitude;if(dist<1e-4f)return true;
            RaycastWorld(from,d/dist,dist,out float hit,out _);
            return hit>=dist-.12f;
        }
        // Expose sky materials for preview/hud code if needed.
        public Color SunColor=>Sun!=null?Sun.color:Color.white;
    }
}
