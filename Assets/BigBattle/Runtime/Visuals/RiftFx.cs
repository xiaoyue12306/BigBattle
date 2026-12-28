using UnityEngine;
using UnityEngine.Rendering;

namespace BigBattle
{
    public static class RiftFx
    {
        public static void HookLine(GameRoot world,Color color,Vector3 from,Vector3 to,float life)
        {
            if(world==null || world.Transients==null)return;
            var go=new GameObject("飞索流光");go.transform.SetParent(world.Transients,false);
            var line=go.AddComponent<LineRenderer>();line.useWorldSpace=true;line.positionCount=2;line.SetPosition(0,from+Vector3.up*.9f);line.SetPosition(1,to+Vector3.up*.9f);
            line.sharedMaterial=Art.FxMat("Rift hook rope "+ColorUtility.ToHtmlStringRGBA(color),color);line.widthMultiplier=.14f;line.numCapVertices=2;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;
            go.AddComponent<RiftHookLine>().Setup(life);
        }
    }

    public sealed class RiftHookLine : MonoBehaviour
    {
        float end;LineRenderer line;
        public void Setup(float life){end=Time.time+life;line=GetComponent<LineRenderer>();}
        void Update()
        {
            if(Time.time>=end){Destroy(gameObject);return;}
            if(line!=null)line.widthMultiplier=.14f*(1f-Mathf.Clamp01((end-Time.time)/.24f)*.5f);
        }
    }

    public sealed class RiftStormFx : MonoBehaviour
    {
        RiftRun run;Transform ring,inner,wall;
        public float WallHeight=>6.2f;
        public float VisualRadius=>wall!=null?wall.localScale.x:0f;
        public void Setup(RiftRun owner)
        {
            run=owner;transform.SetParent(owner.transform,false);transform.localPosition=Vector3.zero;
            wall=BuildWall().transform;
            ring=Art.Ring("暗域外焰",transform,1f,.024f,new Color(1f,.42f,.78f,.94f),.06f,96).transform;
            inner=Art.Ring("暗域内金线",transform,1f,.012f,new Color(1f,.84f,.95f,.9f),.05f,96).transform;
            Paint();
        }
        GameObject BuildWall()
        {
            const int segments=96;var vertices=new Vector3[(segments+1)*2];var colors=new Color[vertices.Length];var triangles=new int[segments*6];
            for(int i=0;i<=segments;i++)
            {
                float angle=i*Mathf.PI*2/segments;float x=Mathf.Sin(angle),z=Mathf.Cos(angle);
                vertices[i*2]=new Vector3(x,0,z);vertices[i*2+1]=new Vector3(x,6.2f,z);
                colors[i*2]=new Color(1,1,1,.66f);colors[i*2+1]=new Color(1,1,1,0);
                if(i<segments){int v=i*2,t=i*6;triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v+1;triangles[t+4]=v+3;triangles[t+5]=v+2;}
            }
            var mesh=new Mesh{name="Rift storm wall cylinder"};mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=triangles;mesh.RecalculateBounds();Art.Own(mesh);
            var go=new GameObject("暗域风暴墙");go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=Art.FxMat("Rift storm wall",new Color(.86f,.22f,.66f,.58f));renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return go;
        }
        void LateUpdate(){if(run!=null && !run.World.Paused)Paint();}
        void Paint()
        {
            if(run==null)return;float radius=Mathf.Max(.5f,run.StormRadius);
            transform.localPosition=new Vector3(run.StormCenter.x,0,run.StormCenter.z);
            float swell=run.StormShrinking?Mathf.Sin(Time.time*5.5f)*.05f:.025f*Mathf.Sin(Time.time*2.2f);
            wall.localScale=new Vector3(radius,1f+swell,radius);wall.Rotate(0,10f*Time.deltaTime,0);
            float pulse=1f+.006f*Mathf.Sin(Time.time*(run.StormShrinking?7f:2.4f));
            ring.localScale=new Vector3(radius*pulse,1,radius*pulse);inner.localScale=new Vector3(radius*.986f,1,radius*.986f);
        }
    }

