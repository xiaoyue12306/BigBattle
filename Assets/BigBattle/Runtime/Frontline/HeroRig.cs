using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigBattle
{
    // Procedural articulated hard-surface hero rig. All parts are original untextured PBR geometry;
    // coordinates: root at feet, +Z forward, +X right.
    public sealed class HeroRig
    {
        public Transform Root, Visual, Hips, Torso, Head, ShoulderL, ElbowL, HandL, ShoulderR, ElbowR, HandR, WeaponRoot, Muzzle, LegL, KneeL, FootL, LegR, KneeR, FootR;
        public HeroId Hero;
        public float S=1f, B=1f, BaseHipsY=.95f, GunLength=.5f;
        public bool IsBoss;
        public readonly List<Transform> Cloth=new List<Transform>();
        public readonly Dictionary<string,Transform> Attach=new Dictionary<string,Transform>();
        readonly List<Vector3> clothBase=new List<Vector3>();
        sealed class Extra { public Transform t; public Vector3 basePos; public Vector3 baseEuler; public Vector3 spin; public float bobAmp,bobSpeed,phase; }
        readonly List<Extra> extras=new List<Extra>();
        float walkPhase,recoilSmooth,deadBlend,castSmooth,crouchSmooth,time;
        float legLAngle,legRAngle,kneeLAngle,kneeRAngle,footLAngle,footRAngle;
        bool armsInit;
        // Spring-driven animation state (v1.3.0): damped springs add follow-through, landing recovery,
        // strafe/turn banking and inertial weapon sway on top of the procedural gait.
        struct Sp
        {
            public float x,v;
            public float Step(float target,float omega,float zeta,float dt)
            {
                int n=Mathf.Clamp(Mathf.CeilToInt(dt*80f),1,10);
                float h=dt/n;
                for(int i=0;i<n;i++){float a=omega*omega*(target-x)-2f*zeta*omega*v;v+=a*h;x+=v*h;}
                return x;
            }
        }
        static void Snap(ref Sp s,float value){s.x=value;s.v=0f;}
        Sp sLegL,sLegR,sKneeL,sKneeR,sFootL,sFootR,sDrive,sFwd,sStrafe,sYawRate,sAir,sLand,sCrouch;
        Sp sHipX,sHipYaw,sHipRoll,sHipPitch;
        Sp sTorsoP,sTorsoY,sTorsoR,sHeadP,sHeadY,sHeadR;
        Sp sShRx,sShRy,sShRz,sElRx,sElRy,sElRz,sShLx,sShLy,sShLz,sElLx,sElLy,sElLz;
        Sp sSwayP,sSwayY;
        bool havePrev; Vector3 prevPos; float prevYaw; bool prevGrounded=true; float airVy;

        class Mats
        {
            public Material primary,secondary,accent,accentSoft,carbon,steel,dark,rubber,visor,white,stripe;
        }

        static Transform Node(string name,Transform parent,Vector3 pos,Vector3? euler=null)
        {
            var go=new GameObject(name);var t=go.transform;t.SetParent(parent,false);t.localPosition=pos;t.localRotation=Quaternion.Euler(euler??Vector3.zero);return t;
        }
        static Transform Part(Transform parent,string name,Mesh mesh,Material mat,Vector3 pos,Vector3? euler=null,float scale=1f,bool shadows=true)
        {
            var t=Node(name,parent,pos,euler);
            var mf=t.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
            var mr=t.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
            mr.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;mr.receiveShadows=true;
            if(scale!=1f)t.localScale=Vector3.one*scale;
            return t;
        }
        static Transform Box(Transform p,string n,Vector3 size,float round,Material m,Vector3 pos,Vector3? euler=null,int seg=3,bool shadows=true)=>Part(p,n,PbrArt.RoundBox(size,round,seg),m,pos,euler,1f,shadows);
        static Transform Ell(Transform p,string n,Vector3 radii,Material m,Vector3 pos,Vector3? euler=null,int lon=16,int lat=10,bool shadows=true)=>Part(p,n,PbrArt.Ellipsoid(radii,lon,lat),m,pos,euler,1f,shadows);
        static Transform Cyl(Transform p,string n,float rT,float rB,float h,Material m,Vector3 pos,Vector3? euler=null,int seg=16,bool shadows=true)=>Part(p,n,PbrArt.Cylinder(rT,rB,h,seg,true),m,pos,euler,1f,shadows);
        static Transform Tor(Transform p,string n,float R,float r,Material m,Vector3 pos,Vector3? euler=null,int segR=28,int segr=8,bool shadows=true)=>Part(p,n,PbrArt.Torus(R,r,segR,segr),m,pos,euler,1f,shadows);
        static Transform GunCyl(Transform p,string n,float rT,float rB,float len,Material m,Vector3 pos)=>Part(p,n,PbrArt.Cylinder(rT,rB,len,14,true),m,pos,new Vector3(90,0,0));
        static Transform Prism(Transform p,string n,Vector3 size,Material m,Vector3 pos,Vector3? euler=null)=>Box(p,n,size,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.22f,m,pos,euler,2);

        public static HeroRig Build(Transform parent,HeroId id)
        {
            switch(id)
            {
                case HeroId.Bulwark:return BuildBulwark(parent,false);
                case HeroId.Lumen:return BuildLumen(parent);
                case HeroId.Vesper:return BuildVesper(parent);
                case HeroId.Warden:return BuildBulwark(parent,true);
                default:return BuildFalcon(parent);
            }
        }

        static HeroRig NewRig(Transform parent,HeroId id,float S,float B,out Mats m)
        {
            var r=new HeroRig{Hero=id,S=S,B=B,BaseHipsY=.95f*S};
            var def=FrontlineDefs.Get(id);
            var primary=id==HeroId.Warden?new Color(.13f,.16f,.22f):def.Primary;
            var secondary=id==HeroId.Warden?new Color(.28f,.35f,.46f):def.Secondary;
            var accent=id==HeroId.Warden?new Color(.3f,.85f,1f):def.Accent;
            m=new Mats
            {
                primary=PbrArt.Pbr(primary,.42f,.58f,0,0,0,null,6f,.14f,.18f),
                secondary=PbrArt.Pbr(secondary,.5f,.6f,0,0,0,null,6f,.16f,.18f),
                accent=PbrArt.Glow(accent,1.9f),
                accentSoft=PbrArt.Pbr(accent,.3f,.7f,0,0,.75f,accent,5f,.06f,.1f),
                carbon=PbrArt.Carbon(id==HeroId.Warden?(Color?)new Color(.045f,.05f,.065f):(Color?)null),
                steel=PbrArt.Steel(false),dark=PbrArt.Steel(true),rubber=PbrArt.Rubber(),
                visor=PbrArt.Glass(Color.Lerp(accent,Color.black,.25f),.85f),
                white=PbrArt.Pbr(new Color(.86f,.88f,.91f),.35f,.55f,0,0,0,null,7f,.12f,.16f),
                stripe=PbrArt.Hazard(id==HeroId.Bulwark?new Color(.85f,.38f,.08f):new Color(.8f,.82f,.85f))
            };
            r.Root=Node("HeroRig_"+id,parent,Vector3.zero);
            r.Visual=Node("Visual",r.Root,Vector3.zero);
            float hipsY=r.BaseHipsY;
            r.Hips=Node("Hips",r.Visual,new Vector3(0,hipsY,0));
            r.Torso=Node("Torso",r.Hips,new Vector3(0,.08f*S,0));
            r.Head=Node("Head",r.Torso,new Vector3(0,.56f*S,.01f*S));
            r.ShoulderR=Node("ShoulderR",r.Torso,new Vector3(.29f*S*B,.40f*S,0));
            r.ElbowR=Node("ElbowR",r.ShoulderR,new Vector3(0,-.30f*S,0));
            r.HandR=Node("HandR",r.ElbowR,new Vector3(0,-.27f*S,0));
            r.ShoulderL=Node("ShoulderL",r.Torso,new Vector3(-.29f*S*B,.40f*S,0));
            r.ElbowL=Node("ElbowL",r.ShoulderL,new Vector3(0,-.30f*S,0));
            r.HandL=Node("HandL",r.ElbowL,new Vector3(0,-.27f*S,0));
            r.WeaponRoot=Node("WeaponRoot",r.HandR,new Vector3(0,-.03f*S,.05f*S));
            r.Muzzle=Node("Muzzle",r.WeaponRoot,new Vector3(0,.03f*S,.55f*S));
            r.LegR=Node("LegR",r.Hips,new Vector3(.12f*S*B,-.03f*S,0));
            r.KneeR=Node("KneeR",r.LegR,new Vector3(0,-.44f*S,0));
            r.FootR=Node("FootR",r.KneeR,new Vector3(0,-.43f*S,0));
            r.LegL=Node("LegL",r.Hips,new Vector3(-.12f*S*B,-.03f*S,0));
            r.KneeL=Node("KneeL",r.LegL,new Vector3(0,-.44f*S,0));
            r.FootL=Node("FootL",r.KneeL,new Vector3(0,-.43f*S,0));
            r.Attach["Hips"]=r.Hips;r.Attach["Torso"]=r.Torso;r.Attach["Head"]=r.Head;
            r.Attach["ShoulderR"]=r.ShoulderR;r.Attach["ElbowR"]=r.ElbowR;r.Attach["HandR"]=r.HandR;
            r.Attach["ShoulderL"]=r.ShoulderL;r.Attach["ElbowL"]=r.ElbowL;r.Attach["HandL"]=r.HandL;
            r.Attach["WeaponRoot"]=r.WeaponRoot;
            r.Attach["LegR"]=r.LegR;r.Attach["KneeR"]=r.KneeR;r.Attach["FootR"]=r.FootR;
            r.Attach["LegL"]=r.LegL;r.Attach["KneeL"]=r.KneeL;r.Attach["FootL"]=r.FootL;
            return r;
        }

        // Attaches the Blender-authored armor/weapon kit (Resources/Heroes/<Hero>/<Hero>) to the animated joints
        // and hides the procedural placeholder parts. Parts are authored in attach-local space.
        static void ApplyBlenderKit(HeroRig r)
        {
            if(r.Root==null)return;
            var prefab=Resources.Load<GameObject>("Heroes/"+r.Hero+"/"+r.Hero);
            if(prefab==null)return;
            var kit=Object.Instantiate(prefab,r.Root);
            kit.name="BlenderKit";
            var kitParts=new HashSet<GameObject>();
            foreach(var mf in kit.GetComponentsInChildren<MeshFilter>(true))
            {
                string nm=mf.name;int sep=nm.IndexOf("__",System.StringComparison.Ordinal);
                if(sep<0)continue;
                string attach=nm.Substring(0,sep);
                if(!r.Attach.TryGetValue(attach,out var target)||target==null)continue;
                var tr=mf.transform;
                tr.SetParent(target,false);
                tr.localPosition=Vector3.zero;tr.localRotation=Quaternion.identity;tr.localScale=Vector3.one;
                var mr=tr.GetComponent<MeshRenderer>();
                if(mr!=null){mr.shadowCastingMode=ShadowCastingMode.On;mr.receiveShadows=true;}
                kitParts.Add(tr.gameObject);
            }
            Object.Destroy(kit);
            var all=r.Root.GetComponentsInChildren<MeshRenderer>(true);
            for(int i=0;i<all.Length;i++)
            {
                var mr=all[i];
                if(mr==null||mr.gameObject.name=="BlobShadow"||kitParts.Contains(mr.gameObject))continue;
                mr.gameObject.SetActive(false);
                Object.Destroy(mr.gameObject);
            }
        }

        static void BuildBaseBody(HeroRig r,Mats m,bool heavy,Color? chestCore=null)
        {
            float S=r.S,B=r.B;
            // Pelvis and belt.
            Box(r.Hips,"Pelvis",new Vector3(.34f*S*B,.22f*S,.25f*S),.05f*S,m.carbon,new Vector3(0,-.01f*S,0));
            Box(r.Hips,"Belt",new Vector3(.37f*S*B,.075f*S,.275f*S),.025f*S,m.secondary,new Vector3(0,.085f*S,0));
            Box(r.Hips,"Buckle",new Vector3(.09f*S,.07f*S,.04f*S),.015f*S,m.steel,new Vector3(0,.085f*S,.145f*S));
            Box(r.Hips,"HipPlateR",new Vector3(.09f*S*B,.2f*S,.17f*S),.03f*S,m.primary,new Vector3(.19f*S*B,.02f*S,0),new Vector3(0,0,-8));
            Box(r.Hips,"HipPlateL",new Vector3(.09f*S*B,.2f*S,.17f*S),.03f*S,m.primary,new Vector3(-.19f*S*B,.02f*S,0),new Vector3(0,0,8));
            // Torso: undersuit, chest plate, abdomen, ribs, collar, core.
            Box(r.Torso,"ChestCore",new Vector3(.36f*S*B,.36f*S,.235f*S),.07f*S,m.carbon,new Vector3(0,.10f*S,0));
            Box(r.Torso,"ChestPlate",new Vector3(.42f*S*B,.27f*S,.29f*S),.06f*S,m.primary,new Vector3(0,.15f*S,.025f*S));
            Box(r.Torso,"UpperChest",new Vector3(.34f*S*B,.11f*S,.30f*S),.04f*S,m.secondary,new Vector3(0,.285f*S,.025f*S));
            Box(r.Torso,"Abdomen",new Vector3(.30f*S*B,.11f*S,.23f*S),.03f*S,m.secondary,new Vector3(0,-.04f*S,0));
            Box(r.Torso,"AbdomenLower",new Vector3(.32f*S*B,.09f*S,.24f*S),.03f*S,m.carbon,new Vector3(0,-.13f*S,0));
            Box(r.Torso,"RibR",new Vector3(.08f*S,.22f*S,.24f*S),.025f*S,m.secondary,new Vector3(.205f*S*B,.12f*S,0));
            Box(r.Torso,"RibL",new Vector3(.08f*S,.22f*S,.24f*S),.025f*S,m.secondary,new Vector3(-.205f*S*B,.12f*S,0));
            Cyl(r.Torso,"Collar",.14f*S*B,.16f*S*B,.08f*S,m.steel,new Vector3(0,.34f*S,0),null,18);
            Color cc=chestCore??FrontlineDefs.Get(r.Hero).Accent;
            var coreMat=PbrArt.Glow(cc,1.5f);
            Box(r.Torso,"ChestCoreGlow",new Vector3(.13f*S,.075f*S,.035f*S),.018f*S,coreMat,new Vector3(0,.18f*S,.165f*S));
            Box(r.Torso,"ChestTrimR",new Vector3(.05f*S,.11f*S,.03f*S),.012f*S,m.accentSoft,new Vector3(.15f*S*B,.17f*S,.15f*S),new Vector3(0,0,-12));
            Box(r.Torso,"ChestTrimL",new Vector3(.05f*S,.11f*S,.03f*S),.012f*S,m.accentSoft,new Vector3(-.15f*S*B,.17f*S,.15f*S),new Vector3(0,0,12));
            // Head.
            Cyl(r.Head,"Neck",.08f*S,.09f*S,.10f*S,m.carbon,new Vector3(0,-.02f*S,0),null,14);
            Ell(r.Head,"Helmet",new Vector3(.135f*S,.155f*S,.145f*S),m.primary,new Vector3(0,.10f*S,0),null,20,12);
            Box(r.Head,"Jaw",new Vector3(.19f*S,.10f*S,.13f*S),.035f*S,m.secondary,new Vector3(0,.035f*S,.075f*S));
            Box(r.Head,"Visor",new Vector3(.20f*S,.055f*S,.07f*S),.02f*S,m.visor,new Vector3(0,.105f*S,.105f*S));
            Box(r.Head,"VisorStrip",new Vector3(.15f*S,.018f*S,.025f*S),.007f*S,m.accent,new Vector3(0,.105f*S,.142f*S));
            Box(r.Head,"EarR",new Vector3(.055f*S,.12f*S,.13f*S),.02f*S,m.steel,new Vector3(.135f*S,.09f*S,-.005f*S));
            Box(r.Head,"EarL",new Vector3(.055f*S,.12f*S,.13f*S),.02f*S,m.steel,new Vector3(-.135f*S,.09f*S,-.005f*S));
            // Arms.
            BuildArm(r,m,r.ShoulderR,r.ElbowR,r.HandR,true,heavy);
            BuildArm(r,m,r.ShoulderL,r.ElbowL,r.HandL,false,heavy);
            // Legs.
            BuildLeg(r,m,r.LegR,r.KneeR,r.FootR,true,heavy);
            BuildLeg(r,m,r.LegL,r.KneeL,r.FootL,false,heavy);
            // Contact blob shadow.
            var shadow=Part(r.Root,"BlobShadow",PbrArt.GroundQuad(1.3f*B*S,1.3f*B*S),PbrArt.SoftShadowMat(),new Vector3(0,.02f,0),null,1f,false);
            shadow.SetParent(r.Root,true);
        }

        static void BuildArm(HeroRig r,Mats m,Transform shoulder,Transform elbow,Transform hand,bool right,bool heavy)
        {
            float S=r.S;float side=right?1:-1;
            Ell(shoulder,"ShoulderJoint",new Vector3(.085f*S,.085f*S,.09f*S),m.dark,new Vector3(0,0,0),null,14,9);
            Box(shoulder,"UpperArm",new Vector3(.105f*S,.25f*S,.12f*S),.035f*S,m.carbon,new Vector3(0,-.14f*S,0));
            Box(shoulder,"UpperArmPlate",new Vector3(.10f*S,.16f*S,.13f*S),.03f*S,m.primary,new Vector3(side*.025f*S,-.12f*S,0));
            if(heavy)
            {
                Box(shoulder,"Pauldron",new Vector3(.25f*S,.15f*S,.26f*S),.055f*S,m.secondary,new Vector3(side*.075f*S,.04f*S,0),new Vector3(0,0,-side*14));
                Box(shoulder,"PauldronPlate",new Vector3(.21f*S,.07f*S,.22f*S),.025f*S,m.primary,new Vector3(side*.12f*S,.10f*S,0),new Vector3(0,0,-side*18));
            }
            else
            {
                Box(shoulder,"Pauldron",new Vector3(.15f*S,.085f*S,.17f*S),.035f*S,m.secondary,new Vector3(side*.045f*S,.045f*S,0),new Vector3(0,0,-side*12));
            }
            Ell(elbow,"Elbow",new Vector3(.06f*S,.065f*S,.065f*S),m.dark,new Vector3(0,0,0),null,12,8);
            Box(elbow,"Forearm",new Vector3(.105f*S,.25f*S,.12f*S),.035f*S,m.carbon,new Vector3(0,-.13f*S,0));
            Box(elbow,"Gauntlet",new Vector3(.13f*S,.2f*S,.15f*S),.035f*S,m.primary,new Vector3(0,-.14f*S,.005f*S));
            Box(elbow,"GauntletTrim",new Vector3(.07f*S,.05f*S,.04f*S),.012f*S,m.accentSoft,new Vector3(0,-.10f*S,.08f*S));
            if(heavy)Box(elbow,"GauntletHeavy",new Vector3(.17f*S,.17f*S,.19f*S),.045f*S,m.secondary,new Vector3(0,-.16f*S,.01f*S));
            Box(hand,"Hand",new Vector3(.085f*S,.095f*S,.10f*S),.028f*S,m.carbon,new Vector3(0,-.03f*S,.01f*S));
        }

        static void BuildLeg(HeroRig r,Mats m,Transform leg,Transform knee,Transform foot,bool right,bool heavy)
        {
            float S=r.S;float side=right?1:-1;
            Ell(leg,"HipJoint",new Vector3(.08f*S,.08f*S,.08f*S),m.dark,Vector3.zero,null,12,8);
            Box(leg,"Thigh",new Vector3(.145f*S,.36f*S,.17f*S),.045f*S,m.carbon,new Vector3(0,-.21f*S,0));
            Box(leg,"ThighPlate",new Vector3(.16f*S,.26f*S,.19f*S),.045f*S,m.primary,new Vector3(0,-.2f*S,.01f*S));
            Box(leg,"ThighSide",new Vector3(.05f*S,.2f*S,.14f*S),.02f*S,m.secondary,new Vector3(side*.085f*S,-.2f*S,0));
            Ell(knee,"KneeJoint",new Vector3(.062f*S,.068f*S,.068f*S),m.dark,Vector3.zero,null,12,8);
            Box(knee,"KneeGuard",new Vector3(.13f*S,.13f*S,.11f*S),.04f*S,m.secondary,new Vector3(0,-.01f*S,.07f*S));
            Box(knee,"Shin",new Vector3(.12f*S,.34f*S,.14f*S),.04f*S,m.carbon,new Vector3(0,-.21f*S,0));
            Box(knee,"ShinPlate",new Vector3(.135f*S,.28f*S,.16f*S),.04f*S,m.primary,new Vector3(0,-.21f*S,.025f*S));
            Box(knee,"ShinTrim",new Vector3(.08f*S,.05f*S,.03f*S),.01f*S,m.accentSoft,new Vector3(0,-.12f*S,.1f*S));
            if(heavy)Box(knee,"KneeHeavy",new Vector3(.19f*S,.16f*S,.14f*S),.05f*S,m.secondary,new Vector3(0,-.02f*S,.09f*S));
            Box(foot,"Boot",new Vector3(.14f*S,.105f*S,.27f*S),.04f*S,m.dark,new Vector3(0,-.005f*S,.055f*S));
            Box(foot,"BootToe",new Vector3(.15f*S,.07f*S,.12f*S),.03f*S,m.primary,new Vector3(0,-.02f*S,.16f*S));
            if(heavy)Box(foot,"BootArmor",new Vector3(.18f*S,.12f*S,.3f*S),.045f*S,m.secondary,new Vector3(0,0,.05f*S));
        }

        // Full procedural pose/animator (v1.3.0): spring-driven gait with heel/toe foot roll, idle weight
        // shift + breathing, air/landing recovery, strafe & turn banking, follow-through arms, inertial
        // weapon sway and a staged collapse. dt is scaled gameplay time; dead is explicit.
        public void Animate(float dt,float speedNorm,bool grounded,float aimPitch,float recoil,float reload01,float cast01,int castKind,bool dead,float deadTime,bool stunned,float dash01,bool ultActive)
        {
            if(dt<=0f)return;
            time+=dt;
            // ---- derive motion from the root transform (works for humans, bots and the hero-select stage)
            Vector3 wpos=Root!=null?Root.position:Vector3.zero;
            float yaw=Root!=null?Root.eulerAngles.y:0f;
            Vector3 localVel=Vector3.zero;float yawRate=0f;
            if(havePrev&&dt>1e-5f)
            {
                Vector3 d=wpos-prevPos;
                if(d.sqrMagnitude<1.44f)
                {
                    localVel=Root!=null?Root.InverseTransformDirection(d)/dt:d/dt;
                    yawRate=Mathf.DeltaAngle(prevYaw,yaw)/dt;
                }
            }
            havePrev=true;prevPos=wpos;prevYaw=yaw;
            if(!prevGrounded&&grounded&&!dead)
            {
                float impact=Mathf.Clamp(-airVy*.07f,.015f,.24f);
                sLand.v-=impact*11f;
            }
            if(!grounded)airVy=Mathf.Lerp(airVy,localVel.y,1f-Mathf.Exp(-dt*12f));
            else airVy=Mathf.Lerp(airVy,0f,1f-Mathf.Exp(-dt*24f));
            prevGrounded=grounded;

            recoilSmooth=Mathf.Clamp01(recoil);
            float targetDead=dead?1f:0f;
            deadBlend=Mathf.MoveTowards(deadBlend,targetDead,dt*5.5f);
            castSmooth=Mathf.Lerp(castSmooth,Mathf.Clamp01(cast01),1f-Mathf.Exp(-dt*16f));
            float crouchTarget=dead?0f:(castKind==3?Mathf.Clamp01(cast01):Mathf.Clamp01(dash01)*.38f);
            crouchSmooth=sCrouch.Step(crouchTarget,18f,.9f,dt);
            float move=Mathf.Clamp01(speedNorm);
            float drive=sDrive.Step(Mathf.Clamp01(localVel.magnitude/6f),16f,.9f,dt);
            float vf=sFwd.Step(Mathf.Clamp(localVel.z/6f,-1.2f,1.2f),14f,.9f,dt);
            float vs=sStrafe.Step(Mathf.Clamp(localVel.x/6f,-1.2f,1.2f),12f,.85f,dt);
            float yr=sYawRate.Step(Mathf.Clamp(yawRate,-420f,420f),10f,.8f,dt);
            float air=sAir.Step((!grounded&&!dead)?1f:0f,15f,.9f,dt);
            float landDip=Mathf.Clamp(sLand.Step(0f,13f,.55f,dt),-.22f,.10f);
            float idle=1f-drive;
            float breath=Mathf.Sin(time*1.55f);
            float weightShift=Mathf.Sin(time*.85f);
            float aim=Mathf.Clamp(aimPitch,-52f,44f);

            // ---- legs: signed-stride gait, knee lag, foot roll; air tuck, crouch, limp when dead
            float phaseDir=vf<-.15f?-1f:1f;
            if(drive>.02f)walkPhase+=dt*(4.6f+8.8f*drive)*phaseDir*Mathf.Clamp01(drive*4f);
            float stride=Mathf.Lerp(15f,42f,drive)*Mathf.Lerp(1f,1.08f,Mathf.Abs(vf));
            if(vf<-.2f)stride*=.74f;
            float bend=Mathf.Lerp(10f,76f,drive);
            float tLegL=-Mathf.Sin(walkPhase)*stride;
            float tKneeL=6f+10f*drive+Mathf.Max(0f,Mathf.Sin(walkPhase+.85f))*bend;
            float tLegR=-Mathf.Sin(walkPhase+Mathf.PI)*stride;
            float tKneeR=6f+10f*drive+Mathf.Max(0f,Mathf.Sin(walkPhase+Mathf.PI+.85f))*bend;
            if(vf<-.2f){tKneeL+=10f*drive;tKneeR+=10f*drive;}
            if(air>.001f)
            {
                tLegL=Mathf.Lerp(tLegL,-30f,.72f*air);tKneeL=Mathf.Lerp(tKneeL,60f,.72f*air);
                tLegR=Mathf.Lerp(tLegR,-6f,.55f*air);tKneeR=Mathf.Lerp(tKneeR,74f,.55f*air);
            }
            if(crouchSmooth>.01f)
            {
                tLegL-=34f*crouchSmooth;tLegR-=34f*crouchSmooth;
                tKneeL+=42f*crouchSmooth;tKneeR+=42f*crouchSmooth;
            }
            if(dead){tLegL=-6f;tLegR=8f;tKneeL=14f;tKneeR=18f;}
            legLAngle=sLegL.Step(tLegL,22f,.92f,dt);legRAngle=sLegR.Step(tLegR,22f,.92f,dt);
            kneeLAngle=sKneeL.Step(tKneeL,24f,.9f,dt);kneeRAngle=sKneeR.Step(tKneeR,24f,.9f,dt);
            float tFootL=-(legLAngle+kneeLAngle)*.44f+drive*Mathf.Max(0f,Mathf.Sin(walkPhase+2.1f))*12f-air*8f;
            float tFootR=-(legRAngle+kneeRAngle)*.44f+drive*Mathf.Max(0f,Mathf.Sin(walkPhase+Mathf.PI+2.1f))*12f-air*8f;
            footLAngle=sFootL.Step(tFootL,20f,.85f,dt);footRAngle=sFootR.Step(tFootR,20f,.85f,dt);
            LegL.localRotation=Quaternion.Euler(legLAngle,0,0);
            LegR.localRotation=Quaternion.Euler(legRAngle,0,0);
            KneeL.localRotation=Quaternion.Euler(kneeLAngle,0,0);
            KneeR.localRotation=Quaternion.Euler(kneeRAngle,0,0);
            FootL.localRotation=Quaternion.Euler(footLAngle,0,0);
            FootR.localRotation=Quaternion.Euler(footRAngle,0,0);

            // ---- hips: bob, lateral weight shift, pelvis yaw/roll, landing dip
            float bob=(-Mathf.Abs(Mathf.Sin(walkPhase))*.05f*drive+breath*.006f+idle*weightShift*.004f)*S;
            float airBob=air*.03f*S;
            float crouch=crouchSmooth*.2f*S;
            float hipX=(Mathf.Sin(walkPhase)*.022f*drive+idle*weightShift*.014f)*S*B;
            Hips.localPosition=new Vector3(sHipX.Step(hipX,16f,.9f,dt),BaseHipsY+bob-crouch+landDip*S+airBob,0f);
            float hipYawT=Mathf.Sin(walkPhase)*5.5f*drive+idle*weightShift*1.4f;
            float hipRollT=-Mathf.Sin(walkPhase)*2.6f*drive+idle*weightShift*1.2f;
            float hipPitchT=drive*2.2f-crouchSmooth*5f-landDip*28f;
            Hips.localRotation=Quaternion.Euler(sHipPitch.Step(hipPitchT,17f,.9f,dt),sHipYaw.Step(hipYawT,17f,.88f,dt),sHipRoll.Step(hipRollT,17f,.88f,dt));

            // ---- torso: speed lean, dash/cast/landing, strafe & turn banking with spring follow-through
            float lean=drive*7.5f+dash01*22f+crouchSmooth*20f-recoilSmooth*2.2f+aim*.12f+air*4f-landDip*52f;
            float twist=Mathf.Sin(walkPhase)*4.5f*drive-vs*6f;
            float roll=-Mathf.Sin(walkPhase)*2.2f*drive-vs*7f+Mathf.Clamp(yr*.011f,-4.5f,4.5f);
            if(stunned&&!dead){lean=16f+Mathf.Sin(time*13f)*5f;roll=Mathf.Sin(time*10f)*7f;twist=Mathf.Sin(time*8f)*5f;}
            if(dead){lean=8f;twist=0f;roll=5f;}
            else if(deadBlend>0f){lean=Mathf.Lerp(lean,-6f,deadBlend);twist=Mathf.Lerp(twist,0f,deadBlend);roll=Mathf.Lerp(roll,4f,deadBlend);}
            float tp=sTorsoP.Step(lean,19f,.84f,dt),ty=sTorsoY.Step(twist,19f,.84f,dt),tr=sTorsoR.Step(roll,19f,.84f,dt);
            Torso.localRotation=Quaternion.Euler(tp,ty,tr);
            Torso.localPosition=new Vector3(0,.08f*S,0);

            // ---- head: aim tracking with counter-rotation, idle scanning and spring lag
            float headPitchT=Mathf.Clamp(-tp*.5f+aim*.42f,-32f,32f)+Mathf.Sin(walkPhase*2f)*1.4f*drive+idle*breath*1.1f-(stunned&&!dead?Mathf.Sin(time*9f)*4f:0f);
            float headYawT=-ty*.55f+idle*(Mathf.Sin(time*.37f)*7f+Mathf.Sin(time*.23f+1.7f)*3f)+vs*4.5f;
            float headRollT=-tr*.35f+idle*weightShift*1.6f;
            Head.localRotation=Quaternion.Euler(sHeadP.Step(headPitchT,14f,.82f,dt),sHeadY.Step(headYawT,13f,.8f,dt),sHeadR.Step(headRollT,13f,.8f,dt));

            // ---- arms: aim pose + step bob + recoil distribution, cast/reload/stun/dead poses, springed
            float tilt=Mathf.Clamp(aim,-45f,40f);
            float stepBob=Mathf.Sin(walkPhase*2f)*drive;
            Vector3 sr=new Vector3(-62f+tilt*.3f-recoilSmooth*4.5f+stepBob*1.5f+air*-4f,0,-14f+vs*2.5f);
            Vector3 er=new Vector3(-58f-recoilSmooth*3.5f+stepBob*.8f,0,0);
            Vector3 sl=new Vector3(-70f+tilt*.26f+Mathf.Sin(walkPhase)*2.2f*drive+air*-5f,0,24f+vs*2f);
            Vector3 el=new Vector3(-46f-recoilSmooth*1.6f+Mathf.Sin(walkPhase)*1.4f*drive,0,0);
            float cast=Mathf.Clamp01(cast01);
            if(cast>.001f)
            {
                if(castKind==1){sl=Vector3.Lerp(sl,new Vector3(-94f,0,12f),cast);el=Vector3.Lerp(el,new Vector3(-16f,0,0),cast);sr=Vector3.Lerp(sr,new Vector3(-56f,0,-9f),cast);er=Vector3.Lerp(er,new Vector3(-46f,0,0),cast);}
                else if(castKind==2){sl=Vector3.Lerp(sl,new Vector3(-132f,0,42f),cast);el=Vector3.Lerp(el,new Vector3(-18f,0,0),cast);sr=Vector3.Lerp(sr,new Vector3(-116f,0,-38f),cast);er=Vector3.Lerp(er,new Vector3(-22f,0,0),cast);}
                else if(castKind==3){sl=Vector3.Lerp(sl,new Vector3(-34f,0,20f),cast);el=Vector3.Lerp(el,new Vector3(-18f,0,0),cast);sr=Vector3.Lerp(sr,new Vector3(-32f,0,-16f),cast);er=Vector3.Lerp(er,new Vector3(-16f,0,0),cast);}
            }
            float reloadPose=Mathf.Clamp01(reload01);
            float rp=Mathf.Sin(reloadPose*Mathf.PI);
            if(rp>.001f)
            {
                sl=Vector3.Lerp(sl,new Vector3(-38f,0,32f),rp);el=Vector3.Lerp(el,new Vector3(-80f,0,0),rp);
                sr=Vector3.Lerp(sr,new Vector3(-56f,0,-10f),rp);er=Vector3.Lerp(er,new Vector3(-64f,0,0),rp);
            }
            if(ultActive){sl=Vector3.Lerp(sl,new Vector3(-98f,0,20f),.35f);sr=Vector3.Lerp(sr,new Vector3(-88f,0,-18f),.35f);}
            if(stunned&&!dead){sr=new Vector3(-16f,0,-8f);er=new Vector3(-15f,0,0f);sl=new Vector3(-20f,0,10f);el=new Vector3(-14f,0,0f);}
            if(dead){sr=new Vector3(-10f,0,-6f);er=new Vector3(-12f,0,0f);sl=new Vector3(-12f,0,8f);el=new Vector3(-10f,0,0f);}
            else if(deadBlend>.5f){float dbl=Mathf.Max(deadBlend,.75f);sr=Vector3.Lerp(sr,new Vector3(-10f,0,-6f),dbl);er=new Vector3(-12f,0,0f);sl=Vector3.Lerp(sl,new Vector3(-12f,0,8f),dbl);el=new Vector3(-10f,0,0f);}
            if(!armsInit){Snap(ref sShRx,sr.x);Snap(ref sShRy,sr.y);Snap(ref sShRz,sr.z);Snap(ref sElRx,er.x);Snap(ref sElRy,er.y);Snap(ref sElRz,er.z);Snap(ref sShLx,sl.x);Snap(ref sShLy,sl.y);Snap(ref sShLz,sl.z);Snap(ref sElLx,el.x);Snap(ref sElLy,el.y);Snap(ref sElLz,el.z);armsInit=true;}
            float om=dead?13f:21f,ze=dead?.95f:.82f;
            ShoulderR.localRotation=Quaternion.Euler(sShRx.Step(sr.x,om,ze,dt),sShRy.Step(sr.y,om,ze,dt),sShRz.Step(sr.z,om,ze,dt));
            ElbowR.localRotation=Quaternion.Euler(sElRx.Step(er.x,om,ze,dt),sElRy.Step(er.y,om,ze,dt),sElRz.Step(er.z,om,ze,dt));
            ShoulderL.localRotation=Quaternion.Euler(sShLx.Step(sl.x,om,ze,dt),sShLy.Step(sl.y,om,ze,dt),sShLz.Step(sl.z,om,ze,dt));
            ElbowL.localRotation=Quaternion.Euler(sElLx.Step(el.x,om,ze,dt),sElLy.Step(el.y,om,ze,dt),sElLz.Step(el.z,om,ze,dt));
            HandR.localRotation=Quaternion.Euler(-8f,0,0);HandL.localRotation=Quaternion.Euler(-8f,0,0);
            float swayP=sSwayP.Step(Mathf.Sin(walkPhase*2f)*1.5f*drive+stepBob*.5f-landDip*46f+airVy*.35f,9f,.7f,dt);
            float swayY=sSwayY.Step(Mathf.Clamp(-yr*.02f,-6f,6f)+vs*3f+Mathf.Sin(walkPhase)*2.2f*drive,9f,.7f,dt);
            // ---- weapon: world-space aim + reload tilt + inertial sway + recoil nudge
            if(WeaponRoot!=null)
            {
                if(deadBlend>.02f)
                {
                    float f=Mathf.Clamp01(deadTime/0.55f);
                    float accel=f*f*(2f-f);
                    WeaponRoot.localRotation=Quaternion.Slerp(WeaponRoot.localRotation,Quaternion.Euler(25f,0,35f),Mathf.Max(deadBlend,accel));
                }
                else
                {
                    float t01=Mathf.Clamp01(reload01);
                    float rt=Mathf.Sin(t01*Mathf.PI);
                    WeaponRoot.rotation=Root.rotation*Quaternion.Euler(aim+rt*34f+swayP+recoilSmooth*1.1f,-rt*14f+swayY,rt*18f+swayY*.35f);
                }
            }
            // ---- staged collapse (accelerating fall + small bounce) or alive recovery
            if(Visual!=null)
            {
                if(dead)
                {
                    float f=Mathf.Clamp01(deadTime/0.55f);
                    float accel=f*f*(2f-f);
                    float bounce=0f;
                    if(deadTime>0.55f){float bt=deadTime-0.55f;bounce=Mathf.Sin(bt*16f)*4.5f*Mathf.Exp(-bt*7f);}
                    Visual.localRotation=Quaternion.Euler(-86f*accel+bounce,0f,9f*accel);
                    Visual.localPosition=new Vector3(0f,(.07f*S)*accel+Mathf.Abs(bounce)*.0012f,0f);
                }
                else if(deadBlend>.001f)
                {
                    Visual.localRotation=Quaternion.Slerp(Quaternion.identity,Quaternion.Euler(-84f,0,0),deadBlend);
                    Visual.localPosition=new Vector3(0,deadBlend*.07f*S,0);
                }
            }
            // ---- cloth: step bounce + inertial lag + strafe/turn sweep
            for(int i=0;i<Cloth.Count;i++)
            {
                float sway=Mathf.Sin(time*2.0f+i*.75f)*(3.5f+move*4.5f)+move*9.5f+dash01*30f+Mathf.Sin(walkPhase*1.0f+i*.9f)*move*5.5f+airVy*1.2f;
                float sideSway=Mathf.Sin(time*1.4f+i*.6f+1f)*(3f+move*3f)-vs*11f-Mathf.Clamp(yr*.02f,-6f,6f);
                var b=clothBase[i];
                Cloth[i].localRotation=Quaternion.Euler(b.x+sway,b.y,b.z+sideSway);
            }
            // ---- extras (halo, bio orb)
            for(int i=0;i<extras.Count;i++)
            {
                var e=extras[i];
                e.t.localPosition=e.basePos+new Vector3(0,Mathf.Sin(time*e.bobSpeed+e.phase)*e.bobAmp*S,0);
                e.t.localRotation=e.t.localRotation*Quaternion.Euler(e.spin*dt);
            }
        }
        public void SnapDeath()
        {
            deadBlend=1f;
            if(Visual!=null){Visual.localRotation=Quaternion.Euler(-86f,0f,9f);Visual.localPosition=new Vector3(0,.07f*S,0);}
        }
        public void ResetDeath()
        {
            deadBlend=0f;armsInit=false;castSmooth=0f;crouchSmooth=0f;recoilSmooth=0f;
            walkPhase=0f;havePrev=false;prevGrounded=true;airVy=0f;
            sLegL=default;sLegR=default;sKneeL=default;sKneeR=default;sFootL=default;sFootR=default;
            sDrive=default;sFwd=default;sStrafe=default;sYawRate=default;sAir=default;sLand=default;sCrouch=default;
            sHipX=default;sHipYaw=default;sHipRoll=default;sHipPitch=default;
            sTorsoP=default;sTorsoY=default;sTorsoR=default;sHeadP=default;sHeadY=default;sHeadR=default;
            sShRx=default;sShRy=default;sShRz=default;sElRx=default;sElRy=default;sElRz=default;
            sShLx=default;sShLy=default;sShLz=default;sElLx=default;sElLy=default;sElLz=default;
            sSwayP=default;sSwayY=default;
            if(Visual!=null){Visual.localRotation=Quaternion.identity;Visual.localPosition=Vector3.zero;}
            if(Hips!=null)Hips.localPosition=new Vector3(0,BaseHipsY,0);
        }
        public void SetVisible(bool visible)
        {
            if(Root!=null&&Root.gameObject.activeSelf!=visible)Root.gameObject.SetActive(visible);
        }
        public Vector3 MuzzlePosition=>Muzzle!=null?Muzzle.position:Root.position+Vector3.up;

        static void AddCloth(HeroRig r,Transform parent,Vector3 pos,Vector3 baseEuler,int count,float segLen,float w,float thick,Material mat,Material trim=null,bool alternate=false,int clothOffset=0)
        {
            Transform cur=Node("ClothRoot",parent,pos,baseEuler);
            for(int i=0;i<count;i++)
            {
                var segEuler=new Vector3(i==0?0f:8f,0,(alternate&&i%2==1)?12f:-2f);
                var seg=Node("Cloth"+i,cur,i==0?Vector3.zero:new Vector3(0,-segLen*r.S,0),segEuler);
                Box(seg,"ClothMesh",new Vector3(w*r.S*(1f-i*.08f),segLen*r.S,thick*r.S),thick*r.S*.4f,mat,new Vector3(0,-segLen*r.S*.5f,0));
                if(trim!=null)Box(seg,"ClothTrim",new Vector3(w*r.S*.16f,segLen*r.S*.94f,thick*r.S*.8f),thick*r.S*.25f,trim,new Vector3((alternate?1:-1)*w*r.S*.38f,-segLen*r.S*.5f,0));
                r.Cloth.Add(seg);r.clothBase.Add(segEuler);r.Attach["Cloth"+(clothOffset+i)]=seg;
                cur=seg;
            }
        }
        static void AddExtra(HeroRig r,Transform t,Vector3 spin,float bobAmp,float bobSpeed,float phase=0f)
        {
            r.extras.Add(new Extra{t=t,basePos=t.localPosition,baseEuler=t.localEulerAngles,spin=spin,bobAmp=bobAmp,bobSpeed=bobSpeed,phase=phase});
        }

        // ---------- FALCON ----------
        static HeroRig BuildFalcon(Transform parent)
        {
            var r=NewRig(parent,HeroId.Falcon,1.0f,.95f,out var m);
            BuildBaseBody(r,m,false,new Color(.2f,.85f,1f));
            // Jet backpack with twin cyan thrusters.
            Box(r.Torso,"JetPack",new Vector3(.29f,.32f,.15f),.045f,m.secondary,new Vector3(0,.18f,-.17f));
            Box(r.Torso,"JetPackTop",new Vector3(.22f,.08f,.12f),.025f,m.white,new Vector3(0,.35f,-.16f));
            for(int s=-1;s<=1;s+=2)
            {
                Cyl(r.Torso,"Thruster"+s,.055f,.068f,.2f,m.dark,new Vector3(s*.095f,.03f,-.23f),new Vector3(-18,0,0),14);
                Part(r.Torso,"ThrusterGlow"+s,PbrArt.Cylinder(.042f,.05f,.035f,12,true),m.accent,new Vector3(s*.095f,-.065f,-.262f),new Vector3(-18,0,0),1f,false);
                Box(r.Torso,"ThrusterFin"+s,new Vector3(.025f,.17f,.1f),.01f,m.white,new Vector3(s*.155f,.19f,-.19f),new Vector3(0,0,-s*12));
            }
            // Helmet: swept crest fin, antenna, cheek guards.
            Box(r.Head,"Crest",new Vector3(.035f,.09f,.27f),.012f,m.secondary,new Vector3(0,.245f,-.03f),new Vector3(-16,0,0));
            Box(r.Head,"CrestTip",new Vector3(.03f,.03f,.09f),.01f,m.accent,new Vector3(0,.262f,-.145f),new Vector3(-16,0,0));
            Box(r.Head,"Antenna",new Vector3(.012f,.15f,.012f),.004f,m.dark,new Vector3(.125f,.21f,-.07f),new Vector3(-12,-4,6));
            Box(r.Head,"CheekR",new Vector3(.045f,.11f,.12f),.018f,m.white,new Vector3(.115f,.01f,.055f),new Vector3(0,0,-8));
            Box(r.Head,"CheekL",new Vector3(.045f,.11f,.12f),.018f,m.white,new Vector3(-.115f,.01f,.055f),new Vector3(0,0,8));
            // Shoulder stripes and blue chest yoke.
            Box(r.Torso,"Yoke",new Vector3(.44f,.09f,.2f),.025f,m.secondary,new Vector3(0,.31f,.05f));
            Box(r.Torso,"YokeTrim",new Vector3(.3f,.025f,.02f),.006f,m.accent,new Vector3(0,.31f,.155f));
            // Waist side cape panel (blue).
            AddCloth(r,r.Torso,new Vector3(-.16f,.14f,-.18f),new Vector3(48,0,-10),3,.23f,.2f,.025f,m.secondary,m.accent,false);
            // Weapon: VK-9 pulse rifle.
            var w=r.WeaponRoot;
            Box(w,"RifleBody",new Vector3(.072f,.11f,.4f),.022f,m.dark,new Vector3(0,.02f,.2f));
            Box(w,"RifleShell",new Vector3(.062f,.055f,.3f),.018f,m.white,new Vector3(0,.085f,.2f));
            GunCyl(w,"Barrel",.02f,.024f,.3f,m.steel,new Vector3(0,.03f,.52f));
            GunCyl(w,"MuzzleBrake",.03f,.03f,.07f,m.dark,new Vector3(0,.03f,.68f));
            Box(w,"Stock",new Vector3(.055f,.095f,.24f),.02f,m.secondary,new Vector3(0,.0f,-.09f));
            Box(w,"StockPad",new Vector3(.065f,.12f,.035f),.012f,m.dark,new Vector3(0,-.005f,-.21f));
            Box(w,"Scope",new Vector3(.052f,.055f,.16f),.016f,m.dark,new Vector3(0,.13f,.2f));
            Box(w,"ScopeLens",new Vector3(.038f,.03f,.015f),.006f,m.accent,new Vector3(0,.13f,.285f));
            Box(w,"Mag",new Vector3(.05f,.15f,.08f),.015f,m.secondary,new Vector3(0,-.1f,.17f),new Vector3(10,0,0));
            Box(w,"Grip",new Vector3(.045f,.1f,.055f),.015f,m.dark,new Vector3(0,-.09f,-.02f),new Vector3(-12,0,0));
            Box(w,"Foregrip",new Vector3(.04f,.08f,.05f),.012f,m.dark,new Vector3(0,-.075f,.33f),new Vector3(8,0,0));
            Box(w,"RailGlow",new Vector3(.01f,.02f,.24f),.005f,m.accent,new Vector3(.041f,.045f,.22f));
            Box(w,"RailGlowL",new Vector3(.01f,.02f,.24f),.005f,m.accent,new Vector3(-.041f,.045f,.22f));
            r.GunLength=.72f;r.Muzzle.localPosition=new Vector3(0,.03f,.74f);
            // Lean silhouette tweaks.
            r.Torso.localScale=new Vector3(1.02f,1f,1f);
            ApplyBlenderKit(r);
            return r;
        }

        // ---------- BULWARK + WARDEN ----------
        static HeroRig BuildBulwark(Transform parent,bool boss)
        {
            float S=boss?1.58f:1.12f,B=boss?1.5f:1.24f;
            var def=FrontlineDefs.Get(boss?HeroId.Warden:HeroId.Bulwark);
            var r=NewRig(parent,boss?HeroId.Warden:HeroId.Bulwark,S,B,out var m);
            if(boss)
            {
                m.primary=PbrArt.Pbr(new Color(.12f,.15f,.22f),.55f,.62f,0,0,0,null,5f,.16f,.2f);
                m.secondary=PbrArt.Pbr(new Color(.3f,.37f,.48f),.6f,.55f,0,0,0,null,5f,.2f,.22f);
                m.accent=PbrArt.Glow(new Color(.28f,.86f,1f),2.0f);
                m.accentSoft=PbrArt.Pbr(new Color(.28f,.86f,1f),.3f,.7f,0,0,1.4f,new Color(.28f,.86f,1f),5f,.06f,.1f);
                m.visor=PbrArt.Glass(new Color(.25f,.85f,1f),1.4f);
            }
            BuildBaseBody(r,m,true,boss?new Color(.25f,.85f,1f):new Color(1f,.62f,.15f));
            r.IsBoss=boss;
            // Massive chest reactor / armor plates.
            Tor(r.Torso,"CoreRing",.105f*S,.028f*S,m.dark,new Vector3(0,.19f*S,.165f*S),new Vector3(90,0,0),24,8);
            Ell(r.Torso,"CoreOrb",new Vector3(.075f*S,.075f*S,.045f*S),m.accent,new Vector3(0,.19f*S,.175f*S),null,16,10,false);
            Box(r.Torso,"Gorget",new Vector3(.5f*S*B*.78f,.1f*S,.32f*S),.04f*S,m.secondary,new Vector3(0,.36f*S,.01f*S));
            Box(r.Torso,"BackPlate",new Vector3(.42f*S*B*.85f,.36f*S,.16f*S),.05f*S,m.secondary,new Vector3(0,.16f*S,-.16f*S));
            // Heavy power pack with twin exhaust stacks.
            Box(r.Torso,"PowerPack",new Vector3(.36f*S,.34f*S,.18f*S),.05f*S,m.primary,new Vector3(0,.2f*S,-.27f*S));
            for(int s=-1;s<=1;s+=2)
            {
                Cyl(r.Torso,"Exhaust"+s,.045f*S,.055f*S,.3f*S,m.dark,new Vector3(s*.13f*S,.36f*S,-.31f*S),new Vector3(-10,0,0),14);
                Cyl(r.Torso,"ExhaustTip"+s,.052f*S,.052f*S,.045f*S,m.steel,new Vector3(s*.145f*S,.51f*S,-.34f*S),new Vector3(-10,0,0),14);
                Box(r.Torso,"PackVent"+s,new Vector3(.045f*S,.16f*S,.03f*S),.01f*S,m.accent,new Vector3(s*.13f*S,.15f*S,-.37f*S));
            }
            // Smaller heavy helmet with amber slit visor.
            Box(r.Head,"Brow",new Vector3(.26f*S,.075f*S,.16f*S),.03f*S,m.secondary,new Vector3(0,.19f*S,.035f*S),new Vector3(8,0,0));
            Box(r.Head,"FaceGuard",new Vector3(.23f*S,.12f*S,.08f*S),.03f*S,m.primary,new Vector3(0,.015f*S,.125f*S));
            Box(r.Head,"Respirator",new Vector3(.1f*S,.065f*S,.06f*S),.02f*S,m.dark,new Vector3(0,-.02f*S,.15f*S));
            // Shoulder hazard panel.
            Box(r.ShoulderR,"HazardPlate",new Vector3(.205f*S,.025f*S,.19f*S),.008f*S,m.stripe,new Vector3(.085f*S,.13f*S,0),new Vector3(0,0,-16));
            Box(r.ShoulderL,"HazardPlate",new Vector3(.205f*S,.025f*S,.19f*S),.008f*S,m.stripe,new Vector3(-.085f*S,.13f*S,0),new Vector3(0,0,16));
            // Extra waist armor.
            Box(r.Hips,"WaistFront",new Vector3(.28f*S,.17f*S,.09f*S),.03f*S,m.primary,new Vector3(0,-.09f*S,.13f*S),new Vector3(8,0,0));
            Box(r.Hips,"WaistRear",new Vector3(.3f*S,.2f*S,.09f*S),.03f*S,m.secondary,new Vector3(0,-.09f*S,-.13f*S),new Vector3(-8,0,0));
            if(boss)
            {
                // Ice crystal crown and shoulder crystals.
                var ice=PbrArt.Pbr(new Color(.55f,.82f,.98f),.25f,.9f,0,0,.9f,new Color(.35f,.8f,1f),4f,.05f,.08f);
                var iceDeep=PbrArt.Pbr(new Color(.32f,.55f,.85f),.35f,.86f,0,0,.5f,new Color(.25f,.65f,1f),4f,.08f,.1f);
                for(int i=0;i<5;i++)
                {
                    float a=(i-2)*.2f;float h=(.24f+Mathf.Cos(i*1.7f)*.08f)*S;
                    Part(r.Head,"CrownCrystal"+i,PbrArt.Cone(.055f*S,h,6),i%2==0?ice:iceDeep,new Vector3(a*S,.24f*S+h*.35f,-.02f*S),new Vector3((i-2)*4,0,(i-2)*-9));
                }
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<3;i++)
                        Part(r.ShoulderR==null?null:(s>0?r.ShoulderR:r.ShoulderL),"ShoulderCrystal"+s+i,PbrArt.Cone((.06f-i*.012f)*S,(.34f+i*.12f)*S,6),i==0?iceDeep:ice,new Vector3(s*(.1f+i*.05f)*S,(.08f+i*.02f)*S,-.06f*S-i*.07f*S),new Vector3(-12-i*8,0,-s*(26+i*10)));
                    for(int i=0;i<3;i++)
                        Part(r.Torso,"BackCrystal"+s+i,PbrArt.Cone(.085f*S,(.42f+i*.14f)*S,6),i%2==0?ice:iceDeep,new Vector3(s*(.12f+i*.07f)*S,.28f*S,-(.34f+i*.03f)*S),new Vector3(-34-i*6,0,-s*(20+i*12)));
                }
                // Giant twin-barrel ice cannon.
                var w=r.WeaponRoot;
                Box(w,"BossGunHousing",new Vector3(.36f*S*.5f,.32f*S*.5f,.62f*S*.5f),.07f*S*.5f,m.primary,new Vector3(0,.02f*S*.5f,.3f*S*.5f));
                Box(w,"BossGunTop",new Vector3(.2f*S*.5f,.12f*S*.5f,.52f*S*.5f),.04f*S*.5f,m.secondary,new Vector3(0,.16f*S*.5f,.32f*S*.5f));
                for(int s=-1;s<=1;s+=2)
                {
                    GunCyl(w,"BossBarrel"+s,.085f*S*.5f,.1f*S*.5f,.56f*S*.5f,m.dark,new Vector3(s*.115f*S*.5f,.05f*S*.5f,.72f*S*.5f));
                    GunCyl(w,"BossMuzzle"+s,.11f*S*.5f,.11f*S*.5f,.12f*S*.5f,m.accent,new Vector3(s*.115f*S*.5f,.05f*S*.5f,.98f*S*.5f));
                    Tor(w,"BossCoil"+s,.12f*S*.5f,.03f*S*.5f,m.accentSoft,new Vector3(s*.115f*S*.5f,.05f*S*.5f,.7f*S*.5f),new Vector3(90,0,0),20,7);
                    Box(w,"BossVent"+s,new Vector3(.04f*S*.5f,.18f*S*.5f,.3f*S*.5f),.01f*S*.5f,m.accent,new Vector3(s*.2f*S*.5f,.02f*S*.5f,.32f*S*.5f));
                }
                Cyl(w,"BossDrum",.16f*S*.5f,.16f*S*.5f,.14f*S*.5f,m.accentSoft,new Vector3(0,-.14f*S*.5f,.22f*S*.5f),new Vector3(0,0,90),18);
                r.GunLength=1.15f*S;r.Muzzle.localPosition=new Vector3(0,.06f*S,.92f*S);
            }
            else
            {
                // MK-IV plasma repeater.
                var w=r.WeaponRoot;
                Box(w,"CannonBody",new Vector3(.19f,.2f,.42f),.05f,m.primary,new Vector3(0,.02f,.2f));
                Box(w,"CannonTop",new Vector3(.15f,.1f,.34f),.03f,m.secondary,new Vector3(0,.14f,.2f));
                Box(w,"CannonLower",new Vector3(.16f,.12f,.3f),.035f,m.dark,new Vector3(0,-.1f,.2f));
                for(int i=0;i<3;i++)
                {
                    float a=i*Mathf.PI*2f/3f;
                    GunCyl(w,"PlasmaBarrel"+i,.036f,.042f,.4f,m.dark,new Vector3(Mathf.Cos(a)*.055f,.02f+Mathf.Sin(a)*.055f,.56f));
                }
                for(int i=0;i<3;i++)
                    Tor(w,"Shroud"+i,.082f,.02f,m.steel,new Vector3(0,.02f,.42f+i*.14f),new Vector3(90,0,0),22,7);
                GunCyl(w,"Core",.025f,.025f,.46f,m.accent,new Vector3(0,.02f,.58f));
                GunCyl(w,"MuzzleCap",.095f,.1f,.08f,m.secondary,new Vector3(0,.02f,.77f));
                Cyl(w,"Drum",.115f,.115f,.18f,m.accentSoft,new Vector3(0,-.02f,.03f),new Vector3(0,0,90),18);
                Box(w,"SidePlateR",new Vector3(.045f,.18f,.3f),.015f,m.secondary,new Vector3(.12f,.03f,.24f));
                Box(w,"SidePlateL",new Vector3(.045f,.18f,.3f),.015f,m.secondary,new Vector3(-.12f,.03f,.24f));
                Box(w,"Handle",new Vector3(.06f,.13f,.06f),.02f,m.dark,new Vector3(0,-.12f,-.04f),new Vector3(-14,0,0));
                Box(w,"GlowStrip",new Vector3(.02f,.03f,.24f),.008f,m.accent,new Vector3(.155f,.08f,.2f));
                Box(w,"GlowStripL",new Vector3(.02f,.03f,.24f),.008f,m.accent,new Vector3(-.155f,.08f,.2f));
                r.GunLength=.82f;r.Muzzle.localPosition=new Vector3(0,.02f,.84f);
            }
            ApplyBlenderKit(r);
            return r;
        }

        // ---------- LUMEN ----------
        static HeroRig BuildLumen(Transform parent)
        {
            var r=NewRig(parent,HeroId.Lumen,.99f,.9f,out var m);
            BuildBaseBody(r,m,false,new Color(.22f,1f,.82f));
            // Halo ring behind head.
            var halo=Node("HaloRoot",r.Torso,new Vector3(0,.62f,-.13f),new Vector3(90,0,0));
            Tor(halo,"HaloOuter",.235f,.018f,m.accent,Vector3.zero,new Vector3(0,0,0),36,8,false);
            Tor(halo,"HaloInner",.18f,.011f,m.accentSoft,new Vector3(0,0,.012f),new Vector3(0,0,0),32,7,false);
            for(int i=0;i<4;i++)
            {
                float a=i*90f;
                Box(halo,"HaloTick"+i,new Vector3(.02f,.055f,.022f),.006f,m.white,Quaternion.Euler(0,0,a+45)*new Vector3(0,.235f,0),new Vector3(0,0,a+45),2);
            }
            AddExtra(r,halo,new Vector3(0,0,35),.012f,1.5f,0f);
            // Emitter backpack with floating bio orb and canisters.
            Box(r.Torso,"MedPack",new Vector3(.27f,.3f,.15f),.045f,m.secondary,new Vector3(0,.2f,-.17f));
            Box(r.Torso,"MedPackPlate",new Vector3(.21f,.16f,.04f),.02f,m.white,new Vector3(0,.23f,-.255f));
            Cyl(r.Torso,"CanisterR",.04f,.04f,.19f,m.white,new Vector3(.12f,.07f,-.24f),new Vector3(-8,0,-6),14);
            Cyl(r.Torso,"CanisterL",.04f,.04f,.19f,m.white,new Vector3(-.12f,.07f,-.24f),new Vector3(-8,0,6),14);
            Cyl(r.Torso,"CanisterGlowR",.022f,.022f,.14f,m.accent,new Vector3(.128f,.07f,-.265f),new Vector3(-8,0,-6),12,false);
            Cyl(r.Torso,"CanisterGlowL",.022f,.022f,.14f,m.accent,new Vector3(-.128f,.07f,-.265f),new Vector3(-8,0,6),12,false);
            var orb=Node("OrbRoot",r.Torso,new Vector3(0,.37f,-.34f));
            Ell(orb,"BioOrb",new Vector3(.06f,.06f,.06f),m.accent,Vector3.zero,null,16,10,false);
            Tor(orb,"OrbRing",.105f,.011f,PbrArt.Pbr(new Color(.55f,.62f,.66f),.55f,.5f,0,0,1.2f,new Color(.25f,1f,.82f),6f,.05f,.1f),Vector3.zero,new Vector3(28,0,20),22,6,false);
            AddExtra(r,orb,new Vector3(0,80,30),.02f,1.8f,.8f);
            // White coat tails.
            AddCloth(r,r.Hips,new Vector3(.115f,.09f,-.115f),new Vector3(22,0,7),3,.25f,.16f,.03f,m.white,m.accentSoft,false,0);
            AddCloth(r,r.Hips,new Vector3(-.115f,.09f,-.115f),new Vector3(22,0,-7),3,.25f,.16f,.03f,m.white,m.accentSoft,false,3);
            r.Attach["Halo"]=halo;r.Attach["Orb"]=orb;
            Box(r.Hips,"FrontApron",new Vector3(.19f,.3f,.035f),.015f,m.white,new Vector3(0,-.1f,.13f),new Vector3(6,0,0));
            Box(r.Hips,"ApronTrim",new Vector3(.045f,.28f,.025f),.008f,m.accentSoft,new Vector3(0,-.1f,.15f),new Vector3(6,0,0));
            // Helmet details: halo horns/headset.
            Box(r.Head,"Brow",new Vector3(.235f,.045f,.14f),.02f,m.white,new Vector3(0,.19f,.04f),new Vector3(10,0,0));
            Box(r.Head,"FacePlate",new Vector3(.14f,.13f,.055f),.025f,m.white,new Vector3(0,.0f,.12f));
            for(int s=-1;s<=1;s+=2)
            {
                Box(r.Head,"HeadWing"+s,new Vector3(.03f,.09f,.15f),.01f,m.white,new Vector3(s*.135f,.16f,-.03f),new Vector3(0,0,-s*14));
                Box(r.Head,"WingGlow"+s,new Vector3(.012f,.035f,.09f),.005f,m.accent,new Vector3(s*.15f,.155f,-.025f),new Vector3(0,0,-s*14));
            }
            // Weapon: biotic emitter.
            var w=r.WeaponRoot;
            Box(w,"EmitterBody",new Vector3(.075f,.085f,.42f),.025f,m.white,new Vector3(0,.02f,.2f));
            Box(w,"EmitterSpine",new Vector3(.04f,.035f,.36f),.012f,m.secondary,new Vector3(0,.085f,.2f));
            Tor(w,"EmitterRing",.085f,.022f,m.white,new Vector3(0,.02f,.46f),new Vector3(90,0,0),24,9);
            Tor(w,"EmitterRingGlow",.062f,.011f,m.accent,new Vector3(0,.02f,.47f),new Vector3(90,0,0),24,7,false);
            Ell(w,"EmitterCore",new Vector3(.045f,.045f,.06f),m.accent,new Vector3(0,.02f,.47f),null,16,10,false);
            for(int i=0;i<3;i++)
            {
                float a=i*120f;
                Box(w,"EmitterFin"+i,new Vector3(.022f,.07f,.22f),.009f,m.white,new Vector3(Mathf.Cos(a*Mathf.Deg2Rad)*.07f,.02f+Mathf.Sin(a*Mathf.Deg2Rad)*.07f,.37f),new Vector3(0,0,a));
            }
            Cyl(w,"BioTank",.04f,.04f,.2f,m.accentSoft,new Vector3(0,-.088f,.13f),new Vector3(90,0,0),14);
            Box(w,"EmitterGrip",new Vector3(.045f,.11f,.055f),.015f,m.dark,new Vector3(0,-.085f,-.02f),new Vector3(-12,0,0));
            Box(w,"EmitterScreen",new Vector3(.06f,.035f,.08f),.01f,m.dark,new Vector3(0,.11f,.05f));
            Box(w,"EmitterScreenGlow",new Vector3(.042f,.02f,.012f),.004f,m.accent,new Vector3(0,.11f,.092f));
            r.GunLength=.55f;r.Muzzle.localPosition=new Vector3(0,.02f,.52f);
            ApplyBlenderKit(r);
            return r;
        }

        // ---------- VESPER ----------
        static HeroRig BuildVesper(Transform parent)
        {
            var r=NewRig(parent,HeroId.Vesper,.99f,.9f,out var m);
            BuildBaseBody(r,m,false,new Color(.25f,.92f,1f));
            // Streamlined hood/helmet.
            Ell(r.Head,"HoodShell",new Vector3(.155f,.18f,.175f),m.carbon,new Vector3(0,.14f,-.015f),null,18,12);
            Box(r.Head,"Mask",new Vector3(.17f,.12f,.1f),.035f,m.primary,new Vector3(0,.035f,.09f));
            Box(r.Head,"VisorBlade",new Vector3(.22f,.032f,.05f),.012f,m.accent,new Vector3(0,.12f,.122f),new Vector3(0,0,0));
            Box(r.Head,"MaskFilter",new Vector3(.09f,.04f,.05f),.012f,m.dark,new Vector3(.055f,.0f,.135f),new Vector3(0,0,-8));
            Box(r.Head,"MaskFilter2",new Vector3(.09f,.04f,.05f),.012f,m.dark,new Vector3(-.055f,.0f,.135f),new Vector3(0,0,8));
            for(int s=-1;s<=1;s+=2)
            {
                Box(r.Head,"HoodFin"+s,new Vector3(.028f,.055f,.26f),.01f,m.secondary,new Vector3(s*.11f,.23f,-.07f),new Vector3(-16,0,-s*10));
                Box(r.Head,"FinEdge"+s,new Vector3(.012f,.015f,.2f),.004f,m.accentSoft,new Vector3(s*.108f,.258f,-.075f),new Vector3(-16,0,-s*10));
            }
            // Sleek chest plates & violet V.
            Box(r.Torso,"ChestV1",new Vector3(.2f,.06f,.05f),.018f,m.secondary,new Vector3(.075f,.23f,.16f),new Vector3(0,0,-26));
            Box(r.Torso,"ChestV2",new Vector3(.2f,.06f,.05f),.018f,m.secondary,new Vector3(-.075f,.23f,.16f),new Vector3(0,0,26));
            Box(r.Torso,"ChestCoreDark",new Vector3(.11f,.11f,.04f),.025f,m.dark,new Vector3(0,.15f,.165f),new Vector3(0,0,45));
            Box(r.Torso,"ChestCoreGlow",new Vector3(.055f,.055f,.03f),.012f,m.accent,new Vector3(0,.15f,.185f),new Vector3(0,0,45),2,false);
            // Light harness pack.
            Box(r.Torso,"Harness",new Vector3(.08f,.34f,.07f),.02f,m.dark,new Vector3(.12f,.16f,-.15f),new Vector3(0,0,8));
            Box(r.Torso,"HarnessL",new Vector3(.08f,.34f,.07f),.02f,m.dark,new Vector3(-.12f,.16f,-.15f),new Vector3(0,0,-8));
            Box(r.Torso,"BackSheath",new Vector3(.17f,.46f,.075f),.02f,m.secondary,new Vector3(0,.2f,-.19f),new Vector3(8,0,0));
            Box(r.Torso,"SheathGlow",new Vector3(.025f,.36f,.02f),.006f,m.accentSoft,new Vector3(0,.21f,-.235f),new Vector3(8,0,0));
            Cyl(r.Torso,"Kunai1",.028f,.028f,.19f,m.steel,new Vector3(.15f,.05f,-.2f),new Vector3(0,0,18),10);
            Cyl(r.Torso,"Kunai2",.028f,.028f,.19f,m.steel,new Vector3(-.15f,.05f,-.2f),new Vector3(0,0,-18),10);
            // Long trailing violet scarf.
            AddCloth(r,r.Torso,new Vector3(0,.36f,-.13f),new Vector3(58,0,0),4,.22f,.17f,.028f,m.secondary,m.accentSoft,true);
            // Waist tassets.
            Box(r.Hips,"TassetR",new Vector3(.12f,.33f,.055f),.02f,m.primary,new Vector3(.16f,-.12f,.07f),new Vector3(8,0,-10));
            Box(r.Hips,"TassetL",new Vector3(.12f,.33f,.055f),.02f,m.primary,new Vector3(-.16f,-.12f,.07f),new Vector3(8,0,10));
            Box(r.Hips,"TassetBack",new Vector3(.16f,.3f,.05f),.02f,m.secondary,new Vector3(0,-.12f,-.13f),new Vector3(-8,0,0));
            // Plasma blade fins on both forearms.
            for(int s=-1;s<=1;s+=2)
            {
                Transform elbow=s>0?r.ElbowR:r.ElbowL;
                Box(elbow,"BladeFin"+s,new Vector3(.028f,.075f,.36f),.012f,m.accent,new Vector3(s*.085f,-.19f,-.1f),new Vector3(-18,0,0),2,false);
                Box(elbow,"BladeMount"+s,new Vector3(.06f,.09f,.1f),.02f,m.secondary,new Vector3(s*.08f,-.15f,.0f));
            }
            // Shoulder violet plates.
            Box(r.ShoulderR,"ShoulderV",new Vector3(.15f,.075f,.17f),.03f,m.secondary,new Vector3(.045f,.08f,0),new Vector3(0,0,-20));
            Box(r.ShoulderL,"ShoulderV",new Vector3(.15f,.075f,.17f),.03f,m.secondary,new Vector3(-.045f,.08f,0),new Vector3(0,0,20));
            // Weapon: twin pulse caster / arm crossbow.
            var w=r.WeaponRoot;
            Box(w,"CasterBody",new Vector3(.11f,.115f,.3f),.03f,m.primary,new Vector3(0,.02f,.17f));
            Box(w,"CasterTop",new Vector3(.08f,.045f,.24f),.015f,m.secondary,new Vector3(0,.09f,.18f));
            for(int s=-1;s<=1;s+=2)
            {
                Box(w,"Prong"+s,new Vector3(.034f,.036f,.36f),.012f,m.dark,new Vector3(s*.06f,.02f,.46f));
                Box(w,"ProngEdge"+s,new Vector3(.012f,.022f,.3f),.006f,m.accent,new Vector3(s*.065f,.02f,.48f),null,2,false);
                Box(w,"BowArm"+s,new Vector3(.2f,.03f,.045f),.01f,m.secondary,new Vector3(s*.14f,.02f,.33f),new Vector3(0,s*42,0));
                Box(w,"BowTipGlow"+s,new Vector3(.035f,.04f,.04f),.01f,m.accent,new Vector3(s*.23f,.02f,.41f),new Vector3(0,s*42,0),2,false);
            }
            Box(w,"CasterString",new Vector3(.38f,.012f,.012f),.004f,m.accentSoft,new Vector3(0,.02f,.34f));
            Box(w,"CasterGrip",new Vector3(.05f,.115f,.06f),.018f,m.dark,new Vector3(0,-.095f,-.01f),new Vector3(-12,0,0));
            Box(w,"CasterMag",new Vector3(.055f,.12f,.07f),.018f,m.secondary,new Vector3(0,-.08f,.13f),new Vector3(10,0,0));
            Box(w,"CasterGlow",new Vector3(.02f,.02f,.16f),.006f,m.accent,new Vector3(.057f,.055f,.17f));
            r.GunLength=.67f;r.Muzzle.localPosition=new Vector3(0,.02f,.68f);
            ApplyBlenderKit(r);
            return r;
        }
    }
}
