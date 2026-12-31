using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // One combat hero (local player, AI ally/enemy, or the Warden boss).
    // Original realistic hero-shooter kits + roguelike perks + Naraka-inspired soul revive & storm survival.
    public sealed class HeroActor
    {
        public int ActorId;
        public ControlMatch Match;
        public HeroDef Def;
        public HeroId HeroId;
        public Team Team;
        public bool IsBoss,IsHuman;
        public int PlayerIndex=-1;
        public int SlotIndex=0;
        public string DisplayName;
        public HeroRig Rig;
        public Transform Root=>Rig.Root;
        public HeroBot Bot;
        public HeroCommand BotCommand;public bool BotHasCommand;
        // Aim & motion.
        public float AimYaw,AimPitch,BodyYaw;
        Vector3 horizVel,knockVel;float verticalVel;public bool Grounded=true;int jumpsLeft;
        float speedNorm;float dash01;
        // Health pools.
        public float MaxHealth=200,MaxArmor=0,Health=200,Armor=0,Overshield=0,OvershieldUntil=0;
        public float TotalHealth=>Health+Armor;
        public float PoolTotal=>Health+Armor+Overshield;
        public float HealthFraction=>Mathf.Clamp01(PoolTotal/Mathf.Max(1f,MaxHealth+MaxArmor));
        // Timers & status (all absolute match clock).
        public float Now;
        public bool Alive=true;
        public float DeadAt,RespawnAt,InvulnerableUntil,StunUntil,SlowUntil,SlowFactor=.22f,DeflectUntil,NextThornsAt,NextPhaseRechargeAt,FastHitAt;
        public float LastDamagedAt=-99f,LastHitDealtAt=-99f;
        // Weapon.
        public int Ammo,ShotCounter;
        public bool Reloading;float ReloadStart,ReloadEnd;
        public float NextFireAt,SpreadHeat,Energy=100f,EnergyRegenAt,NextBeamTick,NextBeamSfx;
        public float RecoilVisual;
        LineRenderer BeamLine;Color BeamColor=new Color(.25f,1f,.85f);
        // Abilities.
        public float Cooldown1ReadyAt,Cooldown2ReadyAt;
        public float UltimateCharge;
        public bool UltActive;float UltUntil;
        int castKind;float castStart,castEnd;float castLockUntil;
        // Per-hero state.
        float dashUntil,dashSpeed;Vector3 dashDir;bool dashIsCharge;readonly HashSet<int> dashHits=new HashSet<int>();
        int seekersLeft;float nextSeekerAt;
        int barrageLeft;float nextBarrageAt;
        float pendingNovaAt,pendingAuroraAt;
        float phantomUntil,nextPhantomStrikeAt;int phantomStrikesLeft;
        float bossRageUntil;
        // Perks & buffs.
        readonly bool[] perks=new bool[Roguelike.AugmentCount];
        float rageUntil,hasteUntil,killerUntil;
        public bool UnyieldingUsed;
        float ammoRegenAcc;
        // DoT / burn.
        float burnUntil,nextBurnTick,burnDps;HeroActor burnSource;
        // Soulbloom.
        public bool SoulAvailable;public Vector3 SoulPos;public float SoulUntil,ReviveProgress;
        // Stats.
        public int Kills,Deaths,Assists,FirstBloods,Multikills,BestStreak,CurrentStreak,MaxMultiChain,MultiKillChain;
        public float DamageDealt,HealingDone,ObjectiveTime;public int RespawnSerial;
        float multiWindowUntil;int recentDamagerNext;
        readonly HeroActor[] recentDamagers=new HeroActor[4];readonly float[] recentDamagerAt=new float[4];
        float recalcAcc;

        public Vector3 Position=>Rig.Root.position;
        public Vector3 Center=>Position+Vector3.up*(Def.Height*.55f);
        public Vector3 Head=>Position+Vector3.up*(Def.Height*.88f);
        public bool Untargetable=>!Alive||(Now<InvulnerableUntil)||(HeroId==HeroId.Vesper&&Now<phantomUntil);
        public bool Deflecting=>Now<DeflectUntil&&Alive;
        public float UltThresholdNow=>Roguelike.UltThreshold(HasPerk(AugId.Warlord)?1:0);
        public bool UltReady=>Alive&&!IsBoss&&UltimateCharge>=UltThresholdNow;
        public bool HasPerk(int id)=>id>=0&&id<perks.Length&&perks[id];
        public void DebugAddPerk(int id){if(id<0||id>=perks.Length)return;perks[id]=true;if(id==AugId.PlatedArmor){MaxArmor=Roguelike.EffectiveMaxArmor(Def,1);Armor=MaxArmor;}}
        public void DebugTeleport(float x,float z,float yaw=0f,float y=0f)
        {
            Rig.Root.position=new Vector3(x,y,z);horizVel=Vector3.zero;knockVel=Vector3.zero;verticalVel=0f;Grounded=true;jumpsLeft=1+(HasPerk(AugId.JetBoots)?1:0);
            AimYaw=yaw;BodyYaw=yaw;AimPitch=0f;Rig.Root.rotation=Quaternion.Euler(0,yaw,0);
        }
        public void DebugSetUlt(float v){UltimateCharge=Mathf.Clamp(v,0f,100f);}
        public int DebugPerkCount(){int n=0;for(int i=0;i<perks.Length;i++)if(perks[i])n++;return n;}
        public float CooldownRemaining1=>Mathf.Max(0f,Cooldown1ReadyAt-Now);
        public float CooldownRemaining2=>Mathf.Max(0f,Cooldown2ReadyAt-Now);
        public bool ReloadingNow=>Reloading;
        public float ReloadFraction01=>Reloading?Mathf.Clamp01((Now-ReloadStart)/Mathf.Max(.05f,ReloadEnd-ReloadStart)):0f;
        public float EnergyFraction=>Mathf.Clamp01(Energy/100f);
        public float Cast01Now=>castKind==0?0f:Mathf.Clamp01((Now-castStart)/Mathf.Max(.05f,castEnd-castStart));
        public int CastKindNow=>castKind;
        public bool Casting=>castKind!=0;
        public int MaxAmmoNow=>IsBoss?999:Roguelike.EffectiveMaxAmmo(Def.Ammo,HasPerk(AugId.TwinMag)?1:0);
        public float SpreadNow=>Def.Spread*(1f+SpreadHeat*1.1f);
        public float FireIntervalNow
        {
            get
            {
                float interval=Def.FireInterval;
                if(HasPerk(AugId.Overclock))interval*=.82f;
                if(Now<killerUntil)interval*=.7f;
                if(IsBoss&&Health<MaxHealth*.4f)interval*=.68f;
                return Mathf.Max(.045f,interval);
            }
        }
        public float ReloadTimeNow=>Def.Reload*(HasPerk(AugId.TwinMag)?.8f:1f);
        public float SpeedNow
        {
            get
            {
                float s=Def.Speed;
                if(HasPerk(AugId.FleetFeet))s*=1.15f;
                if(HasPerk(AugId.LoadedDice))s*=1.06f;
                if(HasPerk(AugId.Berserker)&&Health<MaxHealth*.4f)s*=1.12f;
                if(Now<hasteUntil)s*=1.4f;
                if(Now<killerUntil)s*=1.2f;
                if(Now<SlowUntil)s*=(1f-SlowFactor);
                if(Now<bossRageUntil)s*=.45f;
                return Mathf.Max(1.2f,s);
            }
        }
        public bool IsMoving=>horizVel.sqrMagnitude>.5f;
        public int AirJumpsLeft=>jumpsLeft;
        public bool GroundedNow=>Grounded;
        public float VerticalVelocity=>verticalVel;

        public void Init(ControlMatch match,int actorId,HeroId heroId,Team team,bool isHuman,int playerIndex,int slot,string displayName,ICollection<int> perkIds,bool boss=false)
        {
            Match=match;ActorId=actorId;HeroId=heroId;Team=team;IsHuman=isHuman;PlayerIndex=playerIndex;SlotIndex=slot;DisplayName=displayName;IsBoss=boss;
            Def=FrontlineDefs.Get(heroId);
            Rig=HeroRig.Build(match.ActorRoot,heroId);
            for(int i=0;i<perks.Length;i++)perks[i]=false;
            if(perkIds!=null)foreach(int id in perkIds)if(id>=0&&id<perks.Length)perks[id]=true;
            if(IsBoss)for(int i=0;i<perks.Length;i++)perks[i]=false;
            MaxHealth=Def.MaxHealth;MaxArmor=Roguelike.EffectiveMaxArmor(Def,HasPerk(AugId.PlatedArmor)?1:0);
            if(boss)MaxArmor=Def.MaxArmor;
            AimYaw=team==Team.Blue?0f:180f;BodyYaw=AimYaw;AimPitch=4f;
            ResetForSpawn(ArcticStationMap.SpawnPoint(team,slot),Now+2.5f);
            Rig.Root.name=displayName+"_"+heroId;
        }
        public void ResetForSpawn(Vector3 pos,float invulnUntil)
        {
            Now=Match.Now;RespawnSerial++;
            MaxHealth=IsBoss?Def.MaxHealth:Def.MaxHealth;
            MaxArmor=IsBoss?Def.MaxArmor:Roguelike.EffectiveMaxArmor(Def,HasPerk(AugId.PlatedArmor)?1:0);
            Health=MaxHealth;Armor=MaxArmor;Overshield=0;OvershieldUntil=0;
            Alive=true;DeadAt=0;SoulAvailable=false;ReviveProgress=0;RespawnAt=0;
            InvulnerableUntil=invulnUntil;StunUntil=0;SlowUntil=0;DeflectUntil=0;burnUntil=0;NextThornsAt=0;NextPhaseRechargeAt=0;
            horizVel=Vector3.zero;knockVel=Vector3.zero;verticalVel=0;Grounded=true;jumpsLeft=1;speedNorm=0;
            dashUntil=0;dashSpeed=0;dashIsCharge=false;dashHits.Clear();seekersLeft=0;barrageLeft=0;pendingNovaAt=0;pendingAuroraAt=0;
            phantomUntil=0;phantomStrikesLeft=0;bossRageUntil=0;
            castKind=0;castLockUntil=0;UltActive=false;UltUntil=0;RecoilVisual=0;SpreadHeat=0;
            Reloading=false;ReloadStart=0;ReloadEnd=0;NextFireAt=0;NextBeamTick=0;NextBeamSfx=0;
            Ammo=MaxAmmoNow;Energy=100f;EnergyRegenAt=0;
            Cooldown1ReadyAt=0;Cooldown2ReadyAt=0;
            if(!IsBoss){UltimateCharge=0f;UltActive=false;}
            UnyieldingUsed=false;rageUntil=0;hasteUntil=0;killerUntil=0;ammoRegenAcc=0;
            MultiKillChain=0;multiWindowUntil=0f;recentDamagerNext=0;for(int i=0;i<4;i++){recentDamagers[i]=null;recentDamagerAt[i]=0f;}
            if(BeamLine!=null)BeamLine.gameObject.SetActive(false);
            Rig.ResetDeath();Rig.SetVisible(true);
            Rig.Root.position=new Vector3(pos.x,0f,pos.z);BodyYaw=AimYaw;Rig.Root.rotation=Quaternion.Euler(0,BodyYaw,0);
            Rig.Animate(0.001f,0,true,AimPitch,0,0,0,0,false,0,false,0,false);
        }
        public void ResetForRound(Vector3 pos,float invulnUntil,float startingUlt)
        {
            UltimateCharge=IsBoss?0f:startingUlt;
            ResetForSpawn(pos,invulnUntil);
            if(!IsBoss)UltimateCharge=Mathf.Min(100f,startingUlt);
            Rig.SetVisible(true);
        }
        public void Revive(Vector3 pos,float fraction,float invuln,bool byUlt)
        {
            Now=Match.Now;RespawnSerial++;
            Rig.Root.position=new Vector3(pos.x,0f,pos.z);Alive=true;DeadAt=0;SoulAvailable=false;ReviveProgress=0;RespawnAt=0;
            Health=Mathf.Max(1f,MaxHealth*fraction);Armor=Mathf.Max(0f,MaxArmor*fraction);Overshield=0;OvershieldUntil=0;
            if(HasPerk(AugId.RiftBlessing)&&!IsBoss)AddOvershield(80f,Now+5f);
            InvulnerableUntil=Now+invuln;StunUntil=0;SlowUntil=0;DeflectUntil=0;burnUntil=0;CastKindClear();
            verticalVel=0;Grounded=true;horizVel=Vector3.zero;knockVel=Vector3.zero;
            Ammo=MaxAmmoNow;Reloading=false;Energy=100f;EnergyRegenAt=0;Cooldown1ReadyAt=Now;Cooldown2ReadyAt=Now;
            dashUntil=0;phantomUntil=0;pendingNovaAt=0;pendingAuroraAt=0;UltActive=false;UltUntil=0;RecoilVisual=0;SpreadHeat=0;
            Rig.ResetDeath();Rig.SetVisible(true);
            Rig.Root.rotation=Quaternion.Euler(0,BodyYaw,0);
            FrontlineVfx.Ring(Position,1.6f,byUlt?new Color(.35f,1f,.85f):FrontlineDefs.TeamColor(Team),.5f,.2f,true);
            FrontlineVfx.Burst(Center,new Color(.5f,1f,.9f),10,3.6f,.3f,.7f,"star_04",-.2f);
            Match.OnRevived(this,byUlt);
        }
        public void RespawnAtSpawn(Vector3 pos)
        {
            float keepUlt=UltimateCharge;ResetForSpawn(pos,Now+FrontlineDefs.SpawnProtection);UltimateCharge=IsBoss?0f:Mathf.Min(keepUlt,UltimateCharge);
        }
        void CastKindClear(){castKind=0;castLockUntil=0;}
        public bool HasLineOfSightTo(HeroActor other)=>other!=null&&Match.HasCombatLos(this,other);

        // ---------- Main tick ----------
        public void Tick(HeroCommand cmd,float dt)
        {
            Now=Match.Now;
            if(!Alive)
            {
                RecoilVisual=Mathf.Max(0,RecoilVisual-dt*8f);
                Rig.Animate(dt,0,true,0,0,0,0,0,true,Now-DeadAt,false,0,false);
                return;
            }
            if(cmd.HasAim){AimYaw=cmd.AimYaw;AimPitch=Mathf.Clamp(cmd.AimPitch,-55f,45f);}
            BodyYaw=Mathf.MoveTowardsAngle(BodyYaw,AimYaw,Mathf.Max(360f,Def.Speed*140f)*dt);
            Rig.Root.rotation=Quaternion.Euler(0,BodyYaw,0);
            if(IsBoss){TickBoss(cmd,dt);return;}
            CurrentCmd=cmd;
            lastMoveDir=FollowCameraMath.MoveToWorld3(cmd.Move,AimYaw);
            bool stunned=Now<StunUntil;
            // Passive regen / burn / buffs.
            if(Now<burnUntil&&Now>=nextBurnTick)
            {
                nextBurnTick=Now+.25f;
                float dot=burnDps*.25f;
                if(burnSource!=null&&burnSource!=this)burnSource.DealDamage(this,dot,Center,1f,true,true,true,false,false,true);
                else ReceiveDamage(dot,burnSource,false,Center,true,false,true);
                FrontlineVfx.Burst(Center+Random.insideUnitSphere*.4f,new Color(1f,.45f,.1f),2,1.2f,.2f,.4f,"flame_01",-.4f);
            }
            if(HasPerk(AugId.NaniteRepair)&&Now-LastDamagedAt>=3.5f&&Health<MaxHealth)Heal(this,16f*dt,false);
            if(HasPerk(AugId.PhaseShield)&&Now>=NextPhaseRechargeAt&&Now-LastDamagedAt>=5f&&Overshield<60f)
            {
                AddOvershield(60f,Now+3.5f);NextPhaseRechargeAt=Now+8f;FrontlineVfx.Flash(Center,new Color(.4f,.75f,1f),.8f,.2f);
            }
            if(HasPerk(AugId.InfiniteReserve)&&Def.Ammo>0&&!Reloading&&Ammo<MaxAmmoNow)
            {
                ammoRegenAcc+=dt*1f;if(ammoRegenAcc>=1f){int add=(int)ammoRegenAcc;ammoRegenAcc-=add;Ammo=Mathf.Min(MaxAmmoNow,Ammo+add);}
            }
            if(Def.Beam&&HasPerk(AugId.InfiniteReserve)&&Energy<100f&&Now>=EnergyRegenAt)Energy=Mathf.Min(100f,Energy+28f*1.4f*dt);
            AddUlt(FrontlineDefs.UltPassivePerSecond*dt*(HasPerk(AugId.Magnet)?1.5f:1f));
            if(Overshield>0f&&Now>OvershieldUntil)Overshield=Mathf.Max(0f,Overshield-45f*dt);
            RecoilVisual=Mathf.Max(0f,RecoilVisual-dt*9.5f);
            SpreadHeat=Mathf.Max(0f,SpreadHeat-dt*3.2f);
            dash01=Now<dashUntil?1f:Mathf.Max(0f,dash01-dt*5f);
            // Reload completion.
            if(Reloading&&Now>=ReloadEnd){Reloading=false;Ammo=MaxAmmoNow;}
            // Aim ray fallback.
            Vector3 rayOrigin,rayDir;
            if(cmd.HasRay){rayOrigin=cmd.AimOrigin;rayDir=cmd.AimDir.normalized;}
            else{rayOrigin=Center;rayDir=FollowCameraMath.LookDirection(AimYaw,AimPitch);}
            // Abilities.
            if(!stunned&&Now>=castLockUntil&&Now>=DashUntilNow)
            {
                if(cmd.Reload)StartReload();
                if(cmd.Ability1)TryAbility(1);
                if(cmd.Ability2)TryAbility(2);
                if(cmd.Ultimate)TryUltimate();
            }
            // Reload auto if empty.
            if(!Def.Beam&&Ammo<=0&&!Reloading&&Def.Ammo>0&&!stunned&&Now>=castLockUntil)StartReload();
            // Movement.
            Vector3 moveDir=FollowCameraMath.MoveToWorld3(cmd.Move,AimYaw);
            bool altAim=cmd.AltFire&&!Def.Beam&&!IsBoss;
            UpdateMovement(dt,stunned,cmd,moveDir,altAim);
            // Firing & per-hero state.
            if(Def.Beam)UpdateBeam(dt,stunned,cmd.Fire,rayOrigin,rayDir);
            else if(!stunned&&Now>=castLockUntil)TryFire(dt,cmd,rayOrigin,rayDir);
            UpdateHeroEffects(dt,cmd,rayOrigin,rayDir,stunned);
            // Rig pose.
            float reload01=Reloading?ReloadFraction01:0f;
            float c01=castKind!=0?Cast01Now:0f;
            if(castKind!=0&&Now>=castEnd)castKind=0;
            bool ultPose=UltActive&&Now<UltUntil;
            Rig.Animate(dt,Mathf.Clamp01(speedNorm),Grounded,AimPitch,RecoilVisual,reload01,c01,castKind,false,0,stunned,dash01,ultPose);
            if(Now>=invulnFlashCheck){invulnFlashCheck=Now+.4f;if(Now<InvulnerableUntil)FrontlineVfx.Ring(Position,1.1f,FrontlineDefs.TeamColor(Team),.4f,.5f,false);}
        }
        float invulnFlashCheck;
        float DashUntilNow=>dashUntil;
        public float GetDash01=>dash01;

        void UpdateMovement(float dt,bool stunned,HeroCommand cmd,Vector3 moveDir,bool altAim)
        {
            bool dashing=Now<dashUntil;
            if(dashing)
            {
                Vector3 before=Position;
                Vector3 p=Position+dashDir*dashSpeed*dt;
                Match.ResolveMovement(this,ref p,true);
                p.y=Position.y;
                Rig.Root.position=p;
                if(dashIsCharge)
                {
                    // Damage enemies passed during the seismic charge.
                    for(int i=0;i<Match.Actors.Count;i++)
                    {
                        var e=Match.Actors[i];
                        if(e.Team==Team||!e.Alive||dashHits.Contains(e.ActorId))continue;
                        float d=Vector3.Distance(new Vector3(e.Position.x,0,e.Position.z),new Vector3(p.x,0,p.z));
                        if(d<1.65f+e.Def.Radius)
                        {
                            dashHits.Add(e.ActorId);
                            DealDamage(e,35f,e.Center,1f,false,false,false,true,true,false);
                            e.AddKnockback(dashDir*9f+Vector3.up*2.2f);
                            e.ApplyStun(.75f);
                            FrontlineVfx.Explosion(e.Position,1.6f,new Color(1f,.6f,.2f),.8f);
                            Match.PlayAt("explosion",e.Center,.7f,1.25f);
                        }
                    }
                }
                if(Random.value<dt*22f&&HeroId==HeroId.Falcon)FrontlineVfx.Afterimage(Rig.Visual,new Color(.3f,.8f,1f),.25f);
                else if(Random.value<dt*18f&&dashIsCharge)FrontlineVfx.Afterimage(Rig.Visual,new Color(1f,.6f,.2f),.25f);
                if(Now>=dashUntil&&dashIsCharge)FrontlineVfx.Ring(Position,1.8f,new Color(1f,.65f,.25f),.35f,.3f,false);
                horizVel=Vector3.zero;knockVel=Vector3.zero;
                // Gravity still applies.
                ApplyGravity(dt,false);
                speedNorm=1f;
                return;
            }
            float targetSpeed=SpeedNow*(altAim?.64f:1f);
            if(cmd.Move.sqrMagnitude>.02f&&!stunned)
            {
                horizVel=Vector3.Lerp(horizVel,moveDir.normalized*targetSpeed,1f-Mathf.Exp(-dt*18f));
            }
            else horizVel=Vector3.Lerp(horizVel,Vector3.zero,1f-Mathf.Exp(-dt*16f));
            if(stunned){horizVel=Vector3.zero;}
            knockVel=Vector3.Lerp(knockVel,Vector3.zero,1f-Mathf.Exp(-dt*5.5f));
            Vector3 delta=(horizVel+knockVel)*dt;
            Vector3 pos=Position+delta;pos.y=Position.y;
            if(delta.sqrMagnitude>1e-8f){Match.ResolveMovement(this,ref pos,false);Rig.Root.position=new Vector3(pos.x,Position.y,pos.z);}
            // Jump.
            if(cmd.Jump&&!stunned)
            {
                int maxJumps=1+(HasPerk(AugId.JetBoots)?1:0);
                if(Grounded){verticalVel=Def.JumpSpeed;Grounded=false;jumpsLeft=maxJumps-1;Match.PlayAt("ui_move",Position,.3f,1.4f);}
                else if(jumpsLeft>0){verticalVel=Def.JumpSpeed*.92f;jumpsLeft--;FrontlineVfx.Ring(Position,1f,new Color(.7f,.9f,1f),.3f,.3f,false);Match.PlayAt("dash",Position,.3f,1.8f);}
            }
            ApplyGravity(dt,true);
            speedNorm=Mathf.Clamp01((horizVel+knockVel).magnitude/6.2f);
        }
        void ApplyGravity(float dt,bool allowGround)
        {
            Vector3 p=Rig.Root.position;
            if(!Grounded||verticalVel>0f){verticalVel-=17.5f*dt;p.y+=verticalVel*dt;}
            if(p.y<=0f){p.y=0f;if(!Grounded)Match.PlayAt("ui_move",p,.2f,.7f);verticalVel=0f;Grounded=true;jumpsLeft=1+(HasPerk(AugId.JetBoots)?1:0);}
            else Grounded=false;
            Rig.Root.position=p;
        }
        public void AddKnockback(Vector3 impulse)
        {
            if(IsBoss)
            {
                if(!SoulAvailable&&impulse.y>1f)impulse=Vector3.zero;
                knockVel+=new Vector3(impulse.x,0,impulse.z)*.1f;return;
            }
            knockVel+=new Vector3(impulse.x,0,impulse.z);
            if(impulse.y>1.2f&&Grounded){verticalVel=Mathf.Max(verticalVel,Mathf.Min(4.2f,impulse.y));Grounded=false;}
        }
        public void ApplyStun(float seconds){if(IsBoss)return;StunUntil=Mathf.Max(StunUntil,Now+seconds);}
        public void ApplySlow(float amount,float seconds)
        {
            if(IsBoss)return;SlowFactor=Mathf.Clamp01(amount);SlowUntil=Mathf.Max(SlowUntil,Now+seconds);
        }
        public void ApplyBurn(HeroActor source,float totalDamage,float seconds)
        {
            if(IsBoss)return;burnSource=source;burnDps=totalDamage/Mathf.Max(.2f,seconds);burnUntil=Now+seconds;nextBurnTick=Mathf.Min(nextBurnTick<=0?Now:nextBurnTick,Now+.25f);if(nextBurnTick<Now)nextBurnTick=Now+.25f;
        }
        public void AddOvershield(float amount,float until)
        {
            if(IsBoss)return;Overshield=Mathf.Min(320f,Overshield+amount);OvershieldUntil=Mathf.Max(OvershieldUntil,until);
        }

        // ---------- Weapon ----------
        public void StartReload()
        {
            if(Def.Beam||IsBoss||Reloading||Ammo>=MaxAmmoNow)return;
            Reloading=true;ReloadStart=Now;ReloadEnd=Now+ReloadTimeNow;
            Match.PlayAt("ui_move",Center,.55f,.7f);
        }
        bool RollCrit(out float critMult)
        {
            critMult=1f;
            if(HasPerk(AugId.CritCore)&&Random.value<Roguelike.CritChance(1,HasPerk(AugId.CritCore)?1:0,HasPerk(AugId.LoadedDice)?1:0)){critMult=1.8f;return true;}
            return false;
        }
        float RollProc(float baseChance)=>Random.value<Roguelike.ProcChance(baseChance,HasPerk(AugId.LoadedDice)?1:0)?1f:0f;
        bool TryProc(float baseChance)=>Random.value<Roguelike.ProcChance(baseChance,HasPerk(AugId.LoadedDice)?1:0);
        void TryFire(float dt,HeroCommand cmd,Vector3 rayOrigin,Vector3 rayDir)
        {
            if(!cmd.Fire)return;
            if(UltActive&&Now<UltUntil&&HeroId==HeroId.Falcon)return; // Sky Barrage channels rockets.
            if(Now<NextFireAt)return;
            if(Ammo<=0){StartReload();return;}
            bool isCrit=RollCrit(out float critMult);
            float spread=SpreadNow;
            Vector3 dir=ApplySpread(rayDir,spread);
            NextFireAt=Now+FireIntervalNow;
            Ammo--;SpreadHeat=Mathf.Min(1f,SpreadHeat+.085f);ShotCounter++;RecoilVisual=1f;
            ShootOnce(rayOrigin,dir,isCrit,critMult,spread);
            Match.OnWeaponFired(this);
            if(HasPerk(AugId.Multishot)&&TryProc(.25f)&&Ammo>=0)
            {
                Vector3 dir2=ApplySpread(rayDir,spread*1.15f);
                ShootOnce(rayOrigin,dir2,isCrit,critMult,spread,true);
            }
            if(HasPerk(AugId.SmartRounds)&&ShotCounter%4==0)Match.SpawnSmartDart(this,rayOrigin,rayDir);
            if(Ammo<=0)StartReload();
        }
        static Vector3 ApplySpread(Vector3 dir,float degrees)
        {
            if(degrees<=.001f)return dir;
            dir.Normalize();Vector3 ortho=Vector3.Cross(dir,Mathf.Abs(dir.y)>.95f?Vector3.right:Vector3.up).normalized;Vector3 ortho2=Vector3.Cross(dir,ortho);
            float rad=degrees*Mathf.Deg2Rad;float rx=Random.Range(-1f,1f)*Mathf.Tan(rad),ry=Random.Range(-1f,1f)*Mathf.Tan(rad);
            return (dir+ortho*rx+ortho2*ry).normalized;
        }
        void ShootOnce(Vector3 rayOrigin,Vector3 dir,bool crit,float critMult,float spread,bool echoShot=false)
        {
            Vector3 muzzle=Rig.MuzzlePosition;
            float kickPitch=Def.HitScan?.42f:.22f;
            if(HeroId==HeroId.Bulwark)kickPitch=.34f;
            if(HeroId==HeroId.Vesper)kickPitch=.38f;
            Match.OnRecoilKick(this,kickPitch*(crit?1.2f:1f),UnityEngine.Random.Range(-.18f,.18f));
            if(Def.HitScan)
            {
                Color tracerCol=Color.Lerp(FrontlineDefs.Get(HeroId).Accent,Color.white,.4f);
                if(crit)tracerCol=Color.Lerp(tracerCol,new Color(1f,.85f,.3f),.55f);
                Match.Hitscan(this,rayOrigin,dir,Def.Range,out HeroActor hit,out Vector3 hitPoint,out Barrier barrier,out float dist);
                Vector3 end=hitPoint;
                FrontlineVfx.Tracer(muzzle,end,tracerCol,.05f,.09f);
                FrontlineVfx.Flash(muzzle,new Color(.75f,.92f,1f),.24f,.055f);
                Match.PlayAt("rifle",muzzle,crit?.78f:.62f,Random.Range(.96f,1.05f));
                if(hit!=null)
                {
                    float dmg=Def.Damage*FrontlineDefs.Falloff(Def,dist);
                    DealDamage(hit,dmg,hitPoint,critMult,false,false,false,true,true,false);
                }
                else if(barrier!=null)
                {
                    barrier.TakeDamage(Def.Damage*1.0f,this);
                    FrontlineVfx.Impact3D(hitPoint,-dir,new Color(.4f,.85f,1f));
                }
                else FrontlineVfx.Impact3D(end,-dir,new Color(.8f,.88f,1f),.6f);
            }
            else
            {
                Color c=FrontlineDefs.Get(HeroId).Accent;
                if(HeroId==HeroId.Falcon)c=new Color(.25f,.85f,1f);
                else if(HeroId==HeroId.Bulwark)c=new Color(1f,.55f,.16f);
                else if(HeroId==HeroId.Vesper)c=new Color(.68f,.4f,1f);
                if(crit)c=Color.Lerp(c,new Color(1f,.9f,.5f),.5f);
                Match.SpawnPulse(this,muzzle,dir,Def.ProjectileSpeed,Def.Damage,c,crit?critMult:1f,Def.Range/Def.ProjectileSpeed+.4f,HeroId==HeroId.Bulwark?new Color(1f,.55f,.16f):c,HeroId==HeroId.Bulwark);
                FrontlineVfx.Flash(muzzle,c*.7f+Color.white*.3f,HeroId==HeroId.Bulwark?.34f:.2f,.055f);
                Match.PlayAt(HeroId==HeroId.Bulwark?"cannon":"caster",muzzle,HeroId==HeroId.Bulwark?.72f:.5f,Random.Range(.95f,1.08f));
            }
        }
        void UpdateBeam(float dt,bool stunned,bool firing,Vector3 rayOrigin,Vector3 rayDir)
        {
            bool active=firing&&!stunned&&Energy>0f&&Now>=castLockUntil;
            Vector3 muzzle=Rig.MuzzlePosition;
            if(active)
            {
                Energy=Mathf.Max(0f,Energy-20f*dt);EnergyRegenAt=Now+.65f;
                HeroActor target=Match.FindBeamTarget(this,rayOrigin,rayDir,Def.Range,out Vector3 hitPoint);
                Vector3 end=target!=null?target.Center:hitPoint;
                bool ally=target!=null&&target.Team==Team;
                Color c=ally?new Color(.3f,1f,.78f):new Color(.35f,.82f,1f);
                if(BeamLine==null)BeamLine=FrontlineVfx.CreateBeam(Match.ActorRoot,new Color(.3f,1f,.85f),.13f);
                if(BeamLine.gameObject.transform.parent!=Match.ActorRoot)BeamLine.transform.SetParent(Match.ActorRoot,false);
                BeamLine.gameObject.SetActive(true);BeamLine.SetPosition(0,muzzle);BeamLine.SetPosition(1,end);
                Color lc=c*1.7f;lc.a=1f;BeamLine.startColor=lc;BeamLine.endColor=lc;
                if(Now>=NextBeamTick&&target!=null)
                {
                    NextBeamTick=Now+.1f;
                    if(ally)
                    {
                        Heal(target,Def.HealPerSecond*.1f,true);
                        if(target.HealthFraction<.98f)FrontlineVfx.HealPulse(end,c);
                    }
                    else
                    {
                        bool crit=RollCrit(out float critMult);
                        float dmg=Def.Damage*.1f;
                        DealDamage(target,dmg,end,critMult,false,false,false,true,true,false);
                    }
                }
                if(Now>=NextBeamSfx){NextBeamSfx=Now+.2f;Match.PlayAt("caster",muzzle,.3f,ally?.85f:1.25f);}
            }
            else
            {
                if(BeamLine!=null&&BeamLine.gameObject.activeSelf)BeamLine.gameObject.SetActive(false);
                if(Energy<100f&&Now>=EnergyRegenAt)Energy=Mathf.Min(100f,Energy+(HasPerk(AugId.InfiniteReserve)?39.2f:28f)*dt);
            }
        }
        public float EnergyNow=>Energy;
        Vector3 lastMoveDir;
        Vector3 CurrentMoveWorld(){Vector3 d=lastMoveDir;d.y=0f;return d;}

        // ---------- Abilities ----------
        bool SpendCooldown(int slot,float baseCd)
        {
            float cd=Roguelike.Cooldown(baseCd,Match.ModDef,HasPerk(AugId.CooldownEngine)?1:0);
            bool refund=false;
            if(HasPerk(AugId.EchoCast)&&TryProc(.25f))refund=true;
            if(slot==2&&HasPerk(AugId.DoubleCast)&&TryProc(.30f))refund=true;
            if(refund)cd=0f;
            if(slot==1)Cooldown1ReadyAt=Now+cd;else Cooldown2ReadyAt=Now+cd;
            if(refund){FrontlineVfx.Ring(Position,1.3f,new Color(.6f,.9f,1f),.35f,.3f,false);Match.PlayAt("ui_confirm",Position,.4f,1.35f);}
            return true;
        }
        public bool TryAbility(int slot)
        {
            if(!Alive||IsBoss||StunUntil>Now||Now<castLockUntil||Now<dashUntil)return false;
            if(slot==1&&Now<Cooldown1ReadyAt)return false;
            if(slot==2&&Now<Cooldown2ReadyAt)return false;
            bool used=false;
            float baseCd=slot==1?Def.Ability1.Cooldown:Def.Ability2.Cooldown;
            switch(HeroId)
            {
                case HeroId.Falcon:
                    if(slot==1)used=UseDash(3.5f,15f,.22f);
                    else used=UseSeekers();
                    break;
                case HeroId.Bulwark:
                    if(slot==1)used=UseBarrier();
                    else used=UseSeismicCharge();
                    break;
                case HeroId.Lumen:
                    if(slot==1)used=UseNanoField();
                    else used=UseGuardianWarp();
                    break;
                case HeroId.Vesper:
                    if(slot==1)used=UseShadowStep();
                    else used=UseDeflect();
                    break;
            }
            if(used)SpendCooldown(slot,baseCd);
            return used;
        }
        bool UseDash(float cd,float speed,float duration)
        {
            Vector3 dir=CurrentMoveWorld();
            if(dir.sqrMagnitude<.01f)dir=FollowCameraMath.FlatForward(AimYaw);dir.y=0;dir.Normalize();
            StartDash(dir,speed,duration,false);
            setCast(1,.24f);Match.PlayAt("dash",Center,.8f,1.15f);FrontlineVfx.Ring(Position,1.6f,new Color(.3f,.8f,1f),.32f,.25f,false);
            return true;
        }
        public void StartDash(Vector3 dir,float speed,float duration,bool charge)
        {
            dir.y=0;if(dir.sqrMagnitude<.001f)dir=Vector3.forward;dashDir=dir.normalized;dashSpeed=speed;dashUntil=Now+duration;dashIsCharge=charge;dash01=1f;dashHits.Clear();Reloading=false;
        }
        bool UseSeekers()
        {
            seekersLeft=4;nextSeekerAt=Now;setCast(1,.32f);Match.PlayAt("ability",Center,.8f,1.1f);
            FrontlineVfx.Ring(Position,1.7f,new Color(1f,.6f,.2f),.35f,.25f,false);
            return true;
        }
        bool UseBarrier()
        {
            Vector3 f=FollowCameraMath.FlatForward(AimYaw);Vector3 p=Position+f*3.3f;
            Match.DeployBarrier(this,p,AimYaw);setCast(1,.3f);Match.PlayAt("barrier",Center,.9f,1f);
            FrontlineVfx.Ring(Position+f*3.3f,2.8f,new Color(.3f,.75f,1f),.4f,.2f,false);
            return true;
        }
        bool UseSeismicCharge()
        {
            Vector3 dir=CurrentMoveWorld();
            if(dir.sqrMagnitude<.01f)dir=FollowCameraMath.FlatForward(AimYaw);
            StartDash(dir,18.5f,.3f,true);
            setCast(3,.34f);Match.PlayAt("dash",Center,.9f,.82f);
            FrontlineVfx.Ring(Position,2.4f,new Color(1f,.6f,.2f),.36f,.2f,false);
            return true;
        }
        bool UseNanoField()
        {
            Vector3 aim=Match.ComputeAimPoint(this,CurrentCmd,5f,17f);
            Vector3 start=Rig.MuzzlePosition;
            Match.SpawnNanoCanister(this,start,new Vector3(aim.x,0f,aim.z));
            setCast(1,.35f);Match.PlayAt("ability",Center,.75f,1.25f);
            return true;
        }
        bool UseGuardianWarp()
        {
            Vector3 dir=CurrentMoveWorld();
            if(dir.sqrMagnitude<.01f)dir=FollowCameraMath.FlatForward(AimYaw);dir.y=0;dir.Normalize();
            Vector3 start=Position;
            FrontlineVfx.Afterimage(Rig.Visual,new Color(.3f,1f,.85f),.35f);
            float dist=6.5f;Vector3 best=start;
            for(float d=dist;d>=.5f;d-=.5f)
            {
                Vector3 cand=start+dir*d;cand.y=0f;
                if(Match.Map.IsInsideObstacle(cand.x,cand.z,Def.Radius+.05f))continue;
                if(Match.BlockedByEnemyBarrier(this,start,cand))continue;
                best=cand;break;
            }
            Rig.Root.position=best;
            Heal(this,40f,false);AddOvershield(60f,Now+3.5f);
            FrontlineVfx.Afterimage(Rig.Visual,new Color(.3f,1f,.85f),.3f);FrontlineVfx.Ring(best,1.7f,new Color(.3f,1f,.85f),.4f,.2f,true);
            Match.PlayAt("dash",Center,.6f,1.5f);setCast(1,.25f);
            return true;
        }
        bool UseShadowStep()
        {
            Vector3 dir=FollowCameraMath.FlatForward(AimYaw).normalized;
            Vector3 start=Position;
            FrontlineVfx.Afterimage(Rig.Visual,new Color(.65f,.45f,1f),.35f);
            Vector3 best=start;float bestD=0f;
            for(float d=10f;d>=.4f;d-=.4f)
            {
                Vector3 cand=start+dir*d;cand.y=0f;
                if(Match.Map.IsInsideObstacle(cand.x,cand.z,Def.Radius+.05f))continue;
                if(Match.BlockedByEnemyBarrier(this,start,cand))continue;
                best=cand;bestD=d;break;
            }
            Rig.Root.position=best;InvulnerableUntil=Mathf.Max(InvulnerableUntil,Now+.16f);
            FrontlineVfx.Afterimage(Rig.Visual,new Color(.65f,.45f,1f),.3f);FrontlineVfx.Ring(best,1.5f,new Color(.65f,.45f,1f),.35f,.2f,false);
            Match.PlayAt("dash",Center,.65f,1.35f);setCast(1,.22f);
            return true;
        }
        bool UseDeflect()
        {
            DeflectUntil=Now+1.2f;setCast(1,.3f);Match.PlayAt("barrier",Center,.75f,1.3f);
            FrontlineVfx.Ring(Position,2f,new Color(.45f,.85f,1f),.4f,.2f,false);
            return true;
        }
        void setCast(int kind,float duration){castKind=kind;castStart=Now;castEnd=Now+duration;castLockUntil=Now+duration;}
        public bool TryUltimate()
        {
            if(!UltReady||IsBoss||StunUntil>Now||UltActive)return false;
            float threshold=UltThresholdNow;
            switch(HeroId)
            {
                case HeroId.Falcon:
                    UltimateCharge=0f;barrageLeft=14;nextBarrageAt=Now;float dur=FrontlineDefs.BarrageDuration*(HasPerk(AugId.Warlord)?1.4f:1f);
                    UltActive=true;UltUntil=Now+dur;setCast(2,dur+.05f);castLockUntil=Now+.12f;
                    Match.PlayAt("ult",Center,1f,1f);FrontlineVfx.Ring(Position,3f,new Color(1f,.55f,.2f),.6f,.15f,false);Match.Shake(Position,.4f,20f);
                    break;
                case HeroId.Bulwark:
                    UltimateCharge=0f;UltActive=true;float windup=1.0f;UltUntil=Now+windup;pendingNovaAt=Now+windup;
                    setCast(3,windup);Match.PlayAt("ult",Center,1f,.85f);
                    FrontlineVfx.Ring(Position,5f,new Color(1f,.6f,.2f),windup,.15f,true);FrontlineVfx.GlowSphere(Center,new Color(1f,.6f,.2f),1f,3.2f,windup,.9f);
                    break;
                case HeroId.Lumen:
                    UltimateCharge=0f;UltActive=true;float ch=.7f;UltUntil=Now+ch;pendingAuroraAt=Now+ch;
                    setCast(2,ch);Match.PlayAt("ult",Center,1f,1.15f);
                    FrontlineVfx.Ring(Position,4.5f,new Color(.3f,1f,.85f),ch,.15f,true);FrontlineVfx.GlowSphere(Center,new Color(.35f,1f,.85f),.8f,3.4f,ch,.9f);
                    break;
                case HeroId.Vesper:
                    UltimateCharge=0f;UltActive=true;float dur2=FrontlineDefs.PhantomDuration*(HasPerk(AugId.Warlord)?1.4f:1f);
                    phantomUntil=Now+dur2;nextPhantomStrikeAt=Now+.06f;phantomStrikesLeft=6;UltUntil=Now+dur2;setCast(1,.25f);
                    Match.PlayAt("ult",Center,1f,1.3f);FrontlineVfx.Ring(Position,3.2f,new Color(.65f,.42f,1f),.5f,.15f,false);
                    FrontlineVfx.Afterimage(Rig.Visual,new Color(.65f,.42f,1f),.4f);
                    break;
            }
            Match.OnUltimateUsed(this);
            return true;
        }
        HeroCommand CurrentCmd;
        void UpdateHeroEffects(float dt,HeroCommand cmd,Vector3 rayOrigin,Vector3 rayDir,bool stunned)
        {
            CurrentCmd=cmd;
            // Accept command direction for dashes computed in TryAbility (store current move each tick).
            if(Now<dashUntil)return;
            switch(HeroId)
            {
                case HeroId.Falcon:
                    if(seekersLeft>0&&Now>=nextSeekerAt)
                    {
                        seekersLeft--;nextSeekerAt=Now+.14f;
                        Vector3 dir=rayDir;Vector3 from=Rig.MuzzlePosition+Vector3.up*.15f;
                        Match.SpawnHomingMissile(this,from,dir,22f,true);
                        FrontlineVfx.Flash(from,new Color(1f,.6f,.2f),.4f,.1f);Match.PlayAt("caster",from,.5f,.75f);
                    }
                    if(UltActive&&Now<UltUntil&&Now>=nextBarrageAt&&barrageLeft>0)
                    {
                        barrageLeft--;nextBarrageAt=Now+.13f;
                        Vector3 aim=Match.ComputeAimPoint(this,cmd,6f,26f,rayOrigin,rayDir);
                        Vector2 rnd=Random.insideUnitCircle*3.6f;aim+=new Vector3(rnd.x,0,rnd.y);
                        Match.SpawnBarrageRocket(this,new Vector3(aim.x,0,aim.z));
                    }
                    if(UltActive&&Now>=UltUntil){UltActive=false;if(castKind==2)castKind=0;}
                    break;
                case HeroId.Bulwark:
                    if(pendingNovaAt>0f&&Now>=pendingNovaAt){pendingNovaAt=0f;UltActive=false;DoOverdriveNova();}
                    break;
                case HeroId.Lumen:
                    if(pendingAuroraAt>0f&&Now>=pendingAuroraAt){pendingAuroraAt=0f;UltActive=false;DoAuroraRevival();}
                    break;
                case HeroId.Vesper:
                    if(Now<phantomUntil)
                    {
                        if(Now>=nextPhantomStrikeAt)
                        {
                            nextPhantomStrikeAt=Now+.17f;
                            if(phantomStrikesLeft>0&&DoPhantomStrike())phantomStrikesLeft--;
                            else{phantomUntil=Now;UltUntil=Now;UltActive=false;}
                        }
                    }
                    else if(UltActive&&phantomUntil>0f&&Now>=phantomUntil){phantomUntil=0f;UltActive=false;if(castKind==1)castKind=0;}
                    break;
            }
        }
        void DoOverdriveNova()
        {
            Vector3 p=Position;const float radius=FrontlineDefs.OverdriveRadius;
            for(int i=0;i<Match.Actors.Count;i++)
            {
                var e=Match.Actors[i];if(e.Team==Team||!e.Alive)continue;
                if(Vector3.Distance(new Vector3(e.Position.x,0,e.Position.z),new Vector3(p.x,0,p.z))<=radius+e.Def.Radius*.5f)
                {
                    Vector3 away=(e.Position-p);away.y=0;if(away.sqrMagnitude<.01f)away=Vector3.forward;
                    DealDamage(e,FrontlineDefs.OverdriveDamage,e.Center,1f,true,false,false,true,true,false);
                    e.AddKnockback(away.normalized*9f+Vector3.up*2.8f);e.ApplyStun(1.0f);
                }
            }
            Heal(this,120f,false);
            FrontlineVfx.Explosion(p,radius,new Color(1f,.58f,.18f),1.6f);
            FrontlineVfx.Ring(p,radius*1.15f,new Color(1f,.8f,.45f),.7f,.1f,false);
            Match.PlayAt("explosion",Center,1.2f,.7f);Match.Shake(p,1.1f,30f);Match.OnBigEvent(this,"过载震爆");
        }
        void DoAuroraRevival()
        {
            Vector3 p=Position;Color c=new Color(.3f,1f,.85f);int revived=0;
            for(int i=0;i<Match.Actors.Count;i++)
            {
                var a=Match.Actors[i];if(a.Team!=Team||a==this)continue;
                if(!a.Alive&&Vector3.Distance(p,a.Position)<=30f){a.Revive(a.SoulAvailable?a.SoulPos:a.Position,.6f,1.4f,true);revived++;}
                else if(a.Alive&&Vector3.Distance(p,a.Position)<=19f){Heal(a,180f,true);a.AddOvershield(80f,Now+5f);FrontlineVfx.Ring(a.Position,1.8f,c,.5f,.2f,true);}
            }
            Heal(this,180f,true);AddOvershield(80f,Now+5f);
            FrontlineVfx.Ring(p,9f,c,.8f,.08f,false);FrontlineVfx.Ring(p,18f,c,.9f,.08f,false);
            FrontlineVfx.GlowSphere(Center,c,1f,10f,.7f,1.3f);FrontlineVfx.Burst(Center,c,26,9f,.45f,1.1f,"star_04",-.35f);
            Match.PlayAt("revive",Center,1.2f,1f);Match.Shake(p,.6f,28f);Match.OnBigEvent(this,"极光复苏");
        }
        bool DoPhantomStrike()
        {
            HeroActor target=null;float best=1e9f;Vector3 p=Position;
            for(int i=0;i<Match.Actors.Count;i++)
            {
                var e=Match.Actors[i];if(e.Team==Team||!e.Alive||e.Untargetable)continue;
                float d=Vector3.Distance(new Vector3(e.Position.x,0,e.Position.z),new Vector3(p.x,0,p.z));
                if(d<=11f&&d<best){best=d;target=e;}
            }
            if(target==null)return false;
            Vector3 dir=(p-target.Position);dir.y=0;if(dir.sqrMagnitude<.01f)dir=-FollowCameraMath.FlatForward(AimYaw);
            Vector3 tp=target.Position+dir.normalized*1.5f;tp.y=0f;
            Match.Map.ResolveMove(ref tp,Def.Radius,Def.Height);
            FrontlineVfx.Afterimage(Rig.Visual,new Color(.62f,.4f,1f),.28f);
            Rig.Root.position=tp;AimYaw=Mathf.Atan2(target.Position.x-tp.x,target.Position.z-tp.z)*Mathf.Rad2Deg;BodyYaw=AimYaw;Rig.Root.rotation=Quaternion.Euler(0,BodyYaw,0);
            Vector3 a=Rig.MuzzlePosition;Vector3 b=target.Center;
            FrontlineVfx.Slash(a,b,new Color(.62f,.42f,1f));
            FrontlineVfx.Afterimage(Rig.Visual,new Color(.62f,.42f,1f),.22f);
            Match.PlayAt("melee",b,.85f,Random.Range(.95f,1.2f));
            DealDamage(target,38f,b,1f,false,false,false,true,true,false);
            Match.Shake(tp,.25f,12f);
            return true;
        }
        void TickBoss(HeroCommand cmd,float dt)
        {
            CurrentCmd=cmd;
            if(Overshield>0f&&Now>OvershieldUntil)Overshield=Mathf.Max(0,Overshield-40f*dt);
            RecoilVisual=Mathf.Max(0,RecoilVisual-dt*7f);
            Vector3 moveDir=FollowCameraMath.MoveToWorld3(cmd.Move,AimYaw);
            float speed=SpeedNow*(Now<bossRageUntil?.4f:1f);
            horizVel=Vector3.Lerp(horizVel,moveDir.normalized*speed,1f-Mathf.Exp(-dt*8f));
            knockVel=Vector3.Lerp(knockVel,Vector3.zero,1f-Mathf.Exp(-dt*6f));
            Vector3 pos=Position+(horizVel+knockVel)*dt;
            Match.ResolveMovement(this,ref pos,false);Rig.Root.position=new Vector3(pos.x,0f,pos.z);
            speedNorm=Mathf.Clamp01(horizVel.magnitude/6.2f);
            Vector3 rayOrigin=cmd.HasRay?cmd.AimOrigin:Center;Vector3 rayDir=cmd.HasRay?cmd.AimDir:FollowCameraMath.LookDirection(AimYaw,AimPitch);
            // Cannon fire.
            if(cmd.Fire&&Now>=NextFireAt)
            {
                NextFireAt=Now+FireIntervalNow;RecoilVisual=1.3f;
                Vector3 dir=ApplySpread(rayDir,Def.Spread);
                Vector3 muzzle=Rig.MuzzlePosition;
                Match.SpawnBossBolt(this,muzzle,dir,Def.ProjectileSpeed,Def.Damage,Now<bossRageUntil?.9f:.45f);
                FrontlineVfx.Flash(muzzle,new Color(.55f,.9f,1f),.55f,.07f);
                Match.PlayAt("cannon",muzzle,1f,.7f);
            }
            // Ground slam pulse in melee range.
            bool enemyClose=false;
            for(int i=0;i<Match.Actors.Count;i++){var a=Match.Actors[i];if(a.Team==Team||!a.Alive)continue;if(Vector3.Distance(a.Position,Position)<6f){enemyClose=true;break;}}
            if(enemyClose&&Now>=NextBossSlam)
            {
                NextBossSlam=Now+6.2f;setCast(3,.5f);
                FrontlineVfx.Ring(Position,5.8f,new Color(.4f,.82f,1f),.6f,.12f,false);FrontlineVfx.Explosion(Position,3.4f,new Color(.4f,.82f,1f),1.1f);
                Match.PlayAt("explosion",Center,1.1f,.72f);Match.Shake(Position,.8f,24f);
                for(int i=0;i<Match.Actors.Count;i++)
                {
                    var a=Match.Actors[i];if(a.Team==Team||!a.Alive)continue;
                    float d=Vector3.Distance(new Vector3(a.Position.x,0,a.Position.z),new Vector3(Position.x,0,Position.z));
                    if(d<=5.6f)
                    {
                        Vector3 away=a.Position-Position;away.y=0;if(away.sqrMagnitude<.01f)away=Vector3.forward;
                        DealDamage(a,42f,a.Center,1f,true,false,false,true,true,false);
                        a.AddKnockback(away.normalized*10f+Vector3.up*3f);a.ApplyStun(.55f);
                    }
                }
            }
            if(Health<MaxHealth*.4f&&Now>=bossRageUntil)bossRageUntil=Now+99f;
            float c01=castKind!=0?Cast01Now:0f;if(castKind!=0&&Now>=castEnd)castKind=0;
            Rig.Animate(dt,Mathf.Clamp01(speedNorm),true,AimPitch,RecoilVisual,0,c01,castKind,false,0,false,0,Now<bossRageUntil);
        }
        public float NextBossSlam=0f;

        // ---------- Damage & healing ----------
        public float DealDamage(HeroActor target,float amount,Vector3 hitPoint,float critMult=1f,bool isAoe=false,bool skipDeflect=false,bool procChain=false,bool allowProcs=true,bool countUlt=true,bool flat=false)
        {
            if(target==null||!target.Alive||amount<=0f)return 0f;
            float dmg=amount*critMult;
            if(!flat)
            {
                if(HasPerk(AugId.Sharpened))dmg*=1.18f;
                if(HasPerk(AugId.Berserker)&&Health<MaxHealth*.4f)dmg*=1.3f;
                if(HasPerk(AugId.ChaosPact))dmg*=1.25f;
                if(Now<rageUntil)dmg*=1.35f;
                if(IsBoss)dmg*=1f;
                if(Team==Team.Red&&Match.ModDef!=null)dmg*=Match.ModDef.EnemyDmgScale;
            }
            float dealt=target.ReceiveDamage(dmg,this,critMult>1.01f,hitPoint,skipDeflect,isAoe,procChain);
            if(dealt>0f)
            {
                DamageDealt+=dealt;LastHitDealtAt=Now;
                if(target.Team!=Team)target.NoteDamager(this);
                if(countUlt&&!procChain)AddUlt(FrontlineDefs.UltimateGainFromDamage(dealt));
                if(!procChain)
                {
                    if(HasPerk(AugId.LeechRounds))Heal(this,dealt*.12f,true);
                    if(target.Team!=Team&&target.Alive)
                    {
                        if(HasPerk(AugId.FrostRounds)&&!isAoe)target.ApplySlow(.22f,1.2f);
                        if(HasPerk(AugId.Incendiary)&&!isAoe)target.ApplyBurn(this,20f,2.5f);
                    }
                }
                if(allowProcs&&!procChain&&target.Team!=Team)
                {
                    if(HasPerk(AugId.SplashRounds)&&!isAoe)
                    {
                        for(int i=0;i<Match.Actors.Count;i++)
                        {
                            var o=Match.Actors[i];if(o==target||o.Team==Team||!o.Alive)continue;
                            if(Vector3.Distance(o.Position,target.Position)<=2.4f+o.Def.Radius*.3f)
                            {
                                DealDamage(o,amount*critMult*.25f,o.Center,1f,true,true,false,false,countUlt,false);
                                FrontlineVfx.Flash(o.Center,new Color(1f,.65f,.25f),.7f,.12f);
                            }
                        }
                    }
                    if(target.Alive&&HasPerk(AugId.ChainLightning)&&TryProc(.25f))
                    {
                        HeroActor other=Match.NearestEnemy(target,this,7f,true);
                        if(other!=null)
                        {
                            FrontlineVfx.Lightning(target.Center,other.Center,new Color(.35f,.85f,1f));
                            DealDamage(other,18f,other.Center,1f,true,true,true,false,true,true);
                            Match.PlayAt("caster",other.Center,.45f,1.4f);
                        }
                    }
                    if(target.Alive&&HasPerk(AugId.Ricochet)&&TryProc(.35f))
                    {
                        HeroActor other=Match.NearestEnemy(target,this,7f,true);
                        if(other!=null)
                        {
                            FrontlineVfx.Tracer(target.Center,other.Center,new Color(1f,.85f,.55f),.05f,.14f);
                            DealDamage(other,amount*critMult*.45f,other.Center,1f,true,true,true,false,true,true);
                        }
                    }
                }
            }
            return dealt;
        }
        // Bypasses armor, overshield, deflect and thorns; used by the shrinking storm zone.
        public void ApplyTrueDamage(float amount,HeroActor source)
        {
            if(!Alive||Now<InvulnerableUntil||amount<=0f)return;
            Health=Mathf.Max(0f,Health-amount);LastDamagedAt=Now;
            if(source!=null)LastAttacker=source;
            if(Health<=0f)Die(source);
        }
        public float ReceiveDamage(float amount,HeroActor source,bool crit,Vector3 hitPoint,bool skipDeflect=false,bool isAoe=false,bool procChain=false)
        {
            if(!Alive||Now<InvulnerableUntil||amount<=0f)return 0f;
            if(HeroId==HeroId.Vesper&&Now<phantomUntil)return 0f;
            if(Now<DeflectUntil&&!skipDeflect&&source!=null&&source.Team!=Team)
            {
                // Parry/deflect: negate and reflect flat 25 damage back at the attacker.
                if(source.Alive&&source.Team!=Team)source.ReceiveDamage(25f,this,false,source.Center,true,true,true);
                FrontlineVfx.Flash(Center,new Color(.45f,.9f,1f),.9f,.14f);
                FrontlineVfx.Tracer(Center,source.Center,new Color(.6f,.95f,1f),.07f,.15f);
                Match.PlayAt("hit",Center,1f,1.35f);
                return 0f;
            }
            amount*=HasPerk(AugId.ChaosPact)?1.15f:1f;
            if(HasPerk(AugId.Thorns)&&source!=null&&source!=this&&source.Team!=Team&&!procChain&&Now>=NextThornsAt&&TryProc(.25f))
            {
                NextThornsAt=Now+1.2f;
                source.ReceiveDamage(12f,this,false,source.Center,true,true,true);
                FrontlineVfx.Lightning(Center,source.Center,new Color(1f,.78f,.36f));
            }
            float pre=Overshield+Armor+Health;
            if(HasPerk(AugId.Unyielding)&&!UnyieldingUsed&&!IsBoss&&pre-amount<=0f)
            {
                UnyieldingUsed=true;Overshield=0f;Armor=0f;Health=1f;InvulnerableUntil=Now+2f;
                Match.PushEnemiesAround(this,5f,8f,this);
                FrontlineVfx.Ring(Position,4.5f,new Color(1f,.85f,.42f),.6f,.12f,false);
                FrontlineVfx.Flash(Center,new Color(1f,.92f,.65f),1.5f,.28f);
                Match.PlayAt("barrier",Center,1.2f,.8f);Match.Shake(Position,.5f,16f);
                return 0f;
            }
            float remaining=amount;
            if(Overshield>0f){float a=Mathf.Min(Overshield,remaining);Overshield-=a;remaining-=a;}
            if(remaining>0f&&Armor>0f){float reduced=remaining*.8f;float absorbed=Mathf.Min(Armor,reduced);Armor-=absorbed;remaining=reduced-absorbed;}
            if(remaining>0f)Health-=remaining;
            if(Health<0f)Health=0f;
            float dealtPre=pre-(Overshield+Armor+Health);
            float dealt=Mathf.Max(0f,Mathf.Min(dealtPre,pre-0f));
            LastDamagedAt=Now;if(source!=null)LastAttacker=source;
            if(dealt>0f)
            {
                Match.OnDamageApplied(source,this,dealt,crit);
                if(source!=null&&source.Team!=Team)Match.AddCameraShake(Position,.12f,12f);
            }
            if(Health<=0f)Die(source);
            return dealt;
        }
        public float Heal(HeroActor target,float amount,bool countUlt=true)
        {
            if(target==null||!target.Alive||amount<=0f)return 0f;
            if(HasPerk(AugId.FieldMedic))amount*=1.35f;
            float before=target.Health+target.Armor;
            float addH=Mathf.Min(target.MaxHealth-target.Health,amount);target.Health+=addH;
            float rem=amount-addH;float addA=Mathf.Min(target.MaxArmor-target.Armor,rem);target.Armor+=addA;
            float healed=(target.Health+target.Armor)-before;
            if(healed>0f&&target.HasPerk(AugId.ShieldConverter))target.AddOvershield(healed*.25f,Now+6f);
            if(healed>0f)
            {
                HealingDone+=healed;
                if(countUlt)AddUlt(FrontlineDefs.UltimateGainFromHealing(healed));
            }
            return healed;
        }
        public HeroActor LastAttacker;
        public void AddUlt(float gain)
        {
            if(IsBoss||UltActive||!Alive&&gain>0f)return;
            if(UltReady)return;
            float mult=Roguelike.UltChargeBonus(Match.ModDef,HasPerk(AugId.UltraCapacitor)?1:0);
            UltimateCharge=Mathf.Min(100f,UltimateCharge+Mathf.Max(0f,gain)*mult);
            if(UltReady&&IsHuman&&!IsBoss&&Match!=null)Match.PlayAt("ui_confirm",Center,.55f,1.65f);
        }
        // Records recent enemy damage so assists can be credited when the target dies.
        public void NoteDamager(HeroActor src)
        {
            if(src==null||src==this||src.Team==Team)return;
            for(int i=0;i<4;i++)if(recentDamagers[i]==src){recentDamagerAt[i]=Now;return;}
            recentDamagers[recentDamagerNext]=src;recentDamagerAt[recentDamagerNext]=Now;recentDamagerNext=(recentDamagerNext+1)%4;
        }
        public void CreditAssists(HeroActor killer,float window=8f)
        {
            for(int i=0;i<4;i++)
            {
                var h=recentDamagers[i];float t=recentDamagerAt[i];recentDamagers[i]=null;
                if(h==null||h==killer||h.Team==Team||Now-t>window)continue;
                h.Assists++;
            }
            recentDamagerNext=0;
        }
        public void OnKill(HeroActor victim)
        {
            Kills++;LastHitDealtAt=Now;
            if(Now<multiWindowUntil)MultiKillChain++;else MultiKillChain=1;
            multiWindowUntil=Now+6.5f;
            if(MultiKillChain==2)Multikills++;
            if(MultiKillChain>MaxMultiChain)MaxMultiChain=MultiKillChain;
            CurrentStreak++;
            if(CurrentStreak>BestStreak)BestStreak=CurrentStreak;
            if(HasPerk(AugId.KillerRhythm))killerUntil=Now+4f;
            if(HasPerk(AugId.SoulSiphon)){Heal(this,50f,true);Cooldown1ReadyAt=Mathf.Max(0,Cooldown1ReadyAt-2f);Cooldown2ReadyAt=Mathf.Max(0,Cooldown2ReadyAt-2f);}
            if(HasPerk(AugId.ChaosPact))
            {
                if(Random.value<.5f)Cooldown1ReadyAt=Now;else Cooldown2ReadyAt=Now;
                FrontlineVfx.Ring(Position,1.4f,new Color(1f,.5f,.25f),.4f,.25f,false);
            }
            AddUlt(3f);
        }
        void Die(HeroActor killer)
        {
            Alive=false;DeadAt=Now;Deaths++;CurrentStreak=0;MultiKillChain=0;multiWindowUntil=0f;Overshield=0;burnUntil=0;RespawnSerial++;
            SoulAvailable=!IsBoss;SoulPos=Position;SoulUntil=Now+8f;ReviveProgress=0;
            RespawnAt=IsBoss?float.MaxValue:Now+Roguelike.RespawnDelayFor(HasPerk(AugId.RiftBlessing)?1:0);
            horizVel=Vector3.zero;knockVel=Vector3.zero;verticalVel=0;Reloading=false;StunUntil=0;DeflectUntil=0;
            seekersLeft=0;barrageLeft=0;pendingNovaAt=0;pendingAuroraAt=0;phantomUntil=0;phantomStrikesLeft=0;UltActive=false;UltUntil=0;dashUntil=0;CastKindClear();
            if(BeamLine!=null)BeamLine.gameObject.SetActive(false);
            UltimateCharge=0f;
            FrontlineVfx.Explosion(Center,1.2f,FrontlineDefs.TeamColor(Team),.6f);
            Match.OnKill(killer,this);
        }
        public void ExternalReviveTick(float dt,float reviveTime,out bool revived)
        {
            revived=false;if(Alive||!SoulAvailable||Now>SoulUntil)return;
            ReviveProgress+=dt;if(ReviveProgress>=reviveTime){revived=true;}
        }

        // ---------- Buffs from pickups ----------
        public void ApplyPickup(PickupType type,float scale,float now)
        {
            Now=now;
            switch(type)
            {
                case PickupType.Medkit:Heal(this,120f*scale,true);break;
                case PickupType.UltCore:UltimateCharge=Mathf.Min(100f,UltimateCharge+45f*scale);break;
                case PickupType.Overshield:AddOvershield(100f*scale,Now+6f*scale);break;
                case PickupType.Rage:rageUntil=Now+8f*scale;break;
                case PickupType.CooldownChip:Cooldown1ReadyAt=Now;Cooldown2ReadyAt=Now;Ammo=MaxAmmoNow;Reloading=false;break;
                case PickupType.Haste:hasteUntil=Now+6f*scale;break;
                case PickupType.Grapple:Match.StartGrapple(this,scale);break;
            }
            FrontlineVfx.PickupBurst(Center,Roguelike.PickupColors[(int)type]);
            Match.PlayAt("pickup",Center,.8f,1f);
        }
        public void Cleanup()
        {
            if(BeamLine!=null){Object.Destroy(BeamLine.gameObject);BeamLine=null;}
            if(Rig!=null&&Rig.Root!=null)Object.Destroy(Rig.Root.gameObject);
        }
    }
}
