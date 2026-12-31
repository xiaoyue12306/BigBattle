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

    // JADE TERRACE: an original moonlit Chinese garden tower courtyard arena (v1.1).
    // Gameplay layout (bounds, spawns, 18 symmetric cover pieces, ray queries) is unchanged from
    // FROSTLINE STATION; all architecture and cover visuals are Blender-authored garden props
    // (Assets/BigBattle/Resources/Garden) under a night sky shader, moon lighting and lantern glow.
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
        ParticleSystem petalPs,fireflyPs; ParticleSystemRenderer petalRenderer,fireflyRenderer;
        Transform moonPearlRoot; readonly List<Transform> pearlRings=new List<Transform>();
        readonly List<Material> localMats=new List<Material>();
        readonly List<ParticleSystem> particles=new List<ParticleSystem>();
        Material petalMat,fireflyMat;
        public int CurrentOwner=-1,CurrentCaptureTeam=-1;float captureProgress=0f;
        float time;
        Material _stone,_stoneDark,_marble,_gold,_lacquer,_woodDark,_jadeGlow,_warmGlow,_redGlow,_moonGlow;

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
        static Transform Tor(Transform p,string n,float R,float r,Material m,Vector3 pos,Vector3? e=null,bool shadows=true)=>Part(p,n,PbrArt.Torus(R,r,32,8),m,pos,e,shadows);
        static Transform Quad(Transform p,string n,Mesh mesh,Material m,Vector3 pos,Vector3? e=null,bool shadows=false)=>Part(p,n,mesh,m,pos,e,shadows);

        public void Build()
        {
            Clear();
            time=0f;
            Root=new GameObject("JadeTerrace").transform;
            StaticRoot=Node("StaticWorld",Root,Vector3.zero);
            DynamicRoot=Node("DynamicWorld",Root,Vector3.zero);
            _stone=PbrArt.Pbr(new Color(.34f,.36f,.38f),.05f,.5f,0,0,0,null,3.2f,.22f,.24f);
            _stoneDark=PbrArt.Pbr(new Color(.13f,.145f,.16f),.1f,.42f,0,0,0,null,3.5f,.26f,.24f);
            _marble=PbrArt.Pbr(new Color(.62f,.63f,.60f),.02f,.55f,0,0,0,null,3f,.14f,.16f);
            _gold=PbrArt.Pbr(new Color(.78f,.56f,.18f),.9f,.62f,0,0,0,null,4f,.1f,.12f);
            _lacquer=PbrArt.Pbr(new Color(.34f,.055f,.04f),.15f,.5f,0,0,0,null,4f,.14f,.16f);
            _woodDark=PbrArt.Pbr(new Color(.11f,.07f,.045f),.05f,.4f,0,0,0,null,5f,.18f,.2f);
            _jadeGlow=PbrArt.Glow(new Color(.32f,.95f,.82f),1.35f);
            _warmGlow=PbrArt.Glow(new Color(1f,.66f,.30f),1.5f);
            _redGlow=PbrArt.Glow(new Color(1f,.25f,.12f),1.5f);
            _moonGlow=PbrArt.Glow(new Color(.86f,.92f,1f),1.7f);
            BuildEnvironment();
            BuildCourtyardGround();
            BuildWalls();
            BuildObstacles();
            BuildMoonPearlAndPoint();
            BuildSpawns();
            BuildBackdropGarden();
            BuildWeather();
            try{StaticBatchingUtility.Combine(StaticRoot.gameObject);}catch(System.Exception e){Debug.LogWarning("[Frontline] Static batching skipped: "+e.Message);}
            SetPointState(-1,-1,0f);
            ApplyModifier(Roguelike.Modifier(RoundModifier.Standard));
        }
        public void Clear()
        {
            if(Root!=null){Object.Destroy(Root.gameObject);Root=null;}
            Obstacles.Clear();pearlRings.Clear();localMats.Clear();particles.Clear();
            pointRingRenderer=null;pointRing2Renderer=null;pointAuraRenderer=null;moonPearlRoot=null;petalPs=null;fireflyPs=null;petalRenderer=null;fireflyRenderer=null;
            Sun=null;Fill=null;SkyMat=null;
        }

        void BuildEnvironment()
        {
            PbrArt.EnsureShaders();
            var skyShader=Shader.Find("BigBattle/DaySkybox");
            SkyMat=new Material(skyShader);localMats.Add(SkyMat);
            // Moon hangs in the south-west sky above the pagoda so hero-select framing shows it behind the hero.
            Vector3 moonDir=new Vector3(-.36f,.46f,-.62f).normalized;
            SkyMat.SetVector("_Zenith",new Color(.010f,.017f,.050f));
            SkyMat.SetVector("_Mid",new Color(.030f,.050f,.120f));
            SkyMat.SetVector("_Horizon",new Color(.105f,.140f,.235f));
            SkyMat.SetVector("_Ground",new Color(.020f,.028f,.045f));
            SkyMat.SetColor("_SunColor",new Color(.86f,.92f,1f));
            SkyMat.SetVector("_SunDir",moonDir);
            SkyMat.SetFloat("_Exposure",1.05f);SkyMat.SetFloat("_Clouds",.42f);SkyMat.SetFloat("_Aurora",0f);
            SkyMat.SetFloat("_Night",1f);SkyMat.SetFloat("_Stars",.62f);
            RenderSettings.skybox=SkyMat;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.18f,.24f,.42f);
            RenderSettings.ambientEquatorColor=new Color(.16f,.17f,.26f);
            RenderSettings.ambientGroundColor=new Color(.11f,.09f,.08f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=new Color(.10f,.13f,.24f);RenderSettings.fogDensity=.0022f;
            PbrArt.ApplySkyReflection(moonDir.y,true);
            var moonGo=new GameObject("JadeMoon");moonGo.transform.SetParent(Root,false);moonGo.transform.rotation=Quaternion.LookRotation(-moonDir);
            Sun=moonGo.AddComponent<Light>();Sun.type=LightType.Directional;Sun.color=new Color(.72f,.82f,1f);Sun.intensity=1.08f;Sun.shadows=LightShadows.Soft;Sun.shadowStrength=.75f;Sun.shadowBias=.05f;Sun.shadowNormalBias=.5f;
            var fillGo=new GameObject("LanternBounce");fillGo.transform.SetParent(Root,false);fillGo.transform.rotation=Quaternion.LookRotation(new Vector3(.25f,-.42f,-.85f));
            Fill=fillGo.AddComponent<Light>();Fill.type=LightType.Directional;Fill.color=new Color(1f,.62f,.38f);Fill.intensity=.26f;Fill.shadows=LightShadows.None;
            RenderSettings.sun=Sun;
        }

        void BuildCourtyardGround()
        {
            var groundMat=PbrArt.GardenGroundMat();localMats.Add(groundMat);
            Quad(StaticRoot,"CourtyardGround",PbrArt.GroundQuad(48f,74f),groundMat,new Vector3(0,0,0));
            // Outer garden plain: dark moss banks and still water beyond the courtyard walls.
            var outerMat=PbrArt.Pbr(new Color(.03f,.05f,.045f),.08f,.55f,0,0,0,null,.5f,.08f,.2f);localMats.Add(outerMat);
            Quad(StaticRoot,"GardenPlain",PbrArt.GroundQuad(460f,460f),outerMat,new Vector3(0,-.06f,0));
            // East pond spanned by the Blender koi bridge.
            var pondMat=PbrArt.Pbr(new Color(.018f,.045f,.06f),.35f,.93f,0,0,0,null,2.2f,.03f,.08f);localMats.Add(pondMat);
            Quad(StaticRoot,"EastPond",PbrArt.GroundQuad(22f,18f),pondMat,new Vector3(34.5f,.02f,-12f));
            var bankRock=PbrArt.Pbr(new Color(.10f,.115f,.10f),0f,.35f,0,0,0,null,3f,.22f,.22f);localMats.Add(bankRock);
            for(int i=0;i<8;i++)
            {
                float a=i*0.785f;
                Ell(StaticRoot,"PondRock"+i,new Vector3(.5f+(i%2)*.22f,.34f,.44f),bankRock,new Vector3(34.5f+Mathf.Cos(a)*11.2f,.08f,-12f+Mathf.Sin(a)*9.2f));
            }
            // Distant karst peak skyline (Guilin-style towers modelled in Blender).
            var peaks=new (float x,float z,float yaw,float s)[]{
                (-92,30,15,1.05f),(20,108,120,1.2f),(86,72,200,1.0f),(126,-12,60,1.15f),(88,-78,300,1.25f),(28,-118,150,1.05f),
                (-24,-126,240,1.2f),(-86,-78,30,1.0f),(-128,-6,90,1.1f),(-70,96,320,1.0f),(112,42,180,.8f),(66,118,10,.9f)};
            for(int i=0;i<peaks.Length;i++)
            {
                var p=peaks[i];GardenArt.SpawnAt(StaticRoot,"KarstPeak",p.x,p.z,p.yaw,p.s*.82f);
            }
        }

        void BuildWalls()
        {
            float wallLen=8.35f,wallH=4.2f;
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*22.85f;
                for(int i=0;i<9;i++)
                {
                    float z=-34f+i*8.5f;
                    GardenArt.Spawn(StaticRoot,"GardenWallLong",new Vector3(x,0f,z),Quaternion.Euler(0,90f,0),
                        new Vector3(wallLen/8.92f,wallH/4.207f,1.0f));
                }
                // Stone buttress pillars at the wall joints.
                for(int i=0;i<=9;i++)
                {
                    float z=-38.25f+i*8.5f;
                    if(z<-34.2f||z>34.2f)continue;
                    Box(StaticRoot,"WallPilaster",new Vector3(1.25f,4.62f,.95f),.06f,_stoneDark,new Vector3(x,2.31f,z),null,2);
                    Box(StaticRoot,"PilasterCap",new Vector3(1.48f,.28f,1.18f),.05f,_marble,new Vector3(x,4.74f,z),null,2);
                    Box(StaticRoot,"PilasterBase",new Vector3(1.42f,.5f,1.12f),.05f,_stone,new Vector3(x,.25f,z),null,2);
                }
                // Hanging lantern posts lining the inner face of each wall.
                float lx=s*21.72f;float yaw=s<0?0f:180f;
                for(int k=0;k<5;k++)
                {
                    float z=-28f+k*14f;
                    GardenArt.SpawnAt(StaticRoot,"LanternPost",lx,z,yaw,1.0f);
                }
            }
            // Back walls with the paifang gate + holographic spawn barrier.
            for(int s=-1;s<=1;s+=2)
            {
                float z=s*34.3f;
                float sign=s;
                GardenArt.Spawn(StaticRoot,"PaifangGate",new Vector3(0f,0f,z),Quaternion.identity,Vector3.one);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=0;i<3;i++)
                    {
                        float x=side*(7.45f+i*5.7f);
                        GardenArt.Spawn(StaticRoot,"GardenWallShort",new Vector3(x,0f,z),Quaternion.identity,
                            new Vector3(5.62f/6.11f,4.35f/4.477f,1.0f));
                    }
                    // small buttress between the wall blocks
                    Box(StaticRoot,"BackPilaster",new Vector3(.9f,4.4f,1.05f),.06f,_stoneDark,new Vector3(side*4.62f,2.2f,z),null,2);
                    Box(StaticRoot,"BackPilasterCap",new Vector3(1.1f,.26f,1.25f),.05f,_marble,new Vector3(side*4.62f,4.52f,z),null,2);
                }
                // Energy gate hologram (not static-batched so it can animate as a local material).
                var gateMat=PbrArt.Holo(sign<0?new Color(.18f,.55f,1f):new Color(1f,.32f,.22f),.85f);localMats.Add(gateMat);
                var gate=Quad(DynamicRoot,"SpawnGate",PbrArt.Panel(6.4f,4.0f,.28f,8,1),gateMat,new Vector3(0,2.15f,z-s*.62f));gate.localRotation=Quaternion.Euler(0,s==1?180f:0f,0);
            }
        }

        bool SpawnCover(string prop,float x,float z,float hx,float hz,float h,float dx,float dz,float dh,bool allowRotate)
        {
            if(!GardenArt.Has(prop))return false;
            // Props whose bounds dip below ground keep the visible height (dh = top above y=0).
            return GardenArt.Fit(StaticRoot,prop,x,z,hx,hz,h,dx,dz,dh,allowRotate)!=null;
        }
        void AddObstacle(float x,float z,float hx,float hz,float h,int style)
        {
            Obstacles.Add(new Obstacle{x=x,z=z,hx=hx,hz=hz,height=h,style=style});
            switch(style)
            {
                case 0:SpawnCover("PalaceWall",x,z,hx,hz,h,3.71f,2.21f,2.704f,true);break;
                case 1:SpawnCover("StoneBalustrade",x,z,hx,hz,h,3.90f,0.84f,1.261f,true);break;
                case 2:SpawnCover("StoneLantern",x,z,hx,hz,h,1.90f,1.90f,3.37f,false);break;
                case 3:SpawnCover("GiftCrates",x,z,hx,hz,h,2.14f,1.88f,1.57f,true);break;
                default:SpawnCover("ScholarRock",x,z,hx,hz,h,3.03f,2.96f,2.712f,true);break;
            }
        }

        void BuildObstacles()
        {
            // Palace wall screens (180-degree symmetric).
            AddObstacle(-12.6f,-11.2f,1.75f,1.1f,2.55f,0);
            AddObstacle(12.6f,11.2f,1.75f,1.1f,2.55f,0);
            AddObstacle(13.3f,-5.8f,1.15f,1.95f,2.7f,0);
            AddObstacle(-13.3f,5.8f,1.15f,1.95f,2.7f,0);
            // Marble balustrades around the control point.
            AddObstacle(8.4f,4.5f,1.95f,.42f,1.25f,1);
            AddObstacle(-8.4f,-4.5f,1.95f,.42f,1.25f,1);
            AddObstacle(-8.4f,4.5f,1.95f,.42f,1.25f,1);
            AddObstacle(8.4f,-4.5f,1.95f,.42f,1.25f,1);
            // Stone lantern towers on the approaches.
            AddObstacle(-5.4f,-16.8f,.95f,.95f,3.35f,2);
            AddObstacle(5.4f,16.8f,.95f,.95f,3.35f,2);
            // Lacquer gift-crate stacks.
            AddObstacle(4.9f,-20.6f,1.0f,1.0f,1.55f,3);
            AddObstacle(-4.9f,20.6f,1.0f,1.0f,1.55f,3);
            // Spawn-side low balustrades.
            AddObstacle(-9.8f,-22.6f,2.15f,.45f,1.35f,1);
            AddObstacle(9.8f,22.6f,2.15f,.45f,1.35f,1);
            // Corner scholar-rockeries.
            AddObstacle(-17.2f,-16.6f,1.45f,1.45f,2.5f,4);
            AddObstacle(17.2f,16.6f,1.45f,1.45f,2.5f,4);
            AddObstacle(17.2f,-16.6f,1.45f,1.45f,2.5f,4);
            AddObstacle(-17.2f,16.6f,1.45f,1.45f,2.5f,4);
        }

        void BuildMoonPearlAndPoint()
        {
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
            auraNeutral=PbrArt.Aura(new Color(.95f,.85f,.62f),.2f,3,.7f,1.1f,.42f);
            // Hovering moon pearl (夜明珠) above the lotus medallion pad.
            moonPearlRoot=Node("MoonPearl",DynamicRoot,new Vector3(0,8.1f,0));
            Ell(moonPearlRoot,"PearlOrb",new Vector3(.85f,.85f,.85f),PbrArt.Glow(new Color(1f,.88f,.62f),1.6f),Vector3.zero,null,false);
            Tor(moonPearlRoot,"PearlCageA",1.25f,.07f,_gold,Vector3.zero,new Vector3(24,0,0));
            Tor(moonPearlRoot,"PearlCageB",1.25f,.07f,_gold,Vector3.zero,new Vector3(-24,0,90));
            Tor(moonPearlRoot,"PearlCageC",1.25f,.05f,_lacquer,Vector3.zero,new Vector3(0,0,0));
            Ell(moonPearlRoot,"PearlInner",new Vector3(.42f,.42f,.42f),PbrArt.Glow(new Color(1f,.97f,.85f),2.0f),Vector3.zero,null,false);
            for(int i=0;i<3;i++)
            {
                var rotor=Node("PearlRotor"+i,DynamicRoot,new Vector3(0,8.1f,0),new Vector3(68+i*24,i*35,i*50));
                Part(rotor,"RotorRing",PbrArt.Torus(1.95f+i*.32f,.06f,44,8),_gold,Vector3.zero,null,true);
                for(int k=0;k<3;k++)Box(rotor,"RotorClamp",new Vector3(.24f,.18f,.3f),.04f,i==0?_redGlow:_warmGlow,new Vector3(Mathf.Cos(k*2.094f)*(1.95f+i*.32f),Mathf.Sin(k*2.094f)*(1.95f+i*.32f),0),new Vector3(0,0,k*120f),2,false);
                pearlRings.Add(rotor);
            }
            var beamMat=PbrArt.Aura(new Color(1.0f,.82f,.5f),.42f,1,.65f,1.3f,.5f);
            for(int i=0;i<2;i++)
            {
                var beam=Quad(DynamicRoot,"PearlBeam",PbrArt.Panel(2.4f,7.4f,0,1,1),beamMat,new Vector3(0,4.1f,0));beam.localRotation=Quaternion.Euler(0,i*90f,0);
            }
            // Stone lotus lantern bollards marking the 8.5 m radius ring.
            for(int i=0;i<4;i++)
            {
                float a=45f+i*90f;Vector3 p=new Vector3(Mathf.Cos(a*Mathf.Deg2Rad)*8.5f,0,Mathf.Sin(a*Mathf.Deg2Rad)*8.5f);
                Cyl(StaticRoot,"PointBollardBase",.34f,.42f,.55f,_stoneDark,p+new Vector3(0,.275f,0),null,8,true);
                Cyl(StaticRoot,"PointBollardGlow",.24f,.24f,.42f,i%2==0?_warmGlow:_jadeGlow,p+new Vector3(0,.78f,0),null,8,false);
                Cyl(StaticRoot,"PointBollardCap",.40f,.16f,.14f,_marble,p+new Vector3(0,1.06f,0),null,8,true);
                Ell(StaticRoot,"PointBollardFinial",new Vector3(.10f,.10f,.14f),_gold,p+new Vector3(0,1.22f,0),null,true);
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
                    Cyl(StaticRoot,"SpawnPad",.82f,.82f,.035f,_stoneDark,p+new Vector3(0,.02f,0),null,22,false);
                    Quad(StaticRoot,"SpawnPadRing",PbrArt.Torus(.68f,.035f,28,7),ring,p+new Vector3(0,.045f,0),null,false);
                    Box(StaticRoot,"SpawnPadArrow",new Vector3(.16f,.02f,.5f),.02f,ring,p+new Vector3(0,.05f,(team==0?.15f:-.15f)),null,2,false);
                }
                // Two lacquer supply terminals beside each gate.
                for(int s=-1;s<=1;s+=2)
                {
                    Box(StaticRoot,"SpawnTerminal",new Vector3(.78f,1.22f,.5f),.05f,_lacquer,new Vector3(s*9.6f,.625f,z+(team==0?1.7f:-1.7f)),null,2);
                    Box(StaticRoot,"SpawnTerminalTrim",new Vector3(.88f,.14f,.6f),.05f,_gold,new Vector3(s*9.6f,1.28f,z+(team==0?1.7f:-1.7f)),null,2);
                    Box(StaticRoot,"SpawnTerminalGlow",new Vector3(.52f,.4f,.05f),.02f,ring,new Vector3(s*9.6f,.86f,z+(team==0?1.43f:-1.43f)),null,2,false);
                }
            }
        }

        void BuildBackdropGarden()
        {
            // Pagoda tower: the south skyline centrepiece (framed behind the hero-select stage).
            GardenArt.SpawnAt(StaticRoot,"PagodaTower",-2f,-46f,0f,1.0f);
            GardenArt.SpawnAt(StaticRoot,"MoonGate",-15.8f,-45.5f,0f,1.0f);
            GardenArt.SpawnAt(StaticRoot,"MoonGate",12.4f,-45.5f,0f,1.0f);
            GardenArt.Spawn(StaticRoot,"GardenWallLong",new Vector3(-25.8f,0f,-45.5f),Quaternion.identity,new Vector3(1.0f,4.3f/4.207f,1.0f));
            GardenArt.Spawn(StaticRoot,"GardenWallLong",new Vector3(22.4f,0f,-45.5f),Quaternion.identity,new Vector3(1.0f,4.3f/4.207f,1.0f));
            // Hexagonal pavilions on the north garden banks.
            GardenArt.SpawnAt(StaticRoot,"Pavilion",27.5f,40.5f,215f,1.0f);
            GardenArt.SpawnAt(StaticRoot,"Pavilion",-30f,38.5f,140f,0.86f);
            // Arched koi bridge over the east pond.
            GardenArt.SpawnAt(StaticRoot,"KoiBridge",34.5f,-12f,90f,1.0f);
            // Bamboo groves along the outer banks and backdrop.
            var bamboo=new (float x,float z,float yaw,float s)[]{
                (26.4f,-25f,20,1.0f),(26.9f,-19f,140,1.15f),(27.2f,2f,260,1.05f),(25.8f,10f,40,.9f),
                (-26.0f,-21f,100,1.1f),(-27.0f,-8f,300,.95f),(-26.2f,16f,170,1.15f),(-25.8f,25f,60,.9f),
                (19.5f,43f,10,1.1f),(13.5f,44.5f,200,.9f),(-18f,42.5f,120,1.05f),(-11f,44f,330,.85f),
                (7f,-44.5f,80,1.0f),(-8.5f,-44.8f,220,.9f),(18.5f,-43.5f,30,1.05f),(-22f,-43.5f,160,.95f)};
            for(int i=0;i<bamboo.Length;i++){var b=bamboo[i];GardenArt.SpawnAt(StaticRoot,"BambooCluster",b.x,b.z,b.yaw,b.s);}
            // Garden lantern posts along the pond walk and gate approaches.
            var lamps=new (float x,float z,float yaw)[]{
                (-12.5f,-40.5f,0),(12.5f,-40.5f,180),(-12.5f,40.5f,0),(12.5f,40.5f,180),
                (25.8f,-28f,90),(26.2f,15f,90),(30.5f,-23.5f,0),(38.5f,-23.5f,180)};
            for(int i=0;i<lamps.Length;i++){var l=lamps[i];GardenArt.SpawnAt(StaticRoot,"LanternPost",l.x,l.z,l.yaw,1.0f);}
        }

        void BuildWeather()
        {
            petalMat=PbrArt.SpriteAlpha("circle_02",new Color(1f,1f,1f,.9f),1f);localMats.Add(petalMat);
            fireflyMat=PbrArt.FxTex("firefly",PbrArt.LoadVfxTex("circle_02"),new Color(1f,.72f,.32f),2.4f,1.2f);localMats.Add(fireflyMat);
            // Drifting peach-blossom petals.
            var petalGo=new GameObject("Petals");petalGo.transform.SetParent(DynamicRoot,false);petalGo.transform.localPosition=new Vector3(0,12f,0);
            petalPs=petalGo.AddComponent<ParticleSystem>();particles.Add(petalPs);
            var pm=petalPs.main;pm.loop=true;pm.prewarm=true;pm.startLifetime=new ParticleSystem.MinMaxCurve(8f,12f);pm.startSpeed=new ParticleSystem.MinMaxCurve(.15f,.55f);
            pm.startSize=new ParticleSystem.MinMaxCurve(.03f,.065f);pm.startColor=new ParticleSystem.MinMaxGradient(new Color(1f,.70f,.80f,.9f),new Color(1f,.86f,.90f,.62f));
            pm.maxParticles=520;pm.simulationSpace=ParticleSystemSimulationSpace.World;pm.gravityModifier=.03f;pm.startRotation=new ParticleSystem.MinMaxCurve(0f,6.28f);
            var pe=petalPs.emission;pe.enabled=true;pe.rateOverTime=new ParticleSystem.MinMaxCurve(90f);
            var psh=petalPs.shape;psh.enabled=true;psh.shapeType=ParticleSystemShapeType.Box;psh.scale=new Vector3(48f,1.5f,76f);
            var pv=petalPs.velocityOverLifetime;pv.enabled=true;pv.space=ParticleSystemSimulationSpace.World;pv.x=new ParticleSystem.MinMaxCurve(.4f,1.1f);pv.y=new ParticleSystem.MinMaxCurve(-1.05f,-.6f);pv.z=new ParticleSystem.MinMaxCurve(.15f,.55f);
            var pc=petalPs.colorOverLifetime;pc.enabled=true;pc.color=new ParticleSystem.MinMaxGradient(new Gradient{alphaKeys=new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.12f),new GradientAlphaKey(.9f,.8f),new GradientAlphaKey(0f,1f)},colorKeys=new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)}});
            var pn=petalPs.noise;pn.enabled=true;pn.strength=.55f;pn.frequency=.24f;pn.scrollSpeed=.3f;
            petalRenderer=petalGo.GetComponent<ParticleSystemRenderer>();petalRenderer.sharedMaterial=petalMat;petalRenderer.renderMode=ParticleSystemRenderMode.Billboard;petalRenderer.maxParticleSize=.02f;petalRenderer.shadowCastingMode=ShadowCastingMode.Off;petalRenderer.receiveShadows=false;petalRenderer.sortMode=ParticleSystemSortMode.Distance;
            petalPs.Play();
            // Warm fireflies wandering above the courtyard.
            var flyGo=new GameObject("Fireflies");flyGo.transform.SetParent(DynamicRoot,false);flyGo.transform.localPosition=new Vector3(0,1.7f,0);
            fireflyPs=flyGo.AddComponent<ParticleSystem>();particles.Add(fireflyPs);
            var fm=fireflyPs.main;fm.loop=true;fm.prewarm=true;fm.startLifetime=new ParticleSystem.MinMaxCurve(4.5f,8f);fm.startSpeed=new ParticleSystem.MinMaxCurve(.05f,.22f);
            fm.startSize=new ParticleSystem.MinMaxCurve(.07f,.15f);fm.startColor=new ParticleSystem.MinMaxGradient(new Color(1f,.78f,.36f,.95f),new Color(1f,.66f,.26f,.85f));
            fm.maxParticles=110;fm.simulationSpace=ParticleSystemSimulationSpace.World;fm.gravityModifier=-.01f;fm.startRotation=new ParticleSystem.MinMaxCurve(0f,6.28f);
            var fe=fireflyPs.emission;fe.enabled=true;fe.rateOverTime=new ParticleSystem.MinMaxCurve(15f);
            var fsh=fireflyPs.shape;fsh.enabled=true;fsh.shapeType=ParticleSystemShapeType.Box;fsh.scale=new Vector3(44f,2.6f,66f);
            var fv=fireflyPs.velocityOverLifetime;fv.enabled=true;fv.space=ParticleSystemSimulationSpace.World;fv.x=new ParticleSystem.MinMaxCurve(-.25f,.25f);fv.y=new ParticleSystem.MinMaxCurve(-.05f,.14f);fv.z=new ParticleSystem.MinMaxCurve(-.25f,.25f);
            var fc=fireflyPs.colorOverLifetime;fc.enabled=true;fc.color=new ParticleSystem.MinMaxGradient(new Gradient{alphaKeys=new[]{new GradientAlphaKey(0f,0f),new GradientAlphaKey(1f,.18f),new GradientAlphaKey(.35f,.42f),new GradientAlphaKey(1f,.66f),new GradientAlphaKey(0f,1f)},colorKeys=new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)}});
            var fn=fireflyPs.noise;fn.enabled=true;fn.strength=.7f;fn.frequency=.32f;fn.scrollSpeed=.22f;
            fireflyRenderer=flyGo.GetComponent<ParticleSystemRenderer>();fireflyRenderer.sharedMaterial=fireflyMat;fireflyRenderer.renderMode=ParticleSystemRenderMode.Billboard;fireflyRenderer.maxParticleSize=.05f;fireflyRenderer.shadowCastingMode=ShadowCastingMode.Off;fireflyRenderer.receiveShadows=false;fireflyRenderer.sortMode=ParticleSystemSortMode.Distance;
            fireflyPs.Play();
        }

        public void ApplyModifier(ModifierDef mod)
        {
            if(mod==null||Sun==null)return;
            float fog=.0022f;Color fogCol=new Color(.10f,.13f,.24f);float moonI=1.08f;float petalRate=90f;float petalFall=-.85f;float fill=.22f;Color moonCol=new Color(.72f,.82f,1f);
            switch(mod.Id)
            {
                case RoundModifier.Blizzard:fog=.0078f;fogCol=new Color(.20f,.25f,.38f);moonI=.92f;petalRate=340f;petalFall=-2.1f;fill=.26f;moonCol=new Color(.7f,.8f,1f);break;
                case RoundModifier.SupplyStorm:fog=.0015f;fogCol=new Color(.11f,.14f,.25f);moonI=1.05f;petalRate=85f;break;
                case RoundModifier.Overclock:fog=.0017f;fogCol=new Color(.10f,.15f,.24f);moonI=1.05f;fill=.18f;break;
                case RoundModifier.Storm:fog=.0026f;fogCol=new Color(.16f,.10f,.30f);moonI=.9f;fill=.16f;moonCol=new Color(.8f,.74f,1f);break;
                case RoundModifier.EliteHunt:fog=.0019f;fogCol=new Color(.17f,.14f,.16f);moonI=1.0f;moonCol=new Color(.95f,.85f,.75f);break;
                case RoundModifier.FinalBoss:fog=.0024f;fogCol=new Color(.13f,.12f,.25f);moonI=.86f;fill=.2f;petalRate=170f;moonCol=new Color(.78f,.82f,1f);break;
            }
            RenderSettings.fogDensity=fog;RenderSettings.fogColor=fogCol;Sun.intensity=moonI;Sun.color=moonCol;Fill.intensity=fill;
            if(petalPs!=null)
            {
                var em=petalPs.emission;em.rateOverTime=petalRate;
                var vel=petalPs.velocityOverLifetime;vel.y=new ParticleSystem.MinMaxCurve(petalFall-.3f,petalFall+.2f);
                var main=petalPs.main;main.startSize=new ParticleSystem.MinMaxCurve(mod.Id==RoundModifier.Blizzard?.055f:.03f,mod.Id==RoundModifier.Blizzard?.11f:.065f);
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
            if(moonPearlRoot!=null)moonPearlRoot.Rotate(0,18f*dt,0,Space.World);
            for(int i=0;i<pearlRings.Count;i++)
            {
                pearlRings[i].Rotate((i==1?-14f:11f+i*3f)*dt,(i==0?18f:(-12f+i*6f))*dt,(i==2?9f:4f)*dt,Space.World);
                float s=1f+Mathf.Sin(time*1.5f+i*1.3f)*.035f;pearlRings[i].localScale=new Vector3(s,s,s);
            }
            if(pointRingRenderer!=null)
            {
                float pulse=1f+.06f*Mathf.Sin(time*4f);
                pointRingRenderer.transform.localScale=new Vector3(pulse,1f,pulse);
                float cs=captureProgress/100f;
                if(CurrentCaptureTeam>=0&&cs>0f)
                {
                    Material ring=CurrentCaptureTeam==0?ringBlue:ringRed;
                    if(CurrentOwner!=CurrentCaptureTeam){pointRingRenderer.sharedMaterial=ring;pointRing2Renderer.sharedMaterial=ring;pointAuraRenderer.sharedMaterial=CurrentCaptureTeam==0?auraBlue:auraRed;}
                    pointRing2Renderer.transform.localScale=new Vector3(1f+cs*.45f,1f,1f+cs*.45f);
                }
                else pointRing2Renderer.transform.localScale=Vector3.one;
            }
            if(petalPs!=null)petalPs.transform.position=new Vector3(0,12f,0);
            if(fireflyPs!=null)fireflyPs.transform.position=new Vector3(0,1.7f,0);
        }

        // ---- Collision & ray queries (gameplay layout identical to v1.0) ----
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
            return found;
        }
        public bool HasLineOfSight(Vector3 from,Vector3 to)
        {
            Vector3 d=to-from;float dist=d.magnitude;if(dist<1e-4f)return true;
            RaycastWorld(from,d/dist,dist,out float hit,out _);
            return hit>=dist-.12f;
        }
        public Color SunColor=>Sun!=null?Sun.color:Color.white;
    }
}
