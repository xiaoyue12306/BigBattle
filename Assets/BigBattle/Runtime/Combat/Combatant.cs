using UnityEngine;

namespace BigBattle
{
    public class Combatant : MonoBehaviour
    {
        public int Team { get; private set; }
        public int PlayerSlot { get; set; } = -1;
        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public bool IsDummy { get; private set; }
        public bool Alive => Health > 0;
        public float Radius = .45f;
        public ActorVisual Visual { get; private set; }
        public GameRoot World { get; private set; }
        public float StunnedUntil { get; protected set; }
        public float InvulnerableUntil;
        public float BoundUntil {get;private set;}
        public float DeflectUntil {get;protected set;}
        public bool Controlled=>Time.time<StunnedUntil || Time.time<BoundUntil;
        public float AttackScale=1;
        public MayhemAugments Augments {get;internal set;}
        public float RevealedUntil {get;private set;}
        public float TowerAggroUntil {get;private set;}
        float slowUntil;
        public bool IsSlowed=>Time.time<slowUntil || Controlled;
        public float MovementScale=>(Time.time<slowUntil?.75f:1)*(Augments!=null?Augments.Movement:1);
        public float CooldownScale(int skill)=>Augments!=null?Augments.Cooldown(skill):1;
        public bool HasAugment(int id)=>Augments!=null && Augments.Has(id);
        public void Slow(float seconds){slowUntil=Mathf.Max(slowUntil,Time.time+seconds);}
        public void Reveal(){RevealedUntil=Time.time+2;}
        public void Stagger(float seconds){StunnedUntil=Mathf.Max(StunnedUntil,Time.time+seconds);}
        public void SetMaximumHealth(float value){float gain=value-MaxHealth;bool alive=Alive;MaxHealth=value;Health=alive?Mathf.Clamp(Health+gain,1,MaxHealth):0;}
        public void SetHealth(float value){Health=Mathf.Clamp(value,0,MaxHealth);}
        public virtual float BaseAttackDamage=>this is MochiEnemy?13:24;
        public virtual int VisualStyle=>this is YueyuePlayer?3:this is MochiEnemy?1:0;
        public virtual bool IsStructure=>false;
        public float LastHitAt { get; private set; } = -100;
        public float TotalDamageReceived { get; private set; }
        Vector3 knockbackVelocity;

        public void Initialize(GameRoot world, int team, float maxHealth, int style, bool dummy = false)
        {
            World = world; Team = team; MaxHealth = maxHealth; Health = maxHealth; IsDummy = dummy;
            Visual = ActorVisual.Create(transform, style);
            world.Actors.Add(this);
        }

        bool TryDeflect(Combatant source)
        {
            if(!World.IsRift || source==null || source==this || source.IsStructure || source.Team==Team || Time.time>=DeflectUntil)return false;
            EndDeflectWindow();
            Vector3 away=transform.position-source.transform.position;away.y=0;away=away.sqrMagnitude>.001f?away.normalized:-source.transform.forward;
            source.Visual.React(away,.8f);
            bool boss=source is RiftEnemy && ((RiftEnemy)source).Boss;
            if(boss)source.Stagger(.35f);else if(!source.Bind(.9f))source.Stagger(.85f);
            source.MeleeInterrupted();
            Vector3 contact=(transform.position+source.transform.position)*.5f+Vector3.up*1.05f;
            World.Fx.Parry(contact,World.TeamColor(Team));
            World.Sound.Play(SoundCue.Clash,1.05f);World.HitPause(true);
            if(World.IsLocalHuman(this)){var cam=World.CameraFor(this);if(cam!=null)cam.Impact(-away,.9f);var inp=World.InputFor(this);if(inp!=null)inp.Rumble(.55f,.1f);}
            if(World.IsLocalHuman(source)){var cam=World.CameraFor(source);if(cam!=null)cam.Shake(.12f);}
            if(HasAugment(30))Heal(MaxHealth*.12f);
            if(World.Rift!=null){World.Rift.NoteDeflect(this,source);if(HasAugment(36))World.Rift.FrostEcho(this);}
            return true;
        }
        public void MeleeInterrupted(){World.Melee.Cancel(this);var hero=this as BananaPlayer;if(hero!=null)hero.InterruptActions();}
        void EndDeflectWindow(){DeflectUntil=0;var hero=this as BananaPlayer;if(hero!=null)hero.EndParryWindow();}

