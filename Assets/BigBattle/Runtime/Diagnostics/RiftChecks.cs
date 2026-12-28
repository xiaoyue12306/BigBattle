using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    public sealed partial class SmokeTest
    {
        BananaDuelist RiftFoe(Vector3 position,int health=120)
        {
            var go=new GameObject("Rift test foe");go.transform.SetParent(world.transform,false);
            var foe=go.AddComponent<BananaDuelist>();foe.SetupEnemy(world);foe.TrainingEnabled=false;
            foe.SetMaximumHealth(health);foe.Restore();foe.transform.position=position;foe.transform.rotation=Quaternion.LookRotation(Vector3.back);
            return foe;
        }
        MayhemAugments RiftCard(BananaPlayer hero,RiftRun rift,int id)
        {
            if(hero.Augments!=null)hero.Augments.Clear();
            var state=MayhemAugments.AttachRift(hero,rift);state.Apply(id);return state;
        }
        void RiftBaseline(RiftRun rift)
        {
            foreach(var p in rift.Players)
            {
                if(p.Actor==null)continue;if(p.Actor.Augments!=null)p.Actor.Augments.Clear();
                MayhemAugments.AttachRift(p.Actor,rift);p.BonusRebirthUsed=false;
            }
        }
        void RiftConfirmAll(RiftRun rift)
        {
            foreach(var p in rift.Humans){if(p.OfferLocked || p.Offer==null)continue;p.OfferSelection=0;rift.ConfirmDraft(p);}
        }
        void RiftFrames(RiftRun rift,CombatInput input=default(CombatInput))
        {
            foreach(var p in rift.Humans){if(p.Input==null)continue;p.Input.Injected=true;p.Input.InjectedFrame=input;}
        }
        int RiftNeutralBeasts(RiftRun rift)
        {
            int count=0;foreach(var actor in world.Actors)if(actor is RiftEnemy && actor.Team==9 && actor.Alive)count++;return count;
        }
        void RiftKillNeutralBeasts(RiftRun rift,BananaPlayer source)
        {
            foreach(var actor in world.Actors.ToArray())if(actor is RiftEnemy && actor.Team==9 && actor.Alive){actor.InvulnerableUntil=0;actor.Damage(9999,source,Vector3.zero,0);}
        }

        IEnumerator RiftChecks()
        {
            yield return RiftLobbyAndSplitChecks();
            yield return RiftFivePlayerChecks();
            yield return RiftMechanicsChecks();
            yield return RiftCoopProgressChecks();
            yield return RiftVersusChecks();
            yield return RiftHookChecks();
            Frame();world.PreferredMode=MatchMode.Garden;world.EnterPractice();yield return new WaitForSecondsRealtime(.05f);Frame();
            Check(!world.IsRift && world.Rift==null && !world.InRiftLobby && world.Transients.childCount==0 && world.Player.Augments==null && world.Player.MaxHealth==180 && world.CameraRig.Camera.rect==new Rect(0,0,1,1) && Object.FindObjectsOfType<AudioListener>().Length==1,"Final Rift cleanup restores the original single-camera practice baseline");
            world.StartBattle();yield return new WaitForSecondsRealtime(.08f);
            Check(!world.IsLane && !world.IsRift && world.Wave==1 && world.EnemyCount==2,"Original garden three-wave battle still starts after the party mode");
            world.EnterPractice();yield return new WaitForSecondsRealtime(.06f);
        }

        IEnumerator RiftLobbyAndSplitChecks()
        {
            Frame();world.PreferredMode=MatchMode.Garden;world.SelectHero(HeroKind.Banana);yield return Wait(.06f);
            world.OpenRiftLobby();yield return null;
            var lobby=world.RiftLobbyData;
            Check(world.InRiftLobby && lobby!=null && lobby.Players.Count==1 && world.State==SessionState.Practice && lobby.Players[0].Binding.Kind==InputKind.Keyboard,"冰渊劫境入口 opens a local lobby with P1 fixed to the primary device");
            var seat2=lobby.TryJoin(new InputBinding{Kind=InputKind.Keyboard,KeyboardLayout=1});
            var seat3=lobby.TryJoin(new InputBinding{Kind=InputKind.Xbox,DeviceIndex=0});
            var seat4=lobby.TryJoin(new InputBinding{Kind=InputKind.Xbox,DeviceIndex=1});
            var seat5=lobby.TryJoin(new InputBinding{Kind=InputKind.Xbox,DeviceIndex=2});
            Check(seat2 && seat3 && seat4 && seat5 && lobby.Players.Count==5 && lobby.Players[4].Slot==4,"Lobby joins the second keyboard layout and Xbox slots up to five local seats");
            Check(!lobby.TryJoin(new InputBinding{Kind=InputKind.Xbox,DeviceIndex=3}) && !lobby.TryJoin(new InputBinding{Kind=InputKind.Keyboard,KeyboardLayout=1}) && lobby.Players.Count==5,"Lobby rejects a sixth player and duplicate devices");
            lobby.Remove(lobby.Players[4]);lobby.Remove(lobby.Players[3]);
            Check(lobby.Players.Count==3 && lobby.Players[2].Slot==2 && lobby.Players[1].Binding.KeyboardLayout==1 && lobby.Players[2].Binding.DeviceIndex==0,"Removing seats keeps slot, team and device bookkeeping consistent");
            lobby.Players[0].Hero=HeroKind.Banana;lobby.Players[1].Hero=HeroKind.Yueyue;lobby.Players[2].Hero=HeroKind.Ali;
            Frame(new CombatInput{PracticeCharge=true});yield return null;Frame();
            bool toggled=lobby.Format==RiftFormat.Versus;
            Frame(new CombatInput{PracticeCharge=true});yield return null;Frame();
            Check(toggled && lobby.Format==RiftFormat.Coop,"P1 H / D-pad left input toggles between co-op and versus in the lobby");
            Frame(new CombatInput{Move=Vector2.right});yield return null;Frame();
            bool cycled=lobby.Players[0].Hero==HeroKind.Yueyue;
            lobby.Players[0].Hero=HeroKind.Banana;lobby.Players[1].Hero=HeroKind.Yueyue;lobby.Players[2].Hero=HeroKind.Ali;
            Check(cycled,"Lobby horizontal input cycles only that player's hero");
            yield return Wait(.08f);yield return Shot("40-rift-lobby");
            lobby.SetReady(lobby.Players[1],true);lobby.SetReady(lobby.Players[2],true);
            Frame(new CombatInput{Confirm=true});yield return null;Frame();
            Check(lobby!=null && lobby.Countdown>0 && lobby.Players[0].Ready,"All-ready seats start the short launch countdown");
            yield return new WaitForSecondsRealtime(1.35f);
            Frame();
            var rift=world.Rift;
            Check(world.IsRift && !world.InRiftLobby && rift!=null && world.State==SessionState.Battle && rift.Humans.Count==3 && rift.Players.Count==3,"Lobby countdown launches the real three-player co-op run");
            Check(rift!=null && world.Paused && rift.Phase==RiftPhase.Draft && rift.Round==0 && rift.Players[0].Hero==HeroKind.Banana && rift.Players[1].Hero==HeroKind.Yueyue && rift.Players[2].Hero==HeroKind.Ali,"Launch opens the paused opening augment draft with each chosen hero");
            if(rift==null)yield break;
            var p1=rift.Humans[0];var p2=rift.Humans[1];var p3=rift.Humans[2];
            RiftFrames(rift);
            Check(p1.Actor==world.Player && p2.Actor is YueyuePlayer && p3.Actor is AliPlayer && p1.Actor.PlayerSlot==0 && p2.Actor.PlayerSlot==1 && p3.Actor.PlayerSlot==2 && p1.Team==0 && p2.Team==0 && p3.Team==0,"Three local heroes use the real hero controllers on one co-op team");
            var rects=SplitScreenLayout.ForPlayers(3);bool cams=true;
            for(int i=0;i<3;i++){var c=rift.Humans[i].Camera;cams&=c!=null && c.Camera!=null && c.Camera.rect==rects[i] && c.Follow==rift.Humans[i].Actor;}
            cams&=rift.Humans[0].Camera==world.CameraRig;
            Check(cams && Object.FindObjectsOfType<AudioListener>().Length==1,"Three cameras use the automatic split-screen layout with one audio listener");
            bool offers=true;
            foreach(var p in rift.Humans)
            {
                var ids=new HashSet<int>();foreach(var c in p.Offer){if(c==null){offers=false;continue;}ids.Add(c.Id);offers&=RiftRules.HeroMatches(c.Id,p.Actor.VisualStyle);}
                offers&=ids.Count==3;
            }
            Check(offers && RiftRules.CardPool(0,true,null).Contains(9) && !RiftRules.CardPool(0,false,null).Contains(9) && RiftRules.CardPool(0,true,null).Contains(39) && !RiftRules.CardPool(3,true,null).Contains(39) && RiftRules.CardPool(8,true,null).Contains(42),"Every human receives three unique hero-valid offers; Rift pools exclude structures and versus-only restrictions");
            Frame();yield return Shot("41-rift-draft");
            Frame(new CombatInput{MenuStep=1});yield return null;Frame();
            bool moved=p1.OfferSelection==1;var oldIds=new HashSet<int>();foreach(var c in p1.Offer)oldIds.Add(c.Id);
            Frame(new CombatInput{Reroll=true});yield return null;Frame();
            bool rerolled=p1.OfferRerolls==0 && !oldIds.Contains(p1.Offer[0].Id) && !oldIds.Contains(p1.Offer[1].Id) && !oldIds.Contains(p1.Offer[2].Id) && !rift.RerollDraft(p1);
            Check(moved && rerolled,"Draft input navigation and the one-per-round refresh replace all three cards");
            int pick=p1.Offer[p1.OfferSelection].Id;
            Frame(new CombatInput{Confirm=true});yield return null;Frame();
            Check(p1.OfferLocked && p1.Actor.Augments.Chosen.Contains(pick),"Confirm locks the selected augment for P1");
            p2.Input.InjectedFrame=new CombatInput{Confirm=true};yield return null;p2.Input.InjectedFrame=default(CombatInput);
            Check(p2.OfferLocked,"P2 confirms independently on its own device");
            rift.CoopMinionQuota[0]=50;rift.CoopStormGrace[0]=0f;rift.CoopStormShrink[0]=.6f;rift.CoopStormEnd[0]=12.5f;rift.CoopStormDps[0]=0f;rift.SpawnInterval=9999f;
            rift.ConfirmDraft(p3);yield return null;
            Check(rift.Phase==RiftPhase.Combat && !world.Paused && rift.Round==1 && rift.Players.TrueForAll(p=>!p.OfferLocked),"All confirmations close the draft and start round one");
            yield return new WaitForSecondsRealtime(.7f);Frame();
            Check(rift.StormFx!=null && Mathf.Abs(rift.StormFx.VisualRadius-rift.StormRadius)<.7f && rift.StormRadius<16f,"The shadow-storm wall and ring visually track the shrinking safe-zone radius");
            Check(rift.SpawnedMinions>0 && rift.CoopEnemiesAlive>0,"Co-op waves spawn real Rift enemies from the edge portals");
            yield return Shot("42-rift-coop-split");
            Vector3 a1=p1.Actor.transform.position,a2=p2.Actor.transform.position,a3=p3.Actor.transform.position;
            Vector3 c1=p1.Camera.transform.position,c2=p2.Camera.transform.position;
            p2.Input.InjectedFrame=new CombatInput{Move=Vector2.up};yield return Wait(.28f);p2.Input.InjectedFrame=default(CombatInput);
            bool cameraMoved=Vector3.Distance(c2,p2.Camera.transform.position)>.3f && Vector3.Distance(c1,p1.Camera.transform.position)<.08f;
            Check(Vector3.Distance(a2,p2.Actor.transform.position)>.8f && Vector3.Distance(a1,p1.Actor.transform.position)<.05f && Vector3.Distance(a3,p3.Actor.transform.position)<.05f && cameraMoved,"P2 input moves only P2 and only P2's split-screen camera follows");
            int k1=p1.Kills,k2=p2.Kills,killed=0;
            foreach(var actor in world.Actors.ToArray())if(actor is RiftEnemy && actor.Team==1 && actor.Alive){actor.InvulnerableUntil=0;actor.Damage(9999,killed==0?p1.Actor:p2.Actor,Vector3.zero,0);killed++;}
            yield return null;
            Check(killed>=2 && p1.Kills>k1 && p2.Kills>k2,"Real player attacks record per-player kills for different local players");
            world.SetPaused(true);float frozenRadius=rift.StormRadius;Vector3 frozenPos=p1.Actor.transform.position;
            Frame(new CombatInput{Move=Vector2.up});yield return Wait(.15f);Frame();
            Check(world.Paused && Time.timeScale==0 && p1.Actor.transform.position==frozenPos && rift.StormRadius==frozenRadius,"Rift pause freezes actors, storm clock and radius");
            world.SetPaused(false);Frame();yield return new WaitForSecondsRealtime(.12f);
            Check(!world.Paused && Mathf.Approximately(Time.timeScale,1f),"Resuming Rift restores the combat clock");
            Frame(new CombatInput{Pause=true});yield return null;Frame();
            Check(world.Paused == true && Time.timeScale==0,"P1 Pause input opens the Rift pause state");
            Frame(new CombatInput{MenuStep=1});yield return null;Frame();
            Frame(new CombatInput{Confirm=true});yield return null;Frame();yield return null;
            Check(!world.IsRift && world.Rift==null && !world.InRiftLobby && world.ActiveMode==MatchMode.Garden && world.Transients.childCount==0 && world.Player.Augments==null && world.Player.MaxHealth==180 && world.Player.Alive && world.Dummy!=null,"Leaving Rift through its pause menu restores practice actors, health, buffs and transients");
            Check(world.CameraRig.Camera.rect==new Rect(0,0,1,1) && world.CameraRig.Follow==world.Player && Object.FindObjectsOfType<AudioListener>().Length==1 && Mathf.Approximately(Time.timeScale,1f),"Leaving Rift restores the single full-screen camera, listener and clock");
        }

        IEnumerator RiftFivePlayerChecks()
        {
            Frame();world.PreferredMode=MatchMode.Garden;world.SelectHero(HeroKind.Banana);yield return Wait(.05f);
            var rift=world.BeginRift(new[]{HeroKind.Banana,HeroKind.Yueyue,HeroKind.Ali,HeroKind.Banana,HeroKind.Ali},RiftFormat.Coop);yield return null;
            if(rift==null){Check(false,"Five-player Rift fixture starts");yield break;}
            RiftFrames(rift);
            var rects=SplitScreenLayout.ForPlayers(5);bool layout=rift.Humans.Count==5 && rift.Players.Count==5 && Object.FindObjectsOfType<AudioListener>().Length==1;
            for(int i=0;i<5;i++){var c=rift.Humans[i].Camera;layout&=c!=null && c.Camera!=null && c.Camera.rect==rects[i] && c.Follow==rift.Humans[i].Actor;rift.Humans[i].Input.Injected=true;rift.Humans[i].Input.InjectedFrame=default(CombatInput);}
            Check(layout,"Five local players receive five split-screen cameras and viewports matching the shared layout");
            bool offers=true;foreach(var p in rift.Humans)offers&=p.Offer!=null && p.Offer.Length==3 && p.Offer[0]!=null && p.Offer[1]!=null && p.Offer[2]!=null;
            Check(offers && rift.Phase==RiftPhase.Draft,"Five-player opening draft creates three offers for each human column");
            yield return Shot("48-rift-five-draft");
            rift.CoopMinionQuota=new[]{50,0,0};rift.CoopEliteCount=new[]{0,0,0};rift.CoopStormGrace=new[]{999f,999f,999f};rift.CoopStormDps=new[]{0f,0f,0f};rift.SpawnInterval=9999f;
            RiftConfirmAll(rift);yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==1 && rift.Humans.Count==5,"Five-player draft closes into simultaneous combat for every seat");
            RiftBaseline(rift);yield return Wait(.15f);yield return Shot("49-rift-five-split");
            Frame();world.PreferredMode=MatchMode.Garden;world.EnterPractice();yield return null;Frame();
            Check(!world.IsRift && world.Rift==null && world.Player.Augments==null && world.Transients.childCount==0 && world.CameraRig.Camera.rect==new Rect(0,0,1,1),"Five-player cleanup removes all extra cameras and restores the single-player baseline");
        }

        IEnumerator RiftMechanicsChecks()
        {
            Frame();world.SelectHero(HeroKind.Banana);yield return Wait(.05f);
            var rift=world.BeginRift(new[]{HeroKind.Banana,HeroKind.Yueyue},RiftFormat.Coop);yield return null;
            if(rift==null){Check(false,"Co-op mechanics fixture starts");yield break;}
            var p1=rift.Humans[0];var p2=rift.Humans[1];RiftFrames(rift);
            rift.CoopMinionQuota=new[]{50,0,0};rift.CoopEliteCount=new[]{0,0,0};rift.CoopStormGrace=new[]{999f,999f,999f};rift.CoopStormDps=new[]{0f,0f,0f};rift.SpawnInterval=9999f;
            Check(rift.Humans.Count==2 && rift.Players.Count==2 && p1.Camera.Camera.rect==new Rect(0,0,.5f,1) && p2.Camera.Camera.rect==new Rect(.5f,0,.5f,1) && p2.Camera.Follow==p2.Actor,"Two-player co-op creates side-by-side split-screen with independent follow targets");
            RiftConfirmAll(rift);yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==1 && !world.Paused,"Second co-op run starts combat after both players draft");
            RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();yield return Wait(.75f);
            int spawned=0;foreach(var actor in world.Actors.ToArray())if(actor is RiftEnemy && actor.Team==1 && actor.Alive){spawned++;actor.InvulnerableUntil=0;actor.Damage(9999,p1.Actor,Vector3.zero,0);}
            Check(spawned>=1,"Controlled co-op fixture spawns real portal enemies before rules are isolated");
            var attacker=RiftFoe(new Vector3(9,0,9));
            p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p1.Actor.transform.position=new Vector3(0,0,-2);p1.Actor.Face(Vector3.forward);
            p1.Input.InjectedFrame=new CombatInput{Parry=true};yield return null;p1.Input.InjectedFrame=default(CombatInput);
            Check(p1.Actor.Parrying && p1.Actor.ParryReadyIn>0,"Parry input starts a timed deflect window and recovery cooldown");
            float hp=p1.Actor.Health;int parryFx=world.Fx.ParryCount;int defl=p1.Deflects;
            bool blocked=p1.Actor.Damage(20,attacker,Vector3.zero,0);
            Check(!blocked && p1.Actor.Health==hp && !p1.Actor.Parrying && world.Fx.ParryCount==parryFx+1 && p1.Deflects==defl+1 && attacker.BoundUntil>Time.time,"A parried hit deals no damage, consumes the window, binds the attacker and emits 振刀 feedback");
            attacker.Cleanse();p1.Actor.InvulnerableUntil=0;float beforeHit=p1.Actor.Health;
            bool afterParry=p1.Actor.Damage(20,attacker,Vector3.zero,0);
            Check(afterParry && p1.Actor.Health<beforeHit,"Once the parry is consumed a second hit lands normally");
            p1.Input.InjectedFrame=new CombatInput{Parry=true};yield return null;p1.Input.InjectedFrame=default(CombatInput);
            Check(!p1.Actor.Parrying && p1.Actor.ParryReadyIn>0,"Parry recovery rejects immediate re-entry");
            attacker.Cleanse();p1.Actor.Restore();p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;
            RiftCard(p1.Actor,rift,30);p1.Actor.InvulnerableUntil=0;p1.Actor.Damage(40,attacker,Vector3.zero,0);float low=p1.Actor.Health;int beforeDefl=p1.Deflects;
            p1.Input.InjectedFrame=new CombatInput{Parry=true};yield return null;p1.Input.InjectedFrame=default(CombatInput);
            Check(p1.Actor.Parrying && p1.Actor.ParryReadyIn<=RiftRules.ParryRecovery*.65f+.03f && p1.Actor.ParryReadyIn>RiftRules.ParryRecovery*.65f-.2f,"Parry master shortens parry recovery by 35%");
            attacker.Cleanse();p1.Actor.Damage(20,attacker,Vector3.zero,0);
            Check(p1.Deflects==beforeDefl+1 && Mathf.Abs(p1.Actor.Health-low-p1.Actor.MaxHealth*.12f)<.05f,"Parry master heals twelve percent maximum health on a successful deflect");
            RiftCard(p1.Actor,rift,36);p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p1.Actor.transform.position=new Vector3(0,0,-2);p1.Actor.Face(Vector3.forward);
            var echoFoe=RiftFoe(new Vector3(1.8f,0,-2),400);echoFoe.InvulnerableUntil=0;
            p1.Input.InjectedFrame=new CombatInput{Parry=true};yield return null;p1.Input.InjectedFrame=default(CombatInput);
            float echoBefore=echoFoe.TotalDamageReceived;attacker.Cleanse();p1.Actor.Damage(20,attacker,Vector3.zero,0);
            Check(echoFoe.TotalDamageReceived>=echoBefore+30f && echoFoe.MovementScale<1f,"Frost echo releases a 3.5-unit cold ring that damages and slows nearby enemies on deflect");
            Destroy(echoFoe.gameObject);yield return null;

            // Hook / grapple
            RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;
            var hookFoe=RiftFoe(new Vector3(0,0,4),400);hookFoe.InvulnerableUntil=0;
            p1.Actor.transform.position=new Vector3(0,0,-2);p1.Actor.Face(Vector3.forward);
            p1.Input.InjectedFrame=new CombatInput{Hook=true};yield return null;p1.Input.InjectedFrame=default(CombatInput);
            Check(p1.Actor.HookReadyIn>4f && p1.Actor.Hooking,"Hook input launches a grapple toward the aimed enemy and starts its recovery");
            yield return Wait(.4f);
            Check(Vector3.Distance(p1.Actor.transform.position,hookFoe.transform.position)<3f && hookFoe.TotalDamageReceived>=10f && !p1.Actor.Hooking,"Grapple pulls the hero beside the target and lands a real hit");
            RiftCard(p1.Actor,rift,32);p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p1.Actor.transform.position=new Vector3(0,0,-2);p1.Actor.Face(Vector3.forward);
            hookFoe.Cleanse();hookFoe.SetMaximumHealth(400);hookFoe.Restore();hookFoe.InvulnerableUntil=0;float hookBefore=hookFoe.TotalDamageReceived;
            p1.Input.InjectedFrame=new CombatInput{Hook=true};yield return null;p1.Input.InjectedFrame=default(CombatInput);
            float hookCd=p1.Actor.HookReadyIn;yield return Wait(.4f);
            Check(hookFoe.TotalDamageReceived>=hookBefore+25f && hookFoe.IsSlowed && hookCd<=3.05f && hookCd>2.5f,"Hook hunter adds 25 damage, slows for one second and cuts grapple recovery by 40%");
            Destroy(hookFoe.gameObject);yield return null;p1.Input.InjectedFrame=default(CombatInput);
            p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p1.Actor.transform.position=new Vector3(20,0,0);p1.Actor.Face(Vector3.right);
            p1.Input.InjectedFrame=new CombatInput{Hook=true};yield return null;p1.Input.InjectedFrame=default(CombatInput);yield return Wait(.4f);
            Check(p1.Actor.transform.position.x>20.5f && p1.Actor.transform.position.magnitude<=RiftRules.ArenaRadius+.01f,"A targetless hook zips along facing but stops at the arena boundary");
            p1.Actor.ResetCombat();
            Check(p1.Actor.HookReadyIn==0 && p1.Actor.ParryReadyIn==0 && !p1.Actor.Hooking && !p1.Actor.Parrying,"Combat reset clears parry and hook state");

            // Shadow storm
            RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p2.Actor.InvulnerableUntil=0;
            p1.Actor.transform.position=new Vector3(0,0,0);p2.Actor.transform.position=new Vector3(12,0,0);
            rift.CoopStormGrace[0]=0f;rift.CoopStormShrink[0]=.05f;rift.CoopStormEnd[0]=7f;rift.CoopStormDps[0]=20f;
            yield return Wait(.2f);
            Check(rift.StormActive && Mathf.Abs(rift.StormRadius-7f)<.1f && rift.StormFx!=null && Mathf.Abs(rift.StormFx.VisualRadius-rift.StormRadius)<.6f,"After its grace period the storm closes to the tuned radius and the visual wall follows it");
            p1.Actor.Restore();p2.Actor.Restore();p1.Actor.InvulnerableUntil=0;p2.Actor.InvulnerableUntil=0;float h1=p1.Actor.Health,h2=p2.Actor.Health;
            yield return Wait(1.8f);
            Check(p1.Actor.Health==h1 && p2.Actor.Health<h2 && p2.Actor.Health>0,"Shadow corruption damages only heroes outside the safe zone");
            world.SetPaused(true);float stormRadius=rift.StormRadius;float pausedHp=p2.Actor.Health;yield return Wait(.35f);
            Check(rift.StormRadius==stormRadius && p2.Actor.Health==pausedHp,"Pause freezes storm ticks and radius");
            world.SetPaused(false);yield return null;
            float lossBase=h2-p2.Actor.Health;RiftCard(p2.Actor,rift,31);p2.Actor.Restore();p2.Actor.InvulnerableUntil=0;p2.Actor.transform.position=new Vector3(12,0,0);p1.Actor.transform.position=new Vector3(0,0,0);
            Check(p2.Actor.MovementScale>=1.14f,"Storm walker grants 15% movement while inside the shadow zone");
            float h31=p2.Actor.Health;yield return Wait(1.8f);float loss31=h31-p2.Actor.Health;
            Check(loss31>0 && lossBase>0 && loss31<lossBase*.6f,"Storm walker reduces real shadow-zone damage by 60%");
            rift.CoopStormGrace[0]=999f;rift.CoopStormDps[0]=0f;yield return Wait(.06f);
            Check(!rift.StormActive,"Clearing the storm grace restores the stable arena state");
        }

        IEnumerator RiftCoopProgressChecks()
        {
            // Revive, wipe defeat, result lobby, then a full shortened three-jie victory.
            Frame();world.SelectHero(HeroKind.Banana);yield return Wait(.04f);
            var rift=world.BeginRift(new[]{HeroKind.Banana,HeroKind.Yueyue},RiftFormat.Coop);yield return null;
            if(rift==null){Check(false,"Co-op revive fixture starts");yield break;}
            var p1=rift.Humans[0];var p2=rift.Humans[1];RiftFrames(rift);
            rift.CoopMinionQuota=new[]{50,0,0};rift.CoopEliteCount=new[]{0,0,0};rift.CoopStormGrace=new[]{999f,999f,999f};rift.CoopStormDps=new[]{0f,0f,0f};rift.SpawnInterval=9999f;
            RiftConfirmAll(rift);yield return null;RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();yield return Wait(.75f);
            foreach(var actor in world.Actors.ToArray())if(actor is RiftEnemy && actor.Team==1 && actor.Alive){actor.InvulnerableUntil=0;actor.Damage(9999,p1.Actor,Vector3.zero,0);}
            yield return null;
            var attacker=RiftFoe(new Vector3(9,0,9));
            p1.Actor.transform.position=new Vector3(0,0,-3);p2.Actor.transform.position=new Vector3(0,0,-1.2f);p1.Actor.InvulnerableUntil=0;p2.Actor.InvulnerableUntil=0;
            rift.CoopReviveSeconds=.45f;rift.CoopReviveRange=2.4f;rift.CoopBloomSeconds=22f;
            p2.Actor.SetHealth(5);bool downed=p2.Actor.Damage(50,attacker,Vector3.zero,0);
            Check(downed && p2.Downed && !p2.Eliminated && p2.AutoReviveAt==0 && p2.Bloom!=null && !p2.Actor.gameObject.activeInHierarchy && world.State==SessionState.Battle,"Lethal co-op damage downs P2 and leaves a real soulbloom instead of ending the run");
            p1.Actor.transform.position=new Vector3(0,0,-2.6f);p1.Camera.Snap();p2.Camera.Snap();
            yield return Shot("43-rift-revive");
            yield return Wait(.25f);
            Check(p2.ReviveProgress>0 && p2.ReviveProgress<1,"A living teammate beside the soulbloom channels revive progress");
            p1.Actor.transform.position=new Vector3(8,0,8);yield return Wait(.15f);float held=p2.ReviveProgress;
            p1.Actor.transform.position=new Vector3(0,0,-2.6f);yield return Wait(.6f);
            Check(!p2.Downed && p2.Actor.gameObject.activeInHierarchy && p2.Actor.Alive && Mathf.Abs(p2.Actor.Health/p2.Actor.MaxHealth-.55f)<.08f && p1.Revives==1 && p2.Bloom==null,"Standing beside the bloom completes the revive at 55% health and credits the reviver");
            Check(held>0,"Moving away pauses but does not erase the channel progress");
            p2.Actor.InvulnerableUntil=0;p2.Actor.SetHealth(5);p2.Actor.Damage(999,attacker,Vector3.zero,0);
            p1.Actor.InvulnerableUntil=0;p1.Actor.Damage(999,attacker,Vector3.zero,0);
            Check(world.State==SessionState.Defeat && rift.Finished && !rift.Victory,"When all co-op heroes are down with no pending rebirth the run ends in defeat");
            yield return Shot("44-rift-defeat");
            Frame(new CombatInput{Confirm=true});yield return null;Frame();yield return null;
            Check(world.InRiftLobby && world.RiftLobbyData!=null && world.RiftLobbyData.Players.Count==2 && world.RiftLobbyData.Format==RiftFormat.Coop && !world.IsRift && world.Rift==null,"Results confirm returns to the lobby with the same two seats and co-op format");
            world.CancelRiftLobby();yield return null;Frame();
            Check(world.State==SessionState.Practice && world.Player.Alive && world.Player.Augments==null && world.CameraRig.Camera.rect==new Rect(0,0,1,1) && Object.FindObjectsOfType<AudioListener>().Length==1,"Cancelling the lobby restores solo practice and the full-screen camera");

            // Shortened full three-jie run.
            Frame();world.SelectHero(HeroKind.Banana);yield return Wait(.04f);
            rift=world.BeginRift(new[]{HeroKind.Banana,HeroKind.Ali},RiftFormat.Coop);yield return null;
            if(rift==null){Check(false,"Co-op progression fixture starts");yield break;}
            p1=rift.Humans[0];p2=rift.Humans[1];RiftFrames(rift);
            rift.CoopMinionQuota=new[]{1,0,0};rift.CoopEliteCount=new[]{0,1,0};rift.CoopStormGrace=new[]{999f,999f,999f};rift.CoopStormDps=new[]{0f,0f,0f};
            rift.CoopStormEnd=new[]{8f,7f,6.5f};rift.CoopStormShrink=new[]{38f,36f,40f};rift.SpawnInterval=.05f;rift.EliteSpawnDelay=.08f;rift.EliteSpawnSpacing=.08f;rift.BossBaseHealth=40f;rift.BossHealthPerPlayer=0f;rift.BossSpawnDelay=.08f;
            Check(rift.Phase==RiftPhase.Draft && rift.Humans.Count==2,"A fresh co-op run starts at the opening draft");
            RiftConfirmAll(rift);yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==1,"Opening draft closes into round one");
            yield return Wait(.85f);
            Check(rift.SpawnedMinions>=1 && rift.CoopEnemiesAlive>=1,"Round one spawns its configured minion quota");
            foreach(var actor in world.Actors.ToArray())if(actor is RiftEnemy && actor.Team==1 && actor.Alive){actor.InvulnerableUntil=0;actor.Damage(9999,p1.Actor,Vector3.zero,0);}
            yield return null;yield return null;
            Check(rift.Phase==RiftPhase.Draft && rift.Round==1 && world.Paused && p1.Actor.Augments.Chosen.Count==1 && p2.Actor.Augments.Chosen.Count==1,"Clearing round one pauses in the second draft and preserves both players' first augment");
            RiftConfirmAll(rift);yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==2 && p1.Actor.Augments.Chosen.Count==2,"Round two starts after a second independent draft and augments accumulate");
            yield return Wait(.25f);
            BananaPlayer elite=null;foreach(var actor in world.Actors)if(actor is BananaPlayer && actor.Team==1 && actor.Alive)elite=(BananaPlayer)actor;
            Check(elite!=null && rift.SpawnedElites==1 && rift.ElitesAlive==1,"Round two spawns a real playable-hero 劫将 with its AI controller");
            if(elite!=null){elite.InvulnerableUntil=0;elite.Damage(9999,p1.Actor,Vector3.zero,0);}
            yield return null;yield return null;
            Check(rift.Phase==RiftPhase.Draft && world.Paused && p1.Actor.Augments.Chosen.Count==2,"Defeating the 劫将 opens the third augment draft");
            RiftConfirmAll(rift);yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==3 && p1.Actor.Augments.Chosen.Count==3,"Round three starts with three accumulated augments per hero");
            yield return Wait(.25f);
            Check(rift.BossSpawned && rift.Boss!=null && rift.Boss.Alive && Mathf.Abs(rift.Boss.MaxHealth-40f)<.1f,"The final jie spawns its scaled 霜渊劫主 boss");
            if(rift.Boss!=null){rift.Boss.InvulnerableUntil=0;rift.Boss.Damage(99999,p1.Actor,Vector3.zero,0);}
            yield return null;yield return null;
            Check(rift.Finished && rift.Victory && world.State==SessionState.Victory,"Defeating the boss completes the three-jie co-op run in victory");
            yield return Shot("45-rift-victory");
            Frame();world.EnterPractice();yield return null;Frame();
            Check(!world.IsRift && world.Rift==null && world.Player.Augments==null && world.Player.MaxHealth==180 && world.Transients.childCount==0,"Co-op victory cleanup removes the run and restores the hero");
        }

        IEnumerator RiftVersusChecks()
        {
            // Solo 乱斗 adds an AI rival.
            Frame();world.SelectHero(HeroKind.Banana);yield return Wait(.04f);
            var rift=world.BeginRift(new[]{HeroKind.Banana},RiftFormat.Versus);yield return null;
            if(rift==null){Check(false,"Solo versus fixture starts");yield break;}
            var p1=rift.Humans[0];RiftFrames(rift);var rival=rift.Players.Count>1?rift.Players[1]:null;
            Check(rift.Humans.Count==1 && rift.Players.Count==2 && rival!=null && !rival.IsHuman && rival.Label=="宿敌" && rival.Actor!=null && rival.Camera==null && rival.Team!=p1.Team,"Solo 乱斗 adds one AI rival on its own team without another viewport");
            Check(rival!=null && rift.Phase==RiftPhase.Draft && rival.OfferLocked && rival.Actor.Augments!=null && rival.Actor.Augments.Chosen.Count==1,"The AI rival drafts automatically while the human chooses");
            rift.VersusStormGrace=999f;rift.VersusStormDps=0f;rift.VersusRebirthDelay=.22f;
            if(p1.Offer!=null){p1.OfferSelection=0;rift.ConfirmDraft(p1);}
            yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==1 && p1.Camera.Camera.rect==new Rect(0,0,1,1) && world.CameraRig.Camera.rect==new Rect(0,0,1,1),"Solo 乱斗 keeps one full-screen camera after the draft");
            Check(RiftNeutralBeasts(rift)==2 && rift.Pickups.Count>=3 && rival!=null && rival.Bot!=null,"Versus rounds spawn neutral ice beasts, jade pickups and a real AI controller");
            Vector3 rivalStart=rival!=null?rival.Actor.transform.position:Vector3.zero;float beastBefore=0;
            foreach(var actor in world.Actors)if(actor is RiftEnemy && actor.Team==9)beastBefore+=actor.TotalDamageReceived;
            yield return Wait(.65f);
            float beastAfter=0;foreach(var actor in world.Actors)if(actor is RiftEnemy && actor.Team==9)beastAfter+=actor.TotalDamageReceived;
            Check(rival!=null && (Vector3.Distance(rivalStart,rival.Actor.transform.position)>.2f || beastAfter>beastBefore),"The AI rival actually moves or damages targets through its real hero controller");
            Frame();world.EnterPractice();yield return null;Frame();

            // Two-human free-for-all: best-of-three flow.
            Frame();world.SelectHero(HeroKind.Yueyue);yield return Wait(.04f);
            rift=world.BeginRift(new[]{HeroKind.Yueyue,HeroKind.Ali},RiftFormat.Versus);yield return null;
            if(rift==null){Check(false,"Two-player versus fixture starts");yield break;}
            p1=rift.Humans[0];var p2=rift.Humans[1];RiftFrames(rift);
            Check(rift.Humans.Count==2 && rift.Players.Count==2 && p1.Team!=p2.Team && p2.Camera!=null && p2.Camera.Camera.rect==new Rect(.5f,0,.5f,1),"Two-human 乱斗 is free-for-all with split-screen cameras and distinct teams");
            rift.VersusStormGrace=999f;rift.VersusStormDps=0f;rift.VersusRebirthDelay=.22f;
            RiftConfirmAll(rift);yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==1 && p1.RoundWins==0 && p2.RoundWins==0,"Two-human versus starts round one after independent draft");
            int expected1=1+(p1.Actor.HasAugment(33)?1:0),expected2=1+(p2.Actor.HasAugment(33)?1:0);
            bool rebirthInit=p1.RebirthsLeft==expected1 && p2.RebirthsLeft==expected2;
            RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();p1.RebirthsLeft=1;p2.RebirthsLeft=1;
            Check(rebirthInit,"Versus round start grants one automatic soul rebirth, plus one when 返魂之种 was drafted");
            RiftKillNeutralBeasts(rift,p1.Actor);yield return null;
            p1.Actor.transform.position=new Vector3(-3,0,0);p2.Actor.transform.position=new Vector3(3,0,0);p1.Actor.Face(Vector3.right);p2.Actor.Face(Vector3.left);
            p1.Camera.Snap();p2.Camera.Snap();yield return Wait(.15f);yield return Shot("46-rift-versus-duel");
            p2.Actor.InvulnerableUntil=0;p2.Actor.SetHealth(5);p2.Actor.Damage(9999,p1.Actor,Vector3.zero,0);
            Check(p2.Downed && !p2.Eliminated && p2.AutoReviveAt>0 && p2.RebirthsLeft==0 && p2.Bloom!=null && world.State==SessionState.Battle,"First versus death consumes the round's automatic soul rebirth");
            yield return Wait(.4f);
            Check(!p2.Downed && p2.Actor.gameObject.activeInHierarchy && p2.Actor.Alive && Mathf.Abs(p2.Actor.Health/p2.Actor.MaxHealth-.55f)<.08f,"Versus auto-rebirth returns at 55% health after its delay");
            p2.Actor.InvulnerableUntil=0;p2.Actor.SetHealth(5);p2.Actor.Damage(9999,p1.Actor,Vector3.zero,0);
            yield return null;yield return null;
            Check(!p2.Eliminated && p1.RoundWins==1 && p2.RoundWins==0 && rift.RoundWinner==p1 && rift.Phase==RiftPhase.Draft && world.Paused && world.State==SessionState.Battle,"Eliminating the last rival awards the round and opens the next draft without ending a best-of-three early");
            RiftConfirmAll(rift);yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==2 && p1.RoundWins==1 && p2.RoundWins==0,"After the round-two draft both heroes re-enter alive");
            RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();p1.RebirthsLeft=1;p2.RebirthsLeft=1;RiftKillNeutralBeasts(rift,p1.Actor);yield return null;
            p1.Actor.transform.position=new Vector3(5,0,0);p2.Actor.transform.position=new Vector3(-5,0,0);
            p1.Actor.InvulnerableUntil=0;p1.Actor.SetHealth(5);p1.Actor.Damage(9999,p2.Actor,Vector3.zero,0);
            Check(p1.Downed && p1.AutoReviveAt>0 && world.State==SessionState.Battle,"P1's first death in round two waits for soul rebirth rather than ending the match");
            yield return Wait(.4f);
            Check(!p1.Downed && p1.Actor.Alive,"P1 auto-rebirths inside the round");
            p1.Actor.InvulnerableUntil=0;p1.Actor.SetHealth(5);p1.Actor.Damage(9999,p2.Actor,Vector3.zero,0);
            yield return null;yield return null;
            Check(p2.RoundWins==1 && p1.RoundWins==1 && rift.RoundWinner==p2 && rift.Phase==RiftPhase.Draft && rift.Players.TrueForAll(x=>!x.Eliminated),"Round two goes to P2 and the tied series opens a third draft");
            RiftConfirmAll(rift);yield return null;
            Check(rift.Phase==RiftPhase.Combat && rift.Round==3 && p1.RoundWins==1 && p2.RoundWins==1,"The tied series starts the deciding third round");
            RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();p1.RebirthsLeft=1;p2.RebirthsLeft=1;RiftKillNeutralBeasts(rift,p1.Actor);yield return null;
            p1.Actor.transform.position=new Vector3(-4,0,0);p2.Actor.transform.position=new Vector3(4,0,0);
            p2.Actor.InvulnerableUntil=0;p2.Actor.SetHealth(5);p2.Actor.Damage(9999,p1.Actor,Vector3.zero,0);
            yield return Wait(.4f);
            p2.Actor.InvulnerableUntil=0;p2.Actor.SetHealth(5);p2.Actor.Damage(9999,p1.Actor,Vector3.zero,0);
            yield return null;yield return null;
            Check(rift.Finished && rift.Victory && rift.OverallWinner==p1 && p1.RoundWins==2 && world.State==SessionState.Victory,"First to two round wins concludes the versus run and names the human winner");
            yield return Shot("47-rift-versus-result");
            Frame();world.PreferredMode=MatchMode.Garden;world.EnterPractice();yield return null;Frame();
            Check(!world.IsRift && world.Rift==null && world.Player.Augments==null && world.Player.MaxHealth==155 && world.Transients.childCount==0,"Leaving versus restores the selected Yueyue baseline and destroys all run objects");
            world.SelectHero(HeroKind.Banana);yield return Wait(.04f);
        }

        IEnumerator RiftHookChecks()
        {
            Frame();world.SelectHero(HeroKind.Banana);yield return Wait(.04f);
            var rift=world.BeginRift(new[]{HeroKind.Banana,HeroKind.Yueyue},RiftFormat.Coop);yield return null;
            if(rift==null){Check(false,"Rift hook fixture starts");yield break;}
            var p1=rift.Humans[0];var p2=rift.Humans[1];RiftFrames(rift);
            rift.CoopMinionQuota=new[]{50,0,0};rift.CoopEliteCount=new[]{0,0,0};rift.CoopStormGrace=new[]{999f,999f,999f};rift.CoopStormDps=new[]{0f,0f,0f};rift.SpawnInterval=9999f;
            RiftConfirmAll(rift);yield return null;RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();yield return Wait(.75f);
            foreach(var actor in world.Actors.ToArray())if(actor is RiftEnemy && actor.Team==1 && actor.Alive){actor.InvulnerableUntil=0;actor.Damage(9999,p1.Actor,Vector3.zero,0);}
            yield return null;
            var foe=RiftFoe(new Vector3(0,0,2),2000);foe.InvulnerableUntil=0;
            p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p1.Actor.transform.position=new Vector3(0,0,0);

            // Soul jade pickups and timed buffs.
            int pickupsBefore=rift.Pickups.Count;rift.SpawnJade(SoulJadeKind.Flame,new Vector3(0,0,1.2f));yield return Wait(.25f);
            Check(p1.Actor.Augments.JadeDamageRemaining>15f && rift.Pickups.Count==pickupsBefore,"Walking near a soul jade attracts and collects it, starting the Flame damage buff");
            foe.Restore();foe.InvulnerableUntil=0;float b=foe.TotalDamageReceived;foe.Damage(10,p1.Actor,Vector3.zero,0);
            Check(Mathf.Abs(foe.TotalDamageReceived-b-12.5f)<.05f,"Flame soul jade raises real outgoing damage by 25%");
            p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;rift.SpawnJade(SoulJadeKind.Gale,new Vector3(0,0,1.1f));yield return Wait(.25f);
            Check(p1.Actor.MovementScale>1.2f && Mathf.Abs(p1.Actor.Cooldown(1)-2.25f)<.05f,"Gale soul jade boosts movement and shortens cooldowns");
            p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;rift.SpawnJade(SoulJadeKind.Guard,new Vector3(0,0,1.1f));yield return Wait(.25f);
            float guardBefore=p1.Actor.Augments.JadeGuardShield;float hpBefore=p1.Actor.Health;
            p1.Actor.Damage(30,foe,Vector3.zero,0);
            Check(guardBefore>=p1.Actor.MaxHealth*.3f-.1f && p1.Actor.Health==hpBefore && p1.Actor.Augments.JadeGuardShield<=guardBefore-29f,"Guard soul jade supplies a separate shield that absorbs real damage");
            p1.Actor.ResetCombat();p1.Actor.SetHealth(60);rift.SpawnJade(SoulJadeKind.Bloom,new Vector3(0,0,1.1f));yield return Wait(.25f);
            Check(Mathf.Abs(p1.Actor.Health-105f)<.06f,"Bloom soul jade restores 25% maximum health");

            // Card 34: Souljade expert.
            RiftCard(p1.Actor,rift,34);p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;
            p1.Actor.Augments.GrantJade(SoulJadeKind.Flame);
            Check(p1.Actor.Augments.JadeDamageRemaining>28f && p1.Actor.Augments.JadeDamageRemaining<=28.9f,"Souljade expert extends Flame duration by 60%");
            p1.Actor.SetHealth(80);float beforeHeal=p1.Actor.Health;rift.SpawnJade(SoulJadeKind.Bloom,new Vector3(0,0,1.1f));yield return Wait(.25f);
            Check(p1.Actor.Health>beforeHeal+45f,"Souljade expert also heals 12% missing health on pickup");

            // Card 35: Frost execution.
            RiftCard(p1.Actor,rift,35);p1.Actor.ResetCombat();foe.Restore();foe.InvulnerableUntil=0;foe.SetMaximumHealth(2000);foe.Restore();
            b=foe.TotalDamageReceived;foe.Damage(10,p1.Actor,Vector3.zero,0);
            Check(Mathf.Abs(foe.TotalDamageReceived-b-10f)<.05f,"Frost execution does not boost an unencumbered target");
            foe.Slow(2f);b=foe.TotalDamageReceived;foe.Damage(10,p1.Actor,Vector3.zero,0);
            bool slowBonus=Mathf.Abs(foe.TotalDamageReceived-b-12.5f)<.05f;foe.Cleanse();foe.Bind(2f);b=foe.TotalDamageReceived;foe.Damage(10,p1.Actor,Vector3.zero,0);
            Check(slowBonus && Mathf.Abs(foe.TotalDamageReceived-b-12.5f)<.05f,"Frost execution adds 25% damage against slowed or hard-controlled enemies");foe.Cleanse();

            // Card 37: Bloodlust on kill.
            RiftCard(p1.Actor,rift,37);p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;
            var victim=RiftFoe(new Vector3(4,0,4),80);victim.InvulnerableUntil=0;
            p1.Actor.Damage(50,victim,Vector3.zero,0);p1.Actor.InvulnerableUntil=0;p1.Actor.Cleanse();p1.Actor.Cast(1,Vector3.zero);
            float low=p1.Actor.Health;float cdBefore=p1.Actor.Remaining(1);int kills=p1.Kills;
            victim.InvulnerableUntil=0;victim.SetHealth(1);victim.Damage(100,p1.Actor,Vector3.zero,0);
            Check(p1.Kills==kills+1 && Mathf.Abs(p1.Actor.Health-low-p1.Actor.MaxHealth*.07f)<.05f && p1.Actor.Remaining(1)<=cdBefore-1f+.06f,"Bloodlust heals 7% maximum health and refunds one second of cooldowns on a real kill");

            // Card 38: Rebirth guard.
            RiftCard(p1.Actor,rift,38);p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p1.Actor.Augments.OnRespawn();
            Check(p1.Actor.InvulnerableUntil-Time.time>=1.9f && p1.Actor.Augments.Shield>=p1.Actor.MaxHealth*.2f-.1f,"Rebirth guard grants two seconds of invulnerability and a 20% shield through the respawn hook");

            // Card 39: Clash master.
            RiftCard(p1.Actor,rift,39);p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;
            var duel=RiftFoe(new Vector3(0,0,1),500);duel.InvulnerableUntil=0;
            p1.Actor.transform.position=new Vector3(0,0,-1);p1.Actor.Face(Vector3.forward);duel.transform.position=new Vector3(0,0,1);duel.transform.rotation=Quaternion.LookRotation(Vector3.back);
            p1.Actor.Damage(50,duel,Vector3.zero,0);p1.Actor.InvulnerableUntil=0;p1.Actor.Cleanse();float hp39=p1.Actor.Health;world.Melee.Clear();
            int clashes=world.Melee.ClashCount;float duelBefore=duel.Health;
            world.Melee.Slash(p1.Actor,Vector3.forward,0,.05f);world.Melee.Slash(duel,Vector3.back,0,.15f);
            yield return Wait(.24f);
            Check(world.Melee.ClashCount==clashes+1 && duel.Health==duelBefore && Mathf.Abs(p1.Actor.Health-hp39-p1.Actor.MaxHealth*.15f)<.05f,"Clash master widens the opposing-blade window by 50% and heals 15% on a clash");
            Destroy(duel.gameObject);

            // Card 40: Golden cleanse dodge.
            RiftCard(p1.Actor,rift,40);p1.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p1.Actor.transform.position=new Vector3(0,0,-5);p1.Actor.Face(Vector3.forward);
            bool cd40=Mathf.Abs(p1.Actor.Cooldown(3)-2.2f*.65f)<.02f;p1.Actor.Bind(2f);bool rooted=p1.Actor.Controlled;
            p1.Input.InjectedFrame=new CombatInput{Dodge=true,Move=Vector2.right};yield return null;p1.Input.InjectedFrame=default(CombatInput);
            float rem=p1.Actor.Remaining(3);bool free=!p1.Actor.Controlled;yield return Wait(.1f);
            Check(cd40 && rooted && free && rem>1.2f && rem<=1.45f && p1.Actor.transform.position.x>-.5f,"Golden cleanse shortens dodge recovery by 35%, breaks a real bind and still dashes");

            // Card 41: Soul siphon on Yueyue.
            RiftCard(p2.Actor,rift,41);p2.Actor.ResetCombat();p2.Actor.InvulnerableUntil=0;p2.Actor.transform.position=new Vector3(-6,0,-6);p2.Actor.Face(Vector3.forward);
            var skullFoe=RiftFoe(new Vector3(-6,0,-1),300);skullFoe.InvulnerableUntil=0;
            p2.Actor.Restore();p2.Actor.SetHealth(60);float p2Low=p2.Actor.Health;float skullBefore=skullFoe.TotalDamageReceived;
            bool casted=p2.Actor.Cast(0,Vector3.zero);yield return Wait(1.05f);
            Check(casted && Mathf.Abs(skullFoe.TotalDamageReceived-skullBefore-35f)<.05f && Mathf.Abs(p2.Actor.Health-p2Low-8f)<.05f,"Soul siphon raises skull damage by 25% and heals 8 health on hit");
            Destroy(skullFoe.gameObject);

            // Card 33: Rebirth seed.
            RiftBaseline(rift);p1.Actor.ResetCombat();p2.Actor.ResetCombat();p1.Actor.InvulnerableUntil=0;p2.Actor.InvulnerableUntil=0;
            rift.CoopRebirthDelay=.22f;rift.CoopReviveSeconds=.4f;RiftCard(p1.Actor,rift,33);
            var killer=RiftFoe(new Vector3(6,0,6),120);killer.InvulnerableUntil=0;
            p1.Actor.SetHealth(5);p1.Actor.Damage(100,killer,Vector3.zero,0);
            Check(p1.Downed && p1.BonusRebirthUsed && p1.AutoReviveAt>0 && p1.Bloom!=null,"Rebirth seed converts the first co-op death into a timed self-rebirth");
            yield return Wait(.4f);
            Check(!p1.Downed && p1.Actor.gameObject.activeInHierarchy && p1.Actor.Alive && Mathf.Abs(p1.Actor.Health/p1.Actor.MaxHealth-.55f)<.08f && p1.AutoReviveAt==0,"Rebirth seed revives at 55% health");
            p1.Actor.InvulnerableUntil=0;p1.Actor.SetHealth(5);p1.Actor.Damage(100,killer,Vector3.zero,0);
            Check(p1.Downed && p1.AutoReviveAt==0 && p1.SoulbloomUntil>Time.time && p1.Bloom!=null,"After the seed is spent the next death leaves a teammate-revive soulbloom");
            rift.ReviveHero(p1,.6f,p1.SoulbloomPosition,false);Destroy(killer.gameObject);

            // Card 42: Bubble echo on a temporary real Ali controller.
            var aliGo=new GameObject("Ali bubble echo test").AddComponent<AliPlayer>();aliGo.transform.SetParent(world.transform,false);aliGo.SetupTeam(world,0);aliGo.PlayerSlot=-1;aliGo.transform.position=new Vector3(8,0,8);
            var aliState=MayhemAugments.AttachRift(aliGo,rift);aliState.Apply(42);aliGo.Restore();aliGo.InvulnerableUntil=0;aliGo.SetHealth(60);float aliLow=aliGo.Health;
            bool placed=world.Bubbles.Place(aliGo,new Vector3(8,0,8),80);yield return Wait(2.05f);
            Check(placed && Mathf.Abs(aliGo.Health-aliLow-6f)<.05f,"Bubble echo heals 6 health on each real bubble detonation");
            world.Bubbles.Clear();aliState.Clear();Destroy(aliGo.gameObject);yield return null;
            Frame();world.PreferredMode=MatchMode.Garden;world.EnterPractice();yield return null;Frame();
        }
    }
}
