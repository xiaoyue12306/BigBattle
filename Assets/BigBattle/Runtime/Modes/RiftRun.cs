using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // Frostfall Rift party run: 1-5 local players, three-jie co-op or best-of-
    // three free-for-all, shared rogue-lite drafts, shadow storm, soulbloom
    // revives, parry / hook rules and jade buffs. All timers use scaled Time.time.
    public sealed partial class RiftRun : MonoBehaviour
    {
        // Tunables are public so the acceptance checks can shorten a full run.
        public int[] CoopMinionQuota={20,12,0};
        public int[] CoopEliteCount={0,2,0};
        public float[] CoopStormGrace={24f,18f,20f};
        public float[] CoopStormEnd={8f,7f,6.5f};
        public float[] CoopStormShrink={38f,36f,40f};
        public float[] CoopStormDps={5f,7f,8f};
        public float SpawnInterval=1.05f,EliteSpawnDelay=4f,EliteSpawnSpacing=10f,JadeSpawnInterval=16f;
        public float BossBaseHealth=1000f,BossHealthPerPlayer=450f,BossSpawnDelay=.8f;
        public float VersusStormGrace=10f,VersusStormShrink=36f,VersusStormEnd=6f,VersusStormHold=8f,VersusFinalShrink=14f,VersusFinalEnd=2.2f;
        public float VersusStormDps=6f,VsStormDpsRamp=2f;
        public float CoopRebirthDelay=2.6f,CoopReviveSeconds=2.2f,CoopReviveRange=2.4f,CoopBloomSeconds=22f,CoopReviveHealth=.55f;
        public float VersusRebirthDelay=2.6f,VersusRebirthHealth=.55f;
        public float PickupAutoRadius=3f,PickupPickupRadius=1f,PickupLifetime=25f;

        public GameRoot World {get;private set;}
        public RiftFormat Format {get;private set;}
        public RiftPhase Phase {get;private set;}=RiftPhase.Combat;
        public bool Finished {get;private set;}
        public bool Victory {get;private set;}
        public RiftPlayer OverallWinner {get;private set;}
        public RiftPlayer RoundWinner {get;private set;}
        public int Round {get;private set;}
        public int Rounds=>RiftRules.Rounds;
        public readonly List<RiftPlayer> Players=new List<RiftPlayer>();
        public readonly List<RiftPlayer> Humans=new List<RiftPlayer>();
        public readonly List<RiftPickup> Pickups=new List<RiftPickup>();
        public int HumanCount=>Humans.Count;
        public bool Drafting=>Phase==RiftPhase.Draft;
        public float RoundStartedAt {get;private set;}
        public float RoundElapsed=>Mathf.Max(0,Time.time-RoundStartedAt);
        public Vector3 StormCenter=>Vector3.zero;
        public float StormRadius {get;private set;}=RiftRules.ArenaRadius;
        public float StormDamagePerSecond {get;private set;}
        public bool StormActive=>StormDamagePerSecond>0f;
        public bool StormShrinking {get;private set;}
        public bool StormFinalPhase {get;private set;}
        public float StormGraceRemaining {get;private set;}
        public RiftStormFx StormFx {get;private set;}
        public RiftEnemy Boss {get;private set;}
        public bool BossSpawned=>bossSpawned;
        public float BossHealth => Boss!=null?Boss.Health:0;
        public float BossMaxHealth => Boss!=null?Boss.MaxHealth:0;
        public int SpawnedMinions=>spawnedMinions;
        public int SpawnedElites=>spawnedElites;
        public int ElitesAlive {get {int n=0;foreach(var a in World.Actors)if(a is BananaPlayer && a.Team==1 && a.Alive && a.gameObject.activeInHierarchy)n++;return n;}}
        public int CoopQuota=>Round>=1 && Round<=CoopMinionQuota.Length?CoopMinionQuota[Round-1]:0;
        public int CoopElitesRequired=>Round>=1 && Round<=CoopEliteCount.Length?CoopEliteCount[Round-1]:0;
        public int CoopEnemiesAlive {get {int n=0;foreach(var a in World.Actors)if(a!=null && a.Alive && a.gameObject.activeInHierarchy && (a is RiftEnemy && a.Team==1 || a is BananaPlayer && a.Team==1))n++;return n;}}
        public int CoopRemaining => Mathf.Max(0,CoopQuota-spawnedMinions)+Mathf.Max(0,CoopElitesRequired-spawnedElites)+CoopEnemiesAlive;

        readonly CombatInput[] frames=new CombatInput[RiftRules.MaxPlayers];
        int pendingRound=1,spawnedMinions,spawnedElites;float nextSpawnAt,nextEliteAt,nextAddAt,nextJadeAt,stormAccumulator,nextVersusJadeAt;bool bossSpawned;

        public Vector3 Clamp(Vector3 point)=>RiftRules.ClampArena(point);
        static Vector2 Flat(Vector3 point)=>new Vector2(point.x,point.z);
        public bool InStormZone(Vector3 point)=>StormActive && Flat(point).magnitude>StormRadius;

        public void Setup(GameRoot world,List<RiftPlayer> members,RiftFormat format)
        {
            World=world;Format=format;Finished=false;Victory=false;Phase=RiftPhase.Combat;Round=0;OverallWinner=null;RoundWinner=null;
            Players.Clear();Humans.Clear();
            for(int i=0;i<members.Count && i<RiftRules.MaxPlayers;i++)
            {
                var m=members[i];m.Slot=i;m.Team=format==RiftFormat.Coop?0:i;m.Color=RiftRules.PlayerColors[i%RiftRules.PlayerColors.Length];m.IsHuman=true;
                m.Kills=m.Deaths=m.Revives=m.RoundWins=m.Deflects=0;m.DamageDealt=0;m.Offer=null;m.OfferLocked=false;m.OfferRerolls=0;m.OfferSelection=0;
                m.Downed=m.Eliminated=m.BonusRebirthUsed=false;m.AutoReviveAt=m.SoulbloomUntil=m.ReviveProgress=0f;m.RebirthsLeft=0;m.Bloom=null;m.Ready=false;m.Camera=null;
                if(m.Hero!=HeroKind.Yueyue && m.Hero!=HeroKind.Ali)m.Hero=HeroKind.Banana;
                if(i==0)
                {
                    m.Actor=world.Player;m.Actor.PlayerSlot=0;m.Actor.SetTeamTint(m.Color);MayhemAugments.AttachRift(m.Actor,this);
                }
                else
                {
                    m.Actor=CreateHero(m.Hero,m.Team,m.Slot,m.Color,"P"+(i+1));MayhemAugments.AttachRift(m.Actor,this);
                }
                m.Bot=null;m.Actor.RespawnAt(Clamp(new Vector3((i-2)*2,0,-10)),Vector3.forward);
                Humans.Add(m);Players.Add(m);
            }
            if(Humans.Count==0)return;
            if(format==RiftFormat.Versus && Humans.Count==1)AddRival();
            SetRosterPositions();
            var rects=SplitScreenLayout.ForPlayers(Humans.Count);
            for(int i=0;i<Humans.Count;i++)
            {
                var p=Humans[i];p.Camera=null;
                if(i==0){World.CameraRig.SetupRift(World,p.Actor,rects[i],true);p.Camera=World.CameraRig;}
                else
                {
                    var camGo=new GameObject("Player "+(i+1)+" split camera");camGo.transform.SetParent(transform,false);
                    var cam=camGo.AddComponent<ArenaCamera>();cam.SetupRift(World,p.Actor,rects[i],false);p.Camera=cam;
                }
                p.Camera.Snap();
            }
            StormFx=new GameObject("暗域风暴").AddComponent<RiftStormFx>();StormFx.Setup(this);
            OpenDraft(1);
        }

        BananaPlayer CreateHero(HeroKind kind,int team,int slot,Color color,string label)
        {
            var go=new GameObject("Rift hero • "+label);go.transform.SetParent(transform,false);
            BananaPlayer hero=kind==HeroKind.Ali?(BananaPlayer)go.AddComponent<AliPlayer>():kind==HeroKind.Yueyue?go.AddComponent<YueyuePlayer>():go.AddComponent<BananaPlayer>();
            hero.SetupTeam(World,team);hero.SetTeamTint(color);hero.PlayerSlot=slot;return hero;
        }

        void AddRival()
        {
            int slot=Humans.Count;var p1=Humans[0];
            var rival=new RiftPlayer{Slot=slot,Team=slot,IsHuman=false,Binding=p1.Binding,Input=null,Hero=GameRoot.BattleHeroes[(System.Array.IndexOf(GameRoot.BattleHeroes,p1.Hero)+1)%3],Color=RiftRules.PlayerColors[slot%RiftRules.PlayerColors.Length]};
            rival.Actor=CreateHero(rival.Hero,rival.Team,-1,rival.Color,"宿敌");MayhemAugments.AttachRift(rival.Actor,this);
            rival.Bot=rival.Actor.gameObject.AddComponent<RiftFighterBot>();rival.Bot.Setup(this,rival.Actor,.85f);
            Players.Add(rival);
        }

        static Vector3 CoopSpawn(int index,int count,float radius=1f)
        {
            float x=(index-(count-1)*.5f)*3.0f;float z=-8.0f+Mathf.Abs(x)*.12f;
            return RiftRules.ClampArena(new Vector3(x,0,z));
        }
        static Vector3 VersusSpawn(int index,int total)
        {
            float angle=90f+index*360f/Mathf.Max(1,total);Vector3 point=Quaternion.Euler(0,angle,0)*new Vector3(0,0,12f);
            return RiftRules.ClampArena(point);
        }
        Vector3 SpawnFor(RiftPlayer p)
        {
            if(Format==RiftFormat.Coop)return CoopSpawn(p.Slot,Humans.Count);
            return VersusSpawn(Players.IndexOf(p),Mathf.Max(1,Players.Count));
        }
        Vector3 SpawnFacing(RiftPlayer p,Vector3 spawn)=>Format==RiftFormat.Coop?Vector3.forward:SpawnFor(p).sqrMagnitude>.01f?-spawn.normalized:Vector3.forward;
        void SetRosterPositions()
        {
            for(int i=0;i<Players.Count;i++)
            {
                var p=Players[i];Vector3 spawn=Format==RiftFormat.Coop?CoopSpawn(p.Slot,Humans.Count):VersusSpawn(i,Players.Count);
                Vector3 facing=Format==RiftFormat.Coop?Vector3.forward:(spawn.sqrMagnitude>.01f?-spawn.normalized:Vector3.forward);
                p.Actor.RespawnAt(spawn,facing);
            }
        }

        // ---------- Draft ----------
        AugmentCard[] Draw(RiftPlayer player,AugmentCard[] avoid)
        {
            var state=player.Actor.Augments;
            var pool=RiftRules.CardPool(player.Actor.VisualStyle,Format==RiftFormat.Coop,state!=null?state.Chosen:null);
            if(avoid!=null)pool.RemoveAll(id=>System.Array.Exists(avoid,c=>c!=null && c.Id==id));
            if(pool.Count<3)
                for(int id=0;id<MayhemAugments.MayhemCardCount && pool.Count<3;id++)
                    if(!pool.Contains(id) && RiftRules.HeroMatches(id,player.Actor.VisualStyle) && (state==null || !state.Chosen.Contains(id)))pool.Add(id);
            var result=new AugmentCard[3];
            for(int i=0;i<3 && pool.Count>0;i++)
            {
                int index=Random.Range(0,pool.Count);result[i]=MayhemAugments.Cards[pool[index]];pool.RemoveAt(index);
            }
            return result;
        }
        public bool RerollDraft(RiftPlayer player)
        {
            if(Phase!=RiftPhase.Draft || Finished || player==null || !player.IsHuman || player.OfferLocked || player.OfferRerolls<=0 || player.Offer==null)return false;
            player.Offer=Draw(player,player.Offer);player.OfferRerolls--;player.OfferSelection=0;return true;
        }
        public bool ConfirmDraft(RiftPlayer player)
        {
            if(Phase!=RiftPhase.Draft || Finished || player==null || player.OfferLocked || player.Offer==null || player.Actor==null || player.Actor.Augments==null)return false;
            var card=player.Offer[Mathf.Clamp(player.OfferSelection,0,2)];if(card==null || !player.Actor.Augments.Apply(card.Id))return false;
            player.OfferLocked=true;return true;
        }
        public void TickDraftInputs()
        {
            if(Phase!=RiftPhase.Draft || Finished)return;
            foreach(var p in Humans)
            {
                if(p.OfferLocked || p.Input==null)continue;
                var f=p.Input.Read();
                if(p.Slot==0 && f.Pause){World.EnterPractice();return;}
                if(f.MenuStep!=0)p.OfferSelection=(p.OfferSelection+f.MenuStep+3)%3;
                if(f.Reroll)RerollDraft(p);
                if(f.Confirm)ConfirmDraft(p);
            }
            bool all=true;foreach(var p in Players)if(!p.OfferLocked){all=false;break;}
            if(all)CloseDraft();
        }
        void OpenDraft(int nextRound)
        {
            Phase=RiftPhase.Draft;pendingRound=nextRound;
            foreach(var p in Players)
            {
                p.Offer=Draw(p,null);p.OfferSelection=0;p.OfferRerolls=1;p.OfferLocked=false;
                if(!p.IsHuman && p.Actor!=null && p.Actor.Augments!=null){var pick=p.Offer[Random.Range(0,3)];if(pick!=null)p.Actor.Augments.Apply(pick.Id);p.OfferLocked=true;}
            }
            World.SetPaused(true);World.Fx.Notice("劫境赐福 · 每位玩家独立三选一 · 选牌时战斗暂停");
        }
        void CloseDraft()
        {
            foreach(var p in Players){p.Offer=null;p.OfferSelection=0;p.OfferRerolls=0;p.OfferLocked=false;}
            World.SetPaused(false);Round=pendingRound;StartRound();
        }

        // ---------- Rounds ----------
        void StartRound()
        {
            Phase=RiftPhase.Combat;RoundStartedAt=Time.time;RoundWinner=null;
            StormRadius=RiftRules.ArenaRadius;StormDamagePerSecond=0;StormShrinking=false;StormFinalPhase=false;StormGraceRemaining=0;stormAccumulator=0;
            spawnedMinions=0;spawnedElites=0;bossSpawned=false;Boss=null;
            nextSpawnAt=Time.time+(Round==3?BossSpawnDelay:.6f);nextEliteAt=Time.time+EliteSpawnDelay;nextAddAt=Time.time+4f;nextJadeAt=Time.time+JadeSpawnInterval;
            World.ClearRiftTransients();CleanupPickups();ClearBattlefieldActors();
            int total=Players.Count;
            for(int i=0;i<Players.Count;i++)
            {
                var p=Players[i];Vector3 spawn=Format==RiftFormat.Coop?CoopSpawn(p.Slot,Humans.Count):VersusSpawn(i,total);
                Vector3 facing=Format==RiftFormat.Coop?Vector3.forward:(spawn.sqrMagnitude>.01f?-spawn.normalized:Vector3.forward);
                PrepareActor(p,spawn,facing);
                p.RebirthsLeft=Format==RiftFormat.Versus?1+(p.Actor.HasAugment(33)?1:0):0;
                if(p.Camera!=null)p.Camera.Snap();
            }
            if(Format==RiftFormat.Versus){SpawnVersusOpening();World.Fx.Notice("乱斗夺晶 · 第 "+Round+" 局 · 三局两胜");}
            else World.Fx.Notice(Round==1?"第一劫 · 霜鬼潮 来袭":Round==2?"第二劫 · 劫将降临":"第三劫 · 霜渊劫主 降临");
        }
        void PrepareActor(RiftPlayer p,Vector3 spawn,Vector3 facing)
        {
            if(p==null || p.Actor==null)return;
            DestroyBloom(p);p.Downed=false;p.Eliminated=false;p.AutoReviveAt=0;p.SoulbloomUntil=0;p.ReviveProgress=0;
            p.Actor.gameObject.SetActive(true);p.Actor.RespawnAt(spawn,facing);
            if(p.Actor.Augments!=null)p.Actor.Augments.OnRespawn();
        }
        void ClearBattlefieldActors()
        {
            for(int i=World.Actors.Count-1;i>=0;i--)
            {
                var actor=World.Actors[i];if(actor==null)continue;
                bool keep=actor is BananaPlayer && PlayerFor((BananaPlayer)actor)!=null;
                if(keep)continue;
                actor.gameObject.SetActive(false);World.Actors.RemoveAt(i);Destroy(actor.gameObject);
            }
        }

        // ---------- Inputs ----------
        public void ReadInputs()
        {
            for(int i=0;i<Humans.Count;i++)frames[i]=Humans[i].Input!=null?Humans[i].Input.Read():default(CombatInput);
        }
        public CombatInput Frame(int humanIndex)=>frames[Mathf.Clamp(humanIndex,0,RiftRules.MaxPlayers-1)];
        public bool AnyPause()
        {
            for(int i=0;i<Humans.Count;i++)if(frames[i].Pause)return true;
            return false;
        }
        public void TickInputs()
        {
            if(Phase!=RiftPhase.Combat || Finished)return;
            for(int i=0;i<Humans.Count;i++)
            {
                var p=Humans[i];if(p.Actor==null || p.Downed || p.Eliminated || !p.Actor.gameObject.activeInHierarchy || !p.Actor.Alive)continue;
                p.Actor.Tick(frames[i]);
            }
        }

        // ---------- Per-frame simulation ----------
        void Update()
        {
            if(World==null || World.Paused || Finished || Phase!=RiftPhase.Combat || World.State!=SessionState.Battle)return;
            float dt=Time.deltaTime;if(dt<=0)return;
            TickStorm(dt);if(Finished)return;
            if(Format==RiftFormat.Coop)TickCoopSpawns();else TickVersusAmbient(dt);
            TickPickups(dt);if(Finished)return;
            TickDowned(dt);if(Finished)return;
            if(Format==RiftFormat.Coop)CheckCoopEnd();else CheckVersusEnd();
        }

        void TickStorm(float dt)
        {
            float elapsed=RoundElapsed;
            if(Format==RiftFormat.Coop)
            {
                int index=Mathf.Clamp(Round-1,0,CoopStormGrace.Length-1);
                float grace=CoopStormGrace[index];
                if(elapsed<grace){StormRadius=RiftRules.ArenaRadius;StormGraceRemaining=grace-elapsed;StormShrinking=false;StormDamagePerSecond=0;StormFinalPhase=false;}
                else
                {
                    float shrink=CoopStormShrink[Mathf.Clamp(index,0,CoopStormShrink.Length-1)];
                    StormRadius=RiftRules.StormRadius(elapsed,grace,shrink,RiftRules.ArenaRadius,CoopStormEnd[Mathf.Clamp(index,0,CoopStormEnd.Length-1)]);
                    StormGraceRemaining=0;StormShrinking=elapsed<grace+shrink;StormFinalPhase=!StormShrinking;
                    StormDamagePerSecond=CoopStormDps[Mathf.Clamp(index,0,CoopStormDps.Length-1)];
                }
            }
            else
            {
                float baseDps=VersusStormDps*(1f+.2f*Mathf.Max(0,Round-1));
                if(elapsed<VersusStormGrace){StormRadius=RiftRules.ArenaRadius;StormGraceRemaining=VersusStormGrace-elapsed;StormShrinking=false;StormDamagePerSecond=0;StormFinalPhase=false;}
                else if(elapsed<VersusStormGrace+VersusStormShrink)
                {
                    StormRadius=RiftRules.StormRadius(elapsed,VersusStormGrace,VersusStormShrink,RiftRules.ArenaRadius,VersusStormEnd);
                    StormGraceRemaining=0;StormShrinking=true;StormDamagePerSecond=baseDps;StormFinalPhase=false;
                }
                else if(elapsed<VersusStormGrace+VersusStormShrink+VersusStormHold)
                {
                    StormRadius=VersusStormEnd;StormGraceRemaining=0;StormShrinking=false;StormDamagePerSecond=baseDps;StormFinalPhase=false;
                }
                else
                {
                    float second=VersusStormGrace+VersusStormShrink+VersusStormHold;
                    StormRadius=RiftRules.StormRadius(elapsed,second,VersusFinalShrink,VersusStormEnd,VersusFinalEnd);
                    StormGraceRemaining=0;StormShrinking=elapsed<second+VersusFinalShrink;StormFinalPhase=!StormShrinking;
                    float over=Mathf.Max(0,elapsed-second-VersusFinalShrink);
                    StormDamagePerSecond=VersusStormDps*(1.25f+.2f*Mathf.Max(0,Round-1))+over*VsStormDpsRamp;
                }
            }
            if(StormDamagePerSecond<=0f)return;
            stormAccumulator+=dt;
            if(stormAccumulator<.25f)return;
            float interval=stormAccumulator;stormAccumulator=0;
            foreach(Combatant actor in World.Actors.ToArray())
            {
                if(actor==null || !actor.Alive || actor.IsStructure || actor is SpiritAlly || !actor.gameObject.activeInHierarchy)continue;
                if(!(actor is BananaPlayer) && !(actor is RiftEnemy))continue;
                if(Flat(actor.transform.position).magnitude<=StormRadius+actor.Radius*.2f)continue;
                float amount=StormDamagePerSecond*interval;if(actor.HasAugment(31))amount*=.4f;
                actor.EnvironmentDamage(amount);
                if(World.State!=SessionState.Battle || Finished || Phase!=RiftPhase.Combat || World.Paused)return;
            }
        }

        Vector3 PickPortalPoint()
        {
            for(int attempt=0;attempt<8;attempt++)
            {
                float angle=(30f+60f*(attempt%6)+Random.Range(-14f,14f))*Mathf.Deg2Rad;Vector3 point=Clamp(new Vector3(Mathf.Sin(angle)*18.6f,0,Mathf.Cos(angle)*18.6f));
                bool clear=true;
                foreach(var p in Humans)if(p.Actor!=null && p.Actor.Alive && p.Actor.gameObject.activeInHierarchy && Vector3.Distance(p.Actor.transform.position,point)<4f){clear=false;break;}
                if(clear)return point;
            }
            float a=Random.Range(0f,Mathf.PI*2);return Clamp(new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*17f);
        }
        int RollMinionKind(){float r=Random.value;return r<.58f?0:r<.85f?1:2;}
        SoulJadeKind RollJadeKind(){float r=Random.value;return r<.30f?SoulJadeKind.Flame:r<.60f?SoulJadeKind.Gale:r<.85f?SoulJadeKind.Guard:SoulJadeKind.Bloom;}
        Vector3 RandomArenaPoint(float minimum,float maximum)
        {
            float a=Random.Range(0f,Mathf.PI*2),r=Random.Range(Mathf.Max(0,minimum),Mathf.Max(minimum,maximum));
            return Clamp(new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r));
        }
        float EnemyHealthScale()=>1f+.38f*(Mathf.Max(1,Humans.Count)-1);
        float EnemyDamageScale()=>1f+.12f*(Mathf.Max(1,Humans.Count)-1);

        void TickCoopSpawns()
        {
            if(Round>=3)
            {
                if(!bossSpawned && Time.time>=nextSpawnAt)SpawnBoss();
                if(bossSpawned && Boss!=null && Boss.Alive && Time.time>=nextAddAt){int adds=0;foreach(var a in World.Actors)if(a is RiftEnemy && a.Team==1 && !((RiftEnemy)a).Boss && a.Alive)adds++;if(adds<6){SpawnMinion(0);SpawnMinion(Random.value<.5f?0:1);}nextAddAt=Time.time+9.2f;}
                return;
            }
            int quota=CoopQuota;
            if(spawnedMinions<quota && Time.time>=nextSpawnAt)
            {
                if(CoopEnemiesAlive<11)
                {
                    int batch=Mathf.Min(quota-spawnedMinions,CoopEnemiesAlive<=6 && Round==1?2:1);
                    for(int i=0;i<batch;i++){SpawnMinion(RollMinionKind());spawnedMinions++;}
                    nextSpawnAt=Time.time+SpawnInterval;
                }
                else nextSpawnAt=Time.time+.3f;
            }
            int elites=CoopElitesRequired;
            if(spawnedElites<elites && Time.time>=nextEliteAt){SpawnElite(spawnedElites);spawnedElites++;nextEliteAt=Time.time+EliteSpawnSpacing;}
            if(Time.time>=nextJadeAt){if(Pickups.Count<10)SpawnJade(RollJadeKind(),RandomArenaPoint(4f,13f));nextJadeAt=Time.time+JadeSpawnInterval;}
        }

        void SpawnMinion(int kind)
        {
            Vector3 point=PickPortalPoint();float health=(kind==2?125f:kind==1?40f:55f)*EnemyHealthScale();
            var go=new GameObject(kind==2?"霜鬼勇士":kind==1?"霜鬼术士":"霜鬼");go.transform.SetParent(transform,false);
            go.AddComponent<RiftEnemy>().Setup(World,this,1,kind,point,health,EnemyDamageScale());
            World.Fx.Circle(point,1.05f,new Color(.9f,.35f,.82f),.42f);World.Fx.Burst(point+Vector3.up*.5f,new Color(.9f,.35f,.82f),5);
        }
        void SpawnElite(int index)
        {
            HeroKind kind=index%3==0?HeroKind.Yueyue:index%3==1?HeroKind.Banana:HeroKind.Ali;
            Vector3 point=PickPortalPoint();
            var go=new GameObject("劫将 • "+RiftRules.HeroName(kind));go.transform.SetParent(transform,false);
            BananaPlayer hero=kind==HeroKind.Ali?(BananaPlayer)go.AddComponent<AliPlayer>():kind==HeroKind.Yueyue?go.AddComponent<YueyuePlayer>():go.AddComponent<BananaPlayer>();
            hero.SetupTeam(World,1);hero.SetTeamTint(Art.Coral);hero.AttackScale=1.15f*EnemyDamageScale();
            float baseHealth=kind==HeroKind.Yueyue?155f:180f;hero.SetMaximumHealth(baseHealth*1.45f*EnemyHealthScale());
            hero.RespawnAt(point,(-point).sqrMagnitude>.01f?-point.normalized:Vector3.forward);
            var brain=go.AddComponent<RiftFighterBot>();brain.Setup(this,hero,1f);
            World.Fx.Circle(point,1.8f,Art.Coral,.6f);World.Fx.Burst(point+Vector3.up,Art.Coral,12);World.Fx.Notice("劫将降临 · "+RiftRules.HeroName(kind)+" 加入战场");
        }
        void SpawnBoss()
        {
            Vector3 point=Clamp(new Vector3(0,0,11f));bossSpawned=true;
            var go=new GameObject("霜渊劫主");go.transform.SetParent(transform,false);
            Boss=go.AddComponent<RiftEnemy>();
            float health=BossBaseHealth+BossHealthPerPlayer*Humans.Count;
            Boss.Setup(World,this,1,3,point,health,EnemyDamageScale()*1.05f);
            World.Fx.Circle(point,3.8f,new Color(.9f,.35f,.82f),.9f);World.Fx.Burst(point+Vector3.up,new Color(.9f,.35f,.82f),18);
            World.Sound.Play(SoundCue.Ultimate,.7f);World.Fx.Notice("第三劫 · 霜渊劫主 降临！");
        }
        void SpawnNeutral(Vector3 point,float health)
        {
            var go=new GameObject("冰原守卫");go.transform.SetParent(transform,false);
            go.AddComponent<RiftEnemy>().Setup(World,this,9,2,Clamp(point),health,1f);
        }
        void SpawnVersusOpening()
        {
            for(int i=0;i<3;i++)SpawnJade(RollJadeKind(),RandomArenaPoint(6f,13f));
            float health=140f+50f*Mathf.Max(1,Humans.Count);
            SpawnNeutral(new Vector3(-7.5f,0,1.5f),health);SpawnNeutral(new Vector3(7.5f,0,-1.5f),health);
            nextVersusJadeAt=Time.time+15f;
            World.Fx.Circle(Vector3.zero,2.4f,Art.Yellow,.5f);
        }
        void TickVersusAmbient(float dt)
        {
            if(Time.time>=nextVersusJadeAt){if(Pickups.Count<6)SpawnJade(RollJadeKind(),RandomArenaPoint(3f,Mathf.Max(4f,StormRadius-1.6f)));nextVersusJadeAt=Time.time+15f;}
        }

        void CheckCoopEnd()
        {
            if(Finished || Phase!=RiftPhase.Combat)return;
            if(Round>=3 && bossSpawned && (Boss==null || !Boss.Alive)){FinishRun(true);return;}
            if(!AnyCoopActiveOrPending()){FinishRun(false);return;}
            if(Round>=3)return;
            if(spawnedMinions>=CoopQuota && spawnedElites>=CoopElitesRequired && CoopEnemiesAlive==0)ClearRound();
        }
        public bool AnyCoopActiveOrPending()
        {
            foreach(var p in Humans)
            {
                if(p.Actor==null)continue;
                if(!p.Downed && !p.Eliminated && p.Actor.Alive && p.Actor.gameObject.activeInHierarchy)return true;
                if(p.Downed && p.AutoReviveAt>0)return true;
            }
            return false;
        }
        void ClearRound()
        {
            if(Finished || Phase!=RiftPhase.Combat)return;
            World.ClearRiftTransients();CleanupPickups();
            for(int i=0;i<Players.Count;i++)
            {
                var p=Players[i];Vector3 spawn=CoopSpawn(p.Slot,Humans.Count);
                if(p.Downed || p.Eliminated || !p.Actor.Alive)ReviveHero(p,.6f,p.Downed?p.SoulbloomPosition:spawn,false);
            }
            World.Fx.Notice("第 "+Round+" 劫已渡 · 劫境赐福");
            OpenDraft(Round+1);
        }
        void CheckVersusEnd()
        {
            if(Finished || Phase!=RiftPhase.Combat || Format!=RiftFormat.Versus || RoundWinner!=null)return;
            int remaining=0;RiftPlayer last=null;
            foreach(var p in Players){if(p.Eliminated)continue;remaining++;last=p;}
            if(remaining>1)return;
            RiftPlayer winner=last;
            if(winner==null){float latest=float.NegativeInfinity;foreach(var p in Players)if(p.EliminatedAt>=latest){latest=p.EliminatedAt;winner=p;}}
            if(winner==null){FinishRun(false);return;}
            RoundWinner=winner;winner.RoundWins++;
            if(winner.RoundWins>=RiftRules.WinsNeeded || Round>=Rounds){OverallWinner=winner;FinishRun(winner.IsHuman);return;}
            World.Fx.Notice(winner.Label+" 赢下第 "+Round+" 局 · 选择强化后进入下一局");
            World.ClearRiftTransients();CleanupPickups();
            foreach(var p in Players)
            {
                Vector3 spawn=VersusSpawn(Players.IndexOf(p),Players.Count);
                if(p.Downed || p.Eliminated || !p.Actor.Alive)ReviveHero(p,1f,spawn,false);
            }
            OpenDraft(Round+1);
        }

        // ---------- Downed, soulbloom and 返魂 ----------
        public RiftPlayer PlayerFor(Combatant actor)
        {
            if(actor==null)return null;foreach(var p in Players)if(p.Actor==actor)return p;return null;
        }
        public RiftPlayer LocalPlayerFor(Combatant actor)
        {
            if(actor is SpiritAlly){var ally=(SpiritAlly)actor;actor=ally.Owner;}
            if(actor==null || actor.PlayerSlot<0)return null;return PlayerFor(actor);
        }
        void CreateBloom(RiftPlayer p)
        {
            if(p.Bloom!=null)return;var go=new GameObject("返魂花 • "+p.Label);p.Bloom=go.AddComponent<RiftSoulbloom>();p.Bloom.Setup(this,p);
        }
        void DestroyBloom(RiftPlayer p){if(p!=null && p.Bloom!=null){if(p.Bloom.gameObject!=null){p.Bloom.gameObject.SetActive(false);Destroy(p.Bloom.gameObject);}p.Bloom=null;}}
        public void HeroDown(BananaPlayer hero)
        {
            if(Finished || Phase!=RiftPhase.Combat || hero==null)return;
            RiftPlayer p=PlayerFor(hero);
            if(p==null)
            {
                World.Fx.Ghost(hero.Visual,true);World.Sound.Play(SoundCue.Pop);World.Actors.Remove(hero);if(hero.gameObject!=null)Destroy(hero.gameObject);return;
            }
            if(p.Eliminated)return;
            World.Melee.Cancel(hero);hero.InterruptActions();hero.gameObject.SetActive(false);if(p.Input!=null)p.Input.StopRumble();
            Vector3 position=Clamp(hero.transform.position);p.SoulbloomPosition=position;p.Downed=true;p.DownedAt=Time.time;p.ReviveProgress=0;p.Deaths++;DestroyBloom(p);
            if(Format==RiftFormat.Versus)
            {
                if(p.RebirthsLeft>0)
                {
                    p.RebirthsLeft--;p.AutoReviveAt=Time.time+VersusRebirthDelay;p.SoulbloomUntil=p.AutoReviveAt;p.Eliminated=false;CreateBloom(p);
                    World.Fx.Notice(p.Label+" 返魂中 · "+VersusRebirthDelay.ToString("0.0")+" 秒后重生");
                }
                else{p.Eliminated=true;p.EliminatedAt=Time.time;p.AutoReviveAt=0;p.SoulbloomUntil=0;World.Fx.Notice(p.Label+" 已淘汰");}
            }
            else
            {
                if(p.Actor!=null && p.Actor.HasAugment(33) && !p.BonusRebirthUsed)
                {
                    p.BonusRebirthUsed=true;p.AutoReviveAt=Time.time+CoopRebirthDelay;p.SoulbloomUntil=p.AutoReviveAt;p.Eliminated=false;CreateBloom(p);
                    World.Fx.Notice(p.Label+" 返魂之种发动 · "+CoopRebirthDelay.ToString("0.0")+" 秒后返魂");
                }
                else
                {
                    p.AutoReviveAt=0;p.SoulbloomUntil=Time.time+CoopBloomSeconds;p.Eliminated=false;CreateBloom(p);
                    World.Fx.Notice(p.Label+" 倒下 · 队友靠近返魂花可将其唤回");
                }
            }
            if(Format==RiftFormat.Coop && !AnyCoopActiveOrPending())FinishRun(false);
            else if(Format==RiftFormat.Versus)CheckVersusEnd();
        }
        void TickDowned(float dt)
        {
            foreach(var p in Players)
            {
                if(!p.Downed)continue;
                if(p.AutoReviveAt>0)
                {
                    if(Time.time>=p.AutoReviveAt)ReviveHero(p,Format==RiftFormat.Versus?VersusRebirthHealth:CoopReviveHealth,p.SoulbloomPosition,true);
                    continue;
                }
                if(Format!=RiftFormat.Coop || p.Eliminated || p.SoulbloomUntil<=0)continue;
                if(Time.time>=p.SoulbloomUntil){p.SoulbloomUntil=0;p.Eliminated=true;p.EliminatedAt=Time.time;DestroyBloom(p);World.Fx.Notice(p.Label+" 魂冢消散 · 下一劫返场");continue;}
                int helpers=0;RiftPlayer best=null;float bestDistance=CoopReviveRange;
                foreach(var other in Humans)
                {
                    if(other==p || other.Downed || other.Eliminated || other.Actor==null || !other.Actor.Alive || !other.Actor.gameObject.activeInHierarchy)continue;
                    float distance=Vector3.Distance(other.Actor.transform.position,p.SoulbloomPosition);
                    if(distance<=CoopReviveRange){helpers++;if(distance<bestDistance){bestDistance=distance;best=other;}}
                }
                if(helpers>0)
                {
                    p.ReviveProgress+=dt/CoopReviveSeconds*(1f+.5f*(helpers-1));
                    if(p.ReviveProgress>=1f){if(best!=null)best.Revives++;ReviveHero(p,CoopReviveHealth,p.SoulbloomPosition,true);}
                }
            }
        }
        public void ReviveHero(RiftPlayer p,float healthFraction,Vector3 position,bool announce)
        {
            if(p==null || p.Actor==null)return;
            DestroyBloom(p);p.Downed=false;p.Eliminated=false;p.AutoReviveAt=0;p.ReviveProgress=0;p.SoulbloomUntil=0;
            Vector3 spawn=Clamp(position);Vector3 facing=Format==RiftFormat.Coop?Vector3.forward:spawn.sqrMagnitude>.01f?-spawn.normalized:Vector3.forward;
            p.Actor.gameObject.SetActive(true);p.Actor.RespawnAt(spawn,facing);
            p.Actor.SetHealth(p.Actor.MaxHealth*Mathf.Clamp(healthFraction,.05f,1f));
            if(p.Actor.Augments!=null)p.Actor.Augments.OnRespawn();
            World.Fx.Circle(spawn,1.4f,new Color(.4f,.9f,1f),.5f);World.Fx.Burst(spawn+Vector3.up*.6f,new Color(.55f,.9f,1f),10);
            if(p.Camera!=null)p.Camera.Snap();
            if(announce)World.Fx.Notice(p.Label+" 返魂归来！");
        }

        // ---------- Jade pickups ----------
        public RiftPickup SpawnJade(SoulJadeKind kind,Vector3 point)
        {
            if(Pickups.Count>=24)return null;
            var go=new GameObject("魂玉 • "+RiftRules.JadeName(kind));var pickup=go.AddComponent<RiftPickup>();pickup.Setup(this,kind,Clamp(point),PickupLifetime);Pickups.Add(pickup);return pickup;
        }
        public RiftPlayer ForceCollect(RiftPickup pickup)
        {
            if(pickup==null)return null;RiftPlayer collector=null;float best=PickupAutoRadius*1.5f;
            foreach(var p in Humans){if(p.Actor==null || p.Downed || p.Eliminated || !p.Actor.Alive || !p.Actor.gameObject.activeInHierarchy)continue;float d=Vector3.Distance(pickup.transform.position,p.Actor.transform.position);if(d<best){best=d;collector=p;}}
            if(collector==null)return null;collector.Actor.Augments?.GrantJade(pickup.Kind);
            World.Fx.Circle(collector.Actor.transform.position,1.3f,RiftPickup.ColorFor(pickup.Kind),.32f);World.Sound.Play(SoundCue.BubblePlace,.7f);
            World.Fx.Notice(collector.Label+" 拾取 "+RiftRules.JadeName(pickup.Kind)+" · "+JadeEffect(pickup.Kind));
            Destroy(pickup.gameObject);Pickups.Remove(pickup);return collector;
        }
        public static string JadeEffect(SoulJadeKind kind)=>kind==SoulJadeKind.Flame?"伤害 +25%":kind==SoulJadeKind.Gale?"移速 +25% · 冷却 -25%":kind==SoulJadeKind.Guard?"获得 30% 护盾":"回复 25% 生命";
        void TickPickups(float dt)
        {
            for(int i=Pickups.Count-1;i>=0;i--)
            {
                var pickup=Pickups[i];
                if(pickup==null){Pickups.RemoveAt(i);continue;}
                if(Time.time>=pickup.ExpiresAt){Destroy(pickup.gameObject);Pickups.RemoveAt(i);continue;}
                RiftPlayer collector=null;float best=PickupAutoRadius;
                foreach(var p in Humans)
                {
                    if(p.Actor==null || p.Downed || p.Eliminated || !p.Actor.Alive || !p.Actor.gameObject.activeInHierarchy)continue;
                    float distance=Vector3.Distance(pickup.transform.position,p.Actor.transform.position);if(distance<best){best=distance;collector=p;}
                }
                if(collector==null)continue;
                if(best>PickupPickupRadius){pickup.transform.position=Clamp(Vector3.MoveTowards(pickup.transform.position,collector.Actor.transform.position,10f*dt));best=Vector3.Distance(pickup.transform.position,collector.Actor.transform.position);}
                if(best<=PickupPickupRadius+1e-4f){ForceCollect(pickup);}
            }
        }
        void CleanupPickups(){foreach(var pickup in Pickups)if(pickup!=null)Destroy(pickup.gameObject);Pickups.Clear();}

        // ---------- Combat bookkeeping hooks ----------
        public void RecordDamage(Combatant source,float actual)
        {
            if(actual<=0 || Finished)return;var p=LocalPlayerFor(source);if(p!=null)p.DamageDealt+=actual;
        }
        public void NoteDeflect(Combatant defender,Combatant attacker){var p=LocalPlayerFor(defender);if(p!=null)p.Deflects++;}
        public void FrostEcho(Combatant defender)
        {
            if(defender==null || !defender.Alive)return;Vector3 center=defender.transform.position;
            World.Fx.Circle(center,3.6f,new Color(.56f,.88f,1f),.42f);World.Fx.Burst(center+Vector3.up*.6f,new Color(.62f,.9f,1f),10);
            foreach(Combatant actor in World.Actors.ToArray())
            {
                if(actor==null || actor==defender || actor.Team==defender.Team || actor.IsStructure || !actor.Alive || !actor.gameObject.activeInHierarchy)continue;
                Vector3 gap=actor.transform.position-center;gap.y=0;if(gap.magnitude>3.6f+actor.Radius)continue;
                actor.Damage(30,defender,gap.sqrMagnitude>.001f?gap.normalized*.2f:Vector3.zero,0);if(actor.Alive)actor.Slow(1.2f);
            }
        }
        public void RecordDefeat(Combatant victim,Combatant killer)
        {
            if(victim==null || victim.IsStructure || victim.IsDummy || victim is SpiritAlly)return;
            bool rosterPlayer=victim is BananaPlayer && PlayerFor((BananaPlayer)victim)!=null;
            if(rosterPlayer)return;
            RiftPlayer killerPlayer=LocalPlayerFor(killer);
            if(killerPlayer!=null && killerPlayer.Actor!=null)
            {
                killerPlayer.Kills++;
                if(killerPlayer.Actor.HasAugment(37)){killerPlayer.Actor.Heal(killerPlayer.Actor.MaxHealth*.07f);killerPlayer.Actor.ReduceCooldowns(1f);}
            }
            if(victim is RiftEnemy)DropFromEnemy((RiftEnemy)victim);
            else
            {
                SpawnJade(RollJadeKind(),victim.transform.position+Vector3.right*.6f);SpawnJade(RollJadeKind(),victim.transform.position-Vector3.left*.6f);
                World.Fx.Notice(killerPlayer!=null?killerPlayer.Label+" 击败劫将！":"劫将已陨落");
            }
        }
        void DropFromEnemy(RiftEnemy enemy)
        {
            if(enemy==null)return;
            if(enemy.Boss){for(int i=0;i<4;i++)SpawnJade((SoulJadeKind)(i%4),enemy.transform.position+Quaternion.Euler(0,i*90,0)*Vector3.right*1.6f);return;}
            if(enemy.Team==9){SpawnJade(RollJadeKind(),enemy.transform.position+Vector3.right*.55f);SpawnJade(RollJadeKind(),enemy.transform.position-Vector3.right*.55f);return;}
            float chance=enemy.Kind==2?.55f:enemy.Kind==1?.18f:.09f;
            if(Random.value<chance)SpawnJade(RollJadeKind(),enemy.transform.position);
        }

        // ---------- Finish / cleanup ----------
        public void FinishRun(bool victory)
        {
            if(Finished)return;Finished=true;Victory=victory;Phase=RiftPhase.Ended;
            foreach(var p in Players)if(p.Input!=null)p.Input.StopRumble();
            if(victory)World.Sound.Play(SoundCue.Win);else World.Sound.Play(SoundCue.Pop);
            if(World.Rift==this)World.FinishRift(victory);
        }
        public List<RiftSeat> SeatSnapshot()
        {
            var seats=new List<RiftSeat>();foreach(var p in Humans)seats.Add(new RiftSeat{Binding=p.Binding,Hero=p.Hero});return seats;
        }
        public void Shutdown()
        {
            Finished=true;Phase=RiftPhase.Ended;
            for(int i=Humans.Count-1;i>=0;i--)
            {
                var p=Humans[i];if(p.Camera!=null && p.Camera!=World.CameraRig){if(p.Camera.gameObject!=null){p.Camera.gameObject.SetActive(false);Destroy(p.Camera.gameObject);}p.Camera=null;}
            }
            foreach(var p in Players)
            {
                if(p.Input!=null)p.Input.StopRumble();DestroyBloom(p);
                if(p.Actor!=null){if(p.Actor.Augments!=null)p.Actor.Augments.Clear();p.Actor.PlayerSlot=-1;}
            }
            CleanupPickups();if(World!=null && World.CameraRig!=null)World.CameraRig.RestoreSingle(World);
            gameObject.SetActive(false);Destroy(gameObject);
        }
    }
}
