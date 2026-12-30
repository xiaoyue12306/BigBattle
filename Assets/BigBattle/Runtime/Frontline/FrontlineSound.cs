using System;
using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // Procedural synthesized SFX bank (original, no external audio assets).
    public sealed class FrontlineSound
    {
        const int Rate=22050;
        Transform root;AudioSource[] pool;int next;readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        public bool Muted=false;public float Volume=1f;

        public void Init(Transform parent)
        {
            if(root!=null)Clear();
            root=new GameObject("FrontlineSound").transform;root.SetParent(parent,false);
            pool=new AudioSource[14];
            for(int i=0;i<pool.Length;i++)
            {
                var s=root.gameObject.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0f;s.volume=1f;s.priority=128;pool[i]=s;
            }
            BuildClips();
        }
        public void Clear()
        {
            if(root!=null){UnityEngine.Object.Destroy(root.gameObject);root=null;}
            clips.Clear();pool=null;
        }
        public AudioClip Get(string name){clips.TryGetValue(name,out var c);return c;}
        public void Play(string name,float volume=1f,float pitch=1f,float pan=0f)
        {
            if(Muted||pool==null)return;if(!clips.TryGetValue(name,out var clip)||clip==null)return;
            var s=pool[next];next=(next+1)%pool.Length;
            s.Stop();s.clip=clip;s.volume=Mathf.Clamp01(volume*Volume);s.pitch=pitch;s.panStereo=Mathf.Clamp(pan,-1f,1f);s.Play();
        }
        static float Noise(System.Random r)=>(float)(r.NextDouble()*2-1);
        static float Decay(float t,float tau)=>Mathf.Exp(-t/tau);
        static float Sine(float f,float t)=>Mathf.Sin(2f*Mathf.PI*f*t);
        static float Saw(float f,float t)=>2f*(f*t-Mathf.Floor(f*t+.5f));
        AudioClip Clip(string name,float seconds,Func<float,float,float> fn)
        {
            int n=Mathf.Max(8,(int)(seconds*Rate));var data=new float[n];float peak=.001f;
            for(int i=0;i<n;i++){float t=(float)i/Rate;data[i]=fn(t,t);if(Mathf.Abs(data[i])>peak)peak=Mathf.Abs(data[i]);}
            int fade=Mathf.Min(160,n);for(int i=0;i<fade;i++)data[n-1-i]*=(float)i/fade;
            float norm=Mathf.Min(1f,.86f/peak);for(int i=0;i<n;i++)data[i]*=norm;
            var clip=AudioClip.Create(name,n,1,Rate,false);clip.SetData(data,0);return clip;
        }
        void BuildClips()
        {
            var rng=new System.Random(1987);
            clips["rifle"]=Clip("rifle",.11f,(b,t)=>{
                float n=Noise(rng)*Decay(t,.028f);float tone=Sine(170f-400f*t,t)*Decay(t,.035f)+Sine(920f,t)*Decay(t,.012f)*.6f;
                float click=t<.004f?Noise(rng)*.7f:0f;return n*.9f+tone*.8f+click;});
            clips["cannon"]=Clip("cannon",.19f,(b,t)=>Noise(rng)*Decay(t,.055f)*.9f+Sine(92f-180f*t,t)*Decay(t,.08f)*1.1f+Sine(310f,t)*Decay(t,.03f)*.4f);
            clips["caster"]=Clip("caster",.09f,(b,t)=>Sine(1450f-4200f*t,t)*Decay(t,.03f)*.8f+Noise(rng)*Decay(t,.018f)*.45f+Sine(420f,t)*Decay(t,.04f)*.4f);
            clips["explosion"]=Clip("explosion",.6f,(b,t)=>{
                float sweep=Sine(64f-70f*t,t)*Decay(t,.16f)*1.2f;float n=Noise(rng)*Decay(t,.14f)*(.7f+.3f*Mathf.Sin(t*90f));
                return sweep+n*.9f;});
            clips["hit"]=Clip("hit",.045f,(b,t)=>Sine(1650f+300f*t,t)*Decay(t,.012f)*.7f+Noise(rng)*Decay(t,.006f)*.35f);
            clips["kill"]=Clip("kill",.22f,(b,t)=>{
                float f=t<.07f?880f:1320f;return Sine(f,t)*Decay(t<.07f?t:t-.07f,.05f)*.8f+Noise(rng)*Decay(t,.01f)*.2f;});
            clips["ability"]=Clip("ability",.26f,(b,t)=>Sine(220f+1800f*t*t,t)*Decay(t,.11f)*.55f+Noise(rng)*Decay(t,.06f)*.35f);
            clips["barrier"]=Clip("barrier",.55f,(b,t)=>{
                float rise=220f+700f*Mathf.Clamp01(t/.25f);return Sine(rise,t)*Decay(t,.22f)*.5f+Sine(rise*1.5f,t)*Decay(t,.18f)*.35f+Noise(rng)*Decay(t,.1f)*.25f;});
            clips["dash"]=Clip("dash",.28f,(b,t)=>Noise(rng)*(.55f+.45f*Mathf.Sin(t*120f))*Decay(t,.1f)*.7f+Sine(160f+900f*t,t)*Decay(t,.12f)*.4f);
            clips["ult"]=Clip("ult",.9f,(b,t)=>{
                float env=Mathf.Clamp01(t/.08f)*Decay(Mathf.Max(0,t-.15f),.35f);
                return (Saw(82f,t)*.35f+Saw(123f,t)*.28f+Sine(660f+1100f*t,t)*.4f+Noise(rng)*.2f*Decay(t,.5f))*env;});
            clips["pickup"]=Clip("pickup",.36f,(b,t)=>{
                float step=Mathf.Floor(t/.09f);float f=new[]{660f,880f,1100f,1320f}[Mathf.Clamp((int)step,0,3)];
                return Sine(f,t)*Decay(t-step*.09f,.06f)*.7f;});
            clips["ui_move"]=Clip("ui_move",.045f,(b,t)=>Sine(900f,t)*Decay(t,.012f)*.5f);
            clips["ui_confirm"]=Clip("ui_confirm",.2f,(b,t)=>Sine(760f+600f*t,t)*Decay(t,.07f)*.6f+Sine(1140f,t)*Decay(t,.05f)*.3f);
            clips["draft"]=Clip("draft",.45f,(b,t)=>(Sine(520f,t)+Sine(780f,t)*.6f+Sine(1040f,t)*.4f)*Decay(t,.16f)*.5f);
            clips["countdown"]=Clip("countdown",.12f,(b,t)=>Sine(660f,t)*Decay(t,.04f)*.65f);
            clips["go"]=Clip("go",.35f,(b,t)=>(Sine(990f,t)+Sine(1485f,t)*.5f)*Decay(t,.12f)*.6f);
            clips["win"]=Clip("win",.9f,(b,t)=>(Sine(523f,t)+Sine(659f,t)*.8f+Sine(784f,t)*.7f+Sine(1046f,t)*.4f)*Mathf.Clamp01(t/.02f)*Decay(t,.35f)*.35f);
            clips["lose"]=Clip("lose",.9f,(b,t)=>(Sine(330f-160f*t,t)+Sine(247f-100f*t,t)*.7f)*Decay(t,.3f)*.45f);
            clips["storm"]=Clip("storm",.6f,(b,t)=>(Noise(rng)*.35f+Sine(70f,t)*.4f)*(.5f+.5f*Mathf.Sin(t*20f))*Decay(t,.28f));
            clips["revive"]=Clip("revive",.65f,(b,t)=>(Sine(440f+1200f*t,t)+Sine(660f+1400f*t,t)*.5f)*Decay(t,.25f)*.45f);
            clips["melee"]=Clip("melee",.2f,(b,t)=>Noise(rng)*Decay(t,.04f)*.6f+Sine(520f+2400f*t,t)*Decay(t,.06f)*.6f);
        }
    }
}
