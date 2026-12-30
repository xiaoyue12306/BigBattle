using UnityEngine;

namespace BigBattle
{
    // Over-the-shoulder third-person hero camera with shift-split viewport support,
    // zoom, recoil kick, shake, aim ray (crosshair center) and gamepad/keyboard-2 aim assist.
    public sealed class HeroCamera : MonoBehaviour
    {
        public Camera Cam;
        public HeroActor Target;
        public ControlMatch Match;
        public int PlayerIndex;
        public bool SelectMode;
        public float Yaw,Pitch=4f;
        public float BaseFov=62f,ZoomFov=48f;
        public float RecoilPitch,RecoilYaw;
        public float Shake;
        public float AssistScale=1f;
        float currentFov=62f,time;
        public AudioListener Listener;
        float lastRespawnSerial=-1;
        Vector3 smoothPos;bool hasPos;
        public float EffectiveYaw=>Yaw+RecoilYaw;
        public float EffectivePitch=>Mathf.Clamp(Pitch-RecoilPitch,-58f,46f);
        public Vector3 Forward=>Quaternion.Euler(EffectivePitch,EffectiveYaw,0)*Vector3.forward;

        public void Init(Transform parent,string name,int playerIndex,bool listener)
        {
            PlayerIndex=playerIndex;
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.position=new Vector3(0,2,0);go.transform.rotation=Quaternion.identity;
            Cam=go.AddComponent<Camera>();Cam.clearFlags=CameraClearFlags.Skybox;Cam.backgroundColor=new Color(.62f,.75f,.9f);Cam.nearClipPlane=.07f;Cam.farClipPlane=650f;
            Cam.fieldOfView=BaseFov;Cam.allowHDR=true;Cam.allowMSAA=true;Cam.depth=playerIndex*2;Cam.renderingPath=RenderingPath.Forward;Cam.useOcclusionCulling=true;
            Listener=go.AddComponent<AudioListener>();Listener.enabled=listener;
            var post=go.AddComponent<CinematicPost>();post.BloomThreshold=1.18f;post.BloomIntensity=.22f;post.DofStrength=.12f;post.Vignette=.17f;post.Grain=.011f;post.Chroma=.0012f;post.Exposure=.96f;post.Contrast=1.04f;post.Saturation=1.08f;
        }
        public void SetViewport(Rect vp)
        {
            if(Cam!=null)Cam.rect=vp;
        }
        public void SetActive(bool active){if(gameObject.activeSelf!=active)gameObject.SetActive(active);}
        public void SetSelectMode(bool select)
        {
            SelectMode=select;Target=null;hasPos=false;RecoilPitch=0;RecoilYaw=0;Shake=0;
            if(select){BaseFov=35f;currentFov=35f;if(Cam!=null)Cam.fieldOfView=35f;}
            else{BaseFov=62f;currentFov=62f;if(Cam!=null)Cam.fieldOfView=62f;}
        }
        public void Attach(HeroActor target,ControlMatch match,int playerIndex)
        {
            Target=target;Match=match;PlayerIndex=playerIndex;SelectMode=false;BaseFov=62f;currentFov=62f;
            Yaw=target!=null?target.AimYaw:0f;Pitch=6f;RecoilPitch=0;RecoilYaw=0;Shake=0;hasPos=false;lastRespawnSerial=target!=null?target.RespawnSerial:-1;
        }
        public void AddShake(float amount){Shake=Mathf.Min(1.8f,Shake+Mathf.Max(0,amount));}
        public void Kick(float pitchUp,float yawKick=0f)
        {
            RecoilPitch=Mathf.Clamp(RecoilPitch+pitchUp,-2f,6f);RecoilYaw=Mathf.Clamp(RecoilYaw+yawKick,-3f,3f);
        }
        public void UpdateLook(CombatInput input,float dt)
        {
            if(SelectMode)return;
            Yaw+=input.AimDelta.x;Pitch-=input.AimDelta.y;
            // Stick / keyboard-2 aim assist: gently magnetises toward enemies near the reticle.
            if(Match!=null&&Target!=null&&Target.Alive&&Match.FindAimAssistTarget(Target,Cam.transform.position,Cam.transform.forward,out Vector3 point))
            {
                Vector3 to=point-Cam.transform.position;float dist=to.magnitude;
                if(dist>.5f)
                {
                    Vector3 dir=to/dist;
                    float wantYaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
                    float wantPitch=-Mathf.Asin(Mathf.Clamp(dir.y,-.99f,.99f))*Mathf.Rad2Deg;
                    float angle=Vector3.Angle(Cam.transform.forward,dir);
                    float cone=9f;float strength=Mathf.Clamp01(1f-angle/cone);
                    float speed=(input.Fire?3.4f:1.3f)*AssistScale*strength*dt;
                    float dY=Mathf.Repeat(wantYaw-Yaw+180f,360f)-180f;
                    float dP=wantPitch-Pitch;
                    Yaw+=dY*Mathf.Min(.6f,speed*3.4f);Pitch+=dP*Mathf.Min(.6f,speed*3.4f);
                }
            }
            Pitch=Mathf.Clamp(Pitch,-52f,40f);
            RecoilPitch=Mathf.Lerp(RecoilPitch,0f,1f-Mathf.Exp(-dt*11f));
            RecoilYaw=Mathf.Lerp(RecoilYaw,0f,1f-Mathf.Exp(-dt*11f));
            Shake=Mathf.Max(0f,Shake-dt*(1.5f+Shake*2.4f));
        }
        public void Place(float dt)
        {
            if(Cam==null)return;
            time+=dt;RecoilPitch=Mathf.Lerp(RecoilPitch,0f,1f-Mathf.Exp(-dt*11f));RecoilYaw=Mathf.Lerp(RecoilYaw,0f,1f-Mathf.Exp(-dt*11f));Shake=Mathf.Max(0f,Shake-dt*(1.5f+Shake*2.4f));
            if(SelectMode)
            {
                // Hero-select showcase framing: selected hero stands at the arena centre, framed to the right.
                float sway=Mathf.Sin(time*.35f);
                Vector3 camPos=new Vector3(.55f+sway*.1f,1.52f+Mathf.Sin(time*.5f)*.025f,4.35f);
                Vector3 lookAt=new Vector3(.02f,1.04f,0f);
                Cam.transform.position=camPos;Cam.transform.rotation=Quaternion.LookRotation((lookAt-camPos).normalized,Vector3.up);
                Cam.fieldOfView=35f;currentFov=35f;Cam.rect=new Rect(0,0,1,1);
                return;
            }
            if(Target==null)return;
            if(Target.RespawnSerial!=lastRespawnSerial){lastRespawnSerial=Target.RespawnSerial;hasPos=false;}
            var cmd=Match!=null?Match.GetHumanCommand(PlayerIndex):default(HeroCommand);
            bool zoom=cmd.AltFire&&!Target.Def.Beam;
            float boom=Target.IsBoss?5.2f:Target.HeroId==HeroId.Bulwark?4.25f:3.95f;
            float shoulder=Target.IsBoss?1.0f:Target.HeroId==HeroId.Bulwark?.86f:.62f;
            if(zoom){boom=Target.HeroId==HeroId.Bulwark?3.4f:2.75f;shoulder*=.8f;}
            Vector3 focus=Target.Position+Vector3.up*(Target.Def.Height*.74f);
            Quaternion rot=Quaternion.Euler(EffectivePitch,EffectiveYaw,0);
            Vector3 fwd=rot*Vector3.forward,right=rot*Vector3.right,up=rot*Vector3.up;
            Vector3 desired=focus-fwd*boom+right*shoulder+up*.06f;
            // Camera collision against map geometry.
            Vector3 delta=desired-focus;float len=delta.magnitude;Vector3 dir=delta/Mathf.Max(.001f,len);
            float usable=len;
            if(Match!=null&&Match.Map!=null&&Match.Map.RaycastWorld(focus,dir,len,out float hit,out _))
            {
                if(hit<len+.15f)usable=Mathf.Clamp(hit-.22f,1.65f,len);
            }
            Vector3 pos=focus+dir*usable;
            if(Match!=null&&Match.Map!=null)
            {
                pos.x=Mathf.Clamp(pos.x,-22.6f,22.6f);pos.z=Mathf.Clamp(pos.z,-35.2f,35.2f);
            }
            pos.y=Mathf.Max(.42f,pos.y);
            if(!hasPos){smoothPos=pos;hasPos=true;}
            else
            {
                float follow=Target.Alive?24f:9f;
                Vector3 targetPos=pos;
                // Keep the camera responsive when the actor moves quickly (dash / respawn).
                if(Vector3.Distance(targetPos,smoothPos)>4.5f)smoothPos=targetPos;
                else smoothPos=Vector3.Lerp(smoothPos,targetPos,1f-Mathf.Exp(-dt*follow));
            }
            Cam.transform.position=smoothPos;
            Quaternion lookRot=Quaternion.Euler(EffectivePitch,EffectiveYaw,0);
            if(Shake>.001f)
            {
                float sx=(Mathf.PerlinNoise(time*34f,PlayerIndex*7.1f)-.5f)*Shake*4.2f;
                float sy=(Mathf.PerlinNoise(PlayerIndex*3.7f+1.3f,time*31f)-.5f)*Shake*4.2f;
                float sz=(Mathf.PerlinNoise(time*27f+4.2f,PlayerIndex*9.1f)-.5f)*Shake*3f;
                lookRot*=Quaternion.Euler(sx,sy,sz);
            }
            Cam.transform.rotation=lookRot;
            float targetFov=zoom?ZoomFov:BaseFov;
            if(Target.IsBoss)targetFov=BaseFov+4f;
            currentFov=Mathf.Lerp(currentFov,targetFov,1f-Mathf.Exp(-dt*14f));
            Cam.fieldOfView=currentFov;
        }
        public void SnapToTarget()
        {
            hasPos=false;
            if(Target!=null){lastRespawnSerial=Target.RespawnSerial;Yaw=Target.AimYaw;Pitch=6f;}
        }
    }
}
