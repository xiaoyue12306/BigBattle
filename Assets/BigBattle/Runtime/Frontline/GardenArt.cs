using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigBattle
{
    // Instancing helpers for the Blender-authored JADE TERRACE garden prop pack
    // (prefabs live under Resources/Garden/<Name>/<Name>.prefab, Y up, base at y=0, front +Z).
    public static class GardenArt
    {
        static readonly Dictionary<string,GameObject> cache=new Dictionary<string,GameObject>();

        public static GameObject Prefab(string name)
        {
            if(cache.TryGetValue(name,out var p))return p;
            p=Resources.Load<GameObject>("Garden/"+name+"/"+name);
            if(p==null)Debug.LogWarning("[Garden] Missing garden prop prefab: "+name);
            cache[name]=p;return p;
        }
        public static void Reset(){cache.Clear();}
        public static bool Has(string name)=>Prefab(name)!=null;

        public static Transform Spawn(Transform parent,string name,Vector3 localPos,Quaternion localRot,Vector3 scale,bool shadows=true)
        {
            var prefab=Prefab(name);
            if(prefab==null)return null;
            var go=Object.Instantiate(prefab,parent);
            go.name=name;
            go.transform.localPosition=localPos;
            go.transform.localRotation=localRot;
            go.transform.localScale=scale;
            if(!shadows)
            {
                foreach(var r in go.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=ShadowCastingMode.Off;
            }
            return go.transform;
        }

        public static Transform SpawnAt(Transform parent,string name,float x,float z,float yaw,float scale=1f,bool shadows=true)
        {
            return Spawn(parent,name,new Vector3(x,0f,z),Quaternion.Euler(0f,yaw,0f),new Vector3(scale,scale,scale),shadows);
        }

        // Fit a prop's Blender-measured design box (designX x designZ footprint, designH visible height)
        // onto a gameplay collision footprint (hx, hz half extents, height).
        public static Transform Fit(Transform parent,string name,float x,float z,float hx,float hz,float height,
            float designX,float designZ,float designH,bool allowRotate=false,float yaw=0f)
        {
            Quaternion rot=Quaternion.Euler(0f,yaw,0f);
            float sx=(hx*2f)/designX,sz=(hz*2f)/designZ;
            if(allowRotate&&hz>hx)
            {
                rot=Quaternion.Euler(0f,yaw+90f,0f);
                sx=(hz*2f)/designX;sz=(hx*2f)/designZ;
            }
            return Spawn(parent,name,new Vector3(x,0f,z),rot,new Vector3(sx,height/designH,sz));
        }
    }
}
