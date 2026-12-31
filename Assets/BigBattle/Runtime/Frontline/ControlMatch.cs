using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BigBattle
{
    public sealed class Barrier
    {
        public ControlMatch Match;public HeroActor Owner;public Team Team;public Vector3 Pos;public float Yaw;
        public float HalfWidth=2.7f,HalfThick=.24f,Height=3.05f;
        public float Hp=FrontlineDefs.BulwarkBarrierHp,ExpireAt,Flash,LastHitAt=-99f;
        public GameObject Go;public Transform T;public Material Mat;public Color BaseColor;
        public float CosYaw,SinYaw;
        public void SetupAngle(){CosYaw=Mathf.Cos(Yaw*Mathf.Deg2Rad);SinYaw=Mathf.Sin(Yaw*Mathf.Deg2Rad);}
        public Vector3 LocalPoint(Vector3 w)
        {
            Vector3 d=w-Pos;
            return new Vector3(d.x*CosYaw-d.z*SinYaw,d.y,d.x*SinYaw+d.z*CosYaw);
        }
        public Vector3 WorldDirFromLocal(Vector3 l) => new Vector3(l.x*CosYaw+l.z*SinYaw,l.y,-l.x*SinYaw+l.z*CosYaw);
        public bool ContainsCircle(Vector3 w,float radius)
        {
            Vector3 l=LocalPoint(w);
            return Mathf.Abs(l.x)<=HalfWidth+radius&&Mathf.Abs(l.z)<=HalfThick+radius&&l.y<Height+.4f;
        }
        public void ResolveCircle(ref Vector3 pos,float radius)
        {
            Vector3 l=LocalPoint(pos);
            float hx=HalfWidth+radius,hz=HalfThick+radius;
            if(Mathf.Abs(l.x)>=hx||Mathf.Abs(l.z)>=hz)return;
            float dx=hx-Mathf.Abs(l.x),dz=hz-Mathf.Abs(l.z);
            if(dz<=dx)l.z=(l.z>=0?1f:-1f)*hz;else l.x=(l.x>=0?1f:-1f)*hx;
            Vector3 wd=WorldDirFromLocal(new Vector3(l.x,0,l.z));
            pos=new Vector3(Pos.x+wd.x,pos.y,Pos.z+wd.z);
        }
        public bool RayHit(Vector3 origin,Vector3 dir,float maxDist,out float t,out Vector3 point,out Vector3 normal)
        {
            t=0f;point=Vector3.zero;normal=Vector3.zero;
            Vector3 lo=origin-Pos;
            Vector3 loLocal=new Vector3(lo.x*CosYaw-lo.z*SinYaw,lo.y,lo.x*SinYaw+lo.z*CosYaw);
            Vector3 dLocal=new Vector3(dir.x*CosYaw-dir.z*SinYaw,dir.y,dir.x*SinYaw+dir.z*CosYaw);
            float tmin=0f,tmax=maxDist;Vector3 nLocal=Vector3.zero;
            for(int axis=0;axis<3;axis++)
            {
                float o=loLocal[axis],d=dLocal[axis];
                float lo3=axis==0?-HalfWidth:axis==1?0f:-HalfThick;
                float hi3=axis==0?HalfWidth:axis==1?Height:HalfThick;
                if(Mathf.Abs(d)<1e-6f){if(o<lo3||o>hi3)return false;continue;}
                float inv=1f/d;float t1=(lo3-o)*inv,t2=(hi3-o)*inv;
                if(t1>t2){float tmp=t1;t1=t2;t2=tmp;}
                if(t1>tmin){tmin=t1;Vector3 nn=Vector3.zero;nn[axis]=d>0?-1f:1f;nLocal=nn;}
                if(t2<tmax)tmax=t2;
                if(tmin>tmax)return false;
            }
            t=tmin;
            Vector3 wd=WorldDirFromLocal(new Vector3(dLocal.x,0,dLocal.z));
            // Normal in world space uses local normal rotated by yaw.
            Vector3 nnw=WorldDirFromLocal(nLocal);
            // WorldDirFromLocal mirrors x/z properly for normals too.
            point=origin+dir*t;normal=nnw.sqrMagnitude>1e-5f?nnw.normalized:Vector3.zero;return true;
        }
        public void TakeDamage(float amount,HeroActor attacker)
        {
            Hp-=amount;Flash=1f;LastHitAt=Match.Now;
            if(Hp<=0f)Match.DestroyBarrier(this);
        }
    }

    public sealed class Projectile
    {
        public enum Kind { Bolt, Homing, BarrageRocket, BossBolt, NanoCanister, SmartDart }
        public Kind K;public HeroActor Owner;public Team Team;public Vector3 Pos,Vel;
        public float Damage=10f,CritMult=1f,Life=1f,Age=0f,Radius=.18f,SplashRadius=0f,SplashFraction=0f;
        public float TrailWidth=.09f;
        public Color Color=Color.white,TrailColor=Color.white;
        public HeroActor Target;public GameObject Go;public Transform T;public TrailRenderer Trail;
        public Vector3 Start,End;public float Duration=.55f;
        public bool Dead;
    }

    public sealed class PickupItem
    {
        public PickupType Type;public Vector3 Pos;public float Age;public float FallTime=.85f;public float Life=24f;
        public GameObject Go;public Transform T;public Transform RingT;public float Spin;
    }
    public sealed class HealFieldItem
    {
        public HeroActor Owner;public Vector3 Pos;public float Radius=FrontlineDefs.NanoFieldRadius;public float ExpireAt;public float NextPulse;
        public GameObject Go;public Transform RingT;public Material Mat;
    }
    public sealed class SoulItem
    {
        public HeroActor Actor;public Vector3 Pos;public float Until;public GameObject Go;public Transform T;public Transform RingT;
    }

    public sealed class ControlMatch
    {
        public ArcticStationMap Map;
        public FrontlineSound Sound;
        public FrontlineRun Run;
        public ModifierDef ModDef;
        public Transform Root,ActorRoot,TransientRoot;
        public readonly List<HeroActor> Actors=new List<HeroActor>();
        public readonly List<HeroActor> BlueTeam=new List<HeroActor>(),RedTeam=new List<HeroActor>();
        public readonly List<Projectile> Projectiles=new List<Projectile>();
        public readonly List<Barrier> Barriers=new List<Barrier>();
        public readonly List<PickupItem> Pickups=new List<PickupItem>();
        public readonly List<HealFieldItem> HealFields=new List<HealFieldItem>();
        public readonly List<SoulItem> Souls=new List<SoulItem>();
        public readonly List<Material> LocalMats=new List<Material>();
        public readonly HeroActor[] Humans=new HeroActor[2];
        readonly HeroCommand[] humanCommands=new HeroCommand[2];
        public bool BotsEnabled=true;
        public bool AutoPlayHumans=false;
        public float Now;
        public float RoundElapsed;
        public float ScoreBlue,ScoreRed;
        public int PointOwner=-1,CaptureTeam=-1;public float CaptureProgress;
        public int BlueOnPoint,RedOnPoint;
        public float StormRadius=float.MaxValue;
        public bool RoundFinished,BlueWonRound;public string RoundEndReason="";
        public int TotalKillsBlue,TotalKillsRed;
        public bool Overtime;public float OvertimeElapsed;public bool FirstBloodDone;public int RoundFirstBloodTeam=-1;
        // UI feedback.
        public struct HitMarkerInfo { public float Time;public bool Kill;public bool Crit; }
        public readonly HitMarkerInfo[] Hitmarkers=new HitMarkerInfo[2];
        public readonly float[] DamageFlashUntil=new float[2];
        public readonly float[] HealFlashUntil=new float[2];
        public struct FeedEntry { public string Killer,Victim,Tag;public Color KillerColor,VictimColor;public float Time;public bool Crit; }
        public readonly List<FeedEntry> Feed=new List<FeedEntry>();
        public string Announcement="";public float AnnouncementUntil;public Color AnnouncementColor=Color.white;
        public float StormWarned=0f;
        public Action<Vector3,float,float> ShakeHandler;
        public Action<HeroActor,float,float> RecoilHandler;
        float nextDropAt;int pickupSeq;GameObject stormGo;Material stormMat;Renderer stormRenderer;float nextStormSfx;
        float nextSoulCheck;
        public HeroActor Boss=>RedTeam.Count>0&&RedTeam[0]!=null&&RedTeam[0].IsBoss?RedTeam[0]:null;

        public void Init(ArcticStationMap map,FrontlineSound sound,FrontlineRun run,Transform parent)
        {
            Map=map;Sound=sound;Run=run;ModDef=MapModifier(run);
            Root=new GameObject("ControlMatch").transform;Root.SetParent(parent,false);
            ActorRoot=new GameObject("Actors").transform;ActorRoot.SetParent(Root,false);
            TransientRoot=new GameObject("Transients").transform;TransientRoot.SetParent(Root,false);
            Now=0f;RoundElapsed=0f;ScoreBlue=0f;ScoreRed=0f;PointOwner=-1;CaptureTeam=-1;CaptureProgress=0f;RoundFinished=false;Overtime=false;OvertimeElapsed=0f;FirstBloodDone=false;RoundFirstBloodTeam=-1;
            Map.ApplyModifier(ModDef);
            SpawnActors();
            nextDropAt=4.5f+UnityEngine.Random.Range(0f,2f);
            bool grappleBonus=false;
            for(int i=0;i<run.LocalHumanCount();i++)if(run.HumanPerks[i].Contains(AugId.GrappleMaster))grappleBonus=true;
            if(grappleBonus)SpawnPickup(run.Rng!=null?(PickupType)run.Rng.Next(0,7):PickupType.Medkit,new Vector3(0,0,-23.5f));
            if(ModDef.StormStart>=0f)CreateStormVisual();
            Map.SetPointState(-1,-1,0f);
            Announce(ModDef.Name,ModDef.Tint,3f);
        }
        static ModifierDef MapModifier(FrontlineRun run)=>run!=null?run.CurrentModifier:Roguelike.Modifier(RoundModifier.Standard);

        public void SpawnActors()
        {
            int humanCount=Run.LocalHumanCount();
            HeroId[] allyBots={HeroId.Bulwark,HeroId.Lumen,HeroId.Vesper,HeroId.Falcon};
            HeroId[] redBots=ModDef.Boss?new[]{HeroId.Warden,HeroId.Lumen,HeroId.Falcon,HeroId.Vesper,HeroId.Bulwark}:new[]{HeroId.Bulwark,HeroId.Lumen,HeroId.Falcon,HeroId.Vesper,HeroId.Falcon};
            int actorSeq=1;
            // Blue team.
            for(int slot=0;slot<5;slot++)
            {
                bool human=slot<humanCount;
                HeroId hero=human?(slot==0?Run.P1Hero:Run.P2Hero):allyBots[(slot-humanCount)%allyBots.Length];
                string name=human?(slot==0?"P1":"P2"):("蓝·"+FrontlineDefs.Get(hero).Name+(slot==4?" II":""));
                var perkList=human?Run.HumanPerks[slot]:Run.BotPerks[0][slot];
                var actor=new HeroActor();actor.Init(this,actorSeq++,hero,Team.Blue,human,human?slot:-1,slot,name,perkList,false);
                if(human){Humans[slot]=actor;if(AutoPlayHumans)actor.Bot=new HeroBot(this,actor);}else actor.Bot=new HeroBot(this,actor);
                AddActor(actor,actorSeq);
            }
            // Red team.
            for(int slot=0;slot<5;slot++)
            {
                HeroId hero=redBots[slot];
                bool boss=ModDef.Boss&&slot==0;
                string name=boss?"冰渊巨像":("红·"+FrontlineDefs.Get(hero).Name+(slot==4?" II":""));
                var actor=new HeroActor();actor.Init(this,actorSeq++,hero,Team.Red,false,-1,slot,name,Run.BotPerks[1][slot],boss);
                actor.Bot=new HeroBot(this,actor,boss);
                AddActor(actor,actorSeq);
            }
            // Spawn heading & starting ult charge.
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];
                if(a.IsBoss)continue;
                float startUlt=0f;
                if(a.HasPerk(AugId.UltraCapacitor))startUlt+=20f;
                if(a.HasPerk(AugId.Warlord))startUlt+=8f;
                Vector3 sp=ArcticStationMap.SpawnPoint(a.Team,a.SlotIndex);
                a.ResetForRound(sp,a.IsHuman?Now+2.4f:Now+2.0f,startUlt);
                if(a.IsHuman)a.AimPitch=2f;
            }
        }
        void AddActor(HeroActor actor,int seq)
        {
            Actors.Add(actor);
            if(actor.Team==Team.Blue)BlueTeam.Add(actor);else RedTeam.Add(actor);
        }
        public void BeginRound()
        {
            Announce(ModDef.Name,ModDef.Tint,3f);
            Map.SetPointState(-1,-1,0f);
        }
        public void SetHumanCommand(int playerIndex,HeroCommand cmd){if(playerIndex>=0&&playerIndex<2)humanCommands[playerIndex]=cmd;}
        public HeroCommand GetHumanCommand(int playerIndex)=>playerIndex>=0&&playerIndex<2?humanCommands[playerIndex]:default(HeroCommand);

        // ---------- Main simulation tick ----------
        public void Tick(float dt)
        {
            if(RoundFinished||dt<=0f)return;
            Now+=dt;RoundElapsed+=dt;
            // 1. Commands & actors.
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];HeroCommand cmd;
                if(a.IsHuman&&!(AutoPlayHumans&&a.Bot!=null))cmd=humanCommands[Mathf.Clamp(a.PlayerIndex,0,1)];
                else
                {
                    if(BotsEnabled&&a.Bot!=null)a.Bot.Think(dt);
                    cmd=a.BotHasCommand?a.BotCommand:QuietCommand(a);
                }
                a.Tick(cmd,dt);
            }
            SeparateHeroes();
            // 2. Soulblooms & respawns.
            UpdateSouls(dt);
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(a.Alive)continue;
                if(Now>=a.RespawnAt&&!RoundFinished&&!a.IsBoss)
                {
                    Vector3 sp=ArcticStationMap.SpawnPoint(a.Team,a.SlotIndex);
                    float yaw=a.Team==Team.Blue?0f:180f;
                    a.AimYaw=yaw;a.AimPitch=2f;
                    RemoveSoulFor(a);
                    a.RespawnAtSpawn(sp);
                    a.AimYaw=yaw;a.BodyYaw=yaw;a.Rig.Root.rotation=Quaternion.Euler(0,yaw,0);
                    FrontlineVfx.Ring(sp,1.6f,FrontlineDefs.TeamColor(a.Team),.5f,.2f,true);
                    PlayAt("pickup",sp,.5f,1.3f);
                }
            }
            // 3. World systems.
            UpdateProjectiles(dt);
            UpdateBarriers(dt);
            UpdateHealFields(dt);
            UpdatePickups(dt);
            UpdateStorm(dt);
            UpdateCapture(dt);
            UpdateFeed();
            // 4. Round end & overtime (加时赛): if the clock runs out on a neutral point while a team is
            //    actively capturing (progress>0), the round continues until that capture resolves or 20s pass.
            if(!RoundFinished)
            {
                if(ScoreBlue>=100f||ScoreRed>=100f)
                {
                    FinishRound(DecideWinner());
                }
                else if(RoundElapsed>=FrontlineDefs.RoundTimeLimit)
                {
                    if(!Overtime&&FrontlineDefs.OvertimeStarts(PointOwner,CaptureTeam,CaptureProgress))
                    {
                        Overtime=true;OvertimeElapsed=0f;
                        Announce("加时赛！"+(CaptureTeam==0?"蓝队":"红队")+"正在占领核心",CaptureTeam==0?new Color(.45f,.85f,1f):new Color(1f,.55f,.45f),3f);
                        PlayAt("go",Vector3.zero,1f,1.32f);
                    }
                    else if(Overtime)UpdateOvertime(dt);
                    else FinishRound(DecideWinner());
                }
                else if(Overtime)UpdateOvertime(dt);
            }
        }
        HeroCommand QuietCommand(HeroActor a)=>new HeroCommand{HasAim=true,AimYaw=a.AimYaw,AimPitch=a.AimPitch};
        bool DecideWinner()
        {
            if(ScoreBlue>=100f&&ScoreBlue>ScoreRed)return true;
            if(ScoreRed>=100f&&ScoreRed>ScoreBlue)return false;
            if(ScoreBlue>ScoreRed)return true;
            if(ScoreRed>ScoreBlue)return false;
            if(PointOwner==0)return true;
            return false;
        }
        void UpdateOvertime(float dt)
        {
            OvertimeElapsed+=dt;
            if(PointOwner>=0){FinishRound(PointOwner==0,"加时赛占领核心");return;}
            bool lost=CaptureTeam<0||CaptureProgress<=0f;
            if(lost||OvertimeElapsed>=FrontlineDefs.OvertimeLimit)FinishRound(DecideWinner(),"加时赛超时判定");
        }
        void FinishRound(bool blueWon,string reason=null)
        {
            RoundFinished=true;BlueWonRound=blueWon;
            RoundEndReason=reason??(ScoreBlue>=100f||ScoreRed>=100f?"核心控制度达到 100%":"回合时间耗尽");
            Run.RecordRound(Mathf.RoundToInt(ScoreBlue),Mathf.RoundToInt(ScoreRed),blueWon,Overtime?"（加时）":"");
            for(int i=0;i<Run.LocalHumanCount();i++)
            {
                var h=Humans[i];if(h==null)continue;
                Run.HumanKills[i]+=h.Kills;Run.HumanDeaths[i]+=h.Deaths;Run.HumanDamage[i]+=h.DamageDealt;Run.HumanHealing[i]+=h.HealingDone;
                Run.HumanAssists[i]+=h.Assists;Run.HumanFirstBloods[i]+=h.FirstBloods;Run.HumanMultikills[i]+=h.Multikills;
                if(h.BestStreak>Run.HumanBestStreak[i])Run.HumanBestStreak[i]=h.BestStreak;
                Run.HumanObjectiveTime[i]+=h.ObjectiveTime;
            }
            PlayAt(blueWon?"win":"lose",Vector3.zero,1f,1f);
        }
        public void Announce(string text,Color color,float duration=2.8f){Announcement=text;AnnouncementColor=color;AnnouncementUntil=Time.unscaledTime+duration;}
        public void OnBigEvent(HeroActor actor,string ultName)
        {
            Announce((actor.Team==Team.Blue?"蓝方":"红方")+" "+actor.Def.Name+" 释放 "+ultName,actor.Team==Team.Blue?new Color(.55f,.85f,1f):new Color(1f,.65f,.6f),2.6f);
        }
        public void OnUltimateUsed(HeroActor actor){}

        // ---------- Hero physical helpers ----------
        public void ResolveMovement(HeroActor actor,ref Vector3 pos,bool isDash)
        {
            Map.ResolveMove(ref pos,actor.Def.Radius,actor.Def.Height);
            for(int pass=0;pass<2;pass++)
            {
                for(int i=0;i<Barriers.Count;i++)
                {
                    var b=Barriers[i];if(b.Team==actor.Team)continue;
                    if(b.ContainsCircle(pos,actor.Def.Radius))b.ResolveCircle(ref pos,actor.Def.Radius);
                }
                pos.x=Mathf.Clamp(pos.x,-ArcticStationMap.BoundX,ArcticStationMap.BoundX);pos.z=Mathf.Clamp(pos.z,-ArcticStationMap.BoundZ,ArcticStationMap.BoundZ);
            }
        }
        void SeparateHeroes()
        {
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(!a.Alive)continue;
                for(int j=i+1;j<Actors.Count;j++)
                {
                    var b=Actors[j];if(!b.Alive)continue;
                    Vector3 d=b.Position-a.Position;d.y=0;float min=a.Def.Radius+b.Def.Radius;float dist=d.magnitude;
                    if(dist>=min||dist<1e-4f)continue;
                    float push=(min-dist);
                    Vector3 n=d/dist;
                    float wa=a.IsBoss?0.05f:b.IsBoss?0.95f:0.5f;float wb=1f-wa;
                    Vector3 pa=a.Position-n*push*wa;Vector3 pb=b.Position+n*push*wb;
                    ResolveMovement(a,ref pa,false);ResolveMovement(b,ref pb,false);
                    pa.y=a.Position.y;pb.y=b.Position.y;a.Rig.Root.position=pa;b.Rig.Root.position=pb;
                }
            }
        }
        public void PushEnemiesAround(HeroActor center,float radius,float force,HeroActor source)
        {
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(a==source||a.Team==source.Team||!a.Alive)continue;
                Vector3 d=a.Position-center.Position;d.y=0;if(d.magnitude>radius||d.sqrMagnitude<.001f)continue;
                a.AddKnockback(d.normalized*force+Vector3.up*2f);
            }
        }
        // ---------- Ray / LOS queries ----------
        public bool HasCombatLos(HeroActor from,HeroActor to)
        {
            if(from==null||to==null)return false;
            Vector3 a=from.Center,b=to.Center;Vector3 d=b-a;float dist=d.magnitude;if(dist<.05f)return true;
            if(!Map.HasLineOfSight(a,b))return false;
            Vector3 dir=d/dist;
            for(int i=0;i<Barriers.Count;i++)
            {
                var barr=Barriers[i];if(barr.Team==from.Team)continue;
                if(barr.RayHit(a,dir,dist,out float t,out _,out _)&&t<dist-.1f)return false;
            }
            return true;
        }
        public bool BlockedByEnemyBarrier(HeroActor actor,Vector3 from,Vector3 to)
        {
            Vector3 d=to-from;d.y=0;float dist=d.magnitude;if(dist<.05f)return false;Vector3 dir=d/dist;Vector3 o=new Vector3(from.x,.9f,from.z);
            for(int i=0;i<Barriers.Count;i++)
            {
                var barr=Barriers[i];if(barr.Team==actor.Team)continue;
                if(barr.RayHit(o,dir,dist,out float t,out _,out _)&&t>=0f&&t<dist-.05f)return true;
            }
            return false;
        }
        static bool RayCylinder(Vector3 origin,Vector3 dir,Vector3 basePos,float radius,float height,out float tHit)
        {
            tHit=0f;
            float ox=origin.x-basePos.x,oz=origin.z-basePos.z;
            float a=dir.x*dir.x+dir.z*dir.z;if(a<1e-7f)return false;
            float b=2f*(ox*dir.x+oz*dir.z);float c=ox*ox+oz*oz-radius*radius;
            float disc=b*b-4f*a*c;if(disc<0f)return false;
            float sq=Mathf.Sqrt(disc);float t=(-b-sq)/(2f*a);if(t<0f)t=(-b+sq)/(2f*a);
            if(t<0f)return false;
            float y=origin.y+dir.y*t;
            if(y<basePos.y+.05f||y>basePos.y+height+.05f)return false;
            tHit=t;return true;
        }
        public void Hitscan(HeroActor shooter,Vector3 origin,Vector3 dir,float maxDist,out HeroActor hitActor,out Vector3 hitPoint,out Barrier hitBarrier,out float hitDist)
        {
            hitActor=null;hitBarrier=null;dir.Normalize();
            float best=maxDist;Vector3 bestPoint=origin+dir*maxDist;bool found=false;
            if(Map.RaycastWorld(origin,dir,maxDist,out float wd,out _)&&wd<best){best=wd;bestPoint=origin+dir*wd;found=true;}
            for(int i=0;i<Barriers.Count;i++)
            {
                var b=Barriers[i];if(b.Team==shooter.Team)continue;
                if(b.RayHit(origin,dir,best,out float t,out Vector3 p,out _)&&t>=0f&&t<best){best=t;bestPoint=p;hitBarrier=b;found=true;}
            }
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(a.Team==shooter.Team||!a.Alive||a.Untargetable)continue;
                if(RayCylinder(origin,dir,a.Position,a.Def.Radius*1.02f,a.Def.Height,out float t)&&t>=0f&&t<best-0.02f){best=t;hitActor=a;bestPoint=origin+dir*t;hitBarrier=null;found=true;}
            }
            hitDist=found?best:maxDist;hitPoint=bestPoint;
        }
        public HeroActor FindBeamTarget(HeroActor source,Vector3 origin,Vector3 dir,float range,out Vector3 hitPoint)
        {
            dir.Normalize();HeroActor best=null;float bestScore=999f;float maxAngle=5.5f;
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(a==source||!a.Alive||a.Untargetable)continue;
                Vector3 to=a.Center-origin;float dist=to.magnitude;if(dist>range||dist<.1f)continue;
                float ang=Vector3.Angle(dir,to);
                if(ang>maxAngle)continue;
                if(!HasBeamLine(source,origin,a.Center))continue;
                bool ally=a.Team==source.Team;
                // A friendly at full health is only preferred when the reticle is very close to them.
                float score=ang+(ally?(a.HealthFraction>.99f?2.4f:0f):.35f);
                if(score<bestScore){bestScore=score;best=a;}
            }
            if(best!=null){hitPoint=best.Center;return best;}
            // No target: trace to world / enemy barrier.
            float bestD=range;Vector3 point=origin+dir*range;
            if(Map.RaycastWorld(origin,dir,range,out float wd,out _)&&wd<bestD){bestD=wd;point=origin+dir*wd;}
            for(int i=0;i<Barriers.Count;i++)
            {
                var b=Barriers[i];if(b.Team==source.Team)continue;
                if(b.RayHit(origin,dir,bestD,out float t,out Vector3 p,out _)&&t>=0f&&t<bestD){bestD=t;point=p;}
            }
            hitPoint=point;return null;
        }
        bool HasBeamLine(HeroActor source,Vector3 from,Vector3 to)
        {
            Vector3 d=to-from;float dist=d.magnitude;if(dist<.05f)return true;Vector3 dir=d/dist;
            if(!Map.HasLineOfSight(from,to))return false;
            for(int i=0;i<Barriers.Count;i++)
            {
                var b=Barriers[i];if(b.Team==source.Team)continue;
                if(b.RayHit(from,dir,dist,out float t,out _,out _)&&t<dist-.08f)return false;
            }
            return true;
        }
        public Vector3 ComputeAimPoint(HeroActor shooter,HeroCommand cmd,float minDist,float maxDist,Vector3? originOverride=null,Vector3? dirOverride=null)
        {
            Vector3 origin=originOverride??(cmd.HasRay?cmd.AimOrigin:shooter.Center);
            Vector3 dir=(dirOverride??(cmd.HasRay?cmd.AimDir:FollowCameraMath.LookDirection(shooter.AimYaw,shooter.AimPitch))).normalized;
            float dist=maxDist;
            if(Map.RaycastWorld(origin,dir,maxDist,out float wd,out _)&&wd<dist)dist=wd;
            // Stop on enemy teammates too, so rockets land where the crosshair rests.
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(a==shooter||a.Team==shooter.Team||!a.Alive||a.Untargetable)continue;
                if(RayCylinder(origin,dir,a.Position,a.Def.Radius*1.1f,a.Def.Height,out float t)&&t>=0f&&t<dist)dist=t;
            }
            Vector3 p=origin+dir*dist;p.y=0f;
            Vector3 flat=new Vector3(p.x-shooter.Position.x,0,p.z-shooter.Position.z);
            if(flat.magnitude<minDist){Vector3 f=FollowCameraMath.FlatForward(shooter.AimYaw);p=new Vector3(shooter.Position.x+f.x*minDist,0,shooter.Position.z+f.z*minDist);}
            p.x=Mathf.Clamp(p.x,-ArcticStationMap.BoundX+1f,ArcticStationMap.BoundX-1f);p.z=Mathf.Clamp(p.z,-ArcticStationMap.BoundZ+1f,ArcticStationMap.BoundZ-1f);
            if(Map.IsInsideObstacle(p.x,p.z,.4f))
            {
                Vector3 start=new Vector3(shooter.Position.x,0,shooter.Position.z);
                for(int k=0;k<10;k++){Vector3 c=Vector3.Lerp(p,start,(k+1)/11f);c.y=0;if(!Map.IsInsideObstacle(c.x,c.z,.4f)){p=c;break;}}
            }
            return p;
        }
        public HeroActor NearestEnemy(HeroActor around,HeroActor asker,float maxDist,bool requireLos)
        {
            HeroActor best=null;float bd=maxDist;
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(a==null||a.Team==asker.Team||!a.Alive||a.Untargetable)continue;
                float d=Vector3.Distance(around.Position,a.Position);
                if(d>bd)continue;
                if(requireLos&&!HasCombatLos(asker,a))continue;
                bd=d;best=a;
            }
            return best;
        }
        // ---------- Feedback ----------
        public void PlayAt(string clip,Vector3 pos,float volume=1f,float pitch=1f)
        {
            if(Sound==null)return;
            float pan=Mathf.Clamp(pos.x/24f*.55f,-.65f,.65f);
            Sound.Play(clip,volume,pitch,pan);
        }
        public void AddCameraShake(Vector3 pos,float amount,float radius)
        {
            if(ShakeHandler!=null)ShakeHandler(pos,amount,radius);
        }
        public void Shake(Vector3 pos,float amount,float radius)=>AddCameraShake(pos,amount,radius);
        public void OnRecoilKick(HeroActor actor,float pitch,float yaw){if(actor!=null&&RecoilHandler!=null)RecoilHandler(actor,pitch,yaw);}
        public bool FindAimAssistTarget(HeroActor shooter,Vector3 camPos,Vector3 camForward,out Vector3 point)
        {
            point=Vector3.zero;if(shooter==null)return false;
            HeroActor best=null;float bestAngle=9.5f;
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(a.Team==shooter.Team||!a.Alive||a.Untargetable)continue;
                Vector3 to=a.Center-camPos;float d=to.magnitude;if(d>58f||d<1.2f)continue;
                float ang=Vector3.Angle(camForward,to);
                if(ang>bestAngle)continue;
                if(!HasCombatLos(shooter,a))continue;
                bestAngle=ang;best=a;point=a.Center;
            }
            return best!=null;
        }
        public void OnWeaponFired(HeroActor actor){}
        public void OnDamageApplied(HeroActor attacker,HeroActor victim,float dealt,bool crit)
        {
            if(attacker!=null&&attacker.IsHuman&&attacker.PlayerIndex>=0&&attacker.PlayerIndex<2)
                Hitmarkers[attacker.PlayerIndex]=new HitMarkerInfo{Time=Now,Kill=false,Crit=crit};
            if(victim!=null&&victim.IsHuman&&victim.PlayerIndex>=0&&victim.PlayerIndex<2)
                DamageFlashUntil[victim.PlayerIndex]=Time.unscaledTime+.3f;
            if(victim!=null&&dealt>2f&&!victim.IsBoss)FrontlineVfx.DamageSpark(victim.Center+UnityEngine.Random.insideUnitSphere*.35f,new Color(1f,.85f,.6f),UnityEngine.Random.onUnitSphere);
        }
        public void OnKill(HeroActor killer,HeroActor victim)
        {
            victim.CreditAssists(killer);
            if(killer!=null&&killer!=victim)
            {
                killer.OnKill(victim);
                if(killer.Team==Team.Blue)TotalKillsBlue++;else TotalKillsRed++;
                if(!victim.IsBoss)
                {
                    if(!FirstBloodDone)
                    {
                        FirstBloodDone=true;RoundFirstBloodTeam=(int)killer.Team;killer.FirstBloods++;
                        Announce(killer.DisplayName+" 拿下首杀！",FrontlineDefs.TeamColor(killer.Team),2.4f);
                        PlayAt("kill",killer.Center,.9f,1.25f);
                    }
                    if(killer.MultiKillChain>=2)
                    {
                        Announce(killer.DisplayName+" "+FrontlineDefs.MultiKillLabel(killer.MultiKillChain)+"！",killer.Team==Team.Blue?new Color(.62f,.9f,1f):new Color(1f,.72f,.62f),2.2f);
                        PlayAt("kill",killer.Center,.95f,1f+Mathf.Min(killer.MultiKillChain,5)*.06f);
                    }
                    else if(killer.CurrentStreak==3||killer.CurrentStreak==5)
                    {
                        Announce(killer.DisplayName+(killer.CurrentStreak==3?" 三连杀 · 势不可挡！":" 五连杀 · 无人能挡！"),killer.Team==Team.Blue?new Color(.62f,.9f,1f):new Color(1f,.72f,.62f),2.2f);
                    }
                }
            }
            if(killer!=null&&killer.IsHuman&&killer.PlayerIndex>=0&&killer.PlayerIndex<2)
                Hitmarkers[killer.PlayerIndex]=new HitMarkerInfo{Time=Now,Kill=true,Crit=false};
            if(victim.IsHuman&&victim.PlayerIndex>=0&&victim.PlayerIndex<2)DamageFlashUntil[victim.PlayerIndex]=Time.unscaledTime+.5f;
            string feedTag=victim.IsBoss?"击杀首领":(killer!=null&&killer.MultiKillChain>=2?FrontlineDefs.MultiKillLabel(killer.MultiKillChain):"击败");
            Feed.Insert(0,new FeedEntry{Killer=killer!=null?killer.DisplayName:"环境",Victim=victim.DisplayName,Tag=feedTag,KillerColor=FrontlineDefs.TeamColor(killer!=null?killer.Team:Team.Blue),VictimColor=FrontlineDefs.TeamColor(victim.Team),Time=Time.unscaledTime,Crit=false});
            if(Feed.Count>6)Feed.RemoveAt(Feed.Count-1);
            AddCameraShake(victim.Position,.3f,16f);
            if(victim.IsBoss)
            {
                ScoreBlue=Mathf.Min(100f,ScoreBlue+30f);
                Announce("冰渊巨像被击破！蓝队控制度 +30%",new Color(1f,.85f,.4f),3.2f);
                PlayAt("explosion",victim.Center,1.2f,.6f);
                for(int i=0;i<3;i++)SpawnPickup((PickupType)(i%7),victim.Position+new Vector3((i-1)*2.2f,0,(i-1)*1.2f));
            }
            else if(ModDef.Id==RoundModifier.EliteHunt&&victim.Team==Team.Red&&UnityEngine.Random.value<.4f)SpawnPickup((PickupType)UnityEngine.Random.Range(0,7),victim.Position);
            if(victim.Team==Team.Red&&ModDef.EnemyHpScale>1.05f&&!victim.IsBoss&&UnityEngine.Random.value<.22f)SpawnPickup((PickupType)UnityEngine.Random.Range(0,7),victim.Position);
            SpawnSoul(victim);
        }
        public void OnRevived(HeroActor actor,bool byUlt)
        {
            if(byUlt)PlayAt("revive",actor.Center,1f,1.05f);
            else PlayAt("revive",actor.Center,.85f,1f);
            if(actor.IsHuman)Hitmarkers[actor.PlayerIndex]=default(HitMarkerInfo);
        }
        void UpdateFeed()
        {
            for(int i=Feed.Count-1;i>=0;i--)if(Time.unscaledTime-Feed[i].Time>5.5f)Feed.RemoveAt(i);
        }
        // ---------- Soulbloom (Naraka-inspired revive) ----------
        public void SpawnSoul(HeroActor actor)
        {
            if(actor.IsBoss)return;
            RemoveSoulFor(actor);
            var go=new GameObject("Soulbloom");go.transform.SetParent(TransientRoot,false);go.transform.position=new Vector3(actor.Position.x,0,actor.Position.z);
            Color c=Color.Lerp(FrontlineDefs.TeamColor(actor.Team),new Color(.6f,1f,.95f),.55f);
            var core=go.AddComponent<MeshFilter>();core.sharedMesh=PbrArt.Torus(.28f,.035f,24,7);
            var cr=go.AddComponent<MeshRenderer>();cr.sharedMaterial=PbrArt.FxTex("soul",null,c,2.2f);cr.shadowCastingMode=ShadowCastingMode.Off;cr.receiveShadows=false;
            go.transform.localPosition=new Vector3(go.transform.position.x,.55f,go.transform.position.z);go.transform.localRotation=Quaternion.Euler(22,0,14);
            var ringT=new GameObject("SoulBeam").transform;ringT.SetParent(go.transform,false);ringT.localPosition=new Vector3(0,.25f,0);
            var mf=ringT.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.GroundQuad(1.9f,1.9f);
            var mr=ringT.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=PbrArt.Aura(c,1.5f,3,.6f,1.2f,.8f);mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            ringT.localPosition=new Vector3(0,-.5f,0);ringT.localRotation=Quaternion.identity;
            for(int k=0;k<2;k++)
            {
                var beamGo=new GameObject("SoulColumn");beamGo.transform.SetParent(go.transform,false);beamGo.transform.localRotation=Quaternion.Euler(0,k*90f,0);beamGo.transform.localScale=new Vector3(1,1,1);
                var bmf=beamGo.AddComponent<MeshFilter>();bmf.sharedMesh=PbrArt.Panel(1.5f,3.2f,0,1,1);
                var bmr=beamGo.AddComponent<MeshRenderer>();bmr.sharedMaterial=PbrArt.Aura(c,.85f,1,.7f,1.4f,.7f);bmr.shadowCastingMode=ShadowCastingMode.Off;bmr.receiveShadows=false;
                beamGo.transform.localPosition=new Vector3(0,1.55f,0);
            }
            var soul=new SoulItem{Actor=actor,Pos=actor.Position,Until=actor.SoulUntil,Go=go,T=go.transform,RingT=ringT};
            Souls.Add(soul);
            FrontlineVfx.Ring(actor.Position,1.5f,c,.5f,.2f,false);
        }
        void RemoveSoulFor(HeroActor actor)
        {
            for(int i=Souls.Count-1;i>=0;i--)if(Souls[i].Actor==actor){if(Souls[i].Go!=null)UnityEngine.Object.Destroy(Souls[i].Go);Souls.RemoveAt(i);}
        }
        void UpdateSouls(float dt)
        {
            for(int i=Souls.Count-1;i>=0;i--)
            {
                var s=Souls[i];
                if(s.Actor.Alive||!s.Actor.SoulAvailable||Now>=s.Until)
                {
                    if(Now>=s.Until)s.Actor.SoulAvailable=false;
                    if(s.Go!=null)UnityEngine.Object.Destroy(s.Go);Souls.RemoveAt(i);continue;
                }
                if(s.T!=null){s.T.Rotate(0,42f*dt,0,Space.World);float bob=Mathf.Sin(Now*3.1f+i)*.08f;s.T.position=new Vector3(s.Pos.x,.6f+bob,s.Pos.z);}
                // Living allies standing near the soul revive faster.
                bool anyReviver=false;float bestSpeed=0f;
                for(int k=0;k<Actors.Count;k++)
                {
                    var a=Actors[k];if(a.Team!=s.Actor.Team||!a.Alive||a==s.Actor)continue;
                    Vector2 d=new Vector2(a.Position.x-s.Pos.x,a.Position.z-s.Pos.z);
                    if(d.magnitude<=Roguelike.ReviveInteractRadius){anyReviver=true;float sp=a.HasPerk(AugId.FieldMedic)?1.5f:1f;if(sp>bestSpeed)bestSpeed=sp;}
                }
                if(anyReviver)
                {
                    s.Actor.ReviveProgress+=dt*bestSpeed;
                    if(UnityEngine.Random.value<dt*6f)FrontlineVfx.HealPulse(s.Pos+Vector3.up*.5f,new Color(.6f,1f,.9f));
                    if(s.Actor.ReviveProgress>=Roguelike.ReviveTime)
                    {
                        var a=s.Actor;float frac=Roguelike.ReviveHealthFraction(a.HasPerk(AugId.RiftBlessing)?1:0);
                        a.Revive(new Vector3(s.Pos.x,0,s.Pos.z),frac,1.3f,false);
                        if(s.Go!=null)UnityEngine.Object.Destroy(s.Go);Souls.RemoveAt(i);
                    }
                }
                else s.Actor.ReviveProgress=Mathf.Max(0f,s.Actor.ReviveProgress-dt*.8f);
            }
        }
        // ---------- Barrier ----------
        public Barrier DeployBarrier(HeroActor owner,Vector3 pos,float yaw)
        {
            for(int i=Barriers.Count-1;i>=0;i--)if(Barriers[i].Owner==owner)DestroyBarrier(Barriers[i]);
            pos.y=0;pos.x=Mathf.Clamp(pos.x,-ArcticStationMap.BoundX+1f,ArcticStationMap.BoundX-1f);pos.z=Mathf.Clamp(pos.z,-ArcticStationMap.BoundZ+1f,ArcticStationMap.BoundZ-1f);
            if(Map.IsInsideObstacle(pos.x,pos.z,.6f))
            {
                Vector3 back=(owner.Position-pos);back.y=0;float len=back.magnitude;if(len>0.01f)pos+=back/len*Mathf.Min(len,1.8f);
            }
            var b=new Barrier{Match=this,Owner=owner,Team=owner.Team,Pos=pos,Yaw=yaw,ExpireAt=Now+FrontlineDefs.BulwarkBarrierLife,BaseColor=owner.Team==Team.Blue?new Color(.16f,.55f,1f):new Color(1f,.32f,.28f)};
            b.SetupAngle();
            b.Go=new GameObject("AegisBarrier");b.T=b.Go.transform;b.T.SetParent(TransientRoot,false);
            b.T.position=new Vector3(pos.x,b.Height*.5f-.08f,pos.z);b.T.rotation=Quaternion.Euler(0,yaw,0);
            var mf=b.Go.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.Panel(b.HalfWidth*2f,b.Height,.35f,10,2);
            var mr=b.Go.AddComponent<MeshRenderer>();b.Mat=PbrArt.Holo(b.BaseColor,1.1f);LocalMats.Add(b.Mat);b.Mat.SetFloat("_Flash",0f);
            mr.sharedMaterial=b.Mat;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            // Emitter posts on both sides.
            for(int s=-1;s<=1;s+=2)
            {
                var post=new GameObject("BarrierEmitter");post.transform.SetParent(b.T,false);post.transform.localPosition=new Vector3(s*(b.HalfWidth-.2f),-b.Height*.5f+.2f,.06f);
                var pmf=post.AddComponent<MeshFilter>();pmf.sharedMesh=PbrArt.RoundBox(new Vector3(.18f,.5f,.24f),.05f,2);
                var pmr=post.AddComponent<MeshRenderer>();pmr.sharedMaterial=PbrArt.Steel(true);pmr.shadowCastingMode=ShadowCastingMode.On;
            }
            Barriers.Add(b);
            FrontlineVfx.Ring(pos,2.9f,b.BaseColor,.45f,.25f,false);
            return b;
        }
        public void DestroyBarrier(Barrier b)
        {
            if(b==null||!Barriers.Remove(b))return;
            if(b.Go!=null)UnityEngine.Object.Destroy(b.Go);
            if(b.Mat!=null){LocalMats.Remove(b.Mat);UnityEngine.Object.Destroy(b.Mat);}
            FrontlineVfx.Ring(b.Pos,3.2f,b.BaseColor,.45f,.2f,false);
            FrontlineVfx.Burst(new Vector3(b.Pos.x,1.2f,b.Pos.z),b.BaseColor,12,5f,.3f,.55f);
            PlayAt("barrier",new Vector3(b.Pos.x,1f,b.Pos.z),.7f,.7f);
        }
        void UpdateBarriers(float dt)
        {
            for(int i=Barriers.Count-1;i>=0;i--)
            {
                var b=Barriers[i];
                if(Now>=b.ExpireAt){DestroyBarrier(b);continue;}
                b.Flash=Mathf.Max(0f,b.Flash-dt*4.5f);
                if(b.Mat!=null)b.Mat.SetFloat("_Flash",b.Flash*.9f);
                float rem=Mathf.Clamp01(b.Hp/FrontlineDefs.BulwarkBarrierHp);
                if(b.Mat!=null&&b.Flash<.05f)b.Mat.SetFloat("_Alpha",Mathf.Lerp(.55f,1.1f,rem));
            }
        }
        // ---------- Projectiles ----------
        public Projectile SpawnPulse(HeroActor owner,Vector3 pos,Vector3 dir,float speed,float damage,Color boltColor,float critMult,float life,Color trailColor,bool heavy)
        {
            var p=AddProjectile(Projectile.Kind.Bolt,owner,pos,dir.normalized*speed,life,boltColor,trailColor);
            p.Damage=damage;p.CritMult=critMult;p.Radius=heavy?.22f:.14f;p.TrailWidth=heavy?.11f:.085f;p.SplashRadius=0f;
            return p;
        }
        public Projectile SpawnBossBolt(HeroActor owner,Vector3 pos,Vector3 dir,float speed,float damage,float splashMult)
        {
            var p=AddProjectile(Projectile.Kind.BossBolt,owner,pos,dir.normalized*speed,1.7f,new Color(.35f,.85f,1f),new Color(.25f,.7f,1f));
            p.Damage=damage;p.CritMult=1f;p.Radius=.45f;p.TrailWidth=.19f;p.SplashRadius=1.9f;p.SplashFraction=splashMult;
            return p;
        }
        public void SpawnHomingMissile(HeroActor owner,Vector3 pos,Vector3 dir,float damage,bool aimAssist)
        {
            var p=AddProjectile(Projectile.Kind.Homing,owner,pos,dir.normalized*22f,3.2f,new Color(1f,.58f,.2f),new Color(1f,.5f,.18f));
            p.Damage=damage;p.Radius=.22f;p.TrailWidth=.1f;p.SplashRadius=1.8f;p.SplashFraction=.35f;
            p.Target=PickHomingTarget(owner,pos,dir,28f);
        }
        public void SpawnBarrageRocket(HeroActor owner,Vector3 targetPoint)
        {
            Vector3 start=targetPoint+new Vector3(UnityEngine.Random.Range(-3.5f,3.5f),17f,UnityEngine.Random.Range(-2f,2f));
            Vector3 aim=targetPoint+new Vector3(UnityEngine.Random.Range(-.8f,.8f),0.25f,UnityEngine.Random.Range(-.8f,.8f));
            Vector3 dir=(aim-start).normalized;
            var p=AddProjectile(Projectile.Kind.BarrageRocket,owner,start,dir*30f,2.4f,new Color(1f,.55f,.2f),new Color(1f,.5f,.15f));
            p.Damage=30f;p.Radius=.3f;p.TrailWidth=.13f;p.SplashRadius=2.6f;p.SplashFraction=.72f;
        }
        public void SpawnSmartDart(HeroActor owner,Vector3 rayOrigin,Vector3 rayDir)
        {
            Vector3 start=owner.Rig.MuzzlePosition+Vector3.up*.1f;
            var p=AddProjectile(Projectile.Kind.SmartDart,owner,start,rayDir.normalized*34f,1.6f,new Color(.3f,.9f,1f),new Color(.25f,.8f,1f));
            p.Damage=22f;p.Radius=.16f;p.TrailWidth=.07f;
            p.Target=PickHomingTarget(owner,rayOrigin,rayDir,30f);
            PlayAt("caster",start,.4f,1.35f);
        }
        public void SpawnNanoCanister(HeroActor owner,Vector3 from,Vector3 to)
        {
            var p=AddProjectile(Projectile.Kind.NanoCanister,owner,from,Vector3.zero,.56f,new Color(.3f,1f,.82f),new Color(.25f,1f,.8f));
            p.Start=from;p.End=new Vector3(to.x,0f,to.z);p.Duration=.56f;p.Radius=.2f;p.TrailWidth=.07f;p.T=null;
            // Lobbed canister is driven by its age; disable linear velocity.
        }
        HeroActor PickHomingTarget(HeroActor owner,Vector3 origin,Vector3 dir,float maxRange)
        {
            HeroActor best=null;float bestScore=1e9f;dir.Normalize();
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(a.Team==owner.Team||!a.Alive||a.Untargetable)continue;
                if(!HasCombatLos(owner,a))continue;
                Vector3 to=a.Center-origin;float dist=to.magnitude;if(dist>maxRange||dist<.1f)continue;
                float ang=Vector3.Angle(dir,to);
                float score=ang+dist*.8f;
                if(score<bestScore){bestScore=score;best=a;}
            }
            return best;
        }
        Projectile AddProjectile(Projectile.Kind kind,HeroActor owner,Vector3 pos,Vector3 vel,float life,Color color,Color trailColor)
        {
            var p=new Projectile{K=kind,Owner=owner,Team=owner.Team,Pos=pos,Vel=vel,Life=life,Color=color,TrailColor=trailColor};
            p.Go=new GameObject("Proj_"+kind);p.T=p.Go.transform;p.T.SetParent(TransientRoot,false);p.T.position=pos;
            var core=new GameObject("Core");core.transform.SetParent(p.T,false);
            var mf=core.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.Ellipsoid(Vector3.one*(kind==Projectile.Kind.BossBolt?.34f:kind==Projectile.Kind.Homing?.22f:.15f),10,7);
            var mr=core.AddComponent<MeshRenderer>();mr.sharedMaterial=PbrArt.FxTex("proj",null,color,1.75f);mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            if(kind!=Projectile.Kind.NanoCanister)
            {
                p.Trail=core.AddComponent<TrailRenderer>();p.Trail.time=.14f;p.Trail.startWidth=.09f;p.Trail.endWidth=0f;p.Trail.sharedMaterial=PbrArt.LineMat();
                p.Trail.startColor=color*.9f+new Color(.4f,.4f,.4f,1f);p.Trail.endColor=new Color(0,0,0,0);p.Trail.shadowCastingMode=ShadowCastingMode.Off;p.Trail.minVertexDistance=.15f;
            }
            Projectiles.Add(p);return p;
        }
        void KillProjectile(Projectile p)
        {
            p.Dead=true;if(p.Go!=null)UnityEngine.Object.Destroy(p.Go);
        }
        void UpdateProjectiles(float dt)
        {
            for(int i=Projectiles.Count-1;i>=0;i--)
            {
                var p=Projectiles[i];
                if(p.Dead){Projectiles.RemoveAt(i);continue;}
                if(p.Owner==null){KillProjectile(p);Projectiles.RemoveAt(i);continue;}
                p.Age+=dt;
                if(p.Age>=p.Life)
                {
                    if(p.K==Projectile.Kind.Homing||p.K==Projectile.Kind.BarrageRocket)Explode(p,p.Pos,null);
                    else if(p.K==Projectile.Kind.NanoCanister)LandCanister(p);
                    KillProjectile(p);Projectiles.RemoveAt(i);continue;
                }
                if(p.K==Projectile.Kind.NanoCanister)
                {
                    float t=Mathf.Clamp01(p.Age/p.Duration);
                    Vector3 pos=Vector3.Lerp(p.Start,p.End,t);pos.y=Mathf.Lerp(p.Start.y,0.2f,t)+4f*3.2f*t*(1f-t);
                    p.Pos=pos;if(p.T!=null)p.T.position=pos;
                    if(t>=1f){LandCanister(p);KillProjectile(p);Projectiles.RemoveAt(i);}
                    continue;
                }
                if((p.K==Projectile.Kind.Homing||p.K==Projectile.Kind.SmartDart)&&p.Target!=null)
                {
                    if(!p.Target.Alive||p.Target.Untargetable)p.Target=null;
                    else
                    {
                        Vector3 desired=(p.Target.Center-p.Pos).normalized;float speed=p.Vel.magnitude;
                        float turn=(p.K==Projectile.Kind.Homing?4.2f:9f)*dt;
                        Vector3 newDir=Vector3.RotateTowards(p.Vel.normalized,desired,turn,0f);
                        p.Vel=newDir*speed;
                    }
                }
                Vector3 move=p.Vel*dt;float moveDist=move.magnitude;Vector3 dir=move/moveDist;
                // World & barrier hits.
                float bestT=moveDist;
                Vector3 bestPoint=p.Pos+move;bool hitWorld=false,hitBarrier=false;Barrier barrHit=null;HeroActor actorHit=null;
                if(Map.RaycastWorld(p.Pos,dir,moveDist+p.Radius,out float wd,out _)&&wd<=moveDist+p.Radius){bestT=wd;bestPoint=p.Pos+dir*wd;hitWorld=true;}
                for(int b=0;b<Barriers.Count;b++)
                {
                    var barr=Barriers[b];if(barr.Team==p.Team)continue;
                    if(barr.RayHit(p.Pos,dir,Mathf.Min(bestT+ p.Radius,60f),out float bt,out Vector3 bp,out _)&&bt>=0f&&bt<bestT){bestT=bt;bestPoint=bp;hitBarrier=true;barrHit=barr;hitWorld=false;}
                }
                // Actor hits.
                for(int a=0;a<Actors.Count;a++)
                {
                    var act=Actors[a];if(act.Team==p.Team||!act.Alive||act.Untargetable)continue;
                    if(p.K==Projectile.Kind.SmartDart&&p.Target!=null&&act!=p.Target)continue;
                    float rad=act.Def.Radius+p.Radius;
                    // Closest approach of segment p.Pos → p.Pos+move to actor center (3D).
                    Vector3 to=act.Center-p.Pos;float tt=Mathf.Clamp(Vector3.Dot(to,dir),0f,moveDist);Vector3 closest=p.Pos+dir*tt;
                    float dy=closest.y-act.Center.y;
                    if(dy>act.Def.Height*.5f+rad||dy< -act.Def.Height*.5f+ .1f)continue;
                    if((closest-act.Center).sqrMagnitude<=rad*rad)
                    {
                        if(tt<bestT+.2f){bestT=tt;bestPoint=closest;actorHit=act;hitWorld=false;hitBarrier=false;barrHit=null;}
                    }
                }
                if(actorHit!=null)
                {
                    if(p.K==Projectile.Kind.Bolt)
                    {
                        FrontlineVfx.Impact3D(bestPoint,-dir,p.Color,.8f);
                        p.Owner.DealDamage(actorHit,p.Damage,bestPoint,p.CritMult,false,false,false,true,true,false);
                    }
                    else if(p.K==Projectile.Kind.BossBolt){Explode(p,bestPoint,actorHit);}
                    else if(p.K==Projectile.Kind.Homing||p.K==Projectile.Kind.BarrageRocket)Explode(p,bestPoint,actorHit);
                    else if(p.K==Projectile.Kind.SmartDart)
                    {
                        FrontlineVfx.Flash(bestPoint,p.Color,.6f,.12f);
                        p.Owner.DealDamage(actorHit,p.Damage,bestPoint,p.CritMult,false,false,false,true,true,false);
                    }
                    KillProjectile(p);Projectiles.RemoveAt(i);continue;
                }
                if(hitBarrier)
                {
                    if(barrHit!=null&&(p.K==Projectile.Kind.Bolt||p.K==Projectile.Kind.BossBolt))
                    {
                        barrHit.TakeDamage(p.Damage*(p.K==Projectile.Kind.BossBolt?1f:.9f),p.Owner);
                        FrontlineVfx.Impact3D(bestPoint,-dir,p.Color);
                    }
                    else if(p.K==Projectile.Kind.Homing||p.K==Projectile.Kind.BarrageRocket||p.K==Projectile.Kind.BossBolt)Explode(p,bestPoint,null);
                    else if(p.K==Projectile.Kind.SmartDart)FrontlineVfx.Flash(bestPoint,p.Color,.5f,.1f);
                    KillProjectile(p);Projectiles.RemoveAt(i);continue;
                }
                if(hitWorld)
                {
                    FrontlineVfx.Impact3D(bestPoint,-dir,p.Color,p.K==Projectile.Kind.BossBolt?1.4f:1f);
                    if(p.K==Projectile.Kind.Homing||p.K==Projectile.Kind.BarrageRocket||p.K==Projectile.Kind.BossBolt)Explode(p,bestPoint,null);
                    KillProjectile(p);Projectiles.RemoveAt(i);continue;
                }
                p.Pos+=move;if(p.T!=null)p.T.position=p.Pos;
            }
        }
        void LandCanister(Projectile p)
        {
            Vector3 pos=new Vector3(p.End.x,0f,p.End.z);
            FrontlineVfx.Ring(pos,2.2f,new Color(.3f,1f,.85f),.4f,.2f,false);
            FrontlineVfx.Burst(pos+Vector3.up*.4f,new Color(.35f,1f,.85f),10,3.5f,.3f,.6f,"star_04",-.3f);
            SpawnHealField(p.Owner,pos);
            PlayAt("ability",pos,.8f,1.25f);
        }
        void Explode(Projectile p,Vector3 pos,HeroActor direct)
        {
            Vector3 center=new Vector3(pos.x,Mathf.Max(pos.y,.35f),pos.z);
            float radius=p.SplashRadius;
            if(direct!=null&&direct.Alive)
            {
                p.Owner.DealDamage(direct,p.Damage,center,p.K==Projectile.Kind.Homing?1.15f:1f,false,false,false,true,true,false);
            }
            if(radius>0.05f)
            {
                for(int i=0;i<Actors.Count;i++)
                {
                    var a=Actors[i];if(a==direct||a.Team==p.Team||!a.Alive||a.Untargetable)continue;
                    float d=Vector3.Distance(new Vector3(a.Position.x,a.Position.y+a.Def.Height*.4f,a.Position.z),center);
                    if(d<=radius+a.Def.Radius*.5f)
                    {
                        float fall=Mathf.Lerp(1f,.45f,Mathf.Clamp01(d/Mathf.Max(.1f,radius)));
                        p.Owner.DealDamage(a,p.Damage*p.SplashFraction*fall,a.Center,1f,true,false,false,false,true,false);
                    }
                }
            }
            Color c=p.K==Projectile.Kind.BossBolt?new Color(.35f,.82f,1f):new Color(1f,.55f,.2f);
            FrontlineVfx.Explosion(center,Mathf.Max(1.5f,radius*1.15f),c,p.K==Projectile.Kind.BarrageRocket?.85f:1f);
            PlayAt("explosion",center,p.K==Projectile.Kind.BarrageRocket?.62f:.78f,UnityEngine.Random.Range(.9f,1.1f));
            AddCameraShake(center,.3f,14f);
        }
        // ---------- Heal fields ----------
        public HealFieldItem SpawnHealField(HeroActor owner,Vector3 pos)
        {
            var f=new HealFieldItem{Owner=owner,Pos=new Vector3(pos.x,0,pos.z),ExpireAt=Now+FrontlineDefs.NanoFieldLife};
            f.Go=new GameObject("NanoField");f.Go.transform.SetParent(TransientRoot,false);f.Go.transform.position=new Vector3(pos.x,.07f,pos.z);
            Color c=new Color(.25f,1f,.82f);
            var ringGo=new GameObject("FieldRing");ringGo.transform.SetParent(f.Go.transform,false);ringGo.transform.localScale=new Vector3(f.Radius*2.56f,1,f.Radius*2.56f);
            var mf=ringGo.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.GroundQuad(1f,1f);
            var mr=ringGo.AddComponent<MeshRenderer>();mr.sharedMaterial=PbrArt.Aura(c,2.2f,3,.55f,1.2f,.7f);mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            var fillGo=new GameObject("FieldFill");fillGo.transform.SetParent(f.Go.transform,false);fillGo.transform.localScale=new Vector3(f.Radius*2.2f,1,f.Radius*2.2f);
            var fmf=fillGo.AddComponent<MeshFilter>();fmf.sharedMesh=PbrArt.GroundQuad(1f,1f);
            var fmr=fillGo.AddComponent<MeshRenderer>();fmr.sharedMaterial=PbrArt.Aura(c,.5f,0,.9f,1.3f,.4f);fmr.shadowCastingMode=ShadowCastingMode.Off;fmr.receiveShadows=false;
            for(int k=0;k<2;k++)
            {
                var beam=new GameObject("FieldBeam");beam.transform.SetParent(f.Go.transform,false);beam.transform.localRotation=Quaternion.Euler(0,k*90f,0);
                var bmf=beam.AddComponent<MeshFilter>();bmf.sharedMesh=PbrArt.Panel(f.Radius*1.4f,3.4f,0,1,1);
                var bmr=beam.AddComponent<MeshRenderer>();bmr.sharedMaterial=PbrArt.Aura(c,.5f,1,.7f,1.5f,.6f);bmr.shadowCastingMode=ShadowCastingMode.Off;
                beam.transform.localPosition=new Vector3(0,1.7f,0);
            }
            f.RingT=ringGo.transform;
            HealFields.Add(f);return f;
        }
        void UpdateHealFields(float dt)
        {
            for(int i=HealFields.Count-1;i>=0;i--)
            {
                var f=HealFields[i];
                if(Now>=f.ExpireAt){if(f.Go!=null)UnityEngine.Object.Destroy(f.Go);HealFields.RemoveAt(i);continue;}
                if(f.RingT!=null){float p=1f+.035f*Mathf.Sin(Now*4.5f+i);f.RingT.localScale=new Vector3(f.Radius*2.56f*p,1,f.Radius*2.56f*p);}
                for(int a=0;a<Actors.Count;a++)
                {
                    var act=Actors[a];if(act.Team!=f.Owner.Team||!act.Alive)continue;
                    Vector2 d=new Vector2(act.Position.x-f.Pos.x,act.Position.z-f.Pos.z);
                    if(d.magnitude>f.Radius)continue;
                    if(act.Health+act.Armor<act.MaxHealth+act.MaxArmor)
                    {
                        f.Owner.Heal(act,FrontlineDefs.NanoHealPerSecond*dt,true);
                        if(act.IsHuman&&act.PlayerIndex>=0&&act.PlayerIndex<2)HealFlashUntil[act.PlayerIndex]=Time.unscaledTime+.25f;
                    }
                }
                if(Now>=f.NextPulse){f.NextPulse=Now+.75f;FrontlineVfx.HealPulse(f.Pos+new Vector3(UnityEngine.Random.Range(-2f,2f),0,UnityEngine.Random.Range(-2f,2f)),new Color(.4f,1f,.85f));}
            }
        }
        // ---------- Supply drops / pickups ----------
        public void SpawnPickup(PickupType type,Vector3 near)
        {
            for(int k=0;k<24;k++)
            {
                Vector2 r=UnityEngine.Random.insideUnitCircle;
                float x=Mathf.Clamp(near.x+r.x*10f,-18f,18f),z=Mathf.Clamp(near.z+r.y*10f,-26f,26f);
                if(Map.IsInsideObstacle(x,z,1.1f))continue;
                SpawnPickupAt(type,x,z);return;
            }
            // Fallback near centre-side.
            SpawnPickupAt(type,near.x,near.z);
        }
        void SpawnPickupAt(PickupType type,float x,float z)
        {
            Vector3 p=new Vector3(x,0,z);
            var item=new PickupItem{Type=type,Pos=p,Age=0f};
            item.Go=new GameObject("SupplyDrop_"+type);item.T=item.Go.transform;item.T.SetParent(TransientRoot,false);item.T.position=new Vector3(p.x,5.5f,p.z);
            Color c=Roguelike.PickupColors[(int)type];
            var crateMat=PbrArt.Pbr(Color.Lerp(c,new Color(.2f,.22f,.25f),.55f),.55f,.55f,0,0,.6f,c,5f,.15f,.15f);
            var cratePrefab=GardenArt.Prefab("SupplyCrate");
            if(cratePrefab!=null)
            {
                var crateModel=UnityEngine.Object.Instantiate(cratePrefab,item.T);
                crateModel.name="Crate";
                crateModel.transform.localPosition=new Vector3(0f,-.52f,0f);
                crateModel.transform.localRotation=Quaternion.Euler(0,45,0);
                crateModel.transform.localScale=Vector3.one*.62f;
            }
            else
            {
                var crate=new GameObject("Crate");crate.transform.SetParent(item.T,false);
                var mf=crate.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.RoundBox(new Vector3(.8f,.55f,.8f),.08f,3);
                var mr=crate.AddComponent<MeshRenderer>();mr.sharedMaterial=crateMat;
                crate.transform.localRotation=Quaternion.Euler(0,45,0);
            }
            var band=new GameObject("Band");band.transform.SetParent(item.T,false);
            var bmf=band.AddComponent<MeshFilter>();bmf.sharedMesh=PbrArt.RoundBox(new Vector3(.86f,.12f,.86f),.04f,2);
            var bmr=band.AddComponent<MeshRenderer>();bmr.sharedMaterial=PbrArt.FxTex("pickupband_"+type,null,c,2.4f);bmr.shadowCastingMode=ShadowCastingMode.Off;band.transform.localRotation=Quaternion.Euler(0,45,0);band.transform.localScale=new Vector3(1.12f,.55f,1.12f);
            for(int k=0;k<2;k++)
            {
                var beam=new GameObject("Beacon");beam.transform.SetParent(item.T,false);beam.transform.localRotation=Quaternion.Euler(0,k*90f,0);
                var beamMf=beam.AddComponent<MeshFilter>();beamMf.sharedMesh=PbrArt.Panel(1.3f,4.5f,0,1,1);
                var beamMr=beam.AddComponent<MeshRenderer>();beamMr.sharedMaterial=PbrArt.Aura(c,1.1f,1,.65f,1.5f,.8f);beamMr.shadowCastingMode=ShadowCastingMode.Off;beamMr.receiveShadows=false;
                beam.transform.localPosition=new Vector3(0,2.2f,0);
            }
            var ringGo=new GameObject("Ring");ringGo.transform.SetParent(item.T,false);ringGo.transform.localRotation=Quaternion.Euler(90,0,0);
            var rmf=ringGo.AddComponent<MeshFilter>();rmf.sharedMesh=PbrArt.Torus(.72f,.035f,26,7);
            var rmr=ringGo.AddComponent<MeshRenderer>();rmr.sharedMaterial=PbrArt.FxTex("pickupring_"+type,null,c,2.2f);rmr.shadowCastingMode=ShadowCastingMode.Off;
            item.RingT=ringGo.transform;
            Pickups.Add(item);
        }
        void UpdatePickups(float dt)
        {
            if(Now>=nextDropAt)
            {
                int radar=0,gm=0;
                for(int i=0;i<Run.LocalHumanCount();i++){if(Run.HumanPerks[i].Contains(AugId.LootRadar))radar=1;if(Run.HumanPerks[i].Contains(AugId.GrappleMaster))gm=1;}
                nextDropAt=Now+Roguelike.SpawnInterval(ModDef,radar,gm)*UnityEngine.Random.Range(.82f,1.18f);
                if(Pickups.Count<5)SpawnPickup((PickupType)UnityEngine.Random.Range(0,7),new Vector3(UnityEngine.Random.Range(-12f,12f),0,UnityEngine.Random.Range(-12f,12f)));
            }
            for(int i=Pickups.Count-1;i>=0;i--)
            {
                var it=Pickups[i];it.Age+=dt;
                if(it.T!=null)
                {
                    float fallT=Mathf.Clamp01(it.Age/it.FallTime);
                    float y=Mathf.Lerp(5.5f,.55f,fallT*fallT);it.T.position=new Vector3(it.Pos.x,y,it.Pos.z);
                    it.T.Rotate(0,55f*dt,0,Space.World);
                    if(it.RingT!=null)it.RingT.localRotation=Quaternion.Euler(90,it.Age*120f,0);
                    if(it.Age>it.Life-4f)it.T.gameObject.SetActive(Mathf.FloorToInt(it.Age*6f)%2==0);
                }
                if(it.Age<it.FallTime)continue;
                if(it.Age>=it.Life){if(it.Go!=null)UnityEngine.Object.Destroy(it.Go);Pickups.RemoveAt(i);continue;}
                HeroActor picker=null;float best=1e9f;
                for(int a=0;a<Actors.Count;a++)
                {
                    var act=Actors[a];if(!act.Alive||act.IsBoss)continue;
                    float radius=1.45f*(act.HasPerk(AugId.Magnet)?1.8f:1f);
                    float d=new Vector2(act.Position.x-it.Pos.x,act.Position.z-it.Pos.z).magnitude;
                    if(d<=radius&&d<best){best=d;picker=act;}
                }
                if(picker!=null)
                {
                    float scale=picker.HasPerk(AugId.GrappleMaster)?1.5f:1f;
                    picker.ApplyPickup(it.Type,scale,Now);
                    if(picker.IsHuman)
                    {
                        Announce(picker.DisplayName+" 获得 "+Roguelike.PickupNames[(int)it.Type],Roguelike.PickupColors[(int)it.Type],1.8f);
                        if(picker.PlayerIndex>=0&&picker.PlayerIndex<2)HealFlashUntil[picker.PlayerIndex]=Time.unscaledTime+.3f;
                    }
                    if(it.Go!=null)UnityEngine.Object.Destroy(it.Go);Pickups.RemoveAt(i);
                }
            }
        }
        public void StartGrapple(HeroActor actor,float scale)
        {
            Vector3 dir=FollowCameraMath.LookDirection(actor.AimYaw,actor.AimPitch);
            Vector3 target=actor.Position+dir*(13f*Mathf.Max(1f,scale));
            Vector3 flat=new Vector3(target.x-actor.Position.x,0,target.z-actor.Position.z);float dist=Mathf.Min(flat.magnitude,15f);
            if(dist<1f){flat=FollowCameraMath.FlatForward(actor.AimYaw);dist=7f;}
            Vector3 fdir=flat.normalized;
            float dur=Mathf.Clamp(dist/22f,.24f,.55f);
            actor.StartDash(fdir,dist/Mathf.Max(.15f,dur),dur,false);
            actor.AddKnockback(new Vector3(fdir.x*2.5f,3.1f,fdir.z*2.5f));
            actor.InvulnerableUntil=Mathf.Max(actor.InvulnerableUntil,Now+.12f);
            FrontlineVfx.Tracer(actor.Rig.MuzzlePosition,actor.Position+fdir*dist+Vector3.up*2.5f,new Color(.4f,.9f,1f),.07f,.24f);
            FrontlineVfx.Afterimage(actor.Rig.Visual,new Color(.35f,.85f,1f),.28f);
            PlayAt("dash",actor.Center,.8f,1.5f);
        }
        // ---------- Storm (Naraka-inspired shrinking zone) ----------
        void CreateStormVisual()
        {
            if(stormMat==null)
            {
                stormMat=new Material(Shader.Find("BigBattle/HoloShield"));stormMat.SetColor("_Color",new Color(.55f,.35f,1f));stormMat.SetColor("_HexColor",new Color(.85f,.65f,1f)*1.2f);
                stormMat.SetFloat("_Alpha",1.15f);stormMat.SetFloat("_HexScale",20f);stormMat.SetFloat("_ScanSpeed",1.7f);stormMat.SetFloat("_Fresnel",.6f);
                LocalMats.Add(stormMat);
            }
            stormGo=new GameObject("StormWall");stormGo.transform.SetParent(TransientRoot,false);
            var mf=stormGo.AddComponent<MeshFilter>();mf.sharedMesh=PbrArt.Cylinder(1f,1f,1f,72,false);
            stormRenderer=stormGo.AddComponent<MeshRenderer>();stormRenderer.sharedMaterial=stormMat;stormRenderer.shadowCastingMode=ShadowCastingMode.Off;stormRenderer.receiveShadows=false;
        }
        void UpdateStorm(float dt)
        {
            if(ModDef.StormStart<0f)return;
            StormRadius=Roguelike.StormRadius(ModDef,RoundElapsed);
            if(stormGo==null)CreateStormVisual();
            bool visible=StormRadius<39f;
            if(stormRenderer!=null&&stormRenderer.enabled!=visible)stormRenderer.enabled=visible;
            if(visible&&stormGo!=null)
            {
                stormGo.transform.position=new Vector3(0,0,0);stormGo.transform.localScale=new Vector3(StormRadius,17f,StormRadius);
            }
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(!a.Alive)continue;
                if(Roguelike.InStorm(a.Position,StormRadius))
                {
                    ApplyStormDamage(a,12f*dt);
                    if(a.IsHuman&&a.PlayerIndex>=0&&a.PlayerIndex<2&&Time.unscaledTime>=StormWarned){ }
                }
            }
            if(visible&&Now>=nextStormSfx){nextStormSfx=Now+3.5f;PlayAt("storm",Vector3.zero,.5f,1f);}
        }
        public void ApplyStormDamage(HeroActor a,float amount)
        {
            a.ApplyTrueDamage(amount,null);
        }
        // ---------- Control point ----------
        void UpdateCapture(float dt)
        {
            BlueOnPoint=0;RedOnPoint=0;
            for(int i=0;i<Actors.Count;i++)
            {
                var a=Actors[i];if(!a.Alive)continue;
                if(new Vector2(a.Position.x,a.Position.z).magnitude<=FrontlineDefs.PointRadius)
                {
                    if(a.Team==Team.Blue){BlueOnPoint++;a.ObjectiveTime+=dt;}else RedOnPoint++;
                }
            }
            bool justCaptured=FrontlineDefs.StepPoint(dt,BlueOnPoint,RedOnPoint,ref CaptureTeam,ref CaptureProgress,ref PointOwner,out float scoreDelta);
            if(PointOwner==0)ScoreBlue=Mathf.Min(100f,ScoreBlue+scoreDelta);
            else if(PointOwner==1)ScoreRed=Mathf.Min(100f,ScoreRed+scoreDelta);
            if(justCaptured)
            {
                Announce(PointOwner==0?"蓝队占领核心！":"红队占领核心！",PointOwner==0?new Color(.45f,.8f,1f):new Color(1f,.5f,.45f),2.4f);
                PlayAt("go",Vector3.zero,.8f,PointOwner==0?1f:.8f);
                FrontlineVfx.Ring(Vector3.zero,FrontlineDefs.PointRadius,FrontlineDefs.TeamColor(PointOwner),.8f,.05f,false);
            }
            Map.SetPointState(PointOwner,CaptureTeam,CaptureProgress);
        }
        // ---------- Cleanup ----------
        public void Dispose()
        {
            for(int i=0;i<Actors.Count;i++)if(Actors[i]!=null)Actors[i].Cleanup();
            Actors.Clear();BlueTeam.Clear();RedTeam.Clear();Projectiles.Clear();Barriers.Clear();Pickups.Clear();HealFields.Clear();Souls.Clear();
            for(int i=0;i<LocalMats.Count;i++)if(LocalMats[i]!=null)UnityEngine.Object.Destroy(LocalMats[i]);
            LocalMats.Clear();
            if(Root!=null)UnityEngine.Object.Destroy(Root.gameObject);Root=null;
            stormGo=null;stormMat=null;stormRenderer=null;
        }
    }
}
