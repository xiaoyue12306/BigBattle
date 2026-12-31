using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigBattle
{
    // Shared procedural hard-surface meshes, PBR materials and sky reflection for ZERO FRONTLINE.
    // Everything is procedural and original; materials are cached and explicitly owned.
    public static class PbrArt
    {
        static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        static readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        static readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        static Cubemap reflectionCube;
        static Shader pbrShader,groundShader,skyShader,holoShader,fxShader,lineShader,auraShader,shadowShader,pbrFallback;

        public static readonly int GroundLayer=0;

        static Shader Find(string name){var s=Shader.Find(name);if(s==null)Debug.LogWarning("[Frontline] Missing shader "+name);return s;}
        public static void EnsureShaders()
        {
            if(pbrShader!=null)return;
            pbrShader=Find("BigBattle/RealisticPbr");groundShader=Find("BigBattle/RealisticGround");skyShader=Find("BigBattle/DaySkybox");
            holoShader=Find("BigBattle/HoloShield");fxShader=Find("BigBattle/FxAdditive");lineShader=fxShader;auraShader=Find("BigBattle/AdditiveAura");shadowShader=Find("BigBattle/SoftShadow");
        }
        public static void Reset()
        {
            foreach(var kv in materials)if(kv.Value!=null)UnityEngine.Object.Destroy(kv.Value);materials.Clear();
            foreach(var kv in meshes)if(kv.Value!=null)UnityEngine.Object.Destroy(kv.Value);meshes.Clear();
            foreach(var o in owned)if(o!=null)UnityEngine.Object.Destroy(o);owned.Clear();
            if(reflectionCube!=null)UnityEngine.Object.Destroy(reflectionCube);reflectionCube=null;reflectionMode=-1;
        }
        static void Track(UnityEngine.Object o){if(o!=null&&!owned.Contains(o))owned.Add(o);}
        public static void DestroyOwned(UnityEngine.Object o){if(o==null)return;owned.Remove(o);UnityEngine.Object.Destroy(o);}

        public static Material Pbr(Color color,float metallic=.25f,float smoothness=.5f,float snow=0f,float stripes=0f,float emission=0f,Color? emit=null,float detail=7f,float wear=.16f,float roughNoise=.22f)
        {
            EnsureShaders();
            Color e=emit??Color.black;
            string key=string.Format("pbr|{0:F3},{1:F3},{2:F3},{3:F3},{4:F3}|{5:F3}|{6:F2}|{7:F3}|{8:F3},{9:F3},{10:F2}",color.r,color.g,color.b,color.a,metallic,smoothness,snow,stripes,emission,e.r,e.g,e.b,detail,wear,roughNoise);
            if(materials.TryGetValue(key,out var m)&&m!=null)return m;
            m=new Material(pbrShader??Shader.Find("Standard"));m.name="PBR_"+color.ToString();
            m.SetColor("_Color",color);m.SetFloat("_Metallic",metallic);m.SetFloat("_Glossiness",smoothness);m.SetFloat("_Snow",snow);m.SetFloat("_Stripes",stripes);
            m.SetColor("_EmissionColor",e);m.SetFloat("_EmissionStrength",emission);m.SetFloat("_DetailScale",detail);m.SetFloat("_Wear",wear);m.SetFloat("_RoughNoise",roughNoise);
            materials[key]=m;Track(m);return m;
        }
        public static Material Glow(Color color,float intensity=2.4f)
        {
            return Pbr(color,.1f,.72f,0,0,intensity,color,4f,.05f,.08f);
        }
        public static Material Carbon(Color? tint=null)=>Pbr(tint??new Color(.055f,.06f,.075f),.05f,.34f,0,0,0,null,10f,.1f,.16f);
        public static Material Rubber()=>Pbr(new Color(.028f,.03f,.036f),.0f,.18f,0,0,0,null,12f,.08f,.12f);
        public static Material Steel(bool dark=false)=>Pbr(dark?new Color(.13f,.15f,.18f):new Color(.5f,.54f,.59f),dark?.86f:.9f,dark?.46f:.62f,0,0,0,null,9f,.24f,.2f);
        public static Material Glass(Color tint,float emission=0f)
        {
            var c=tint;c.a=1f;return Pbr(c,.35f,.93f,0,0,emission,tint,5f,.04f,.06f);
        }
        public static Material SnowTop(Color color,float metallic=.25f,float smoothness=.55f)=>Pbr(color,metallic,smoothness,1f,0,0,null,6f,.14f,.2f);
        public static Material Hazard(Color baseColor,float metallic=.3f,float smoothness=.48f)=>Pbr(baseColor,metallic,smoothness,0f,.85f,0,null,6f,.22f,.24f);

        public static Material GroundMat(float snow=1f)
        {
            EnsureShaders();
            string key="ground|"+snow.ToString("F2");
            if(materials.TryGetValue(key,out var m)&&m!=null)return m;
            m=new Material(groundShader);m.SetColor("_BaseColor",new Color(.34f,.37f,.41f));m.SetColor("_BaseColor2",new Color(.21f,.24f,.28f));
            m.SetColor("_SnowColor",new Color(.74f,.8f,.9f));m.SetFloat("_SnowAmount",snow);m.SetColor("_LineColor",new Color(.96f,.62f,.1f));m.SetColor("_AccentColor",new Color(.86f,.9f,.95f));
            m.SetFloat("_Metallic",.16f);m.SetFloat("_Glossiness",.44f);m.SetVector("_SnowSize",new Vector4(22f,34f,0,0));
            materials[key]=m;Track(m);return m;
        }
        // JADE TERRACE night courtyard: bluestone slabs, lotus medallion pad, koi pond ring, boardwalks.
        public static Material GardenGroundMat()
        {
            EnsureShaders();
            const string key="ground|garden";
            if(materials.TryGetValue(key,out var m)&&m!=null)return m;
            m=new Material(groundShader);
            m.SetFloat("_Garden",1f);
            m.SetColor("_BaseColor",new Color(.26f,.29f,.32f));
            m.SetColor("_BaseColor2",new Color(.17f,.20f,.235f));
            m.SetColor("_MossColor",new Color(.035f,.062f,.030f));
            m.SetColor("_WaterColor",new Color(.012f,.035f,.050f));
            m.SetColor("_SnowColor",new Color(.5f,.52f,.5f));m.SetFloat("_SnowAmount",0f);
            m.SetColor("_LineColor",new Color(.74f,.54f,.17f));m.SetColor("_AccentColor",new Color(.52f,.54f,.50f));
            m.SetFloat("_Metallic",.12f);m.SetFloat("_Glossiness",.5f);
            m.SetVector("_SnowSize",new Vector4(22f,34f,0,0));
            materials[key]=m;Track(m);return m;
        }
        public static Material Holo(Color color,float alpha=1.05f)
        {
            EnsureShaders();
            var m=new Material(holoShader);m.SetColor("_Color",color);m.SetColor("_HexColor",Color.Lerp(color,Color.white,.65f)*1.2f);m.SetFloat("_Alpha",alpha);
            Track(m);return m;
        }
        public static Material FxTex(string name,Texture2D tex,Color color,float intensity=2f,float flicker=0f)
        {
            EnsureShaders();
            string key="fxt|"+name+"|"+color.r.ToString("F2")+","+color.g.ToString("F2")+","+color.b.ToString("F2")+"|"+intensity+"|"+flicker;
            if(materials.TryGetValue(key,out var m)&&m!=null)return m;
            m=new Material(fxShader);m.name="FxTex_"+name+(tex!=null?"_tex":"");
            m.mainTexture=tex!=null?tex:Texture2D.whiteTexture;
            m.SetColor("_Color",color);m.SetFloat("_Intensity",intensity);m.SetFloat("_Flicker",flicker);
            materials[key]=m;Track(m);return m;
        }
        public static Material FxAdd(string name,Sprite sprite,Color color,float intensity=2f,float flicker=0f)
        {
            EnsureShaders();
            string key="fx|"+name+"|"+color.r.ToString("F2")+","+color.g.ToString("F2")+","+color.b.ToString("F2")+"|"+intensity+"|"+flicker;
            if(materials.TryGetValue(key,out var m)&&m!=null)return m;
            m=new Material(fxShader);m.name="Fx_"+name;
            if(sprite!=null)m.mainTexture=sprite.texture;
            m.SetColor("_Color",color);m.SetFloat("_Intensity",intensity);m.SetFloat("_Flicker",flicker);
            materials[key]=m;Track(m);return m;
        }
        public static Texture2D LoadVfxTex(string name)=>Resources.Load<Texture2D>("SoulVfx/"+name);
        public static Material FxParticle(string texName,float intensity=2.2f)
        {
            EnsureShaders();
            string key="fxp|"+texName+"|"+intensity;
            if(materials.TryGetValue(key,out var m)&&m!=null)return m;
            m=new Material(fxShader);m.name="FxParticle_"+texName;m.mainTexture=LoadVfxTex(texName)??Texture2D.whiteTexture;
            m.SetColor("_Color",Color.white*intensity);m.SetFloat("_Intensity",1f);m.SetFloat("_Flicker",0f);
            materials[key]=m;Track(m);return m;
        }
        public static Material Aura(Color color,float intensity=1.2f,int mode=0,float feather=1f,float noise=1f,float scroll=1f)
        {
            EnsureShaders();
            string key="aura|"+color.r.ToString("F2")+","+color.g.ToString("F2")+","+color.b.ToString("F2")+"|"+intensity+"|"+mode+"|"+feather+"|"+noise+"|"+scroll;
            if(materials.TryGetValue(key,out var m)&&m!=null)return m;
            m=new Material(auraShader);m.SetColor("_Color",color);m.SetFloat("_Intensity",intensity);m.SetFloat("_Mode",mode);m.SetFloat("_Feather",feather);m.SetFloat("_NoiseScale",noise);m.SetFloat("_Scroll",scroll);
            materials[key]=m;Track(m);return m;
        }
        static Material softShadow;
        public static Material SpriteAlpha(string texName,Color tint,float intensity=1f)
        {
            EnsureShaders();
            string key="spa|"+texName+"|"+tint.r.ToString("F2")+","+tint.g.ToString("F2")+","+tint.b.ToString("F2")+"|"+intensity;
            if(materials.TryGetValue(key,out var m)&&m!=null)return m;
            m=new Material(Shader.Find("BigBattle/SpriteAlpha"));m.name="SpriteAlpha_"+texName;m.mainTexture=LoadVfxTex(texName)??Texture2D.whiteTexture;
            m.SetColor("_Color",new Color(tint.r*intensity,tint.g*intensity,tint.b*intensity,tint.a));materials[key]=m;Track(m);return m;
        }
        public static Material SoftShadowMat()
        {
            EnsureShaders();
            if(softShadow==null){softShadow=new Material(shadowShader);softShadow.SetColor("_Color",new Color(.01f,.02f,.04f,.62f));Track(softShadow);}
            return softShadow;
        }
        static Material fxLineWhite;
        public static Material LineMat() // vertex-coloured additive lines
        {
            EnsureShaders();
            if(fxLineWhite==null){fxLineWhite=new Material(fxShader);fxLineWhite.SetTexture("_MainTex",Texture2D.whiteTexture);fxLineWhite.SetColor("_Color",Color.white);fxLineWhite.SetFloat("_Intensity",1.6f);Track(fxLineWhite);}
            return fxLineWhite;
        }

        // ---- Mesh library ----
        static Mesh Cached(string key,Func<Mesh> build)
        {
            if(meshes.TryGetValue(key,out var m)&&m!=null)return m;
            m=build();m.name=key;meshes[key]=m;Track(m);return m;
        }
        public static Mesh RoundBox(Vector3 size,float radius=.06f,int seg=3)
        {
            radius=Mathf.Min(radius,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.48f);seg=Mathf.Clamp(seg,1,8);
            string key=string.Format("rb|{0:F3},{1:F3},{2:F3}|{3:F3}|{4}",size.x,size.y,size.z,radius,seg);
            return Cached(key,()=>BuildRoundBox(size,radius,seg));
        }
        static Mesh BuildRoundBox(Vector3 size,float radius,int seg)
        {
            Vector3 half=size*.5f;Vector3 inner=half-Vector3.one*radius;
            var verts=new List<Vector3>();var norms=new List<Vector3>();var uvs=new List<Vector2>();var tris=new List<int>();
            Vector3[] axes={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
            for(int f=0;f<6;f++)
            {
                Vector3 n=axes[f];
                Vector3 u=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.Cross(Vector3.up,n).normalized;
                Vector3 v=Vector3.Cross(n,u);
                int baseIndex=verts.Count;
                for(int j=0;j<=seg;j++)
                    for(int i=0;i<=seg;i++)
                    {
                        float fu=Mathf.Lerp(-1,1,(float)i/seg),fv=Mathf.Lerp(-1,1,(float)j/seg);
                        // Square-to-disc warp on the face keeps corner rounding smooth.
                        Vector3 faceCenter=Vector3.Scale(n,half);
                        Vector3 flat=faceCenter+u*(fu*Vector3.Dot(half,u))+v*(fv*Vector3.Dot(half,v));
                        Vector3 innerPoint=new Vector3(Mathf.Clamp(flat.x,-inner.x,inner.x),Mathf.Clamp(flat.y,-inner.y,inner.y),Mathf.Clamp(flat.z,-inner.z,inner.z));
                        Vector3 dir=flat-innerPoint;
                        Vector3 pos=dir.sqrMagnitude>1e-10f?innerPoint+dir.normalized*radius:flat;
                        Vector3 norm=dir.sqrMagnitude>1e-10f?dir.normalized:n;
                        // blend normals on flat regions toward face normal for clean shading
                        if(Mathf.Abs(n.x)>.5f){float fw=Mathf.InverseLerp(inner.x-radius,inner.x,Mathf.Abs(flat.x));if(inner.x<1e-4f)fw=1f;norm=new Vector3(n.x*(1-fw*.35f),norm.y,norm.z).normalized;}
                        verts.Add(pos);norms.Add(norm);uvs.Add(new Vector2((fu+1)*.5f,(fv+1)*.5f));
                    }
                for(int j=0;j<seg;j++)for(int i=0;i<seg;i++)
                {
                    int a=baseIndex+j*(seg+1)+i,b=a+1,c=a+seg+1,d=c+1;
                    // outward winding depends on axis orientation
                    tris.Add(a);tris.Add(b);tris.Add(c);tris.Add(b);tris.Add(d);tris.Add(c);
                }
            }
            var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetNormals(norms);mesh.SetUVs(0,uvs);mesh.SetTriangles(tris,0);
            FixOutward(mesh);mesh.RecalculateBounds();return mesh;
        }
        static void FixOutward(Mesh mesh)
        {
            var verts=mesh.vertices;var norms=mesh.normals;var tris=mesh.triangles;
            // Use mesh volume/orientation check: ensure triangles agree with stored normals; flip all if needed.
            int agree=0,disagree=0;
            for(int i=0;i<tris.Length;i+=3)
            {
                Vector3 a=verts[tris[i]],b=verts[tris[i+1]],c=verts[tris[i+2]];
                Vector3 fn=Vector3.Cross(b-a,c-a);Vector3 vn=norms[tris[i]]+norms[tris[i+1]]+norms[tris[i+2]];
                if(Vector3.Dot(fn,vn)>=0)agree++;else disagree++;
            }
            if(disagree>agree)
            {
                for(int i=0;i<tris.Length;i+=3){int t=tris[i+1];tris[i+1]=tris[i+2];tris[i+2]=t;}
                mesh.triangles=tris;
            }
        }
        public static Mesh Ellipsoid(Vector3 radii,int lon=18,int lat=12)
        {
            string key=string.Format("el|{0:F3},{1:F3},{2:F3}|{3}|{4}",radii.x,radii.y,radii.z,lon,lat);
            return Cached(key,()=>BuildEllipsoid(radii,lon,lat));
        }
        static Mesh BuildEllipsoid(Vector3 r,int lon,int lat)
        {
            var verts=new List<Vector3>();var norms=new List<Vector3>();var uvs=new List<Vector2>();var tris=new List<int>();
            for(int y=0;y<=lat;y++)
            {
                float v=(float)y/lat;float phi=Mathf.PI*v;
                for(int x=0;x<=lon;x++)
                {
                    float u=(float)x/lon;float theta=Mathf.PI*2*u;
                    Vector3 dir=new Vector3(Mathf.Sin(phi)*Mathf.Cos(theta),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(theta));
                    verts.Add(new Vector3(dir.x*r.x,dir.y*r.y,dir.z*r.z));
                    Vector3 n=new Vector3(dir.x/r.x,dir.y/r.y,dir.z/r.z).normalized;norms.Add(n);uvs.Add(new Vector2(u,1-v));
                }
            }
            for(int y=0;y<lat;y++)for(int x=0;x<lon;x++)
            {
                int a=y*(lon+1)+x,b=a+lon+1,c=a+1,d=b+1;
                tris.Add(a);tris.Add(b);tris.Add(c);tris.Add(c);tris.Add(b);tris.Add(d);
            }
            var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetNormals(norms);mesh.SetUVs(0,uvs);mesh.SetTriangles(tris,0);FixOutward(mesh);mesh.RecalculateBounds();return mesh;
        }
        // Along Y, centered.
        public static Mesh Cylinder(float rTop,float rBottom,float height,int seg=16,bool caps=true)
        {
            string key=string.Format("cy|{0:F3},{1:F3},{2:F3}|{3}|{4}",rTop,rBottom,height,seg,caps);
            return Cached(key,()=>BuildCylinder(rTop,rBottom,height,seg,caps));
        }
        static Mesh BuildCylinder(float rTop,float rBottom,float height,int seg,bool caps)
        {
            var verts=new List<Vector3>();var norms=new List<Vector3>();var uvs=new List<Vector2>();var tris=new List<int>();
            float h=height*.5f;
            for(int y=0;y<=1;y++)
            {
                float r=y==0?rBottom:rTop;float py=y==0?-h:h;
                for(int i=0;i<=seg;i++)
                {
                    float t=(float)i/seg;float a=t*Mathf.PI*2;float cx=Mathf.Cos(a),cz=Mathf.Sin(a);
                    verts.Add(new Vector3(cx*r,py,cz*r));
                    float slope=(rBottom-rTop)/Mathf.Max(height,.001f);
                    norms.Add(new Vector3(cx,slope,cz).normalized);uvs.Add(new Vector2(t,y));
                }
            }
            for(int i=0;i<seg;i++){int a=i,b=i+1,c=i+seg+1,d=c+1;tris.Add(a);tris.Add(c);tris.Add(b);tris.Add(b);tris.Add(c);tris.Add(d);}
            if(caps)
            {
                if(rTop>1e-4f)AddCap(verts,norms,uvs,tris,new Vector3(0,h,0),rTop,seg,true);
                if(rBottom>1e-4f)AddCap(verts,norms,uvs,tris,new Vector3(0,-h,0),rBottom,seg,false);
            }
            var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetNormals(norms);mesh.SetUVs(0,uvs);mesh.SetTriangles(tris,0);FixOutward(mesh);mesh.RecalculateBounds();return mesh;
        }
        static void AddCap(List<Vector3> v,List<Vector3> n,List<Vector2> uv,List<int> t,Vector3 c,float r,int seg,bool up)
        {
            int center=v.Count;v.Add(c);n.Add(up?Vector3.up:Vector3.down);uv.Add(new Vector2(.5f,.5f));
            int start=v.Count;
            for(int i=0;i<=seg;i++)
            {
                float a=(float)i/seg*Mathf.PI*2;
                v.Add(new Vector3(c.x+Mathf.Cos(a)*r,c.y,c.z+Mathf.Sin(a)*r));n.Add(up?Vector3.up:Vector3.down);uv.Add(new Vector2(Mathf.Cos(a)*.5f+.5f,Mathf.Sin(a)*.5f+.5f));
            }
            for(int i=0;i<seg;i++)
            {
                if(up){t.Add(center);t.Add(start+i);t.Add(start+i+1);}else{t.Add(center);t.Add(start+i+1);t.Add(start+i);}
            }
        }
        public static Mesh Cone(float radius,float height,int seg=16)=>Cylinder(.001f,radius,height,seg,true);
        public static Mesh Torus(float ringRadius,float tubeRadius,int segR=36,int segr=10)
        {
            string key=string.Format("to|{0:F3},{1:F3}|{2}|{3}",ringRadius,tubeRadius,segR,segr);
            return Cached(key,()=>BuildTorus(ringRadius,tubeRadius,segR,segr));
        }
        static Mesh BuildTorus(float R,float r,int segR,int segr)
        {
            var verts=new List<Vector3>();var norms=new List<Vector3>();var uvs=new List<Vector2>();var tris=new List<int>();
            for(int i=0;i<=segR;i++)
            {
                float a=(float)i/segR*Mathf.PI*2;float ca=Mathf.Cos(a),sa=Mathf.Sin(a);
                for(int j=0;j<=segr;j++)
                {
                    float b=(float)j/segr*Mathf.PI*2;float cb=Mathf.Cos(b),sb=Mathf.Sin(b);
                    Vector3 n=new Vector3(ca*cb,sb,sa*cb);
                    verts.Add(new Vector3(ca*(R+r*cb),r*sb,sa*(R+r*cb)));norms.Add(n);uvs.Add(new Vector2((float)i/segR,(float)j/segr));
                }
            }
            for(int i=0;i<segR;i++)for(int j=0;j<segr;j++)
            {
                int a=i*(segr+1)+j,b=a+segr+1,c=a+1,d=b+1;
                tris.Add(a);tris.Add(c);tris.Add(b);tris.Add(c);tris.Add(d);tris.Add(b);
            }
            var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetNormals(norms);mesh.SetUVs(0,uvs);mesh.SetTriangles(tris,0);FixOutward(mesh);mesh.RecalculateBounds();return mesh;
        }
        // Horizontal plane (XZ) centered, uv 0..1.
        public static Mesh GroundQuad(float width,float depth)
        {
            string key=string.Format("gq|{0:F3},{1:F3}",width,depth);
            return Cached(key,()=>
            {
                float w=width*.5f,d=depth*.5f;
                var mesh=new Mesh();
                mesh.vertices=new[]{new Vector3(-w,0,-d),new Vector3(w,0,-d),new Vector3(-w,0,d),new Vector3(w,0,d)};
                mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)};
                mesh.normals=new[]{Vector3.up,Vector3.up,Vector3.up,Vector3.up};
                mesh.triangles=new[]{0,2,1,1,2,3};mesh.RecalculateBounds();return mesh;
            });
        }
        // Vertical XY quad facing local -Z/+Z (double-sided materials are used for FX), uv 0..1, optional curvature.
        public static Mesh Panel(float width,float height,float curve=0f,int segX=1,int segY=1)
        {
            string key=string.Format("pn|{0:F3},{1:F3},{2:F3}|{3}|{4}",width,height,curve,segX,segY);
            return Cached(key,()=>
            {
                var verts=new List<Vector3>();var uvs=new List<Vector2>();var norms=new List<Vector3>();var tris=new List<int>();
                for(int y=0;y<=segY;y++)for(int x=0;x<=segX;x++)
                {
                    float u=(float)x/segX,v=(float)y/segY;float px=(u-.5f)*width,py=(v-.5f)*height;
                    float z=curve*(1f-(u*2f-1f)*(u*2f-1f))*-1f; // bow toward -Z
                    verts.Add(new Vector3(px,py,z));uvs.Add(new Vector2(u,v));norms.Add(Vector3.back);
                }
                for(int y=0;y<segY;y++)for(int x=0;x<segX;x++)
                {
                    int a=y*(segX+1)+x,b=a+1,c=a+segX+1,d=c+1;
                    tris.Add(a);tris.Add(c);tris.Add(b);tris.Add(b);tris.Add(c);tris.Add(d);
                }
                var mesh=new Mesh();mesh.SetVertices(verts);mesh.SetUVs(0,uvs);mesh.SetNormals(norms);mesh.SetTriangles(tris,0);mesh.RecalculateBounds();return mesh;
            });
        }
        public static Mesh Quad(float w,float h)=>Panel(w,h,0,1,1);

        // ---- Environment reflection cubemap ----
        static int reflectionMode=-1;
        public static void ApplySkyReflection(float sunUp=.52f){ApplySkyReflection(sunUp,false);}
        public static void ApplySkyReflection(float sunUp,bool night)
        {
            int want=night?1:0;
            if(reflectionCube==null||reflectionMode!=want)
            {
                if(reflectionCube!=null){UnityEngine.Object.Destroy(reflectionCube);reflectionCube=null;}
                const int size=48;
                reflectionCube=new Cubemap(size,TextureFormat.RGBA32,true);
                Color zenith,mid,horizon,ground,glowCol;
                if(night){zenith=new Color(.012f,.020f,.060f);mid=new Color(.032f,.052f,.12f);horizon=new Color(.10f,.13f,.22f);ground=new Color(.035f,.038f,.05f);glowCol=new Color(.84f,.92f,1f);}
                else{zenith=new Color(.08f,.22f,.56f);mid=new Color(.26f,.46f,.82f);horizon=new Color(.64f,.78f,.94f);ground=new Color(.54f,.64f,.8f);glowCol=new Color(1f,.86f,.66f);}
                Vector3 sun=new Vector3(.45f,sunUp,.55f).normalized;
                for(int face=0;face<6;face++)
                {
                    var cols=new Color[size*size];
                    for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                    {
                        float u=(x+.5f)/size*2f-1f,v=(y+.5f)/size*2f-1f;Vector3 d;
                        switch((CubemapFace)face)
                        {
                            case CubemapFace.PositiveX:d=new Vector3(1,-v,-u);break;
                            case CubemapFace.NegativeX:d=new Vector3(-1,-v,u);break;
                            case CubemapFace.PositiveY:d=new Vector3(u,1,v);break;
                            case CubemapFace.NegativeY:d=new Vector3(u,-1,-v);break;
                            case CubemapFace.PositiveZ:d=new Vector3(u,-v,1);break;
                            default:d=new Vector3(-u,-v,-1);break;
                        }
                        d.Normalize();
                        Color c;
                        if(d.y>=0){c=Color.Lerp(horizon,mid,Mathf.SmoothStep(0,.4f,d.y));c=Color.Lerp(c,zenith,Mathf.SmoothStep(.25f,1f,d.y));}
                        else c=Color.Lerp(horizon,ground,Mathf.Clamp01(-d.y*3f));
                        float s=Mathf.Clamp01(Vector3.Dot(d,sun));
                        if(night)
                        {
                            c+=glowCol*(Mathf.Pow(s,10f)*.10f+Mathf.Pow(s,120f)*.42f);
                            // warm lantern glow near the horizon
                            c+=new Color(.30f,.17f,.06f)*Mathf.Pow(1f-Mathf.Abs(d.y),6f)*.35f;
                        }
                        else c+=glowCol*(Mathf.Pow(s,8f)*.22f+Mathf.Pow(s,120f)*.55f);
                        c.a=1f;cols[y*size+x]=c;
                    }
                    reflectionCube.SetPixels(cols,(CubemapFace)face);
                }
                reflectionCube.Apply(true);
                reflectionMode=want;
            }
            RenderSettings.defaultReflectionMode=DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture=reflectionCube;
            RenderSettings.reflectionIntensity=.85f;
        }
    }
}
