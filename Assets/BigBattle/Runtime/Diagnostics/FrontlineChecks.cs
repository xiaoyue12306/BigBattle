using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace BigBattle
{
    // In-player engine validation for BIGBATTLE: ZERO FRONTLINE.
    // Runs when the built player is launched with --smoke-test. Drives real hero actors, cameras,
    // HUD screenshots, combat/abilities/perks, draft/results/pause flow and fast-forward AI 5v5 rounds.
    public sealed partial class FrontlineChecks : MonoBehaviour
    {
        GameRoot root;
        readonly List<(string name,bool ok,string detail)> results=new List<(string,bool,string)>();
        readonly List<string> errors=new List<string>();
        readonly List<string> shots=new List<string>();
        int passed,failed;
        string outDir;
        static readonly Color AimCol=Color.white;

        void Check(string name,bool ok,string detail="")
        {
            results.Add((name,ok,detail));if(ok)passed++;else{failed++;Debug.LogWarning("[FrontlineChecks] FAIL "+name+" "+detail);}
        }
        IEnumerator Start()
        {
            root=GameRoot.Instance;
            outDir=Path.Combine(RootDir(),"Artifacts","Smoke");Directory.CreateDirectory(outDir);
            Directory.CreateDirectory(Path.Combine(outDir,"shots"));
            var stack=new Stack<IEnumerator>();stack.Push(RunAll());
            while(stack.Count>0)
            {
                var top=stack.Peek();bool moved;
                try{moved=top.MoveNext();}
                catch(Exception ex){errors.Add(ex.ToString());failed++;Debug.LogException(ex);break;}
                if(!moved){stack.Pop();continue;}
                object cur=top.Current;
                if(cur is IEnumerator nested){stack.Push(nested);continue;}
                yield return cur;
            }
            try{WriteReport();}catch(Exception ex){Debug.LogException(ex);}
            yield return new WaitForSecondsRealtime(.25f);
            Application.Quit(failed==0?0:1);
        }
        static string RootDir()
        {
            string p=Application.dataPath;return Path.GetFullPath(Path.Combine(p,"..","..",".."));
        }
        void WriteReport()
        {
            var sb=new StringBuilder();
            sb.Append("{\n  \"result\": \"").Append(failed==0?"passed":"failed").Append("\",\n");
            sb.Append("  \"utc\": \"").Append(DateTime.UtcNow.ToString("o")).Append("\",\n");
            sb.Append("  \"passed\": ").Append(passed).Append(",\n  \"failed\": ").Append(failed).Append(",\n");
            sb.Append("  \"checks\": [\n");
            for(int i=0;i<results.Count;i++)
            {
                sb.Append("    {\"name\": \"").Append(Esc(results[i].name)).Append("\", \"ok\": ").Append(results[i].ok?"true":"false");
                if(!results[i].ok&&!string.IsNullOrEmpty(results[i].detail))sb.Append(", \"detail\": \"").Append(Esc(results[i].detail)).Append("\"");
                sb.Append("}").Append(i<results.Count-1?",":"").Append("\n");
            }
            sb.Append("  ],\n  \"errors\": [");
            for(int i=0;i<errors.Count;i++)sb.Append(i>0?", ":" ").Append("\"").Append(Esc(errors[i])).Append("\"");
            sb.Append("],\n  \"shots\": [");
            for(int i=0;i<shots.Count;i++)sb.Append(i>0?", ":" ").Append("\"shots/").Append(shots[i]).Append(".png\"");
            sb.Append("],\n  \"graphics\": {\"device\": \"").Append(Esc(SystemInfo.graphicsDeviceName)).Append("\", \"api\": \"").Append(SystemInfo.graphicsDeviceType).Append("\", \"shaderLevel\": ").Append(SystemInfo.graphicsShaderLevel).Append(", \"shadows\": ").Append(SystemInfo.supportsShadows?"true":"false").Append("}\n}\n");
            File.WriteAllText(Path.Combine(outDir,"report.json"),sb.ToString(),new UTF8Encoding(false));
        }
        static string Esc(string s)=>s==null?"":s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n").Replace("\r","");

        // ---------- Helpers ----------
        ControlMatch Setup(int seed,HeroId hero,Action<FrontlineRun> setup=null,bool p2=false,bool autoPlay=false)
        {
            root.ManualSim=false;root.Paused=false;Time.timeScale=1f;
            root.DebugStartCustomRun(seed,hero,p2?HeroId.Lumen:HeroId.Falcon,p2,setup,autoPlay);
            root.DebugBeginPlaying();root.ManualSim=true;
            var m=root.Match;m.BotsEnabled=false;m.AutoPlayHumans=false;
            for(int i=0;i<m.Actors.Count;i++){var a=m.Actors[i];a.InvulnerableUntil=0f;a.Now=m.Now;a.BotHasCommand=false;}
            return m;
        }
        static void Away(HeroActor a){a.DebugTeleport(19f,31f,0f);}
        static void ParkAllies(ControlMatch m,HeroActor keep=null){foreach(var a in m.BlueTeam)if(a!=keep)Away(a);}
        static void ParkEnemies(ControlMatch m,HeroActor keep=null){foreach(var a in m.RedTeam)if(a!=keep)Away(a);}
        HeroCommand CmdAim(HeroActor a,Vector3 point,bool fire=false,Vector2 move=default,bool ab1=false,bool ab2=false,bool ult=false,bool jump=false)
        {
            Vector3 origin=a.Center;Vector3 d=point-origin;if(d.sqrMagnitude<1e-6f)d=Vector3.forward;d.Normalize();
            float yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;float pitch=-Mathf.Asin(Mathf.Clamp(d.y,-1f,1f))*Mathf.Rad2Deg;
            return new HeroCommand{Move=move,HasAim=true,AimYaw=yaw,AimPitch=pitch,HasRay=true,AimOrigin=origin,AimDir=d,Fire=fire,Ability1=ab1,Ability2=ab2,Ultimate=ult,Jump=jump};
        }
        HeroCommand CmdYaw(HeroActor a,float yaw,float pitch=0f,Vector2 move=default,bool fire=false,bool ab1=false,bool ab2=false,bool ult=false,bool jump=false)
        {
            Vector3 origin=a.Center;Vector3 d=FollowCameraMath.LookDirection(yaw,pitch);
            return new HeroCommand{Move=move,HasAim=true,AimYaw=yaw,AimPitch=pitch,HasRay=true,AimOrigin=origin,AimDir=d,Fire=fire,Ability1=ab1,Ability2=ab2,Ultimate=ult,Jump=jump};
        }
        void Step(ControlMatch m,float seconds,float dt=.05f)
        {
            int n=Mathf.Max(1,Mathf.RoundToInt(seconds/dt));
            for(int i=0;i<n&&!m.RoundFinished;i++)m.Tick(dt);
        }
        void StepCmd(ControlMatch m,HeroCommand cmd,float seconds,float dt=.05f)
        {
            int n=Mathf.Max(1,Mathf.RoundToInt(seconds/dt));
            for(int i=0;i<n&&!m.RoundFinished;i++){m.SetHumanCommand(0,cmd);m.Tick(dt);}
        }
        void StepCmd(ControlMatch m,Func<HeroCommand> cmd,float seconds,float dt=.05f)
        {
            int n=Mathf.Max(1,Mathf.RoundToInt(seconds/dt));
            for(int i=0;i<n&&!m.RoundFinished;i++){m.SetHumanCommand(0,cmd());m.Tick(dt);}
        }
        void Pulse(ControlMatch m,HeroCommand cmd,float dt=.05f){m.SetHumanCommand(0,cmd);m.Tick(dt);}
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex=ScreenCapture.CaptureScreenshotAsTexture();
            if(tex==null){Check("screenshot "+name,false,"null texture");yield break;}
            shots.Add(name);
            File.WriteAllBytes(Path.Combine(outDir,"shots",name+".png"),tex.EncodeToPNG());
            float sum=0,sum2=0;int count=0;int step=Mathf.Max(1,tex.width/80);
            for(int y=0;y<tex.height;y+=step)for(int x=0;x<tex.width;x+=step)
            {
                Color c=tex.GetPixel(x,y);float l=c.r*.2126f+c.g*.7152f+c.b*.0722f;sum+=l;sum2+=l*l;count++;
            }
            float mean=sum/Mathf.Max(1,count);float std=Mathf.Sqrt(Mathf.Max(0,sum2/Mathf.Max(1,count)-mean*mean));
            Check("render "+name+" visible & balanced",mean>.07f&&mean<.92f&&std>.035f,"mean="+mean.ToString("F3")+" std="+std.ToString("F3")+" size="+tex.width+"x"+tex.height);
            Destroy(tex);
        }
        void ForceCams()
        {
            if(root.Cam1!=null&&root.Cam1.gameObject.activeSelf)root.Cam1.Place(0.016f);
            if(root.Cam2!=null&&root.Cam2.gameObject.activeSelf)root.Cam2.Place(0.016f);
        }

        // ---------- Main flow ----------
        IEnumerator RunAll()
        {
            yield return null;yield return null;
            Check("boot hero select phase",root.Phase==GamePhase.HeroSelect&&root.Match==null);
            Check("map obstacles created",root.Map.Obstacles.Count>=18,"count="+root.Map.Obstacles.Count);
            Check("map symmetric 180",CheckSymmetry());
            Check("arena center and spawns clear",!root.Map.IsInsideObstacle(0,0,.5f)&&!root.Map.IsInsideObstacle(0,0,5.5f)&&!root.Map.IsInsideObstacle(ArcticStationMap.SpawnX[0],ArcticStationMap.SpawnZ,.4f)&&!root.Map.IsInsideObstacle(ArcticStationMap.SpawnX[2],-ArcticStationMap.SpawnZ,.4f));
            Check("all custom shaders resolved",ShadersPresent());
            Debug.Log("[FrontlineChecks] stage BootAndRigChecks");
            yield return BootAndRigChecks();
            Debug.Log("[FrontlineChecks] stage HeroSelectChecks");
            yield return HeroSelectChecks();
            Debug.Log("[FrontlineChecks] stage ControlledMechanicsFalcon");
            yield return ControlledMechanicsFalcon();
            Debug.Log("[FrontlineChecks] stage ControlledMechanicsBulwark");
            yield return ControlledMechanicsBulwark();
            Debug.Log("[FrontlineChecks] stage ControlledMechanicsLumen");
            yield return ControlledMechanicsLumen();
            Debug.Log("[FrontlineChecks] stage ControlledMechanicsVesper");
            yield return ControlledMechanicsVesper();
            Debug.Log("[FrontlineChecks] stage PerkChecks");
            yield return PerkChecks();
            Debug.Log("[FrontlineChecks] stage PickupAndSoulChecks");
            yield return PickupAndSoulChecks();
            Debug.Log("[FrontlineChecks] stage StormAndRoundFlowChecks");
            yield return StormAndRoundFlowChecks();
            Debug.Log("[FrontlineChecks] stage PauseAndResultsChecks");
            yield return PauseAndResultsChecks();
            Debug.Log("[FrontlineChecks] stage CompetitiveChecks");
            yield return CompetitiveChecks();
            Debug.Log("[FrontlineChecks] stage BossChecks");
            yield return BossChecks();
            Debug.Log("[FrontlineChecks] stage VisualCaptureChecks");
            yield return VisualCaptureChecks();
            Debug.Log("[FrontlineChecks] stage FullAutoSimulation");
            yield return FullAutoSimulation();
            Debug.Log("[FrontlineChecks] stage CleanupChecks");
            yield return CleanupChecks();
        }
        bool CheckSymmetry()
        {
            foreach(var o in root.Map.Obstacles)
            {
                bool found=false;foreach(var p in root.Map.Obstacles)if(p!=o&&Mathf.Abs(p.x+o.x)<.01f&&Mathf.Abs(p.z+o.z)<.01f&&Mathf.Abs(p.hx-o.hx)<.01f&&Mathf.Abs(p.hz-o.hz)<.01f){found=true;break;}
                if(!found)return false;
            }
            return true;
        }
        bool ShadersPresent()
        {
            string[] names={"BigBattle/RealisticPbr","BigBattle/RealisticGround","BigBattle/DaySkybox","BigBattle/HoloShield","BigBattle/FxAdditive","BigBattle/AdditiveAura","BigBattle/SoftShadow","BigBattle/CombatFX","BigBattle/SoulParticle","BigBattle/SpriteAlpha","Hidden/BigBattle/CinematicPost"};
            foreach(var n in names)if(Shader.Find(n)==null)return false;return true;
        }
        IEnumerator BootAndRigChecks()
        {
            Check("stage rig exists",root.StageRig!=null&&root.StageRig.Muzzle!=null);
            Check("sun and skybox",root.Map.Sun!=null&&RenderSettings.skybox!=null&&RenderSettings.skybox.shader.name=="BigBattle/DaySkybox");
            int steel=root.Map.Obstacles.Count;foreach(var o in root.Map.Obstacles)if(o.height>2.3f)steel++;
            Check("obstacle heights valid",steel>root.Map.Obstacles.Count);
            // Collision & ray queries.
            Vector3 p=new Vector3(-12.6f,0f,-11.2f);bool hit=root.Map.ResolveMove(ref p,.5f);Check("map pushes out of cover",hit&&!root.Map.IsInsideObstacle(p.x,p.z,.45f));
            Vector3 outP=new Vector3(60,0,-80);root.Map.ResolveMove(ref outP,.5f);Check("map clamps arena bounds",Mathf.Abs(outP.x)<=ArcticStationMap.BoundX+.01f&&Mathf.Abs(outP.z)<=ArcticStationMap.BoundZ+.01f);
            root.Map.RaycastWorld(new Vector3(0,2,-10),Vector3.forward,30,out float hd,out Vector3 hn);Check("forward ray free of low cover",hd>20f,"hd="+hd);
            root.Map.RaycastWorld(new Vector3(-12.6f,1.5f,-16),Vector3.forward,20,out float cd,out _);Check("ray hits cargo cover",cd>1f&&cd<6f,"cd="+cd);
            Check("ray aabb helper",ArcticStationMap.RayAabb(new Vector3(0,1,-10),Vector3.forward, -1,1,0,2,-5,5,out float rt,out _)&&Mathf.Abs(rt-5f)<.01f);
            // Build rigs for all heroes + boss.
            foreach(var id in new[]{HeroId.Falcon,HeroId.Bulwark,HeroId.Lumen,HeroId.Vesper,HeroId.Warden})
            {
                var rig=HeroRig.Build(transform,id);
                int parts=rig.Root.GetComponentsInChildren<MeshRenderer>().Length;
                Check("rig "+id+" parts>28",parts>28,"parts="+parts);
                Check("rig "+id+" skeleton",rig.Hips!=null&&rig.Torso!=null&&rig.Head!=null&&rig.ShoulderR!=null&&rig.ElbowR!=null&&rig.WeaponRoot!=null&&rig.Muzzle!=null&&rig.LegL!=null&&rig.KneeL!=null);
                rig.Animate(.05f,.6f,true,10f,.5f,.3f,.4f,1,false,0,false,.2f,false);
                Check("rig "+id+" animates",rig.Root.position.sqrMagnitude<.01f);
                Destroy(rig.Root.gameObject);
            }
            Check("eighteen cover pieces present",root.Map.Obstacles.Count>=18);
            yield return null;
        }
        IEnumerator HeroSelectChecks()
        {
            root.P1Input.Injected=false;root.P2Input.Injected=false;
            WaitForSecondsRealtime wait=new WaitForSecondsRealtime(.12f);
            yield return wait;yield return Shot("select_falcon");
            root.CycleP1(1);yield return wait;Check("hero select switches hero",root.P1HeroIndex==1&&root.StageRig!=null&&root.StageRig.Hero==HeroId.Bulwark);
            yield return Shot("select_bulwark");
            root.CycleP1(1);yield return wait;yield return Shot("select_lumen");
            root.CycleP1(1);yield return wait;yield return Shot("select_vesper");
            root.CycleP1(1);yield return wait;Check("hero select wraps to falcon",root.P1HeroIndex==0&&root.StageRig.Hero==HeroId.Falcon);
            // P1 input injection cycles hero.
            root.P1Input.Injected=true;root.P1Input.InjectedFrame=new CombatInput{MenuRight=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("p1 input cycles hero",root.P1HeroIndex==1);
            root.P1Input.InjectedFrame=new CombatInput{MenuLeft=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("p1 input cycles back",root.P1HeroIndex==0);
            // P2 join via debug + injected menu/confirm; P1 confirm; both ready starts the run.
            root.DebugJoinP2(InputKind.Keyboard2,0);
            Check("p2 joins local party",root.P2Joined&&root.P2Input.Kind==InputKind.Keyboard2);
            root.P2Input.Injected=true;
            root.P2Input.InjectedFrame=new CombatInput{MenuRight=true};yield return null;root.P2Input.InjectedFrame=default;yield return null;
            Check("p2 selects own hero",root.P2HeroIndex==3);
            root.P2Input.InjectedFrame=new CombatInput{MenuLeft=true};yield return null;root.P2Input.InjectedFrame=default;yield return null;
            Check("p2 cycles back to lumen",root.P2HeroIndex==2);
            yield return new WaitForSecondsRealtime(.32f);
            root.P1Input.InjectedFrame=new CombatInput{Confirm=true};root.P2Input.InjectedFrame=new CombatInput{Confirm=true};yield return null;
            root.P1Input.InjectedFrame=default;root.P2Input.InjectedFrame=default;yield return null;
            Check("both ready starts run",root.Phase==GamePhase.Countdown&&root.Match!=null&&root.Run.P2Joined&&root.Run.LocalHumanCount()==2);
            if(root.Match==null){Check("hero select start produced a match",false,"phase="+root.Phase+" p1r="+root.P1Ready+" p2r="+root.P2Ready);root.EnterHeroSelect(false);yield break;}
            Check("run config captured",root.Run.P1Hero==HeroId.Falcon&&root.Run.P2Hero==HeroId.Lumen&&root.Run.Modifiers[2]==RoundModifier.FinalBoss);
            Check("split screen viewports",root.Cam1.Cam.rect.width==.5f&&root.Cam2.gameObject.activeSelf&&root.Cam2.Cam.rect.x==.5f&&root.Cam2.Cam.rect.width==.5f);
            int activeListeners=0;foreach(var al in FindObjectsOfType<AudioListener>(true))if(al.enabled&&al.gameObject.activeInHierarchy)activeListeners++;
            Check("single audio listener",activeListeners==1&&root.Cam1.Listener.enabled&&!root.Cam2.Listener.enabled,"count="+activeListeners);
            Check("match has two humans",root.Match.Humans[0]!=null&&root.Match.Humans[1]!=null&&root.Match.Humans[1].PlayerIndex==1&&root.Match.BlueTeam.Count==5&&root.Match.RedTeam.Count==5);
            Check("cursor locked in countdown",Cursor.lockState==CursorLockMode.Locked);
            root.P1Input.Injected=false;root.P2Input.Injected=false;
            root.ManualSim=true;root.DebugBeginPlaying();
            Step(root.Match,.3f);
            Check("manual sim advances match clock",root.Match.Now>.2f);
            root.EnterHeroSelect(true);Time.timeScale=1f;
            Check("hero select restores single camera & keeps party",root.Phase==GamePhase.HeroSelect&&root.Match==null&&root.P2Joined&&root.Cam1.Cam.rect.width==1f&&!root.Cam2.gameObject.activeSelf&&Time.timeScale==1f&&Cursor.lockState==CursorLockMode.None);
            root.ManualSim=false;
            yield return null;
        }

        // ---------- FALCON ----------
        IEnumerator ControlledMechanicsFalcon()
        {
            var m=Setup(101,HeroId.Falcon);var p=m.Humans[0];var e=m.RedTeam[0];
            ParkAllies(m);ParkEnemies(m,e);
            p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);
            float pool0=e.PoolTotal;float hp0=p.Health;
            Check("falcon spawn stats",p.MaxHealth==200&&p.MaxArmor==0&&p.Ammo==34&&p.Health==200);
            // One deterministic hitscan shot at 6m: 17 * armor 0.8 = 13.6.
            Pulse(m,CmdAim(p,e.Center,fire:true));
            Check("hitscan damages armor",Mathf.Abs((pool0-e.PoolTotal)-13.6f)<.35f,"drop="+(pool0-e.PoolTotal));
            Check("shot uses ammo & marks hit",p.Ammo==33&&p.DamageDealt>0f&&m.Hitmarkers[0].Time>0f&&p.ShotCounter==1);
            // Sustained fire.
            float pool1=e.PoolTotal;
            StepCmd(m,()=>CmdAim(p,e.Center,fire:true),.6f);
            Check("sustained rifle fire",e.PoolTotal<pool1-40f&&p.Ammo<30,"drop="+(pool1-e.PoolTotal)+" ammo="+p.Ammo);
            // Falloff at 40m: 17 * lerp(1,.65, .667) * .8 = 10.43.
            p.DebugTeleport(0,-32,0);e.DebugTeleport(0,8,180);float poolF=e.PoolTotal;p.NextFireAt=0;float ammoBefore=p.Ammo;
            Pulse(m,CmdAim(p,e.Center,fire:true));
            float fd=(poolF-e.PoolTotal);
            Check("falloff reduces long range damage",fd>9.5f&&fd<11.5f,"drop="+fd);
            // Reload flow.
            p.Ammo=1;p.Reloading=false;p.NextFireAt=0;e.DebugTeleport(0,8,180);
            Pulse(m,CmdAim(p,e.Center,fire:true));
            Check("empty magazine starts reload",p.ReloadingNow&&p.Ammo==0);
            StepCmd(m,()=>CmdAim(p,e.Center,fire:false),p.ReloadTimeNow+.15f);
            Check("reload restores full magazine",!p.ReloadingNow&&p.Ammo==34);
            // Cover blocks line of fire.
            p.DebugTeleport(-12.6f,-16f,0);e.DebugTeleport(-12.6f,-7.4f,180);float coverPool=e.PoolTotal;p.NextFireAt=0;
            StepCmd(m,()=>CmdAim(p,e.Center,fire:true),.6f);
            Check("cover blocks hitscan",Mathf.Abs(coverPool-e.PoolTotal)<.01f&&p.Ammo<34);
            // Ability 1 boost dash (forward 15 m/s for .22s).
            e.DebugTeleport(0,20,180);p.DebugTeleport(0,-14,0);p.NextFireAt=0;p.Cooldown1ReadyAt=0;p.Cooldown2ReadyAt=0;
            Pulse(m,CmdYaw(p,0,0,new Vector2(0,1),ab1:true));
            Check("falcon dash starts",p.Cooldown1ReadyAt>m.Now&&p.CooldownRemaining1>0f);
            StepCmd(m,()=>CmdYaw(p,0,0),.35f);
            Check("falcon dash moves forward",p.Position.z>-11.4f,"z="+p.Position.z);
            float cdLeft=p.CooldownRemaining1;
            Check("ability cooldown prevents reuse",cdLeft>1.5f&&!p.TryAbility(1));
            // Ability 2 seeker pod.
            p.DebugTeleport(0,-12,0);e.DebugTeleport(0,-3,180);e.MaxHealth=600;e.Health=600;e.Armor=300;Away(e);
            // Keep enemy at 9m in front for homing.
            e.DebugTeleport(0,-3,180);
            p.Cooldown2ReadyAt=0;m.Projectiles.Clear();float ePool=e.PoolTotal;
            Pulse(m,CmdAim(p,e.Center,ab2:true));
            bool sawHoming=false;for(int i=0;i<40;i++){m.SetHumanCommand(0,CmdAim(p,e.Center));m.Tick(.05f);if(m.Projectiles.Exists(x=>x.K==Projectile.Kind.Homing))sawHoming=true;}
            Check("seeker pod launches homing missiles",sawHoming&&p.Cooldown2ReadyAt>m.Now);
            Check("seeker missiles damage target",ePool-e.PoolTotal>45f,"drop="+(ePool-e.PoolTotal));
            // Ultimate Sky Barrage.
            p.DebugSetUlt(100);Check("falcon ult ready at 100",p.UltReady);
            e.DebugTeleport(0,-5,180);p.DebugTeleport(0,-14,0);e.MaxHealth=8000;e.Health=8000;e.Armor=0;float uPool=e.PoolTotal;
            bool sawRocket=false;
            Pulse(m,CmdAim(p,e.Center,ult:true));
            Check("ultimate consumes charge",p.UltimateCharge<1f&&p.UltActive);
            for(int i=0;i<70;i++){m.SetHumanCommand(0,CmdAim(p,e.Center));m.Tick(.05f);if(m.Projectiles.Exists(x=>x.K==Projectile.Kind.BarrageRocket))sawRocket=true;}
            Check("sky barrage rockets spawn & explode",sawRocket&&uPool-e.PoolTotal>55f,"drop="+(uPool-e.PoolTotal));
            Check("sky barrage ends",!p.UltActive);
            // Ability 2 with park unused etc.
            yield return null;
        }

        // ---------- BULWARK ----------
        IEnumerator ControlledMechanicsBulwark()
        {
            var m=Setup(102,HeroId.Bulwark);var p=m.Humans[0];var e=m.RedTeam[0];
            ParkAllies(m);ParkEnemies(m,e);
            Check("bulwark heavy stats",p.MaxHealth==300&&p.MaxArmor==300&&Mathf.Abs(p.Def.Speed-5.05f)<.01f);
            // Armor absorbs 20% reduced damage: 400 raw -> 320 vs armor 300 -> 20 health loss.
            p.DebugTeleport(0,-10,0);p.Armor=300;p.Health=300;
            e.DealDamage(p,400f,p.Center,1f,false,false,false,false,false,true);
            Check("armor absorbs 20% reduction",p.Armor==0f&&Mathf.Abs(p.Health-280f)<.1f,"armor="+p.Armor+" hp="+p.Health);
            p.Armor=300;p.Health=300;
            // Aegis barrier.
            p.DebugTeleport(0,-8,0);var ally=m.BlueTeam[1];ally.DebugTeleport(0,-15,0);e.DebugTeleport(0,-1,180);e.BotHasCommand=false;
            p.Cooldown1ReadyAt=0;
            Pulse(m,CmdAim(p,e.Center,ab1:true));
            var barrier=m.Barriers.Count>0?m.Barriers[0]:null;
            Check("hard-light barrier deploys",barrier!=null&&Mathf.Abs(barrier.Pos.z+4.7f)<.3f&&barrier.Hp>=619f&&barrier.HalfWidth>=2.6f);
            if(barrier!=null)
            {
                Step(m,.1f);
                Vector3 dirToP=(p.Center-e.Center).normalized;
                m.Hitscan(e,e.Center,dirToP,40f,out HeroActor hitA,out Vector3 hitP,out Barrier hitB,out float dist);
                Check("barrier blocks enemy hitscan",hitA==null&&hitB==barrier,"actor="+(hitA!=null?hitA.DisplayName:"null")+" barrier="+(hitB!=null?"yes":"no"));
                Vector3 dirToE=(e.Center-ally.Center).normalized;
                m.Hitscan(ally,ally.Center,dirToE,40f,out HeroActor hitA2,out _,out Barrier hitB2,out _);
                Check("allied shots pass own barrier",hitB2==null&&(hitA2==e||hitA2==null));
                // Enemy movement blocked by barrier.
                e.DebugTeleport(0,-2.8f,180);e.BotHasCommand=true;e.BotCommand=CmdYaw(e,180f,0f,new Vector2(0,1));
                for(int i=0;i<30;i++){e.BotCommand=CmdYaw(e,180f,0f,new Vector2(0,1));m.Tick(.05f);}
                Check("barrier blocks enemy movement",e.Position.z>barrier.Pos.z+.2f,"enemy z="+e.Position.z+" barrier z="+barrier.Pos.z);
                float bhp=barrier.Hp;barrier.TakeDamage(100f,p);Check("barrier takes damage",barrier.Hp==bhp-100f);
                // Let it expire (7s lifetime).
                e.BotHasCommand=false;StepCmd(m,()=>CmdAim(p,e.Center),7.2f);
                Check("barrier expires",m.Barriers.Count==0);
            }
            // Seismic charge.
            p.DebugTeleport(0,-8,0);e.DebugTeleport(0,-4.2f,180);p.Cooldown2ReadyAt=0;float ePool=e.PoolTotal;
            Pulse(m,CmdYaw(p,0,0,new Vector2(0,1),ab2:true));
            Check("seismic charge starts",p.Cooldown2ReadyAt>m.Now);
            StepCmd(m,()=>CmdYaw(p,0,0,new Vector2(0,1)),.5f);
            Check("seismic charge lunges forward",p.Position.z>-6.4f,"z="+p.Position.z);
            Check("seismic charge damages & stuns",ePool-e.PoolTotal>15f&&e.StunUntil>m.Now&&e.Position.z>-4.2f,"drop="+(ePool-e.PoolTotal)+" z="+e.Position.z);
            // Ultimate Overdrive Nova.
            e.DebugTeleport(0,-4.2f,180);var e2=m.RedTeam[1];ParkEnemies(m,e);e2.DebugTeleport(0,24,180);
            p.DebugTeleport(0,-8,0);p.Health=100;p.DebugSetUlt(100);float ep=e.PoolTotal;float e2p=e2.PoolTotal;
            Pulse(m,CmdAim(p,e.Center,ult:true));
            Check("overdrive consumes ult",p.UltimateCharge<1f&&p.UltActive);
            StepCmd(m,()=>CmdAim(p,e.Center),.5f);
            Check("overdrive has windup",Mathf.Abs(ep-e.PoolTotal)<.01f);
            StepCmd(m,()=>CmdAim(p,e.Center),.65f);
            Check("overdrive nova hits nearby enemy",ep-e.PoolTotal>60f&&e.StunUntil>m.Now,"drop="+(ep-e.PoolTotal));
            Check("overdrive nova spares far enemy",Mathf.Abs(e2p-e2.PoolTotal)<.01f);
            Check("overdrive heals self",p.Health>200f);
            yield return null;
        }

        // ---------- LUMEN ----------
        IEnumerator ControlledMechanicsLumen()
        {
            var m=Setup(103,HeroId.Lumen);var p=m.Humans[0];var ally=m.BlueTeam[1];var e=m.RedTeam[0];
            ParkAllies(m,ally);ParkEnemies(m,e);
            p.DebugTeleport(0,-10,0);ally.DebugTeleport(0,-4,0);e.DebugTeleport(14,-26,180);
            Check("lumen stats",p.MaxHealth==200&&p.Def.Beam&&Mathf.Abs(p.Energy-100f)<.01f);
            // Heal beam on low ally.
            ally.Health=60f;ally.Armor=300f;float ah=ally.Health;
            StepCmd(m,()=>CmdAim(p,ally.Center,fire:true),.55f);
            Check("biotic beam heals ally",ally.Health>ah+15f&&p.HealingDone>0f&&p.Energy<92f,"heal="+(ally.Health-ah)+" energy="+p.Energy);
            // Damage beam on enemy.
            ally.DebugTeleport(14,-24,0);e.DebugTeleport(0,-4,180);p.Energy=100f;p.EnergyRegenAt=m.Now+5f;
            float ep=e.PoolTotal;
            StepCmd(m,()=>CmdAim(p,e.Center,fire:true),.55f);
            Check("biotic beam burns enemy",ep-e.PoolTotal>10f&&p.Energy<92f,"drop="+(ep-e.PoolTotal));
            // Energy regeneration after delay.
            float en=p.Energy;StepCmd(m,()=>CmdAim(p,e.Center,fire:false),1.6f);
            Check("biotic energy recharges",p.Energy>en+10f,"energy="+p.Energy);
            // Nano field.
            p.DebugTeleport(0,-10,0);ally.DebugTeleport(0,-3,0);ally.Health=50f;ally.Armor=300f;p.Cooldown1ReadyAt=0;
            Pulse(m,CmdYaw(p,0,-10f,ab1:true));
            Check("nano field ability casts",p.Cooldown1ReadyAt>m.Now);
            StepCmd(m,()=>CmdYaw(p,0,-10f),.7f);
            Check("nano canister creates healing field",m.HealFields.Count>=1);
            float af=ally.Health;
            StepCmd(m,()=>CmdYaw(p,0,0f),.8f);
            Check("nano field heals ally over time",ally.Health>af+18f,"heal="+(ally.Health-af));
            // Guardian warp.
            ParkAllies(m,ally);ally.DebugTeleport(12,-24,0);e.DebugTeleport(0,20,180);
            p.DebugTeleport(0,-12,0);p.Overshield=0;p.Cooldown2ReadyAt=0;
            Pulse(m,CmdYaw(p,0,0,new Vector2(0,1),ab2:true));
            Step(m,.1f);
            Check("guardian warp blinks 6.5m",Mathf.Abs(p.Position.z-(-5.5f))<.7f,"z="+p.Position.z);
            Check("guardian warp grants overshield",p.Overshield>=59f&&p.Cooldown2ReadyAt>m.Now);
            // Aurora Revival ultimate.
            var deadAlly=m.BlueTeam[2];deadAlly.DebugTeleport(0,-5,0);deadAlly.ApplyTrueDamage(99999f,null);
            Check("ally died with soul",!deadAlly.Alive&&deadAlly.SoulAvailable&&m.Souls.Count>=1);
            var nearAlly=m.BlueTeam[3];nearAlly.DebugTeleport(0,-7,0);nearAlly.Health=50;nearAlly.Armor=0;
            p.DebugTeleport(0,-11,0);p.Health=120;p.DebugSetUlt(100);p.Cooldown2ReadyAt=9999f;
            Step(m,.28f);
            Pulse(m,CmdAim(p,nearAlly.Center,ult:true));
            Check("aurora revival starts channel",p.UltActive&&p.UltimateCharge<1f);
            StepCmd(m,()=>CmdAim(p,nearAlly.Center),.85f);
            Check("aurora ritual revives fallen ally",deadAlly.Alive&&deadAlly.Health>10f,"hp="+(deadAlly.Alive?deadAlly.Health:0));
            Check("aurora ritual heals & shields team",nearAlly.Health>180f&&nearAlly.Overshield>=70f&&p.Overshield>=70f&&p.Health>=199f);
            Check("revived ally soul removed",m.Souls.TrueForAll(s=>s.Actor!=deadAlly));
            yield return null;
        }

        // ---------- VESPER ----------
        IEnumerator ControlledMechanicsVesper()
        {
            var m=Setup(104,HeroId.Vesper);var p=m.Humans[0];var e=m.RedTeam[0];
            ParkAllies(m);ParkEnemies(m,e);
            p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-2,180);
            Check("vesper flanker stats",p.MaxHealth==200&&p.Ammo==26&&Mathf.Abs(p.Def.Speed-6.5f)<.01f);
            float pool=e.PoolTotal;
            StepCmd(m,()=>CmdAim(p,e.Center,fire:true),.55f);
            Check("pulse bolts hit & consume ammo",pool-e.PoolTotal>20f&&p.Ammo<23&&p.ShotCounter>=2,"drop="+(pool-e.PoolTotal)+" ammo="+p.Ammo);
            // Shadow step forward 10m; clear corridor from (0,-10) → z 0.
            e.DebugTeleport(16,-30,180);p.DebugTeleport(0,-10,0);p.Cooldown1ReadyAt=0;
            Pulse(m,CmdYaw(p,0,0,ab1:true));
            Step(m,.06f);
            Check("shadow step teleports 10m",Mathf.Abs(p.Position.z-0f)<.6f&&p.Cooldown1ReadyAt>m.Now,"z="+p.Position.z);
            Check("shadow step grants brief invulnerability",p.InvulnerableUntil>m.Now-.01f);
            StepCmd(m,()=>CmdYaw(p,0,0),.25f);
            // Deflect negates & reflects 25.
            p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);p.Cooldown2ReadyAt=0;float pp=p.PoolTotal;float ep=e.PoolTotal;
            Pulse(m,CmdYaw(p,0,0,ab2:true));
            Check("deflect field active",p.Deflecting&&p.Cooldown2ReadyAt>m.Now);
            e.DealDamage(p,100f,p.Center,1f,false,false,false,false,false,true);
            Check("deflect negates incoming damage",Mathf.Abs(pp-p.PoolTotal)<.01f);
            Check("deflect reflects 25 to attacker",ep-e.PoolTotal>15f,"reflect="+(ep-e.PoolTotal));
            StepCmd(m,()=>CmdYaw(p,0,0),1.35f);
            Check("deflect expires",!p.Deflecting);
            // Ultimate phantom storm.
            p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);e.MaxHealth=3000;e.Health=3000;e.Armor=0;e.StunUntil=0;
            p.DebugSetUlt(100);float ehp=e.Health;
            Pulse(m,CmdAim(p,e.Center,ult:true));
            Check("phantom storm starts & consumes ult",p.UltActive&&p.UltimateCharge<1f);
            StepCmd(m,()=>CmdAim(p,e.Center),.05f);
            float hpSelf=p.Health;
            e.DealDamage(p,80f,p.Center,1f,false,false,false,false,false,true);
            Check("phantom storm makes vesper untargetable",p.Untargetable&&Mathf.Abs(hpSelf-p.Health)<.01f,"untargetable="+p.Untargetable);
            StepCmd(m,()=>CmdAim(p,e.Center),1.45f);
            Check("phantom storm strikes repeated",ehp-e.Health>150f,"dealt="+(ehp-e.Health));
            Check("phantom storm finishes",!p.UltActive&&!p.Untargetable);
            yield return null;
        }
    }
}
