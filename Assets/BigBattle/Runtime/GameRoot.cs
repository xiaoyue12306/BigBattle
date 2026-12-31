using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    public enum GamePhase { HeroSelect, Draft, Countdown, Playing, RoundOver, Results }

    // BIGBATTLE: ZERO FRONTLINE — entry point and party-run orchestrator.
    // Realistic PBR hero shooter + local 1-2 player split screen + roguelike 3-round run:
    // random modifiers, 36 draftable augments, supply drops, soulbloom revives, storm & final boss.
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance;
        public GamePhase Phase=GamePhase.HeroSelect;
        public FrontlineRun Run;
        public ArcticStationMap Map;
        public FrontlineSound Sound;
        public ControlMatch Match;
        public LocalInput P1Input,P2Input;
        public HeroCamera Cam1,Cam2;
        public bool Paused;public int PauseIndex;
        // Hero select / party state.
        public int P1HeroIndex=0,P2HeroIndex=2;
        public bool P2Joined,P1Ready,P2Ready;
        public float HeroSelectTime;
        public string NoticeText="";public float NoticeUntil;
        // Draft state.
        public int DraftPlayerIndex;public List<AugmentDef> DraftOffer;public int DraftChoice;public float DraftOpenedAt;public string LastDraftPickText="";
        // Flow timers.
        public float CountdownRemaining,RoundOverRemaining;int countdownLastTick=4;
        public bool ResultsWin;public float ResultsAt;
        // Testing / preview helpers.
        public bool AutoPlayHumans=false;public bool AutoDraft=false;public int ForceSeed=-1;public bool ManualSim=false;
        // Stage.
        Transform stageRoot;public HeroRig StageRig;public HeroId StageHero;
        // Controller join edge tracking.
        readonly ushort[] lastXboxButtons=new ushort[4];
        float p2JoinLockUntil;

        void Awake()
        {
            Instance=this;
            Application.targetFrameRate=120;QualitySettings.vSyncCount=0;
            PbrArt.EnsureShaders();
            Map=new ArcticStationMap();Map.Build();
            Sound=new FrontlineSound();Sound.Init(transform);
            FrontlineVfx.Init(transform);
            P1Input=new LocalInput(InputKind.KeyboardMouse,0);
            P2Input=new LocalInput(InputKind.Keyboard2,0);
            Cam1=CreateCamera("HeroCamera_P1",0,true);
            Cam2=CreateCamera("HeroCamera_P2",1,false);
            Cam2.gameObject.SetActive(false);
            gameObject.AddComponent<FrontlineHud>().Bind(this);
            Run=new FrontlineRun();
            EnterHeroSelect(false);
            var args=System.Environment.GetCommandLineArgs();
            for(int i=0;i<args.Length;i++)
            {
                if(args[i]=="--smoke-test")gameObject.AddComponent<FrontlineChecks>();
                else if(args[i]=="--frontline-preview")gameObject.AddComponent<FrontlinePreview>();
            }
        }
        // ---------- Debug / automated test entry points ----------
        public void DebugJoinP2(InputKind kind,int slot){JoinP2(kind,slot);}
        public void DebugStartCustomRun(int seed,HeroId p1,HeroId p2,bool p2Joined,System.Action<FrontlineRun> setup=null,bool autoPlay=false)
        {
            ManualSim=false;Paused=false;Time.timeScale=1f;
            P2Joined=p2Joined;P1HeroIndex=(int)p1;P2HeroIndex=(int)p2;AutoPlayHumans=autoPlay;
            P1Input.SetDevice(InputKind.KeyboardMouse,0);P2Input.SetDevice(InputKind.Keyboard2,0);
            Run.NewRun(seed,p1,p2,p2Joined,InputKind.KeyboardMouse,p2Joined?InputKind.Keyboard2:InputKind.Xbox,0);
            if(setup!=null)setup(Run);
            StartRound();
        }
        public void DebugBeginPlaying(){if(Phase==GamePhase.Countdown){Phase=GamePhase.Playing;if(Match!=null)Match.BeginRound();}}
        public void DebugOpenPause(){if(Phase==GamePhase.Playing&&!Paused)OpenPause();}
        public void DebugForceDraft(){EnterDraft();}
        public void DebugForceResults(bool win){EnterResults(win);}
        public void DebugEnterRoundOver(){if(Phase==GamePhase.Playing)EnterRoundOver();}
        public void DebugEnterDraft(){EnterDraft();}
        public void DebugSetCountdown(float t){CountdownRemaining=t;}
        HeroCamera CreateCamera(string name,int index,bool listener)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);
            var c=go.AddComponent<HeroCamera>();c.Init(go.transform,name,index,listener);return c;
        }
        void OnDestroy()
        {
            if(Match!=null){Match.Dispose();Match=null;}
            FrontlineVfx.Clear();PbrArt.Reset();GardenArt.Reset();
            if(Instance==this)Instance=null;
        }
        void EnsureCam2()
        {
            if(Cam2==null){Cam2=CreateCamera("HeroCamera_P2",1,false);}
        }
        public void Notice(string text,float seconds=2.2f){NoticeText=text;NoticeUntil=Time.unscaledTime+seconds;}
        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!locked;
        }

        // ---------- Hero select ----------
        public void EnterHeroSelect(bool keepParty)
        {
            if(Match!=null){Match.Dispose();Match=null;}
            DestroyStage();
            Paused=false;Time.timeScale=1f;
            Phase=GamePhase.HeroSelect;HeroSelectTime=0f;P1Ready=false;P2Ready=false;
            NoticeText="";DraftOffer=null;
            if(keepParty&&Run!=null){P2Joined=Run.P2Joined;P1HeroIndex=Mathf.Clamp((int)Run.P1Hero,0,3);P2HeroIndex=Mathf.Clamp((int)Run.P2Hero,0,3);P1Input.SetDevice(Run.P1Kind,0);if(P2Joined)P2Input.SetDevice(Run.P2Kind,Run.P2XboxSlot);}
            else {P2Joined=false;P2Ready=false;}
            for(int i=0;i<4;i++)lastXboxButtons[i]=0;
            Map.ApplyModifier(Roguelike.Modifier(RoundModifier.Standard));
            Map.SetPointState(-1,-1,0);
            BuildStage(HeroIdOf(P1HeroIndex));
            Cam1.gameObject.SetActive(true);Cam1.SelectMode=true;Cam1.SetSelectMode(true);Cam1.SetViewport(new Rect(0,0,1,1));Cam1.Listener.enabled=true;
            if(Cam2!=null)Cam2.gameObject.SetActive(false);
            SetCursorLocked(false);
        }
        HeroId HeroIdOf(int idx)=>FrontlineDefs.Heroes[Mathf.Clamp(idx,0,3)].Id;
        void DestroyStage()
        {
            if(stageRoot!=null){Destroy(stageRoot.gameObject);stageRoot=null;StageRig=null;}
        }
        void BuildStage(HeroId hero)
        {
            DestroyStage();
            StageHero=hero;
            stageRoot=new GameObject("HeroSelectStage").transform;stageRoot.SetParent(transform,false);
            StageRig=HeroRig.Build(stageRoot,hero);
            StageRig.Root.position=Vector3.zero;
            StageRig.Root.rotation=Quaternion.identity;
            // Small studio-style accent lights separate the selected hero from the bright arena backdrop.
            AddStageLight("Key",new Vector3(2.7f,3.3f,3.4f),new Vector3(-.15f,1.1f,0),new Color(1f,.955f,.88f),2.6f,11f,50f,LightType.Spot);
            AddStageLight("Rim",new Vector3(-2.3f,2.5f,-2.1f),Vector3.zero,new Color(.5f,.78f,1f),1.5f,9f,0f,LightType.Point);
            AddStageLight("Fill",new Vector3(-.4f,1.2f,3.8f),Vector3.zero,new Color(.82f,.9f,1f),.5f,7f,0f,LightType.Point);
        }
        void AddStageLight(string n,Vector3 pos,Vector3 lookAt,Color c,float intensity,float range,float spotAngle,LightType type)
        {
            var go=new GameObject("StageLight_"+n);go.transform.SetParent(stageRoot,false);go.transform.position=pos;
            if(lookAt!=Vector3.zero||type==LightType.Spot)go.transform.rotation=Quaternion.LookRotation((lookAt-pos).normalized);
            var l=go.AddComponent<Light>();l.type=type;l.color=c;l.intensity=intensity;l.range=range;
            if(type==LightType.Spot){l.spotAngle=spotAngle;l.innerSpotAngle=spotAngle*.55f;l.shadows=LightShadows.Soft;l.shadowStrength=.5f;}else l.shadows=LightShadows.None;
        }
        public void CycleP1(int dir)
        {
            P1HeroIndex=(P1HeroIndex+dir+4)%4;P1Ready=false;BuildStage(HeroIdOf(P1HeroIndex));Sound.Play("ui_move",.6f);
        }
        public void CycleP2(int dir)
        {
            P2HeroIndex=(P2HeroIndex+dir+4)%4;P2Ready=false;Sound.Play("ui_move",.6f);
        }
        void ToggleP1Device()
        {
            if(P1Input.Kind==InputKind.Xbox){P1Input.SetDevice(InputKind.KeyboardMouse,0);P1Ready=false;Notice("P1 切换为 键盘 + 鼠标",1.6f);return;}
            int slot=FindFreeXboxSlot(-1);
            if(slot>=0){P1Input.SetDevice(InputKind.Xbox,slot);P1Ready=false;Notice("P1 切换为 Xbox #"+(slot+1)+"（右摇杆瞄准带辅助）",2f);}
            else Notice("未检测到 Xbox 手柄：请连接后重试",2f);
        }
        int FindFreeXboxSlot(int exclude)
        {
            for(int s=0;s<4;s++)
            {
                if(s==exclude)continue;
                if(P1Input!=null&&P1Input.Kind==InputKind.Xbox&&P1Input.XboxSlot==s)continue;
                if(P2Joined&&P2Input.Kind==InputKind.Xbox&&P2Input.XboxSlot==s)continue;
                XInput.State st;if(XInput.TryRead(s,out st))return s;
            }
            return -1;
        }
        int ScanXboxJoinEdges()
        {
            int joinSlot=-1;
            for(int s=0;s<4;s++)
            {
                ushort bits=0;if(XInput.TryRead(s,out XInput.State st))bits=st.Gamepad.Buttons;
                bool aNow=(bits&XInput.A)!=0;bool aPrev=(lastXboxButtons[s]&XInput.A)!=0;
                lastXboxButtons[s]=bits;
                if(s==(P1Input.Kind==InputKind.Xbox?P1Input.XboxSlot:-1))continue;
                if(P2Joined)continue;
                if(aNow&&!aPrev&&joinSlot<0)joinSlot=s;
            }
            return joinSlot;
        }
        void JoinP2(InputKind kind,int slot)
        {
            P2Joined=true;P2Ready=false;P2Input.SetDevice(kind,slot);p2JoinLockUntil=Time.unscaledTime+.22f;
            Notice("P2 加入：" + P2Input.DeviceLabel,2.2f);Sound.Play("ui_confirm",.7f);
        }
        void UpdateHeroSelect(float udt)
        {
            HeroSelectTime+=udt;
            if(StageRig!=null)
            {
                StageRig.Root.position=Vector3.zero;
                StageRig.Root.rotation=Quaternion.Euler(0,Mathf.Sin(HeroSelectTime*.55f)*26f,0);
                StageRig.Animate(udt,0f,true,0f,0f,0f,0f,0,false,0,false,0f,false);
            }
            Map.Tick(udt,HeroSelectTime);
            int joinSlot=ScanXboxJoinEdges();
            if(Input.GetKeyDown(KeyCode.Tab))ToggleP1Device();
            CombatInput f1=P1Input.Read();
            if(f1.MenuLeft)CycleP1(-1);
            if(f1.MenuRight)CycleP1(1);
            if(f1.Confirm){P1Ready=!P1Ready;Sound.Play("ui_confirm",.75f,P1Ready?1.05f:.9f);}
            if(!P2Joined)
            {
                bool kbJoin=P1Input.Kind!=InputKind.Keyboard2&&Input.GetKeyDown(KeyCode.Keypad0);
                if(joinSlot>=0)JoinP2(InputKind.Xbox,joinSlot);
                else if(kbJoin)JoinP2(InputKind.Keyboard2,0);
            }
            else
            {
                CombatInput f2=P2Input.Read();
                if(P2Input.Kind==InputKind.Keyboard2)
                {
                    if(Input.GetKeyDown(KeyCode.KeypadDivide)){int free=FindFreeXboxSlot(-1);if(free>=0){P2Input.SetDevice(InputKind.Xbox,free);P2Ready=false;p2JoinLockUntil=Time.unscaledTime+.2f;Notice("P2 切换为 "+P2Input.DeviceLabel,1.8f);}}
                }
                else if(f2.Back&&Time.unscaledTime>=p2JoinLockUntil)
                {
                    P2Input.SetDevice(InputKind.Keyboard2,0);P2Ready=false;Notice("P2 切换为 键盘 2",1.8f);
                }
                if(f2.MenuLeft)CycleP2(-1);
                if(f2.MenuRight)CycleP2(1);
                if(f2.Confirm&&Time.unscaledTime>=p2JoinLockUntil){P2Ready=!P2Ready;Sound.Play("ui_confirm",.7f,P2Ready?1.05f:.9f);}
                if(P2Input.Kind==InputKind.Xbox&&!P2Input.PollConnected())Notice("P2 手柄已断开，请重新连接或在英雄选择按 Back 切换键盘 2",.6f);
            }
            Cam1.Place(udt);
            if(P1Ready&&(!P2Joined||P2Ready))StartRunFromSelect();
        }
        public void StartRunFromSelect()
        {
            int seed=ForceSeed>=0?ForceSeed+new System.Random().Next(1000):(System.Environment.TickCount^(int)(Time.realtimeSinceStartup*977f))&0x7fffffff;
            Run.NewRun(seed,HeroIdOf(P1HeroIndex),HeroIdOf(P2HeroIndex),P2Joined,P1Input.Kind,P2Kind(),P2Slot());
            StartRound();
        }
        InputKind P2Kind()=>P2Input.Kind;
        int P2Slot()=>P2Input.Kind==InputKind.Xbox?P2Input.XboxSlot:0;

        // ---------- Round flow ----------
        public void StartRound()
        {
            if(Match!=null){Match.Dispose();Match=null;}
            DestroyStage();
            Run.RoundIndex=Mathf.Clamp(Run.RoundIndex,0,FrontlineRun.Rounds-1);
            int humans=Run.LocalHumanCount();
            Match=new ControlMatch{AutoPlayHumans=AutoPlayHumans};
            Match.Init(Map,Sound,Run,transform);
            Match.ShakeHandler=HandleShake;Match.RecoilHandler=HandleRecoil;
            var layout=SplitScreenLayout.ForPlayers(humans);
            EnsureCam2();
            Cam1.gameObject.SetActive(true);Cam1.SelectMode=false;Cam1.SetViewport(layout[0]);Cam1.Listener.enabled=true;Cam1.Attach(Match.Humans[0],Match,0);Cam1.Pitch=6f;Cam1.Place(0.001f);
            if(humans==2&&Match.Humans[1]!=null)
            {
                Cam2.gameObject.SetActive(true);Cam2.Listener.enabled=false;Cam2.SetViewport(layout[1]);Cam2.Attach(Match.Humans[1],Match,1);Cam2.Pitch=6f;Cam2.Place(0.001f);
            }
            else {Cam2.gameObject.SetActive(false);Cam1.SetViewport(new Rect(0,0,1,1));}
            Phase=GamePhase.Countdown;CountdownRemaining=FrontlineDefs.RoundReadyTime;countdownLastTick=4;Paused=false;Time.timeScale=1f;SetCursorLocked(true);
        }
        void EnterDraft()
        {
            Phase=GamePhase.Draft;Time.timeScale=0f;SetCursorLocked(false);
            DraftPlayerIndex=0;DraftChoice=0;DraftOpenedAt=Time.unscaledTime;LastDraftPickText="";
            DraftOffer=Run.RollDraftForPlayer(0);
            Sound.Play("draft",.85f);
        }
        void UpdateDraft(float udt)
        {
            if(Time.unscaledTime<DraftOpenedAt+.38f)return;
            CombatInput f=DraftPlayerIndex==0?P1Input.Read():P2Input.Read();
            if(f.MenuLeft){DraftChoice=(DraftChoice+2)%3;Sound.Play("ui_move",.6f);}
            if(f.MenuRight){DraftChoice=(DraftChoice+1)%3;Sound.Play("ui_move",.6f);}
            bool confirm=f.Confirm;
            if(AutoDraft&&Time.unscaledTime>=DraftOpenedAt+.9f)confirm=true;
            if(confirm&&DraftOffer!=null&&DraftOffer.Count>0)
            {
                int idx=Mathf.Clamp(DraftChoice,0,DraftOffer.Count-1);var a=DraftOffer[idx];
                Run.PickForPlayer(DraftPlayerIndex,a.Id);Sound.Play("draft",.9f,1.12f);
                LastDraftPickText=(DraftPlayerIndex==0?"P1":"P2")+" 选择「"+a.Name+"」";
                if(DraftPlayerIndex==0&&Run.P2Joined)
                {
                    DraftPlayerIndex=1;DraftChoice=0;DraftOffer=Run.RollDraftForPlayer(1);DraftOpenedAt=Time.unscaledTime;Sound.Play("draft",.8f);
                    p2JoinLockUntil=Time.unscaledTime+.35f;
                }
                else
                {
                    Run.RollBotAugments();Time.timeScale=1f;StartRound();
                }
            }
        }
        void EnterRoundOver()
        {
            Phase=GamePhase.RoundOver;RoundOverRemaining=FrontlineDefs.RoundOverTime;
        }
        void UpdateRoundOver(float udt)
        {
            RoundOverRemaining-=udt;Map.Tick(udt,Time.unscaledTime);
            if(Cam1!=null&&Cam1.gameObject.activeSelf)Cam1.Place(udt);
            if(Cam2!=null&&Cam2.gameObject.activeSelf)Cam2.Place(udt);
            if(RoundOverRemaining<=0f)
            {
                bool win=Match!=null&&Match.BlueWonRound;
                if(win)
                {
                    if(Run.RoundIndex>=FrontlineRun.Rounds){Run.RunWon=true;EnterResults(true);}
                    else EnterDraft();
                }
                else EnterResults(false);
            }
        }
        void EnterResults(bool win)
        {
            Phase=GamePhase.Results;ResultsWin=win;ResultsAt=Time.unscaledTime;Time.timeScale=0f;SetCursorLocked(false);
            Sound.Play(win?"win":"lose",.95f);
        }
        void UpdateResults(float udt)
        {
            if(Time.unscaledTime<ResultsAt+.45f)return;
            CombatInput f=P1Input.Read();
            if(f.Confirm){EnterHeroSelect(true);return;}
            if(f.Reload)RetrySameHeroes();
        }
        public void RetrySameHeroes()
        {
            if(Run==null)return;
            HeroId p1=Run.P1Hero,p2=Run.P2Hero;bool j=Run.P2Joined;InputKind k1=Run.P1Kind,k2=Run.P2Kind;int slot=Run.P2XboxSlot;
            int seed=ForceSeed>=0?ForceSeed+137:((System.Environment.TickCount+137)^(int)(Time.realtimeSinceStartup*733f))&0x7fffffff;
            Run.NewRun(seed,p1,p2,j,k1,k2,slot);
            StartRound();
        }
        // ---------- Pause ----------
        public void TogglePause(){if(Phase==GamePhase.Playing){if(Paused)ClosePause();else OpenPause();}}
        void OpenPause()
        {
            Paused=true;PauseIndex=0;Time.timeScale=0f;SetCursorLocked(false);Sound.Play("ui_move",.6f);
            P1Input.StopRumble();if(P2Input!=null)P2Input.StopRumble();
        }
        void ClosePause(){Paused=false;Time.timeScale=1f;SetCursorLocked(true);}
        void UpdatePause(float udt)
        {
            CombatInput f=P1Input.Read();
            if(f.Pause){ClosePause();return;}
            if(f.MenuUp){PauseIndex=(PauseIndex+4)%5;Sound.Play("ui_move",.55f);}
            if(f.MenuDown){PauseIndex=(PauseIndex+1)%5;Sound.Play("ui_move",.55f);}
            if(f.Confirm)
            {
                Sound.Play("ui_confirm",.7f);
                switch(PauseIndex)
                {
                    case 0:ClosePause();break;
                    case 1:Paused=false;Time.timeScale=1f;if(Match!=null){Match.Dispose();Match=null;}StartRound();break;
                    case 2:EnterHeroSelect(true);break;
                    case 3:Sound.Muted=!Sound.Muted;Notice(Sound.Muted?"音效已关闭":"音效已开启",1.4f);break;
                    case 4:Application.Quit();break;
                }
            }
        }
        // ---------- Playing ----------
        void UpdatePlaying(float dt)
        {
            if(ManualSim)return;
            int humans=Run.LocalHumanCount();
            CombatInput p1=default,p2=default;bool hasP1=false,hasP2=false;
            if(!AutoPlayHumans)
            {
                p1=P1Input.Read();hasP1=true;
                if(p1.Pause){OpenPause();return;}
                if(humans==2&&Run.P2Joined){p2=P2Input.Read();hasP2=true;if(p2.Pause){OpenPause();return;}}
            }
            for(int i=0;i<humans&&i<2;i++)
            {
                var actor=Match.Humans[i];var cam=i==0?Cam1:Cam2;var inp=i==0?p1:p2;bool has=i==0?hasP1:hasP2;
                if(actor==null||cam==null)continue;
                if(AutoPlayHumans)
                {
                    cam.AssistScale=0f;float k=1f-Mathf.Exp(-dt*9f);
                    cam.Yaw=Mathf.LerpAngle(cam.Yaw,actor.AimYaw,k);cam.Pitch=Mathf.Lerp(cam.Pitch,actor.AimPitch,k);
                    Match.SetHumanCommand(i,default(HeroCommand));
                    continue;
                }
                if(!has)continue;
                cam.AssistScale=P1Input.AimAssistActive||(i==1&&P2Input.AimAssistActive)?1f:0f;
                cam.UpdateLook(inp,dt);
                var cmd=new HeroCommand{Move=actor.Alive?inp.Move:Vector2.zero,HasAim=true,AimYaw=cam.EffectiveYaw,AimPitch=cam.EffectivePitch,HasRay=true,AimOrigin=cam.Cam.transform.position,AimDir=cam.Cam.transform.forward};
                if(actor.Alive){cmd.Fire=inp.Fire;cmd.AltFire=inp.AltFire;cmd.AltHeld=inp.AltFire;cmd.Jump=inp.Jump;cmd.Ability1=inp.Ability1;cmd.Ability2=inp.Ability2;cmd.Ultimate=inp.Ultimate;cmd.Reload=inp.Reload;}
                Match.SetHumanCommand(i,cmd);
            }
            Match.Tick(dt);
            if(Cam1!=null&&Cam1.gameObject.activeSelf)Cam1.Place(dt);
            if(Cam2!=null&&Cam2.gameObject.activeSelf)Cam2.Place(dt);
            Map.Tick(dt,Time.time);
            if(Match.RoundFinished){EnterRoundOver();}
        }
        void HandleShake(Vector3 pos,float amount,float radius)
        {
            AddShakeTo(Cam1,pos,amount,radius);if(Cam2!=null&&Cam2.gameObject.activeSelf)AddShakeTo(Cam2,pos,amount,radius);
        }
        void AddShakeTo(HeroCamera cam,Vector3 pos,float amount,float radius)
        {
            if(cam==null||cam.Target==null)return;
            float d=Vector3.Distance(cam.Target.Position,pos);
            if(d>radius)return;float f=1f-Mathf.Clamp01(d/Mathf.Max(.1f,radius));
            cam.AddShake(amount*(.35f+f*.65f));
        }
        void HandleRecoil(HeroActor actor,float pitch,float yaw)
        {
            if(actor==null||!actor.IsHuman)return;
            var cam=actor.PlayerIndex==0?Cam1:Cam2;if(cam!=null)cam.Kick(pitch,yaw);
        }
        void Update()
        {
            float udt=Time.unscaledDeltaTime;float dt=Time.deltaTime;
            switch(Phase)
            {
                case GamePhase.HeroSelect:UpdateHeroSelect(udt);break;
                case GamePhase.Countdown:
                    CountdownRemaining-=udt;
                    int sec=Mathf.CeilToInt(CountdownRemaining);
                    if(sec!=countdownLastTick&&sec>0&&sec<=3){countdownLastTick=sec;Sound.Play("countdown",.7f);}
                    if(Cam1!=null&&Cam1.gameObject.activeSelf)Cam1.Place(udt);
                    if(Cam2!=null&&Cam2.gameObject.activeSelf)Cam2.Place(udt);
                    Map.Tick(udt,Time.unscaledTime);
                    if(CountdownRemaining<=0f){Phase=GamePhase.Playing;if(Match!=null)Match.BeginRound();Sound.Play("go",.8f);}
                    break;
                case GamePhase.Playing:
                    if(Paused)UpdatePause(udt);else UpdatePlaying(dt);
                    break;
                case GamePhase.RoundOver:UpdateRoundOver(udt);break;
                case GamePhase.Draft:UpdateDraft(udt);break;
                case GamePhase.Results:UpdateResults(udt);break;
            }
        }
        void OnApplicationFocus(bool focus)
        {
            if(focus&&Phase==GamePhase.Playing&&!Paused)SetCursorLocked(true);
        }
    }
}
