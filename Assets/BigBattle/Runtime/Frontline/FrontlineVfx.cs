using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigBattle
{
    // Bounded transient VFX for ZERO FRONTLINE: tracers, beams, flashes, rings, bursts,
    // chain lightning, afterimages and explosions. Everything lives under one owned root.
    public static class FrontlineVfx
    {
        sealed class FadeFx { public GameObject go; public Transform t; public float age,life; public Vector3 s0,s1; public float i0,i1; public Renderer r; public Vector3 vel; }
        sealed class LineFx { public LineRenderer lr; public float age,life; public Color c0,c1; }
        sealed class GhostFx { public GameObject go; public float age,life; public MeshRenderer[] rens; public float intensity; }
        sealed class TimedGo { public GameObject go; public float dieAt; }
        static Transform root;
        static readonly List<FadeFx> fades=new List<FadeFx>();
        static readonly List<LineFx> lines=new List<LineFx>();
        static readonly List<GhostFx> ghosts=new List<GhostFx>();
        static readonly List<TimedGo> timed=new List<TimedGo>();
        static readonly MaterialPropertyBlock mpb=new MaterialPropertyBlock();
        static Shader alphaShader,addShader,auraShader;
        static float age;

        public static int ActiveEffects=>fades.Count+lines.Count+ghosts.Count+timed.Count;
        public static void Init(Transform parent)
        {
            Clear();
            root=new GameObject("FrontlineVfx").transform;root.SetParent(parent,false);
            root.gameObject.AddComponent<VfxRunner>();
            alphaShader=Shader.Find("BigBattle/FxAdditive");addShader=Shader.Find("BigBattle/SpriteAlpha");auraShader=Shader.Find("BigBattle/AdditiveAura");
        }
        public static void Clear()
        {
            if(root!=null){Object.Destroy(root.gameObject);root=null;}
            fades.Clear();lines.Clear();ghosts.Clear();timed.Clear();age=0f;
        }
        static Transform EnsureRoot(Transform parent=null)
        {
            if(root==null){root=new GameObject("FrontlineVfx").transform;if(parent!=null)root.SetParent(parent,false);}
            return root;
        }
        public static void Tick(float dt)
        {
            if(dt<=0f)return;age+=dt;
            for(int i=fades.Count-1;i>=0;i--)
            {
                var f=fades[i];f.age+=dt;float k=Mathf.Clamp01(f.age/f.life);
                if(f.t!=null){f.t.localScale=Vector3.LerpUnclamped(f.s0,f.s1,k);f.t.position+=f.vel*dt;}
                if(f.r!=null){mpb.Clear();mpb.SetFloat("_Intensity",Mathf.Lerp(f.i0,f.i1,k));f.r.SetPropertyBlock(mpb);}
                if(f.age>=f.life){if(f.go!=null)Object.Destroy(f.go);fades.RemoveAt(i);}
            }
            for(int i=lines.Count-1;i>=0;i--)
            {
                var l=lines[i];l.age+=dt;float k=1f-Mathf.Clamp01(l.age/l.life);
                if(l.lr!=null){Color c=l.c0*k;Color d=l.c1*k;l.lr.startColor=c;l.lr.endColor=d;}
                if(l.age>=l.life){if(l.lr!=null)Object.Destroy(l.lr.gameObject);lines.RemoveAt(i);}
            }
            for(int i=ghosts.Count-1;i>=0;i--)
            {
                var g=ghosts[i];g.age+=dt;float k=1f-Mathf.Clamp01(g.age/g.life);
                if(g.rens!=null)
                {
                    mpb.Clear();mpb.SetFloat("_Intensity",g.intensity*(.35f+.65f*k));
                    for(int r=0;r<g.rens.Length;r++)if(g.rens[r]!=null)g.rens[r].SetPropertyBlock(mpb);
                }
                if(g.age>=g.life){if(g.go!=null)Object.Destroy(g.go);ghosts.RemoveAt(i);}
            }
            for(int i=timed.Count-1;i>=0;i--)
            {
                if(timed[i].dieAt<=age){if(timed[i].go!=null)Object.Destroy(timed[i].go);timed.RemoveAt(i);}
            }
        }
        static void RegisterParticle(ParticleSystem ps,float life)
        {
            ps.Play(true);
            timed.Add(new TimedGo{go=ps.gameObject,dieAt=age+life});
        }
        public static void Tracer(Vector3 from,Vector3 to,Color color,float width=.045f,float life=.08f)
        {
            Vector3 d=to-from;if(d.sqrMagnitude<.0004f)return;
            var go=new GameObject("Tracer");go.transform.SetParent(EnsureRoot(),false);
            var lr=go.AddComponent<LineRenderer>();lr.useWorldSpace=true;lr.positionCount=2;lr.SetPosition(0,from);lr.SetPosition(1,to);
            lr.widthMultiplier=width;lr.sharedMaterial=PbrArt.LineMat();lr.shadowCastingMode=ShadowCastingMode.Off;lr.receiveShadows=false;
            lr.textureMode=LineTextureMode.Stretch;lr.alignment=LineAlignment.View;lr.numCapVertices=1;
            Color c=color*1.5f;c.a=1f;lr.startColor=c;lr.endColor=c*new Color(1,1,1,.55f);
            lines.Add(new LineFx{lr=lr,life=life,c0=c,c1=c});
        }
        public static LineRenderer CreateBeam(Transform parent,Color color,float width=.11f)
        {
            var go=new GameObject("Beam");go.transform.SetParent(parent,false);
            var lr=go.AddComponent<LineRenderer>();lr.useWorldSpace=true;lr.positionCount=2;lr.widthMultiplier=width;lr.sharedMaterial=PbrArt.LineMat();
            lr.shadowCastingMode=ShadowCastingMode.Off;lr.receiveShadows=false;lr.alignment=LineAlignment.View;lr.textureMode=LineTextureMode.Stretch;lr.numCapVertices=2;
            Color c=color*1.6f;c.a=1f;lr.startColor=c;lr.endColor=c;go.SetActive(false);return lr;
        }
        public static void Flash(Vector3 pos,Color color,float size=.35f,float life=.07f)
        {
            var go=new GameObject("Flash");go.transform.SetParent(EnsureRoot(),false);go.transform.position=pos;
            var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.Ellipsoid(Vector3.one*.5f,12,8);
            var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=PbrArt.FxTex("white",null,color,2.3f);mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            fades.Add(new FadeFx{go=go,t=go.transform,life=life,s0=Vector3.one*size*.6f,s1=Vector3.one*size,i0=1.6f,i1=0f,r=mr});
        }
        public static void GlowSphere(Vector3 pos,Color color,float s0,float s1,float life,float intensity=1.2f)
        {
            var go=new GameObject("GlowSphere");go.transform.SetParent(EnsureRoot(),false);go.transform.position=pos;
            var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.Ellipsoid(Vector3.one*.5f,16,10);
            var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=PbrArt.FxTex("glowsphere",null,color,1.35f);mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            fades.Add(new FadeFx{go=go,t=go.transform,life=life,s0=Vector3.one*s0,s1=Vector3.one*s1,i0=intensity,i1=0f,r=mr});
        }
        public static void Ring(Vector3 pos,float radius,Color color,float life=.42f,float startFrac=.22f,bool filled=false)
        {
            float scale=radius*2.56f;
            var go=new GameObject("Ring");go.transform.SetParent(EnsureRoot(),false);go.transform.position=new Vector3(pos.x,Mathf.Max(pos.y,.06f),pos.z);
            var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.GroundQuad(1f,1f);
            var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=PbrArt.Aura(color,2.4f,filled?0:3,filled?.8f:.55f,1.2f,.8f);mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            fades.Add(new FadeFx{go=go,t=go.transform,life=life,s0=Vector3.one*(scale*startFrac),s1=Vector3.one*scale,i0=2.2f,i1=0f,r=mr});
        }
        public static void Burst(Vector3 pos,Color color,int count,float speed,float size,float life,string tex="spark_06",float gravity=1.1f)
        {
            if(timed.Count>34)return;
            var go=new GameObject("Burst");go.transform.SetParent(EnsureRoot(),false);go.transform.position=pos;
            var ps=go.AddComponent<ParticleSystem>();
            var main=ps.main;main.loop=false;main.duration=.2f;main.startLifetime=new ParticleSystem.MinMaxCurve(life*.5f,life);main.startSpeed=new ParticleSystem.MinMaxCurve(speed*.35f,speed);
            main.startSize=new ParticleSystem.MinMaxCurve(size*.55f,size);main.startColor=color;main.gravityModifier=gravity;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=Mathf.Max(8,count);
            main.startRotation=new ParticleSystem.MinMaxCurve(0f,6.28f);
            var em=ps.emission;em.enabled=false;
            var sh=ps.shape;sh.enabled=true;sh.shapeType=ParticleSystemShapeType.Sphere;sh.radius=.18f;
            var col=ps.colorOverLifetime;col.enabled=true;col.color=new ParticleSystem.MinMaxGradient(new Gradient{alphaKeys=new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.85f,.5f),new GradientAlphaKey(0,1)},colorKeys=new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)}});
            var sizeMod=ps.sizeOverLifetime;sizeMod.enabled=true;sizeMod.size=new ParticleSystem.MinMaxCurve(1f,new AnimationCurve(new Keyframe(0,1),new Keyframe(1,.15f)));
            var r=go.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=PbrArt.FxParticle(tex,1.7f);r.renderMode=ParticleSystemRenderMode.Billboard;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            ps.Play();ps.Emit(count);
            timed.Add(new TimedGo{go=go,dieAt=age+life+1.3f});
        }
        public static void Explosion(Vector3 pos,float radius,Color color,float scale=1f)
        {
            Color c=color*.58f+Color.white*.3f;
            Flash(pos+Vector3.up*.4f,c,radius*.46f*scale,.09f);
            GlowSphere(pos+Vector3.up*.35f,color,radius*.2f,radius*1.35f*scale,.28f,.85f);
            Ring(pos,radius*1.15f*scale,color,.44f,.16f,false);
            Ring(pos,radius*.6f*scale,c,.26f,.2f,true);
            Burst(pos+Vector3.up*.3f,color,10,radius*1.9f,.32f*scale,.5f);
            Burst(pos+Vector3.up*.2f,c,5,radius*.95f,.22f*scale,.36f,"star_04",.5f);
        }
        public static void Lightning(Vector3 from,Vector3 to,Color color)
        {
            var go=new GameObject("ChainLightning");go.transform.SetParent(EnsureRoot(),false);
            var lr=go.AddComponent<LineRenderer>();lr.useWorldSpace=true;lr.positionCount=6;lr.widthMultiplier=.1f;lr.sharedMaterial=PbrArt.LineMat();lr.shadowCastingMode=ShadowCastingMode.Off;
            Vector3 dir=to-from;Vector3 perp=Vector3.Cross(dir.normalized,Vector3.up);if(perp.sqrMagnitude<.01f)perp=Vector3.right;perp.Normalize();
            for(int i=0;i<6;i++)
            {
                float t=i/5f;Vector3 p=Vector3.Lerp(from,to,t);
                float j=(i==0||i==5)?0f:Mathf.Sin(i*7.3f+age*31f)*.35f+Mathf.Cos(i*3.1f+from.x)*.2f;
                lr.SetPosition(i,p+perp*j+Vector3.up*j*.35f);
            }
            Color c=color*2f;c.a=1f;lr.startColor=c;lr.endColor=c;
            lines.Add(new LineFx{lr=lr,life=.16f,c0=c,c1=c});
            Flash(to,color,.4f,.09f);
            Burst(to,color,4,3.5f,.22f,.25f,"spark_06",.2f);
        }
        public static void HealPulse(Vector3 pos,Color color)
        {
            Flash(pos+Vector3.up*.2f,color,.35f,.18f);
            Burst(pos+Vector3.up*.4f,color,3,1.4f,.24f,.7f,"circle_02",-.5f);
        }
        public static void Slash(Vector3 from,Vector3 to,Color color)
        {
            Vector3 mid=(from+to)*.5f+Vector3.up*.6f;
            Tracer(from,mid,color,.16f,.2f);Tracer(mid,to,color,.16f,.2f);
            Tracer(from,to,color,.05f,.14f);
            Burst(to,color,5,4.5f,.3f,.32f);
        }
        public static void PickupBurst(Vector3 pos,Color color)
        {
            Ring(pos,.9f,color,.45f,.2f,true);
            Burst(pos+Vector3.up*.7f,color,10,4.2f,.3f,.55f,"star_04",.2f);
            GlowSphere(pos+Vector3.up*.7f,color,.3f,1.2f,.25f,1f);
        }
        public static void Afterimage(Transform visual,Color color,float life=.3f)
        {
            if(visual==null||ghosts.Count>10)return;
            var clone=Object.Instantiate(visual.gameObject);
            clone.name="Afterimage";
            var list=new List<MeshRenderer>();
            foreach(var mr in clone.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(mr.name.StartsWith("BlobShadow")||mr.sharedMaterial==PbrArt.SoftShadowMat()){mr.gameObject.SetActive(false);continue;}
                mr.sharedMaterial=PbrArt.FxTex("ghost",null,color,1f);mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;list.Add(mr);
            }
            clone.transform.SetParent(EnsureRoot(),true);
            clone.transform.position=visual.position;clone.transform.rotation=visual.rotation;
            ghosts.Add(new GhostFx{go=clone,life=life,rens=list.ToArray(),intensity=1.4f});
            mpb.Clear();mpb.SetFloat("_Intensity",1f);
            for(int i=0;i<ghosts[ghosts.Count-1].rens.Length;i++)ghosts[ghosts.Count-1].rens[i].SetPropertyBlock(mpb);
        }
        public static void Impact3D(Vector3 point,Vector3 normal,Color color,float scale=1f)
        {
            Flash(point,color,.28f*scale,.07f);
            if(scale>.45f)Burst(point,color,4,3.2f,.22f*scale,.26f,"spark_06",1.4f);
            Tracer(point,point+normal.normalized*.6f*scale,color,.035f,.07f);
        }
        public static void DamageSpark(Vector3 pos,Color color,Vector3 away)
        {
            Burst(pos,color,4,4.5f,.24f,.3f,"spark_06",1.2f);
            Tracer(pos,pos+away.normalized*.9f,color,.05f,.1f);
        }
    }
    // Drives VFX with scaled time so pause (timeScale 0) freezes effects, matching the gameplay clock.
    public sealed class VfxRunner : MonoBehaviour
    {
        void Update(){FrontlineVfx.Tick(Time.deltaTime);}
        void OnDestroy(){FrontlineVfx.Clear();}
    }
}
