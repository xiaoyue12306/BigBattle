using UnityEngine;

namespace BigBattle
{
    // Bright, clean photographic post stack tuned for the realistic day-lit arctic arena.
    // Uses the retained BigBattle/CinematicPost shader (ACES tonemap, threshold bloom, tiny vignette/grain/CA).
    public sealed class CinematicPost : MonoBehaviour
    {
        public Shader shader;
        Material material;
        public float BloomThreshold=1.18f,BloomIntensity=.22f;
        public float DofStrength=.12f,DofFocus=.3f,DofRange=.22f;
        public float Vignette=.17f,Grain=.011f,Chroma=.0012f,Exposure=.96f,Contrast=1.04f,Saturation=1.08f;
        public Color ShadowTint=new Color(.97f,1f,1.04f,1f),HighlightTint=new Color(1.02f,1.01f,1f,1f),Lift=new Color(.003f,.008f,.016f,0f);

        void OnEnable(){Ensure();}
        void Ensure()
        {
            if(shader==null)shader=Shader.Find("Hidden/BigBattle/CinematicPost");
            if(shader!=null&&material==null){material=new Material(shader);material.hideFlags=HideFlags.HideAndDontSave;}
        }
        void OnDisable(){if(material!=null){DestroyImmediate(material);material=null;}}
        void OnRenderImage(RenderTexture src,RenderTexture dst)
        {
            Ensure();
            if(material==null){Graphics.Blit(src,dst);return;}
            int w=Mathf.Max(1,src.width/2),h=Mathf.Max(1,src.height/2);
            var bright=RenderTexture.GetTemporary(w,h,0,src.format);
            var temp=RenderTexture.GetTemporary(w,h,0,src.format);
            var bloomA=RenderTexture.GetTemporary(w,h,0,src.format);
            var bloomB=RenderTexture.GetTemporary(w,h,0,src.format);
            int dw=Mathf.Max(1,src.width/4),dh=Mathf.Max(1,src.height/4);
            var dofA=RenderTexture.GetTemporary(dw,dh,0,src.format);
            var dofB=RenderTexture.GetTemporary(dw,dh,0,src.format);
            material.SetFloat("_Threshold",BloomThreshold);
            Graphics.Blit(src,bright,material,0);
            // Separable blur into bloomA/B twice for a soft lens-like glow.
            material.SetVector("_Direction",new Vector4(1f,0,0,0));Graphics.Blit(bright,bloomA,material,1);
            material.SetVector("_Direction",new Vector4(0,1,0,0));Graphics.Blit(bloomA,bloomB,material,1);
            Graphics.Blit(bloomB,temp,material,2);
            material.SetVector("_Direction",new Vector4(1.6f,0,0,0));Graphics.Blit(temp,bloomA,material,1);
            material.SetVector("_Direction",new Vector4(0,1.6f,0,0));Graphics.Blit(bloomA,bloomB,material,1);
            // Slight depth-independent softening used at the far edges.
            Graphics.Blit(src,dofA,material,2);
            Graphics.Blit(dofA,dofB,material,2);
            Graphics.Blit(dofB,dofA,material,2);
            material.SetTexture("_BloomTex",bloomB);
            material.SetTexture("_DofTex",dofA);
            material.SetFloat("_BloomIntensity",BloomIntensity);
            material.SetFloat("_DofStrength",DofStrength);material.SetFloat("_DofFocus",DofFocus);material.SetFloat("_DofRange",DofRange);
            material.SetFloat("_Vignette",Vignette);material.SetFloat("_Grain",Grain);material.SetFloat("_Chroma",Chroma);
            material.SetFloat("_Exposure",Exposure);material.SetFloat("_Contrast",Contrast);material.SetFloat("_Saturation",Saturation);
            material.SetColor("_ShadowTint",ShadowTint);material.SetColor("_HighlightTint",HighlightTint);material.SetColor("_Lift",Lift);
            material.SetFloat("_Clock",Time.unscaledTime);
            Graphics.Blit(src,dst,material,3);
            RenderTexture.ReleaseTemporary(bright);RenderTexture.ReleaseTemporary(temp);
            RenderTexture.ReleaseTemporary(bloomA);RenderTexture.ReleaseTemporary(bloomB);
            RenderTexture.ReleaseTemporary(dofA);RenderTexture.ReleaseTemporary(dofB);
        }
    }
}