    public sealed class RiftSoulbloom : MonoBehaviour
    {
        RiftPlayer player;RiftRun run;Transform core;float seed;
        public RiftPlayer Owner=>player;
        public void Setup(RiftRun owner,RiftPlayer ownerPlayer)
        {
            run=owner;player=ownerPlayer;transform.SetParent(owner.transform,false);transform.position=ownerPlayer.SoulbloomPosition;
            Art.Ring("返魂花光环",transform,1.05f,.075f,new Color(.35f,.9f,1f),.05f,40);
            Art.Ring("返魂花金环",transform,.72f,.05f,Art.Yellow,.06f,32);
            core=new GameObject("返魂花芯").transform;core.SetParent(transform,false);core.localPosition=Vector3.up*.45f;
            for(int i=0;i<6;i++)
            {
                float a=i*60f;var petal=Art.Shape("返魂花瓣",PrimitiveType.Capsule,core,Quaternion.Euler(0,a,0)*new Vector3(0,.18f,.36f),new Vector3(.22f,.32f,.10f),i%2==0?new Color(.45f,.9f,1f):Art.Yellow);
                petal.transform.localRotation=Quaternion.Euler(42,a,0);
            }
            Art.Shape("返魂花芯光球",PrimitiveType.Sphere,core,Vector3.zero,Vector3.one*.32f,Color.white);
            var halo=Art.Glint(core,new Color(.7f,.95f,1f),false);halo.transform.localPosition=Vector3.up*.2f;halo.transform.localScale=Vector3.one*.9f;
            seed=transform.position.x*1.7f;
        }
        void Update()
        {
            if(run==null || run.World==null || run.World.Paused)return;
            float t=Time.time*2.2f+seed;core.localPosition=Vector3.up*(.45f+Mathf.Sin(t)*.12f);core.Rotate(0,90*Time.deltaTime,0);
            transform.localScale=Vector3.one*(1f+.05f*Mathf.Sin(t*1.7f));
        }
    }

    public sealed class RiftPickup : MonoBehaviour
    {
        public SoulJadeKind Kind {get;private set;}
        public RiftRun Run {get;private set;}
        public float Born {get;private set;}
        public float ExpiresAt {get;private set;}
        Transform gem;float seed;
        public static Color ColorFor(SoulJadeKind kind)=>kind==SoulJadeKind.Flame?new Color(1f,.38f,.26f):kind==SoulJadeKind.Gale?new Color(.32f,.82f,1f):kind==SoulJadeKind.Guard?new Color(.72f,.6f,1f):new Color(.4f,.95f,.62f);
        public void Setup(RiftRun run,SoulJadeKind kind,Vector3 position,float lifetime=25f)
        {
            Run=run;Kind=kind;Born=Time.time;ExpiresAt=Time.time+lifetime;transform.SetParent(run.transform,false);transform.position=position;
            seed=position.x*2.3f+position.z*1.7f;Color tint=ColorFor(kind);
            Art.Ring("魂玉底座",transform,.55f,.055f,tint,.04f,28);
            gem=new GameObject("魂玉").transform;gem.SetParent(transform,false);gem.localPosition=Vector3.up*.62f;
            var body=Art.Shape("魂玉晶体",PrimitiveType.Cube,gem,Vector3.zero,new Vector3(.36f,.36f,.36f),tint);body.transform.localRotation=Quaternion.Euler(45,0,45);
            Art.Shape("魂玉高光",PrimitiveType.Sphere,gem,Vector3.zero,Vector3.one*.22f,Color.Lerp(tint,Color.white,.65f));
            var halo=Art.Glint(gem,tint,false);halo.transform.localScale=Vector3.one*.95f;
        }
        void Update()
        {
            if(Run==null || Run.World==null || Run.World.Paused || gem==null)return;
            float t=Time.time*2.6f+seed;gem.localPosition=Vector3.up*(.62f+Mathf.Sin(t)*.12f);gem.Rotate(0,95*Time.deltaTime,0,Space.World);
        }
    }
}
