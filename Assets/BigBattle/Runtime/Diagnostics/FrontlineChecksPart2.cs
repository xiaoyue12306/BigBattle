using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    public sealed partial class FrontlineChecks
    {
        // ---------- ROGUELIKE PERKS ----------
        IEnumerator PerkChecks()
        {
            // Deterministic stat & combat perks.
            var m=Setup(201,HeroId.Falcon,r=>{
                foreach(int id in new[]{AugId.Sharpened,AugId.TwinMag,AugId.Overclock,AugId.PlatedArmor,AugId.FleetFeet,AugId.JetBoots,AugId.UltraCapacitor,AugId.CooldownEngine,AugId.Warlord})r.HumanPerks[0].Add(id);
            });
            var p=m.Humans[0];var e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            Check("plated armor adds 100 armor",p.MaxArmor==100f&&p.Armor==100f);
            Check("twin mag +50% ammo",p.MaxAmmoNow==51&&p.Ammo==51);
            Check("overclock -18% fire interval",Mathf.Abs(p.FireIntervalNow-.105f*.82f)<.002f);
            Check("warlord ult threshold 75",Mathf.Abs(p.UltThresholdNow-75f)<.01f);
            Check("ultra capacitor + warlord starting charge",Mathf.Abs(p.UltimateCharge-28f)<.1f,"charge="+p.UltimateCharge);
            p.UltimateCharge=0f;p.AddUlt(10f);Check("ultra capacitor +40% ult gain",Mathf.Abs(p.UltimateCharge-14f)<.02f,"charge="+p.UltimateCharge);
            Check("twin mag reload time -20%",Mathf.Abs(p.ReloadTimeNow-1.2f*.8f)<.01f);
            // Sharpened +18%: 17 * 1.18 = 20.06 (no armor on dummy).
            e.MaxHealth=5000;e.Health=5000;e.Armor=0;p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);
            float pod=e.PoolTotal;p.NextFireAt=0;Pulse(m,CmdAim(p,e.Center,fire:true));
            Check("sharpened +18% damage",Mathf.Abs((pod-e.PoolTotal)-17f*1.18f)<.35f,"drop="+(pod-e.PoolTotal));
            // Fleet feet: move speed > base for 1.0s.
            Away(e);p.DebugTeleport(0,-24,0);float z0=p.Position.z;
            StepCmd(m,()=>CmdYaw(p,0,0,new Vector2(0,1)),1.0f);
            Check("fleet feet moves faster",p.Position.z-z0>6.65f,"moved="+(p.Position.z-z0));
            // Jet boots double jump.
            p.DebugTeleport(0,-12,0);Pulse(m,CmdYaw(p,0,0,jump:true));
            Check("first jump leaves ground with air jump banked",!p.GroundedNow&&p.AirJumpsLeft==1,"air="+p.AirJumpsLeft+" y="+p.Position.y);
            Pulse(m,CmdYaw(p,0,0,jump:true));
            Check("jet boots consume air jump",p.AirJumpsLeft==0);
            // Cooldown engine: 3.5 * .7 = 2.45s.
            p.DebugTeleport(0,-16,0);p.Cooldown1ReadyAt=0;
            Pulse(m,CmdYaw(p,0,0,new Vector2(0,1),ab1:true));
            Check("cooldown engine -30% cooldown",Mathf.Abs(p.CooldownRemaining1-2.45f)<.15f,"cd="+p.CooldownRemaining1);
            // Warlord: 2.8s barrage remains active after 2.2s.
            p.DebugTeleport(0,-20,0);p.DebugSetUlt(75f);Check("ult ready at 75 with warlord",p.UltReady);
            Step(m,.3f);
            Pulse(m,CmdYaw(p,0,-20f,ult:true));
            StepCmd(m,()=>CmdYaw(p,0,-20f),2.2f);
            Check("warlord extends ultimate duration",p.UltActive,"ultActive="+p.UltActive);
            StepCmd(m,()=>CmdYaw(p,0,-20f),.8f);
            Check("extended ultimate ends",!p.UltActive);

            // Crit & leech.
            m=Setup(202,HeroId.Falcon,r=>{r.HumanPerks[0].Add(AugId.CritCore);r.HumanPerks[0].Add(AugId.LeechRounds);});
            p=m.Humans[0];e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            e.MaxHealth=100000;e.Health=100000;e.Armor=0;p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);p.Health=100;p.Ammo=999;p.NextFireAt=0;
            StepCmd(m,()=>CmdAim(p,e.Center,fire:true),6.2f);
            int shots=p.ShotCounter;float baseDmg=shots*17f;
            Check("crit core rolls 1.8x hits",p.DamageDealt>baseDmg*1.08f&&p.DamageDealt<baseDmg*1.45f,"shots="+shots+" dealt="+p.DamageDealt);
            Check("leech rounds heal attacker",p.Health>135f,"hp="+p.Health);

            // Proc perks: splash, chain, ricochet, incendiary, frost.
            m=Setup(203,HeroId.Falcon,r=>{
                foreach(int id in new[]{AugId.SplashRounds,AugId.ChainLightning,AugId.Ricochet,AugId.Incendiary,AugId.FrostRounds})r.HumanPerks[0].Add(id);
            });
            p=m.Humans[0];e=m.RedTeam[0];var e2=m.RedTeam[1];ParkAllies(m);ParkEnemies(m,e);ParkEnemies(m,e2);
            e.MaxHealth=5000;e.Health=5000;e.Armor=0;e2.MaxHealth=5000;e2.Health=5000;e2.Armor=0;
            p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);e2.DebugTeleport(1.3f,-4,180);p.Ammo=999;p.NextFireAt=0;
            StepCmd(m,()=>CmdAim(p,e.Center,fire:true),1.2f);
            Check("frost rounds slow primary target",e.SlowUntil>m.Now&&Mathf.Abs(e.SlowFactor-.22f)<.01f);
            Check("splash/chain/ricochet hit secondary target",e2.Health<5000f-15f,"e2 hp="+e2.Health);
            float burnBefore=e.Health;
            StepCmd(m,()=>CmdAim(p,e.Center,fire:false),1.0f);
            Check("incendiary burns over time",e.Health<burnBefore-4f,"burn="+(burnBefore-e.Health));

            // Smart rounds (20 shots -> 5 homing darts, no extra ammo).
            m=Setup(204,HeroId.Falcon,r=>{r.HumanPerks[0].Add(AugId.SmartRounds);});
            p=m.Humans[0];e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            e.MaxHealth=5000;e.Health=5000;e.Armor=0;p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);p.Ammo=1000;p.NextFireAt=0;
            int guard=0;while(p.ShotCounter<20&&guard++<600){m.SetHumanCommand(0,CmdAim(p,e.Center,fire:true));m.Tick(.02f);}
            StepCmd(m,()=>CmdAim(p,e.Center,fire:false),.5f);
            Check("smart rounds fire tracker darts",Mathf.Abs(p.DamageDealt-(20f*17f+5f*22f))<1.5f&&p.Ammo==980,"dealt="+p.DamageDealt+" ammo="+p.Ammo+" shots="+p.ShotCounter);
            // Multishot (extra free shot chance, no extra ammo spent).
            m=Setup(2041,HeroId.Falcon,r=>{r.HumanPerks[0].Add(AugId.Multishot);});
            p=m.Humans[0];e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            e.MaxHealth=5000;e.Health=5000;e.Armor=0;p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);p.Ammo=1000;p.NextFireAt=0;
            guard=0;while(p.ShotCounter<20&&guard++<600){m.SetHumanCommand(0,CmdAim(p,e.Center,fire:true));m.Tick(.02f);}
            Check("multishot adds extra hits without extra ammo",p.DamageDealt>20f*17f+2f&&p.Ammo==980&&p.DamageDealt<20f*17f*1.8f,"dealt="+p.DamageDealt+" ammo="+p.Ammo+" shots="+p.ShotCounter);

            // Chaos pact & berserker damage math + increased damage taken.
            m=Setup(205,HeroId.Falcon,r=>{r.HumanPerks[0].Add(AugId.ChaosPact);r.HumanPerks[0].Add(AugId.Berserker);});
            p=m.Humans[0];e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            e.MaxHealth=5000;e.Health=5000;e.Armor=0;p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-4,180);
            float cp0=e.PoolTotal;p.NextFireAt=0;Pulse(m,CmdAim(p,e.Center,fire:true));
            Check("chaos pact +25% damage",Mathf.Abs((cp0-e.PoolTotal)-17f*1.25f)<.35f,"drop="+(cp0-e.PoolTotal));
            p.Health=70f;p.NextFireAt=0;float cp1=e.PoolTotal;Pulse(m,CmdAim(p,e.Center,fire:true));
            Check("berserker +30% when low",Mathf.Abs((cp1-e.PoolTotal)-17f*1.25f*1.3f)<.5f,"drop="+(cp1-e.PoolTotal));
            p.Health=200f;float ph=p.Health;e.DealDamage(p,100f,p.Center,1f,false,false,false,false,false,true);
            Check("chaos pact +15% damage taken",Mathf.Abs((ph-p.Health)-115f)<.2f,"taken="+(ph-p.Health));

            // Unyielding, thorns, soul siphon, killer rhythm.
            m=Setup(206,HeroId.Falcon,r=>{
                foreach(int id in new[]{AugId.Unyielding,AugId.Thorns,AugId.SoulSiphon,AugId.KillerRhythm})r.HumanPerks[0].Add(id);
            });
            p=m.Humans[0];e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            p.DebugTeleport(0,-10,0);e.DebugTeleport(0,-5,180);p.Health=200;
            e.DealDamage(p,500f,p.Center,1f,false,false,false,false,false,true);
            Check("unyielding survives lethal once",p.Alive&&p.Health<=1.01f&&p.UnyieldingUsed&&p.InvulnerableUntil>m.Now);
            float uh=p.Health;e.DealDamage(p,80f,p.Center,1f,false,false,false,false,false,true);
            Check("unyielding grants temporary invulnerability",Mathf.Abs(uh-p.Health)<.01f);
            p.InvulnerableUntil=0f;p.Health=140f;p.Cooldown1ReadyAt=m.Now+10f;
            e.MaxHealth=200;e.Health=5f;e.Armor=0;e.StunUntil=0;p.NextFireAt=0;
            Pulse(m,CmdAim(p,e.Center,fire:true));
            Check("kill triggers soul siphon & killer rhythm",p.Kills==1&&p.Health>180f&&p.Cooldown1ReadyAt<m.Now+9f&&p.FireIntervalNow<.08f,"hp="+p.Health+" cd="+(p.Cooldown1ReadyAt-m.Now)+" interval="+p.FireIntervalNow);
            var e3=m.RedTeam[1];ParkEnemies(m,e);ParkEnemies(m,e3);e3.DebugTeleport(0,-5,180);e3.MaxHealth=1000;e3.Health=1000;e3.Armor=0;
            p.DebugTeleport(0,-10,0);p.Health=200;
                        for(int i=0;i<80;i++){e3.DealDamage(p,.5f,p.Center,1f,false,false,false,false,false,true);m.SetHumanCommand(0,CmdYaw(p,0,0));m.Tick(.05f);}
            Check("thorns shocks attacker over hits",e3.Health<1000f-8f,"e3 hp="+e3.Health);

            // Defensive & utility perks.
            m=Setup(207,HeroId.Falcon,r=>{
                foreach(int id in new[]{AugId.NaniteRepair,AugId.PhaseShield,AugId.ShieldConverter,AugId.FieldMedic,AugId.RiftBlessing,AugId.InfiniteReserve})r.HumanPerks[0].Add(id);
            });
            p=m.Humans[0];ParkAllies(m);ParkEnemies(m);
            p.DebugTeleport(0,-10,0);p.Health=100f;p.Overshield=0f;p.OvershieldUntil=0f;p.LastDamagedAt=m.Now-10f;p.NextPhaseRechargeAt=0f;
            Step(m,.4f);
            Check("nanite repair regenerates out of combat",p.Health>106f,"hp="+p.Health);
            Check("phase shield grants periodic overshield",p.Overshield>=59f&&p.NextPhaseRechargeAt>m.Now,"shield="+p.Overshield);
            p.Health=50f;p.Overshield=0f;p.OvershieldUntil=0f;p.NextPhaseRechargeAt=m.Now+999f;
            float healed=p.Heal(p,50f,false);
            Check("field medic +35% healing",Mathf.Abs(healed-67.5f)<.5f,"healed="+healed);
            Check("shield converter turns healing into overshield",p.Overshield>10f,"shield="+p.Overshield);
            p.Ammo=10;p.Reloading=false;p.NextFireAt=m.Now+99f;float a0=p.Ammo;Step(m,.3f);p.Ammo=Mathf.Min(p.Ammo,10);Step(m,2.2f);
            Check("infinite reserve regenerates ammo",p.Ammo>=12,"ammo="+p.Ammo);
            p.DebugTeleport(10,-24,0);p.Health=40f;p.Overshield=0f;p.ApplyTrueDamage(99999f,null);
            Check("rift blessing shortens own respawn",!p.Alive&&p.RespawnAt-m.Now>3.2f&&p.RespawnAt-m.Now<3.6f,"delay="+(p.RespawnAt-m.Now));
            Step(m,3.6f);
            Check("hero auto-respawns at base",p.Alive&&Vector3.Distance(p.Position,ArcticStationMap.SpawnPoint(Team.Blue,0))<1.5f);
            p.DebugAddPerk(AugId.FrostRounds);Check("debug perk grants",p.HasPerk(AugId.FrostRounds));

            // Pickups, radius scaling & status effects.
            m=Setup(208,HeroId.Falcon,r=>{foreach(int id in new[]{AugId.Magnet,AugId.GrappleMaster,AugId.LootRadar})r.HumanPerks[0].Add(id);});
            p=m.Humans[0];ParkAllies(m);ParkEnemies(m);
            p.DebugTeleport(0,-14,0);p.Health=40f;
            m.SpawnPickup(PickupType.Medkit,new Vector3(0,0,-8));var it=m.Pickups[m.Pickups.Count-1];
            float px=it.Pos.x,pz=it.Pos.z;float dx=2.1f,dz=0f;bool ok=false;
            for(int k=0;k<16;k++){float a=k*Mathf.PI/8f;float cx=px+Mathf.Cos(a)*2.1f,cz=pz+Mathf.Sin(a)*2.1f;if(!m.Map.IsInsideObstacle(cx,cz,.4f)){dx=cx;dz=cz;ok=true;break;}}
            if(ok){p.DebugTeleport(dx,dz,0);for(int k=0;k<24&&m.Pickups.Count>0;k++)m.Tick(.05f);}
            Check("magnet widens pickup radius & grapple master boosts value",ok&&p.Health>=199f,"hp="+p.Health);
            p.Cooldown1ReadyAt=m.Now+6f;p.Cooldown2ReadyAt=m.Now+6f;p.Ammo=3;p.ApplyPickup(PickupType.CooldownChip,1f,m.Now);
            Check("cooldown chip resets abilities & reloads",p.CooldownRemaining1<=0f&&p.CooldownRemaining2<=0f&&p.Ammo==p.MaxAmmoNow);
            p.Overshield=0f;p.ApplyPickup(PickupType.Overshield,1f,m.Now);Check("overshield battery adds 100 shield",p.Overshield>=99f);
            p.DebugSetUlt(0f);p.ApplyPickup(PickupType.UltCore,1f,m.Now);Check("ult core grants 45% charge",p.UltimateCharge>=44.9f);
            var dummy=m.RedTeam[0];ParkEnemies(m,dummy);dummy.MaxHealth=1000;dummy.Health=1000;dummy.Armor=0;p.DebugTeleport(0,-10,0);dummy.DebugTeleport(0,-4,180);
            p.ApplyPickup(PickupType.Rage,1f,m.Now);p.NextFireAt=0;float r0=dummy.PoolTotal;Pulse(m,CmdAim(p,dummy.Center,fire:true));
            Check("rage potion +35% damage",Mathf.Abs((r0-dummy.PoolTotal)-17f*1.35f)<.4f,"drop="+(r0-dummy.PoolTotal));
            p.DebugTeleport(0,-20,0);p.ApplyPickup(PickupType.Haste,1f,m.Now);StepCmd(m,()=>CmdYaw(p,0,0,new Vector2(0,1)),.8f);
            Check("haste boots speed up movement",p.Position.z+20f>5.4f,"moved="+(p.Position.z+20f));
            p.DebugTeleport(0,-22,0);
            p.Cooldown1ReadyAt=0f;p.ApplyPickup(PickupType.Grapple,1f,m.Now);StepCmd(m,()=>CmdYaw(p,0,0),.4f);
            Check("grapple hook launches forward",p.Position.z>-18f,"z="+p.Position.z);

            // Grant all 36 augments together without breaking anything.
            m=Setup(209,HeroId.Falcon,r=>{for(int i=0;i<36;i++)r.HumanPerks[0].Add(i);});
            p=m.Humans[0];ParkAllies(m);ParkEnemies(m);p.DebugTeleport(0,-10,0);StepCmd(m,()=>CmdYaw(p,0,0),.3f);
            Check("all 36 augments active together",p.DebugPerkCount()==36&&p.MaxArmor==100f&&p.MaxAmmoNow==51);
            yield return null;
        }

        // ---------- SOULS, REVIVES & RESPAWNS ----------
        IEnumerator PickupAndSoulChecks()
        {
            var m=Setup(301,HeroId.Falcon);var p=m.Humans[0];ParkAllies(m);ParkEnemies(m);
            // Controlled soul revive.
            var ally=m.BlueTeam[1];p.DebugTeleport(0,-8,0);ally.DebugTeleport(0,-4,0);
            ally.ApplyTrueDamage(99999f,null);
            Check("death leaves a soulbloom",!ally.Alive&&ally.SoulAvailable&&m.Souls.Count>=1&&ally.RespawnAt-m.Now>4.8f);
            p.DebugTeleport(.5f,-4,0);
            StepCmd(m,()=>CmdYaw(p,0,0),.6f);
            Check("soul revive is in progress",ally.ReviveProgress>0f&&!ally.Alive);
            StepCmd(m,()=>CmdYaw(p,0,0),.65f);
            Check("standing near soulbloom revives ally at half health",ally.Alive&&Mathf.Abs(ally.Health-150f)<2f&&Mathf.Abs(ally.Armor-150f)<2f,"hp="+ally.Health+" armor="+ally.Armor);
            Check("revived ally soul is consumed",m.Souls.TrueForAll(s=>s.Actor!=ally));
            // Auto respawn far from team.
            var ally2=m.BlueTeam[2];ally2.DebugTeleport(15,-24,0);p.DebugTeleport(-15,10,0);ally2.ApplyTrueDamage(99999f,null);
            float delay=ally2.RespawnAt-m.Now;
            StepCmd(m,()=>CmdYaw(p,0,0),delay+.25f);
            Check("unrevived ally respawns at base",ally2.Alive&&Vector3.Distance(ally2.Position,ArcticStationMap.SpawnPoint(Team.Blue,2))<1.5f&&delay>4.8f);
            // Field medic speeds soul revive.
            p.DebugAddPerk(AugId.FieldMedic);
            var ally3=m.BlueTeam[3];p.DebugTeleport(8,-10,0);ally3.DebugTeleport(8,-6,0);ally3.ApplyTrueDamage(99999f,null);
            p.DebugTeleport(8.4f,-6,0);
            StepCmd(m,()=>CmdYaw(p,0,0),.85f);
            Check("field medic revives faster",ally3.Alive&&m.Souls.TrueForAll(s=>s.Actor!=ally3));
            yield return null;
        }

        // ---------- STORM, CAPTURE & ROUND FLOW ----------
        IEnumerator StormAndRoundFlowChecks()
        {
            var m=Setup(401,HeroId.Falcon,r=>{r.Modifiers[0]=RoundModifier.Storm;});
            var p=m.Humans[0];ParkAllies(m);ParkEnemies(m);p.DebugTeleport(0,-14,0);
            StepCmd(m,()=>CmdYaw(p,0,0),25f);
            Check("storm shrinks over time",m.StormRadius>10f&&m.StormRadius<30f,"radius="+m.StormRadius);
            Check("storm wall visual exists",m.Root.Find("Transients/StormWall")!=null);
            p.DebugTeleport(19f,30f,0);float h0=p.Health;
            StepCmd(m,()=>CmdYaw(p,0,0),1.0f);
            Check("storm damages heroes outside the safe zone",h0-p.Health>8f&&h0-p.Health<17f,"loss="+(h0-p.Health));
            p.DebugTeleport(0,-10,0);float h1=p.Health;
            StepCmd(m,()=>CmdYaw(p,0,0),1.0f);
            Check("safe zone prevents storm damage",Mathf.Abs(h1-p.Health)<.01f);

            // Standard capture flow.
            m=Setup(402,HeroId.Falcon);p=m.Humans[0];var e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            p.DebugTeleport(0,0,0);e.DebugTeleport(18,28,180);
            StepCmd(m,()=>CmdYaw(p,0,0),4.5f);
            Check("blue captures neutral core",m.PointOwner==0&&m.ScoreBlue>0f&&m.Map.CurrentOwner==0,"owner="+m.PointOwner+" score="+m.ScoreBlue);
            StepCmd(m,()=>CmdYaw(p,0,0),1.0f);
            Check("owned core keeps scoring",m.ScoreBlue>2f);
            e.DebugTeleport(1.2f,1.2f,180);float prog=m.CaptureProgress;float sb=m.ScoreBlue;
            StepCmd(m,()=>CmdYaw(p,0,0),.6f);
            Check("contested core pauses capture but keeps scoring",Mathf.Abs(m.CaptureProgress-prog)<.01f&&m.ScoreBlue>sb+1f);
            p.DebugTeleport(10,-20,0);e.DebugTeleport(1.2f,1.2f,180);
            StepCmd(m,()=>CmdYaw(p,0,0),3.0f);
            Check("red decaptures blue core",m.PointOwner==-1&&m.CaptureTeam==1);
            StepCmd(m,()=>CmdYaw(p,0,0),4.6f);
            Check("red captures core",m.PointOwner==1&&m.ScoreRed>0f,"owner="+m.PointOwner+" red="+m.ScoreRed);
            Check("map point visual follows owner",m.Map.CurrentOwner==1);
            // Finish round on blue score threshold.
            e.DebugTeleport(18,28,180);m.PointOwner=0;m.CaptureTeam=-1;m.CaptureProgress=0;
            m.ScoreBlue=99.2f;m.ScoreRed=20f;
            StepCmd(m,()=>CmdYaw(p,0,0),1.6f);
            Check("round ends at 100% score",m.RoundFinished&&m.BlueWonRound&&m.Run.RoundIndex==1&&m.Run.RoundBlueScore[0]>=99);
            Check("map point visual follows manual owner",root.Map.CurrentOwner==m.PointOwner);
            // RoundOver -> draft (auto) -> next countdown.
            root.DebugEnterRoundOver();
            float waited=0f;while(root.Phase==GamePhase.RoundOver&&waited<5f){yield return new WaitForSecondsRealtime(.1f);waited+=.1f;}
            Check("round over transitions to roguelike draft",root.Phase==GamePhase.Draft&&root.DraftOffer!=null&&root.DraftOffer.Count==3&&Time.timeScale==0f,"phase="+root.Phase);
            Check("draft halts simulation clock",root.Match!=null&&root.Match.RoundFinished);
            root.AutoDraft=true;waited=0f;while(root.Phase==GamePhase.Draft&&waited<4f){yield return new WaitForSecondsRealtime(.1f);waited+=.1f;}
            root.AutoDraft=false;
            Check("draft pick advances to next round",root.Phase==GamePhase.Countdown&&root.Run.HumanPerks[0].Count==1&&root.Run.BotPerks[1][0].Count==1&&Time.timeScale==1f,"phase="+root.Phase+" perks="+root.Run.HumanPerks[0].Count);
            Check("new round materialises with fresh actors",root.Match!=null&&root.Match.Humans[0]!=null&&!root.Match.RoundFinished&&root.Match.Actors.Count==10);
            Check("picked augment applied to actor",root.Match.Humans[0].HasPerk(root.Run.HumanPerks[0][0]));

            // Losing a round goes to results.
            m=Setup(403,HeroId.Falcon);ParkAllies(m);ParkEnemies(m);m.PointOwner=1;m.CaptureTeam=-1;m.ScoreRed=99.3f;m.ScoreBlue=10f;
            StepCmd(m,()=>CmdYaw(m.Humans[0],0,0),1.5f);
            Check("red score threshold ends round as loss",m.RoundFinished&&!m.BlueWonRound&&m.Run.RoundIndex==0);
            root.DebugEnterRoundOver();waited=0f;while(root.Phase==GamePhase.RoundOver&&waited<5f){yield return new WaitForSecondsRealtime(.1f);waited+=.1f;}
            Check("losing round leads to results",root.Phase==GamePhase.Results&&!root.ResultsWin&&Time.timeScale==0f,"phase="+root.Phase);
        }

        // ---------- COMPETITIVE RULES & BOT AI (v1.4.0) ----------
        IEnumerator CompetitiveChecks()
        {
            // Overtime: neutral point, blue capturing when the 120s clock expires -> overtime -> capture wins the round.
            var m=Setup(601,HeroId.Falcon);var p=m.Humans[0];var e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            e.DebugTeleport(18,28,180);p.DebugTeleport(0,0,0);m.RoundElapsed=118.2f;
            StepCmd(m,()=>CmdYaw(p,0,0),.85f);
            e.DebugTeleport(1.0f,1.0f,180);
            StepCmd(m,()=>CmdYaw(p,0,0),1.3f);
            Check("overtime starts when time expires while capturing",m.Overtime&&!m.RoundFinished&&m.CaptureTeam==0&&m.CaptureProgress>10f&&m.RoundElapsed>=FrontlineDefs.RoundTimeLimit,"ot="+m.Overtime+" t="+m.RoundElapsed+" prog="+m.CaptureProgress);
            e.DebugTeleport(18,28,180);
            StepCmd(m,()=>CmdYaw(p,0,0),4.6f);
            Check("overtime capture wins round for capturing team",m.RoundFinished&&m.BlueWonRound&&m.RoundEndReason.Contains("加时")&&root.Run.History.Count>0&&root.Run.History[root.Run.History.Count-1].Contains("加时"),"reason="+m.RoundEndReason);

            // Overtime lost: progress decays to zero -> falls back to score / point-owner tiebreak.
            m=Setup(602,HeroId.Falcon);p=m.Humans[0];e=m.RedTeam[0];ParkAllies(m);ParkEnemies(m,e);
            e.DebugTeleport(18,28,180);p.DebugTeleport(0,0,0);m.RoundElapsed=118.9f;m.ScoreBlue=12f;m.ScoreRed=12f;
            StepCmd(m,()=>CmdYaw(p,0,0),1.2f);
            bool otEntered=m.Overtime&&!m.RoundFinished;
            p.DebugTeleport(12,-20,0);
            StepCmd(m,()=>CmdYaw(p,0,0),1.8f);
            Check("overtime lost capture falls back to score",otEntered&&m.RoundFinished&&!m.BlueWonRound&&m.RoundEndReason.Contains("加时"),"ot="+otEntered+" reason="+m.RoundEndReason);

            // First blood, double/triple kill, assist & streak -> aggregated into the run at round end.
            m=Setup(603,HeroId.Falcon);p=m.Humans[0];var r0=m.RedTeam[0];var r1=m.RedTeam[1];var r2=m.RedTeam[2];var ally=m.BlueTeam[1];
            ParkAllies(m,ally);ParkEnemies(m);
            p.DebugTeleport(0,-10,0);r0.DebugTeleport(0,-5,180);r1.DebugTeleport(1.2f,-5,180);ally.DebugTeleport(2.4f,-9,0);
            r0.MaxHealth=10;r0.Health=10;r0.Armor=0;r1.MaxHealth=20;r1.Health=20;r1.Armor=0;r2.MaxHealth=10;r2.Health=10;r2.Armor=0;
            float chip=ally.DealDamage(r1,10f,r1.Center,1f,false,false,false,true,false,false);
            p.NextFireAt=0;Pulse(m,CmdAim(p,r0.Center,fire:true));
            Check("first blood announced on first kill",chip>0f&&p.Kills==1&&p.FirstBloods==1&&m.RoundFirstBloodTeam==0&&m.FirstBloodDone&&m.Announcement.Contains("首杀"),"kills="+p.Kills+" fb="+p.FirstBloods+" ann="+m.Announcement);
            p.NextFireAt=0;Pulse(m,CmdAim(p,r1.Center,fire:true));
            Check("double kill counted and announced",p.Kills==2&&p.MultiKillChain==2&&p.Multikills==1&&m.Announcement.Contains("双杀"),"chain="+p.MultiKillChain+" mk="+p.Multikills+" ann="+m.Announcement);
            Check("assist credited to chip-damage ally",ally.Assists==1,"assists="+ally.Assists);
            r2.DebugTeleport(-1.2f,-5,180);
            p.NextFireAt=0;Pulse(m,CmdAim(p,r2.Center,fire:true));
            Check("triple kill extends chain and first blood stays single",p.Kills==3&&p.MultiKillChain==3&&p.Multikills==1&&p.MaxMultiChain==3&&p.BestStreak==3&&p.FirstBloods==1&&m.Announcement.Contains("三杀"),"chain="+p.MultiKillChain+" mk="+p.Multikills+" fb="+p.FirstBloods+" ann="+m.Announcement);
            p.DebugTeleport(0,0,0);m.PointOwner=0;m.CaptureTeam=-1;m.CaptureProgress=0;m.ScoreBlue=99.5f;
            StepCmd(m,()=>CmdYaw(p,0,0),.8f);
            Check("run aggregates competitive stats at round end",m.RoundFinished&&root.Run.HumanKills[0]==3&&root.Run.HumanAssists[0]==0&&root.Run.HumanFirstBloods[0]==1&&root.Run.HumanMultikills[0]==1&&root.Run.HumanBestStreak[0]>=3&&root.Run.HumanObjectiveTime[0]>0f,"kills="+root.Run.HumanKills[0]+" mk="+root.Run.HumanMultikills[0]+" obj="+root.Run.HumanObjectiveTime[0]);

            // Bot AI: seeks a nearby supply drop and grabs it.
            m=Setup(604,HeroId.Falcon);ParkAllies(m);ParkEnemies(m);
            m.Pickups.Clear();m.SpawnPickup(PickupType.Haste,new Vector3(4f,-8f,0));
            var pk=m.Pickups[m.Pickups.Count-1];var picker=m.RedTeam[1];
            Vector3 toward=new Vector3(-pk.Pos.x,0,-pk.Pos.z);toward=toward.sqrMagnitude>.01f?toward.normalized:Vector3.forward;
            picker.DebugTeleport(pk.Pos.x+toward.x*3f,pk.Pos.z+toward.z*3f,180);
            m.BotsEnabled=true;
            for(int k=0;k<140&&m.Pickups.Contains(pk)&&!m.RoundFinished;k++)m.Tick(.05f);
            Check("bot seeks and grabs a supply drop",!m.Pickups.Contains(pk)&&!m.RoundFinished,"left="+m.Pickups.Count);
            m.BotsEnabled=false;

            // Bot AI: leaves the storm zone toward the safe centre even with an enemy nearby.
            m=Setup(605,HeroId.Falcon,r=>{r.Modifiers=new[]{RoundModifier.Storm,RoundModifier.Storm,RoundModifier.FinalBoss};});
            ParkAllies(m);ParkEnemies(m);
            var runner=m.RedTeam[1];var p2=m.Humans[0];
            p2.DebugTeleport(17f,0f,180);p2.MaxHealth=5000;p2.Health=5000;
            runner.DebugTeleport(20f,0f,180);
            m.RoundElapsed=58f;m.BotsEnabled=true;
            for(int k=0;k<30&&!m.RoundFinished;k++)m.Tick(.05f);
            float runnerDist=new Vector2(runner.Position.x,runner.Position.z).magnitude;
            Check("bot leaves storm zone toward centre",runner.Alive&&runnerDist<16.5f,"dist="+runnerDist);
            m.BotsEnabled=false;

            // Bot AI: runs to a fallen ally's soulbloom and revives them.
            m=Setup(606,HeroId.Falcon);ParkAllies(m);ParkEnemies(m);
            var fallen=m.BlueTeam[1];var medic=m.BlueTeam[2];
            fallen.DebugTeleport(6f,-12f,180);
            fallen.ApplyTrueDamage(9999f,m.RedTeam[0]);
            Check("soulbloom spawned for bot revive",!fallen.Alive&&fallen.SoulAvailable&&m.Souls.Count>=1);
            medic.DebugTeleport(6f,-17.5f,0);
            m.BotsEnabled=true;float waited=0f;
            for(int k=0;k<90&&!fallen.Alive&&!m.RoundFinished;k++){m.Tick(.05f);waited+=.05f;}
            Check("bot walks to soulbloom and revives ally",fallen.Alive&&fallen.Position.z>-13f,"alive="+fallen.Alive+" t="+waited.ToString("0.00"));
            m.BotsEnabled=false;
            yield return null;
        }

        // ---------- PAUSE, RESULTS, 2P DRAFT ----------
        IEnumerator PauseAndResultsChecks()
        {
            // Pause freezes scaled time; menu navigation & sound toggle; resume.
            var m=Setup(501,HeroId.Falcon);root.ManualSim=false;root.P1Input.Injected=true;root.P1Input.InjectedFrame=default;
            yield return null;
            float t0=Time.timeScale;
            root.P1Input.InjectedFrame=new CombatInput{Pause=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("escape pauses match",root.Paused&&Time.timeScale==0f&&Cursor.lockState==CursorLockMode.None,"paused="+root.Paused+" ts="+Time.timeScale);
            float now0=root.Match.Now;yield return new WaitForSecondsRealtime(.3f);
            Check("paused match clock frozen",Mathf.Abs(root.Match.Now-now0)<.001f);
            for(int i=0;i<3;i++){root.P1Input.InjectedFrame=new CombatInput{MenuDown=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;}
            Check("pause menu navigates",root.PauseIndex==3,"idx="+root.PauseIndex);
            root.P1Input.InjectedFrame=new CombatInput{Confirm=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("pause menu toggles sound",root.Sound.Muted);
            root.Sound.Muted=false;
            root.P1Input.InjectedFrame=new CombatInput{Pause=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("escape resumes match",!root.Paused&&Time.timeScale==1f);
            // Restart round from pause menu.
            var oldMatch=root.Match;root.DebugOpenPause();
            root.P1Input.InjectedFrame=new CombatInput{MenuDown=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("pause cursor moved to restart",root.PauseIndex==1);
            root.P1Input.InjectedFrame=new CombatInput{Confirm=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("restart round rebuilds clean match",root.Phase==GamePhase.Countdown&&root.Match!=null&&root.Match!=oldMatch&&!root.Paused&&Time.timeScale==1f);
            root.P1Input.Injected=false;root.ManualSim=true;root.EnterHeroSelect(true);Time.timeScale=1f;

            // Results screen confirm -> hero select.
            m=Setup(502,HeroId.Falcon);root.DebugForceResults(true);root.P1Input.Injected=true;root.P1Input.InjectedFrame=default;
            yield return new WaitForSecondsRealtime(.6f);
            Check("results phase active",root.Phase==GamePhase.Results&&root.ResultsWin&&Time.timeScale==0f);
            root.P1Input.InjectedFrame=new CombatInput{Confirm=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("results confirm returns to hero select",root.Phase==GamePhase.HeroSelect&&root.Match==null&&Time.timeScale==1f&&root.StageRig!=null&&root.Cam1.Cam.rect.width==1f);
            // Results retry same heroes.
            m=Setup(503,HeroId.Bulwark);int oldSeed=root.Run.Seed;HeroId oldHero=root.Run.P1Hero;root.DebugForceResults(false);yield return new WaitForSecondsRealtime(.6f);
            root.P1Input.InjectedFrame=new CombatInput{Reload=true};yield return null;root.P1Input.InjectedFrame=default;yield return null;
            Check("results retry restarts run with same hero",root.Phase==GamePhase.Countdown&&root.Run.RoundIndex==0&&root.Run.P1Hero==oldHero&&root.Run.HumanPerks[0].Count==0&&root.Match!=null&&root.Match.Humans[0].HeroId==oldHero,"phase="+root.Phase);
            root.P1Input.Injected=false;

            // Two-player independent draft.
            m=Setup(504,HeroId.Falcon,r=>{},p2:true);root.DebugEnterDraft();
            Check("draft opens for p1 first",root.Phase==GamePhase.Draft&&root.DraftPlayerIndex==0&&root.DraftOffer.Count==3&&Time.timeScale==0f);
            root.AutoDraft=true;float w=0f;while(root.Phase==GamePhase.Draft&&w<6f){yield return new WaitForSecondsRealtime(.1f);w+=.1f;}
            root.AutoDraft=false;
            Check("p1 and p2 draft independently",root.Run.HumanPerks[0].Count==1&&root.Run.HumanPerks[1].Count==1,"p="+root.Run.HumanPerks[0].Count+"/"+root.Run.HumanPerks[1].Count);
            Check("two-player draft begins next round",root.Phase==GamePhase.Countdown&&root.Match!=null&&root.Match.Humans[1]!=null&&root.Match.Humans[1].HasPerk(root.Run.HumanPerks[1][0]));
            root.ManualSim=true;root.EnterHeroSelect(true);root.ManualSim=false;Time.timeScale=1f;
            yield return null;
        }

        // ---------- BOSS ROUND ----------
        IEnumerator BossChecks()
        {
            var m=Setup(601,HeroId.Falcon,r=>{r.Modifiers[2]=RoundModifier.FinalBoss;r.RoundIndex=2;});
            var p=m.Humans[0];var boss=m.Boss;
            Check("final round spawns warden boss",boss!=null&&boss.IsBoss&&boss.HeroId==HeroId.Warden&&boss.Def.MaxHealth==2400&&boss.Def.MaxArmor==600&&boss.Bot!=null);
            Check("boss team has four escorts",m.RedTeam.Count==5&&boss!=null&&m.RedTeam[0]==boss&&!m.RedTeam[1].IsBoss&&!m.RedTeam[4].IsBoss);
            Check("boss rig is large",boss!=null&&boss.Rig.IsBoss&&boss.Rig.S>1.4f);
            if(boss!=null)
            {
                ParkAllies(m);ParkEnemies(m,boss);p.DebugTeleport(0,-8,0);p.Health=200;p.Armor=0;p.Overshield=0;p.StunUntil=0;
                boss.DebugTeleport(0,-3.2f,180);boss.NextBossSlam=0f;boss.BotHasCommand=true;
                bool sawBossBolt=false;float ph=p.Health;
                for(int i=0;i<26;i++){boss.BotCommand=CmdAim(boss,p.Center,fire:true);m.SetHumanCommand(0,CmdYaw(p,0,0));m.Tick(.05f);if(m.Projectiles.Exists(x=>x.K==Projectile.Kind.BossBolt))sawBossBolt=true;}
                Check("boss fires ice-core cannon",sawBossBolt);
                Check("boss melee slam hits & staggers",ph-p.Health>30f&&p.Position.z<-8.4f,"hp="+p.Health+" z="+p.Position.z);
                Check("boss ignores stun effects",UnaffectedByStun(boss,m));
                // Kill boss: reward + score + loot + no respawn.
                boss.BotHasCommand=false;boss.Health=5f;boss.Armor=0f;boss.StunUntil=0f;
                p.DebugTeleport(0,-12,0);p.Health=200;p.StunUntil=0;p.InvulnerableUntil=0;boss.DebugTeleport(0,-4,180);
                float sb=m.ScoreBlue;int pickupsBefore=m.Pickups.Count;
                StepCmd(m,()=>CmdAim(p,boss.Center,fire:true),.35f);
                Check("warden can be defeated",!boss.Alive);
                Check("boss defeat grants score & loot",m.ScoreBlue>=sb+29.5f&&m.Pickups.Count>=pickupsBefore+3,"score+"+(m.ScoreBlue-sb)+" pickups+"+(m.Pickups.Count-pickupsBefore));
                Check("boss death announcement",m.Announcement.Contains("巨像"));
                Step(m,6.0f);
                Check("boss does not respawn",!boss.Alive&&m.Souls.TrueForAll(s=>s.Actor!=boss));
            }
            yield return null;
        }
        static bool UnaffectedByStun(HeroActor a,ControlMatch m){a.ApplyStun(2f);return a.StunUntil<=m.Now+.01f;}

        // ---------- VISUAL SCREENSHOTS ----------
        IEnumerator VisualCaptureChecks()
        {
            // One-player live gameplay (AI-driven hero for screenshot).
            root.AutoPlayHumans=true;root.AutoDraft=false;root.DebugStartCustomRun(701,HeroId.Bulwark,HeroId.Falcon,false,r=>{},true);
            root.DebugBeginPlaying();root.ManualSim=true;
            Step(root.Match,2.2f);
            root.ManualSim=false;
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("gameplay_solo");
            Check("solo live hud render",root.Match!=null&&root.Cam1.gameObject.activeSelf&&root.Match.Humans[0]!=null&&Vector3.Distance(root.Match.Humans[0].Position,ArcticStationMap.SpawnPoint(Team.Blue,0))>1f);
            root.EnterHeroSelect(false);Time.timeScale=1f;root.P1Input.Injected=false;root.P2Input.Injected=false;
            // Two-player split-screen live gameplay.
            root.AutoPlayHumans=true;root.DebugStartCustomRun(702,HeroId.Lumen,HeroId.Vesper,true,r=>{},true);
            root.DebugBeginPlaying();root.ManualSim=true;
            Step(root.Match,2.6f);
            root.ManualSim=false;
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shot("gameplay_split");
            Check("split live both viewports",root.Cam1.Cam.rect.width==.5f&&root.Cam2.gameObject.activeSelf&&root.Cam2.Cam.rect.x==.5f&&root.Match.Humans[1]!=null);
            root.EnterHeroSelect(false);Time.timeScale=1f;
            // Boss round live.
            root.AutoPlayHumans=true;root.DebugStartCustomRun(703,HeroId.Falcon,HeroId.Lumen,true,r=>{r.Modifiers[2]=RoundModifier.FinalBoss;r.RoundIndex=2;},true);
            root.DebugBeginPlaying();root.ManualSim=true;
            Step(root.Match,3.2f);
            if(root.Match.Boss!=null)root.Match.Boss.DebugTeleport(0,3.5f,180);
            if(root.Match.Humans[0]!=null)root.Match.Humans[0].DebugTeleport(-1.8f,-6.5f,0);
            Step(root.Match,.8f);
            root.ManualSim=false;
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("boss_round");
            Check("boss live round renders",root.Match!=null&&root.Match.Boss!=null&&root.Cam2.gameObject.activeSelf);
            // Draft overlay screenshot.
            root.ManualSim=true;root.AutoDraft=false;root.DebugEnterDraft();
            yield return new WaitForSecondsRealtime(.45f);
            yield return Shot("draft_overlay");
            Check("draft overlay renders 3 cards",root.Phase==GamePhase.Draft&&root.DraftOffer.Count==3);
            root.EnterHeroSelect(false);Time.timeScale=1f;
            // Results overlay.
            root.DebugForceResults(true);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Shot("results_overlay");
            Check("results overlay renders",root.Phase==GamePhase.Results);
            root.EnterHeroSelect(false);Time.timeScale=1f;
            // Pause overlay.
            root.AutoPlayHumans=true;root.DebugStartCustomRun(704,HeroId.Falcon,HeroId.Falcon,false,r=>{},true);
            root.DebugBeginPlaying();root.ManualSim=false;
            yield return new WaitForSecondsRealtime(.9f);
            root.DebugOpenPause();
            yield return new WaitForSecondsRealtime(.2f);
            yield return Shot("pause_overlay");
            Check("pause overlay renders",root.Paused&&Time.timeScale==0f);
            root.Paused=false;Time.timeScale=1f;root.EnterHeroSelect(false);Time.timeScale=1f;
            // Two-player hero select.
            root.DebugJoinP2(InputKind.Keyboard2,0);root.P2HeroIndex=3;
            yield return new WaitForSecondsRealtime(.15f);
            yield return Shot("select_party");
            Check("party hero select renders",root.P2Joined&&root.Phase==GamePhase.HeroSelect);
            root.EnterHeroSelect(false);root.AutoPlayHumans=false;root.AutoDraft=false;root.ManualSim=false;Time.timeScale=1f;
            yield return null;
        }

        // ---------- FULL AI 5v5 RUN (FAST-FORWARD) ----------
        static float TotalDamage(ControlMatch m){float s=0;for(int i=0;i<m.Actors.Count;i++)s+=m.Actors[i].DamageDealt;return s;}
        static float TotalHealing(ControlMatch m){float s=0;for(int i=0;i<m.Actors.Count;i++)s+=m.Actors[i].HealingDone;return s;}
        static bool AllActorsInBounds(ControlMatch m)
        {
            for(int i=0;i<m.Actors.Count;i++)
            {
                var a=m.Actors[i];Vector3 p=a.Position;
                if(float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsNaN(p.z)||float.IsInfinity(p.x))return false;
                if(Mathf.Abs(p.x)>23f||Mathf.Abs(p.z)>35f||p.y<-0.2f||p.y>6f)return false;
            }
            return true;
        }
        IEnumerator FullAutoSimulation()
        {
            root.AutoPlayHumans=true;root.AutoDraft=true;root.ManualSim=true;
            UnityEngine.Random.InitState(801);
            root.DebugStartCustomRun(801,HeroId.Falcon,HeroId.Lumen,true,r=>{r.Modifiers=new[]{RoundModifier.SupplyStorm,RoundModifier.EliteHunt,RoundModifier.FinalBoss};},true);
            root.DebugBeginPlaying();root.ManualSim=true;
            int roundsPlayed=0;float totalHumanDamage=0f;float totalDamageAll=0f;int totalKills=0;bool sawDraft=false;
            for(int round=0;round<3;round++)
            {
                if(root.Phase!=GamePhase.Playing){Check("auto simulation in playing phase",false,"round="+round+" phase="+root.Phase);break;}
                var m=root.Match;
                int ticks=0;while(!m.RoundFinished&&ticks<2700){m.Tick(.05f);ticks++;}
                roundsPlayed++;
                float dmg=TotalDamage(m);int kills=m.TotalKillsBlue+m.TotalKillsRed;
                totalDamageAll+=dmg;totalKills+=kills;if(m.Humans[0]!=null)totalHumanDamage+=m.Humans[0].DamageDealt;if(m.Humans[1]!=null)totalHumanDamage+=m.Humans[1].DamageDealt;
                Check("auto round "+(round+1)+" finishes",m.RoundFinished,"elapsed="+m.RoundElapsed+" score="+m.ScoreBlue+":"+m.ScoreRed+" ticks="+ticks);
                Check("auto round "+(round+1)+" has real combat",dmg>300f&&kills>=1,"dmg="+dmg+" kills="+kills);
                Check("auto round "+(round+1)+" actors stay in bounds",AllActorsInBounds(m));
                if(round==2)Check("boss present in final auto round",m.Boss!=null&&m.Boss.IsBoss&&m.Boss.HeroId==HeroId.Warden);
                bool won=m.BlueWonRound;
                root.DebugEnterRoundOver();
                float w=0f;while(root.Phase==GamePhase.RoundOver&&w<5f){yield return new WaitForSecondsRealtime(.1f);w+=.1f;}
                if(root.Phase==GamePhase.Results)
                {
                    Check("auto results screen matches outcome",root.ResultsWin==won&&root.Run.RunWon==(won&&root.Run.RoundIndex>=FrontlineRun.Rounds),"win="+won+" runWon="+root.Run.RunWon+" idx="+root.Run.RoundIndex);
                    break;
                }
                if(!won){Check("auto loss should lead to results",false,"phase="+root.Phase);break;}
                Check("auto round "+(round+1)+" enters draft after win",root.Phase==GamePhase.Draft,"phase="+root.Phase);
                w=0f;while(root.Phase==GamePhase.Draft&&w<7f){yield return new WaitForSecondsRealtime(.1f);w+=.1f;}
                sawDraft=true;
                Check("auto draft grants both players an augment",root.Phase==GamePhase.Countdown&&root.Run.HumanPerks[0].Count==round+1&&root.Run.HumanPerks[1].Count==round+1,"phase="+root.Phase+" p1="+root.Run.HumanPerks[0].Count+" p2="+root.Run.HumanPerks[1].Count);
                Check("bots gained augments per round",root.Run.BotPerks[1][4].Count==round+1&&root.Run.BotPerks[0][2].Count==round+1,"red="+root.Run.BotPerks[1][4].Count+" blue="+root.Run.BotPerks[0][2].Count);
                if(root.Phase!=GamePhase.Countdown)break;
                root.DebugBeginPlaying();
            }
            Check("auto simulation played at least one full round",roundsPlayed>=1,"rounds="+roundsPlayed);
            Check("auto simulation produced damage/kills",totalDamageAll>500f&&totalKills>=1,"dmg="+totalDamageAll+" kills="+totalKills+" humanDmg="+totalHumanDamage);
            Check("autopilot human heroes contribute",totalHumanDamage>0f,"humanDmg="+totalHumanDamage);
            Check("run history recorded",root.Run.History.Count>=1&&(root.Run.RoundBlueScore[0]+root.Run.RoundRedScore[0])>0,"hist="+root.Run.History.Count+" score="+root.Run.RoundBlueScore[0]+":"+root.Run.RoundRedScore[0]);
            Check("drafts occurred if rounds won",roundsPlayed==1||sawDraft);

            // Always validate a complete standalone final-boss round with full AI squads.
            root.EnterHeroSelect(false);Time.timeScale=1f;
            // Standalone final-boss round with autopilot squads, fast-forwarded to completion.
            root.AutoPlayHumans=true;root.AutoDraft=true;root.ManualSim=true;
            UnityEngine.Random.InitState(802);
            root.DebugStartCustomRun(802,HeroId.Falcon,HeroId.Lumen,true,r=>{r.Modifiers=new[]{RoundModifier.Storm,RoundModifier.SupplyStorm,RoundModifier.FinalBoss};r.RoundIndex=2;},true);
            root.DebugBeginPlaying();root.ManualSim=true;
            var bm=root.Match;
            Check("standalone boss round spawns warden",bm!=null&&bm.Boss!=null&&bm.Boss.IsBoss);
            int bticks=0;while(bm!=null&&!bm.RoundFinished&&bticks<2700){bm.Tick(.05f);bticks++;}
            float bd0=bm!=null?TotalDamage(bm):0f;
            Check("standalone boss round finishes",bm!=null&&bm.RoundFinished,"elapsed="+(bm!=null?bm.RoundElapsed:0)+" score="+(bm!=null?bm.ScoreBlue:0)+":"+(bm!=null?bm.ScoreRed:0));
            Check("standalone boss round has combat & phase",bm!=null&&bd0>500f&&AllActorsInBounds(bm),"dmg="+bd0);
            bool bwon=bm!=null&&bm.BlueWonRound;int bKills=bm!=null?bm.TotalKillsBlue+bm.TotalKillsRed:0;bool bossKilled=bm!=null&&bm.Boss!=null&&!bm.Boss.Alive;
            root.DebugEnterRoundOver();
            float bw=0f;while(root.Phase==GamePhase.RoundOver&&bw<5f){yield return new WaitForSecondsRealtime(.1f);bw+=.1f;}
            Check("boss round transitions to results",root.Phase==GamePhase.Results&&root.ResultsWin==bwon,"phase="+root.Phase+" won="+bwon+" score="+(bm!=null?bm.ScoreBlue+":"+bm.ScoreRed:""));
            Check("boss round produced kills/damage",bKills>=1&&bd0>0f,"kills="+bKills);
            Check("boss round may defeat warden or time out consistently",bm!=null&&(bossKilled||bwon||bm.ScoreRed>=100f||bm.RoundElapsed>=FrontlineDefs.RoundTimeLimit-0.2f));
            root.EnterHeroSelect(false);root.AutoPlayHumans=false;root.AutoDraft=false;root.ManualSim=false;Time.timeScale=1f;
            yield return null;
        }
        // ---------- RESET & CLEANUP ----------
        IEnumerator CleanupChecks()
        {
            yield return null;
            Check("exit restores hero select",root.Phase==GamePhase.HeroSelect&&root.Match==null&&root.Cam1.SelectMode&&root.Cam1.Cam.rect.width==1f&&!root.Cam2.gameObject.activeSelf);
            Check("exit restores time & cursor",Time.timeScale==1f&&Cursor.lockState==CursorLockMode.None&&Cursor.visible);
            Check("exit restores party defaults",root.P1Ready==false&&root.P2Ready==false&&!root.P2Joined);
            Check("stage rebuilt after cleanup",root.StageRig!=null&&root.StageRig.Hero==HeroId.Falcon);
            Check("vfx bounded after run",FrontlineVfx.ActiveEffects<90,"active="+FrontlineVfx.ActiveEffects);
            Check("audio clips synthesised",root.Sound.Get("rifle")!=null&&root.Sound.Get("explosion")!=null&&root.Sound.Get("ult")!=null&&root.Sound.Get("draft")!=null);
            Check("transient match roots cleaned",root.transform.Find("ControlMatch")==null&&root.transform.Find("HeroSelectStage")!=null);
            root.DebugStartCustomRun(999,HeroId.Vesper,HeroId.Bulwark,true,r=>{r.HumanPerks[0].Add(AugId.CooldownEngine);r.HumanPerks[1].Add(AugId.TwinMag);},false);
            Check("fresh custom run resets state",root.Run.RoundIndex==0&&root.Run.RoundsCleared==0&&root.Run.History.Count==0&&root.Run.P1Hero==HeroId.Vesper&&root.Run.HumanKills[0]==0&&root.P2Joined&&root.Match!=null);
            root.EnterHeroSelect(false);Time.timeScale=1f;
            yield return null;
            Check("second cleanup leaves select ready",root.Phase==GamePhase.HeroSelect&&root.Match==null&&root.transform.Find("ControlMatch")==null);
        }
    }
}
