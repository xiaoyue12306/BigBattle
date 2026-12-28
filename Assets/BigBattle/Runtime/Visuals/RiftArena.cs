using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // Original circular frost altar for local party play. No League / Naraka
    // art is extracted; only the play structure is inspired by those modes.
    public sealed class RiftArena : MonoBehaviour
    {
        static readonly Color Abyss=new Color(.045f,.08f,.15f),Dark=new Color(.11f,.17f,.25f),Stone=new Color(.30f,.39f,.49f),Rim=new Color(.38f,.48f,.58f),Pale=new Color(.46f,.57f,.67f),Snow=new Color(.82f,.90f,.96f),Ice=new Color(.24f,.62f,.82f),Magenta=new Color(.82f,.28f,.62f),Warm=new Color(1f,.62f,.24f);
        GameObject Shape(string name,PrimitiveType type,Vector3 point,Vector3 scale,Color color,float turn=0)
        {
            var go=Art.Shape(name,type,transform,point,scale,color);if(turn!=0)go.transform.localRotation=Quaternion.Euler(0,turn,0);return go;
        }
        public void Build()
        {
            var sun=new GameObject("Rift cold daylight").AddComponent<Light>();sun.transform.SetParent(transform,false);sun.transform.rotation=Quaternion.Euler(52,-28,0);sun.type=LightType.Directional;sun.color=new Color(.78f,.88f,1f);sun.intensity=1.2f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.42f;
            Shape("Bottomless rift abyss",PrimitiveType.Cube,new Vector3(0,-20,0),new Vector3(260,.2f,260),Abyss);
            var foundation=Shape("Floating altar foundation",PrimitiveType.Cylinder,new Vector3(0,-1.6f,0),new Vector3(26.8f,1.5f,26.8f),Dark);
            var platform=Shape("Octagonal frost platform",PrimitiveType.Cylinder,new Vector3(0,-.38f,0),new Vector3(24.2f,.34f,24.2f),Rim);
            foundation.transform.localRotation=Quaternion.Euler(0,22.5f,0);platform.transform.localRotation=Quaternion.Euler(0,22.5f,0);
            Shape("Arena floor",PrimitiveType.Cylinder,new Vector3(0,-.12f,0),new Vector3(21.7f,.14f,21.7f),Stone);
            Shape("Outer snow ring inlay",PrimitiveType.Cylinder,new Vector3(0,-.09f,0),new Vector3(16.1f,.11f,16.1f),new Color(.34f,.44f,.55f));
            Shape("Inner rune floor",PrimitiveType.Cylinder,new Vector3(0,-.075f,0),new Vector3(10.6f,.105f,10.6f),new Color(.27f,.37f,.48f));
            Shape("Yang return dais",PrimitiveType.Cylinder,new Vector3(0,-.05f,0),new Vector3(5.6f,.11f,5.6f),new Color(.42f,.54f,.64f));
            // Engraved circles and radial seams.
            Art.Ring("Arena edge light",transform,21.15f,.08f,Snow,.035f);
            Art.Ring("Frost seam ring",transform,16.2f,.045f,Ice,.035f);
            Art.Ring("Inner frost seam",transform,10.65f,.06f,Snow,.035f);
            Art.Ring("Yang dais cyan rune",transform,5.5f,.11f,new Color(.35f,.9f,1f),.04f);
            Art.Ring("Yang dais gold rune",transform,4.85f,.055f,Art.Yellow,.045f);
            Art.Ring("Yang dais heart",transform,2.6f,.06f,new Color(.55f,.88f,1f),.04f);
            for(int i=0;i<12;i++)
            {
                float a=i*30f;Shape("Radial paving seam",PrimitiveType.Cube,Quaternion.Euler(0,a,0)*new Vector3(0,.012f,13.2f),new Vector3(.10f,.02f,15.0f),Dark,a);
                if(i%2==0)Shape("Snow along radial seam",PrimitiveType.Cube,Quaternion.Euler(0,a,0)*new Vector3(0,.03f,18.4f),new Vector3(.34f,.035f,2.2f),Snow,a);
            }
            // Four low rune pylons frame the central return dais without blocking it.
            for(int i=0;i<4;i++)
            {
                float a=i*90f+45f;Vector3 p=Quaternion.Euler(0,a,0)*new Vector3(0,0,5.05f);
                Shape("Yang pylon footing",PrimitiveType.Cube,p+new Vector3(0,.14f,0),new Vector3(.72f,.28f,.72f),Dark,a);
                Shape("Yang pylon ice body",PrimitiveType.Cube,p+new Vector3(0,.62f,0),new Vector3(.34f,1.0f,.34f),Pale,a).transform.localRotation=Quaternion.Euler(0,a,45);
                Shape("Yang pylon glowing tip",PrimitiveType.Sphere,p+new Vector3(0,1.26f,0),Vector3.one*.34f,i%2==0?new Color(.45f,.92f,1f):Art.Yellow);
            }
            // Eight watcher pillars and four warm braziers around the outer rim.
            for(int i=0;i<8;i++)
            {
                float a=i*45f+22.5f;Vector3 p=Quaternion.Euler(0,a,0)*new Vector3(0,0,24.6f);
                Shape("Watcher pillar footing",PrimitiveType.Cube,p+new Vector3(0,.18f,0),new Vector3(1.7f,.7f,1.7f),Dark,a);
                Shape("Watcher pillar shaft",PrimitiveType.Capsule,p+new Vector3(0,2.15f,0),new Vector3(1.05f,2.2f,1.05f),Stone,a);
                Shape("Watcher pillar snow cap",PrimitiveType.Cube,p+new Vector3(0,4.45f,0),new Vector3(1.3f,.22f,1.3f),Snow,a);
                var crystal=Shape("Watcher frozen crystal",PrimitiveType.Cube,p+new Vector3(0,5.3f,0),new Vector3(.62f,1.1f,.62f),i%2==0?Ice:Magenta,a);crystal.transform.localRotation=Quaternion.Euler(18,a,35);
                Shape("Watcher pillar rune",PrimitiveType.Cube,p+Quaternion.Euler(0,a,0)*new Vector3(0,2.3f,.62f),new Vector3(.16f,.8f,.08f),i%2==0?Ice:Magenta,a);
            }
            for(int i=0;i<4;i++)
            {
                float a=i*90f+45f;Vector3 p=Quaternion.Euler(0,a,0)*new Vector3(0,0,23.4f);
                Shape("Rift brazier pedestal",PrimitiveType.Cylinder,p+new Vector3(0,.55f,0),new Vector3(.6f,.55f,.6f),Dark);
                Shape("Rift brazier bowl",PrimitiveType.Cylinder,p+new Vector3(0,1.15f,0),new Vector3(.85f,.16f,.85f),Dark);
                Shape("Warm rift brazier flame",PrimitiveType.Sphere,p+new Vector3(0,1.55f,0),new Vector3(.55f,.72f,.55f),Warm);
            }
            // Snow parapets, broken battlements and hanging icicles around the walkable edge.
            var rng=new System.Random(48211);
            for(int i=0;i<28;i++)
            {
                float a=i*(360f/28f);Vector3 p=Quaternion.Euler(0,a,0)*new Vector3(0,0,23.2f);
                if(i%7==3)continue;
                Shape("Snow bank along raft",PrimitiveType.Cube,p+new Vector3(0,.22f,0),new Vector3(2.25f,.34f,.82f),i%3==0?Snow:new Color(.68f,.8f,.9f),a);
            }
            for(int i=0;i<18;i++)
            {
                float a=i*20f+10f;Vector3 p=Quaternion.Euler(0,a,0)*new Vector3(0,0,24.2f);
                if(i%3==0)continue;
                Shape("Broken frost battlement",PrimitiveType.Cube,p+new Vector3(0,1.05f,0),new Vector3(1.15f,.95f,.72f),Stone,a);
                Shape("Battlement snow cap",PrimitiveType.Cube,p+new Vector3(0,1.6f,0),new Vector3(1.22f,.13f,.8f),Snow,a);
            }
            for(int i=0;i<40;i++)
            {
                float a=i*9f;float length=1.1f+(float)rng.NextDouble()*1.9f;Vector3 p=Quaternion.Euler(0,a,0)*new Vector3(0,0,22.2f+((i%3)*.35f));
                var icicle=Shape("Hanging rift icicle",PrimitiveType.Cube,p+new Vector3(0,-.8f-length*.5f,0),new Vector3(.16f,length,.16f),Ice,a);icicle.transform.localRotation=Quaternion.Euler(45,a,0);
            }
            // Six enemy emergence rune sockets on the outer floor.
            for(int i=0;i<6;i++)
            {
                float a=i*60f+30f;Vector3 p=Quaternion.Euler(0,a,0)*new Vector3(0,0,18.6f);
                Art.Ring("Rift spawn socket",transform,1.05f,.075f,Magenta,.04f).transform.localPosition=p;
                for(int k=0;k<3;k++){float b=a+k*120f;var shard=Shape("Spawn socket shard",PrimitiveType.Cube,p+Quaternion.Euler(0,b,0)*new Vector3(0,.24f,1.25f),new Vector3(.2f,.55f,.2f),k==0?Magenta:Ice,b);shard.transform.localRotation=Quaternion.Euler(14,b,22);}
            }
            // Distant frozen peaks frame the altar.
            var cliffMesh=Art.CurvedTube(new[]{Vector3.zero,new Vector3(.08f,.55f,0),new Vector3(-.1f,1,.12f)},new[]{.65f,.9f,.02f},7);
            var snowMesh=Art.CurvedTube(new[]{Vector3.zero,new Vector3(.02f,.18f,0),new Vector3(-.08f,.48f,.08f)},new[]{.76f,.53f,.015f},7);
            for(int i=0;i<18;i++)
            {
                float a=i*20f;float radius=52f+(i%3)*9f;Vector3 basePos=Quaternion.Euler(0,a,0)*new Vector3(0,0,radius)+Vector3.down*(9f+i%2*3f);
                var rock=Art.MeshObject("Distant rift peak",transform,cliffMesh,i%2==0?Dark:Stone);rock.transform.localPosition=basePos;rock.transform.localScale=new Vector3(8,15+i%3*4,8);rock.transform.localRotation=Quaternion.Euler(0,i*31,a+90);
                var cap=Art.MeshObject("Snow crown on rift peak",transform,snowMesh,Snow);cap.transform.localPosition=basePos+Vector3.up*(10+i%2*2.5f);cap.transform.localScale=new Vector3(7,9,7);cap.transform.localRotation=rock.transform.localRotation;
            }
            CombineStatic();
        }
        void CombineStatic()
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();var originals=new List<GameObject>();
            foreach(var filter in GetComponentsInChildren<MeshFilter>())
            {
                var renderer=filter.GetComponent<MeshRenderer>();if(renderer==null)continue;var material=renderer.sharedMaterial;
                if(!groups.ContainsKey(material))groups.Add(material,new List<CombineInstance>());
                groups[material].Add(new CombineInstance{mesh=filter.sharedMesh,transform=transform.worldToLocalMatrix*filter.transform.localToWorldMatrix});originals.Add(filter.gameObject);
            }
            foreach(var pair in groups)
            {
                var mesh=new Mesh{name="Batched frost altar masonry",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray());Art.Own(mesh);
                var go=new GameObject("Rift altar static batch • "+pair.Key.name);go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
            foreach(var go in originals){go.SetActive(false);Destroy(go);}
        }
    }
}