        public virtual bool Damage(float amount, Combatant source, Vector3 push, float stun = .08f)
        {
            if (!Alive || source == null || source.Team == Team || Time.time < InvulnerableUntil || amount <= 0) return false;
            if (World.IsRift && Time.time < DeflectUntil && TryDeflect(source)) return false;
            Reveal();source.Reveal();if(source.Augments!=null)amount=source.Augments.Outgoing(this,amount);if(Augments!=null)amount=Augments.Incoming(amount);
            if(World.IsLane && this is BananaPlayer && source is BananaPlayer)source.TowerAggroUntil=Time.time+2.5f;
            if(amount<=0){LastHitAt=Time.time;Visual.Flash();return true;}float priorHealth=Health;
            World.Melee.Cancel(this);
            LastHitAt = Time.time; TotalDamageReceived += amount;
            Health = Mathf.Max(0, Health-amount); Visual.Flash();
            if(Augments!=null)Augments.Damaged();
            Vector3 direction=transform.position-source.transform.position;direction.y=0;
            Visual.React(direction.normalized,amount>=30?1.3f:.8f);
            if(stun>=1 && !IsDummy)Visual.Slip(stun);
            World.Fx.Hit(transform.position + Vector3.up*.9f, amount, World.IsLocalHuman(source));
            bool localVictim=World.IsLocalHuman(this),localSource=World.IsLocalHuman(source);
            if(localVictim){var cam=World.CameraFor(this);if(cam!=null)cam.Shake(.10f);var inp=World.InputFor(this);if(inp!=null)inp.Rumble(.30f,.12f);World.Sound.Play(SoundCue.Hurt);}
            if(localSource)
            {
                bool heavy=amount>=30;var inp=World.InputFor(source);if(inp!=null)inp.Rumble(heavy?.38f:.20f,heavy?.10f:.055f);
                World.Sound.Impact(heavy);var cam=World.CameraFor(source);if(cam!=null)cam.Impact(direction,heavy?1.1f:.5f);
                if(amount>=20)World.HitPause(heavy);
            }
            if (!IsDummy && !IsStructure)
            {
                StunnedUntil = Mathf.Max(StunnedUntil, Time.time+stun);
                knockbackVelocity+=push*18;
                if(stun>=.5f && this is YueyuePlayer)((YueyuePlayer)this).InterruptCharge();
            }
            float dealt=Mathf.Min(priorHealth,amount);
            if(World.IsRift && World.Rift!=null)World.Rift.RecordDamage(source,dealt);
            if (Health <= 0)
            {
                if (IsDummy) { Health = MaxHealth; World.Fx.Notice(this is BananaDuelist?"漂亮！陪练生命已恢复":"漂亮！木桩已重置"); }
                else { World.RecordDefeat(this,source);Die(); }
            }
            if(source!=null && source.Augments!=null)source.Augments.Hit(this,dealt);return true;
        }

        public bool EnvironmentDamage(float amount)
        {
            if(!Alive || amount<=0)return false;
            if(Augments!=null)amount=Augments.Incoming(amount);
            LastHitAt=Time.time;
            if(amount<=0)return true;
            TotalDamageReceived+=amount;Health=Mathf.Max(0,Health-amount);
            if(Augments!=null)Augments.Damaged();
            if(Health<=0){World.RecordDefeat(this,null);Die();}
            return true;
        }

        public bool Bind(float seconds)
        {
            if(!Alive || IsStructure || Time.time<InvulnerableUntil)return false;
            BoundUntil=Mathf.Max(BoundUntil,Time.time+seconds);StunnedUntil=Mathf.Max(StunnedUntil,BoundUntil);knockbackVelocity=Vector3.zero;MeleeInterrupted();
            var mage=this as YueyuePlayer;if(mage!=null)mage.InterruptCharge();
            return true;
        }
        public void Cleanse(){StunnedUntil=BoundUntil=slowUntil=0;knockbackVelocity=Vector3.zero;}
        public void Restore() { Health = MaxHealth; InvulnerableUntil = 0;Cleanse(); }
        public void Heal(float amount){if(Alive && amount>0)Health=Mathf.Min(MaxHealth,Health+amount);}
        public void WeaponRecoil(Vector3 away)
        {
            Visual.React(away,.45f);StunnedUntil=Mathf.Max(StunnedUntil,Time.time+.10f);
            knockbackVelocity+=away*1.6f;
        }
        protected virtual void LateUpdate()
        {
            if(World==null || World.Paused || !Alive || IsStructure)return;
            if(Time.time<BoundUntil){knockbackVelocity=Vector3.zero;return;}
            transform.position=World.Clamp(transform.position+knockbackVelocity*Time.deltaTime);
            knockbackVelocity*=Mathf.Exp(-18*Time.deltaTime);
        }
        protected virtual void Die()
        {
            World.Fx.Burst(transform.position+Vector3.up*.5f,Art.Coral,9);
            if(World.IsRift && World.Rift!=null && this is BananaPlayer){World.Rift.HeroDown((BananaPlayer)this);return;}
            if(World.IsLane && this is BananaPlayer){World.Lane.HeroDown((BananaPlayer)this);return;}
            if (this == World.Player) { World.Finish(false); Visual.SetDefeated(); }
            else { World.Fx.Ghost(Visual,true);if(!World.IsRift && Team!=World.Player.Team)World.Score++; World.Sound.Play(SoundCue.Pop); World.Actors.Remove(this); Destroy(gameObject); }
        }
        protected virtual void OnDestroy() { if (World != null) World.Actors.Remove(this); }
    }
}
