using UnityEngine;

namespace BigBattle
{
    public class BananaPlayer : Combatant
    {
        public static readonly float[] Cooldowns = { .52f, 3f, 5f, 2.2f, 10f };
        public static readonly string[] ComboNames={"一式 · 起手横斩","二式 · 反手追斩","三式 · 月牙终结"};
        static readonly float[] ComboCadence={.30f,.34f,.52f};
        static readonly float[] ComboDuration={.29f,.33f,.46f};
        public static readonly string[] SkillNames = { "普攻", "突刺", "香蕉皮", "闪避", "旋转连斩" };
        readonly float[] readyAt = new float[5];
        readonly float[] casts = new float[5];
        public Vector3 Facing { get; protected set; } = Vector3.back;
        public virtual string HeroName=>"香蕉刺客";
        public virtual string[] ActionNames=>SkillNames;
        public virtual float Cooldown(int index)=>Cooldowns[index]*CooldownScale(index);
        public virtual string ActionHint(int index)=>index==0?"按住连击":"就绪";
        public bool Spinning => Time.time < spinUntil;
        public float Speed = 5.1f;
        public float Travelled { get; private set; }
        public virtual float Casts(int index) => casts[index];
        public virtual float Remaining(int index) => Mathf.Max(0,readyAt[index]-Time.time);
        public bool Parrying => Time.time < parryUntil;
        public float ParryReadyIn => World!=null && World.IsRift?Mathf.Max(0,parryReadyAt-Time.time):0;
        public bool Hooking => Time.time < hookUntil;
        public float HookReadyIn => World!=null && World.IsRift?Mathf.Max(0,hookReadyAt-Time.time):0;
        protected Transform teamRing,parryRing;protected Renderer teamPointer;
        float parryUntil,parryReadyAt,hookUntil,hookReadyAt;
        Vector3 hookFrom,hookTo;Combatant hookTarget;
        float dashUntil, dashSpeed, spinUntil, nextSpinHit;
        Vector3 dashDirection;
        int bufferedSkill=-1;
        float bufferedUntil;
        Vector3 bufferedMove;
        Transform arrow;
        public int ComboStep {get;private set;}=-1;
        public bool ComboActive=>ComboStep>=0 && Time.time-lastCombo<1.05f;
        public readonly int[] ComboUsage=new int[3];
        float lastCombo=-100,pendingAt=float.PositiveInfinity,nextGhost,nextFootstep;
        int pendingSkill=-1;
        Vector3 pendingAim;
        float attackBufferUntil=-100;bool attackHeld;

        public virtual void Setup(GameRoot world)
        {SetupTeam(world,0);}
        public virtual void SetupTeam(GameRoot world,int team)
        {
            Initialize(world,team,180,0);if(team!=0)Visual.SetAccent(Art.Coral);
            var selection = Art.Ring("Hero team ring",transform,.65f,.075f,team==0?Art.Mint:Art.Coral);
            selection.transform.localPosition=Vector3.zero;teamRing=selection.transform;
            var pointer = new GameObject("Facing arrow"); pointer.transform.SetParent(transform,false); arrow = pointer.transform;
            var mesh = new Mesh { name="Facing arrow" };
            mesh.vertices=new[]{new Vector3(-.18f,.03f,.84f),new Vector3(0,.03f,1.18f),new Vector3(.18f,.03f,.84f)};
            mesh.triangles=new[]{0,1,2}; mesh.RecalculateNormals();
            Art.MeshObject("Facing arrow mesh",arrow,mesh,Art.Mint);
            teamPointer=arrow.GetComponentInChildren<Renderer>();
            parryRing=Art.Ring("振刀架势环",transform,1.02f,.085f,new Color(.56f,.92f,1f),.045f,48).transform;parryRing.gameObject.SetActive(false);
            transform.rotation=Quaternion.LookRotation(Facing);
        }
        public virtual void SetTeamTint(Color color)
        {
            string hex=ColorUtility.ToHtmlStringRGB(color);
            if(teamRing!=null)teamRing.GetComponent<Renderer>().sharedMaterial=Art.Mat("ring"+hex,color,true);
            if(teamPointer!=null)teamPointer.sharedMaterial=Art.Mat("c"+hex,color);
            Visual.SetAccent(color);
        }
        public void Face(Vector3 direction){direction.y=0;if(direction.sqrMagnitude>.001f)Facing=direction.normalized;}
        protected void CancelParry(){parryUntil=0;DeflectUntil=0;}
        public void EndParryWindow(){parryUntil=0;DeflectUntil=0;}
        public virtual void RespawnAt(Vector3 point,Vector3 direction)
        {
            World.Melee.Cancel(this);dashUntil=spinUntil=0;bufferedSkill=pendingSkill=-1;ComboStep=-1;lastCombo=-100;attackHeld=false;attackBufferUntil=-100;
            parryUntil=parryReadyAt=hookUntil=hookReadyAt=0;hookTarget=null;DeflectUntil=0;if(parryRing!=null)parryRing.gameObject.SetActive(false);
            Restore();Visual.gameObject.SetActive(true);Visual.ResetState();transform.position=point;Face(direction);transform.rotation=Quaternion.LookRotation(Facing);InvulnerableUntil=Time.time+1.5f;
        }
        public virtual void InterruptActions()
        {
            World.Melee.Cancel(this);pendingSkill=-1;bufferedSkill=-1;attackBufferUntil=-100;attackHeld=false;dashUntil=0;spinUntil=0;
            var mage=this as YueyuePlayer;if(mage!=null)mage.InterruptCharge();
        }
        public virtual void ReduceCooldowns(float seconds)
        {
            for(int i=0;i<readyAt.Length;i++)readyAt[i]-=seconds;
            parryReadyAt-=seconds;hookReadyAt-=seconds;
        }

        protected bool TickRiftMovement(CombatInput input,Vector3 move)
        {
            if(!World.IsRift)return false;
            if(input.Parry)TryStartParry();
            if(input.Hook)TryHook(move);
            if(Hooking)
            {
                TickHook();transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(Facing),Time.deltaTime*26f);
                if(arrow!=null)arrow.gameObject.SetActive(false);Visual.Animate(1,false);TickParryAura();return true;
            }
            return false;
        }
        public bool TryStartParry()
        {
            if(!World.IsRift || !Alive || Time.time<parryReadyAt || Parrying || Hooking || Controlled || Time.time<StunnedUntil)return false;
            var mage=this as YueyuePlayer;if(mage!=null && mage.Charging)return false;
            InterruptActions();
            parryUntil=Time.time+RiftRules.ParryWindow;DeflectUntil=parryUntil;
            parryReadyAt=Time.time+RiftRules.ParryRecovery*(HasAugment(30)?.65f:1f)*(HasAugment(3)?.85f:1f);
            return true;
        }
        public bool TryHook(Vector3 movement)
        {
            if(!World.IsRift || !Alive || Controlled || Parrying || Hooking || Time.time<hookReadyAt)return false;
            var mage=this as YueyuePlayer;if(mage!=null && mage.Charging)return false;
            Vector3 aim=movement.sqrMagnitude>.01f?movement.normalized:Facing;aim.y=0;if(aim.sqrMagnitude<.01f)aim=Facing;
            Combatant best=null;float bestScore=float.MaxValue;
            foreach(var actor in World.Actors)
            {
                if(actor==null || actor==this || actor.Team==Team || actor.IsStructure || actor.IsDummy || !World.Targetable(actor,this))continue;
                Vector3 delta=actor.transform.position-transform.position;delta.y=0;float distance=delta.magnitude;
                if(distance>RiftRules.HookRange+1.5f || distance<.05f)continue;
                float dot=Vector3.Dot(aim,delta/distance);if(dot<.25f)continue;
                float score=distance*(1.65f-dot);if(score<bestScore){bestScore=score;best=actor;}
            }
            hookTarget=best;Vector3 targetPos=best!=null?best.transform.position:transform.position+aim*RiftRules.HookRange;
            Vector3 offset=targetPos-transform.position;offset.y=0;Vector3 direction=offset.sqrMagnitude>.001f?offset.normalized:aim;
            hookTo=World.Clamp(best!=null?targetPos-direction*(best.Radius+1.05f):targetPos);
            hookFrom=transform.position;float length=Vector3.Distance(hookFrom,hookTo);
            hookUntil=Time.time+Mathf.Max(.12f,length/RiftRules.HookSpeed+.04f);
            hookReadyAt=Time.time+RiftRules.HookRecovery*(HasAugment(32)?.6f:1f)*(HasAugment(3)?.85f:1f);
            InterruptActions();Facing=direction;
            RiftFx.HookLine(World,World.TeamColor(Team),hookFrom,hookTo,.24f);
            return true;
        }
        void TickHook()
        {
            transform.position=Vector3.MoveTowards(transform.position,hookTo,RiftRules.HookSpeed*Time.deltaTime);
            if(Vector3.Distance(transform.position,hookTo)>.16f && Time.time<hookUntil)
            {
                if(Time.frameCount%3==0)World.Fx.Ghost(Visual);
                return;
            }
            transform.position=hookTo;hookUntil=0;var target=hookTarget;hookTarget=null;
            if(target!=null && target.Alive && target.gameObject.activeInHierarchy)
            {
                Vector3 offset=target.transform.position-transform.position;offset.y=0;float reach=target.Radius+2.2f;
                if(offset.magnitude<=reach)
                {
                    Vector3 direction=offset.sqrMagnitude>.001f?offset.normalized:Facing;
                    if(target.Damage(HasAugment(32)?25:10,this,direction*.18f,0) && HasAugment(32))target.Slow(1f);
                    World.Fx.Burst(target.transform.position+Vector3.up,Art.Yellow,6);
                }
            }
        }
        protected void TickParryAura()
        {
            if(parryRing==null)return;bool active=Parrying && World.IsRift;
            if(parryRing.gameObject.activeSelf!=active)parryRing.gameObject.SetActive(active);
            if(!active)return;
            parryRing.Rotate(0,560*Time.deltaTime,0,Space.World);
            float pulse=1f+.07f*Mathf.Sin(Time.time*19f);parryRing.localScale=new Vector3(pulse,1,pulse);
        }

        public virtual void Tick(CombatInput input)
        {
            if (!Alive) return;
            Vector3 previous = transform.position;
            Vector3 movement = new Vector3(input.Move.x,0,input.Move.y);
            if(TickRiftMovement(input,movement)){Travelled+=Vector3.Distance(previous,transform.position);return;}
            if(World.IsRift && HasAugment(40) && Time.time<StunnedUntil && input.Dodge)Cast(3,movement);
            if(input.Attack && !attackHeld)attackBufferUntil=Time.time+.24f;
            attackHeld=input.Attack;
            if(pendingSkill>=0 && Time.time>=pendingAt)ResolveContact();
            if (Time.time >= dashUntil && Time.time >= StunnedUntil)
            {
                if (movement.sqrMagnitude>.01f) Facing=movement.normalized;
                transform.position=World.Clamp(transform.position+movement*Speed*MovementScale*Time.deltaTime*(Spinning?.8f:1f)*(Parrying?.7f:1f));
            }
            int requested=input.Dodge?3:input.Thrust?1:input.Peel?2:input.Ultimate?4:-1;
            if(requested>=0){bufferedSkill=requested;bufferedMove=movement;bufferedUntil=Time.time+.15f;}
            if (Time.time >= StunnedUntil)
            {
                if(bufferedSkill>=0 && Time.time<=bufferedUntil)
                {
                    if(Cast(bufferedSkill,bufferedMove))bufferedSkill=-1;
                }
                else
                {
                    bufferedSkill=-1;
                    if((input.Attack || Time.time<attackBufferUntil) && Cast(0,movement))attackBufferUntil=-100;
                }
            }
            if (Time.time<dashUntil) transform.position=World.Clamp(transform.position+dashDirection*dashSpeed*Time.deltaTime);
            if(Time.time<dashUntil && Time.time>=nextGhost){nextGhost=Time.time+.045f;World.Fx.Ghost(Visual);}
            if(movement.sqrMagnitude>.1f && Time.time>=nextFootstep && Time.time>=dashUntil)
            {nextFootstep=Time.time+.22f;World.Fx.Dust(transform.position);World.Sound.Play(SoundCue.Step);}
            if (Spinning && Time.time>=nextSpinHit)
            {
                nextSpinHit=Time.time+.16f;
                World.HitArea(this,transform.position,2.35f*(HasAugment(20)?1.2f:1),Vector3.forward,-1,13*(HasAugment(20)?1.4f:1),.20f);
                World.Fx.WhirlBeat(transform.position);
            }
            transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(Facing),Time.deltaTime*28);
            Travelled+=Vector3.Distance(previous,transform.position);
            Visual.Animate(movement.magnitude,Spinning);
            arrow.gameObject.SetActive(!Spinning);
            TickParryAura();
        }

        public virtual bool Cast(int skill, Vector3 movement)
        {
            bool cleanseDodge=skill==3 && World.IsRift && HasAugment(40);
            if (skill<0 || skill>=readyAt.Length || Remaining(skill)>.001f || Time.time<dashUntil || (Time.time<StunnedUntil && !cleanseDodge) || !Alive) return false;
            if (Parrying && skill!=3) return false;
            if (Spinning && skill!=3) return false;
            readyAt[skill]=Time.time+Cooldowns[skill]; casts[skill]++;
            readyAt[skill]=Time.time+Cooldown(skill);Reveal();
            Vector3 aim = World.Assist(this,Facing,skill==2?5.2f:3f);
            switch(skill)
            {
                case 0:
                    ComboStep=ComboActive?(ComboStep+1)%3:0;lastCombo=Time.time;ComboUsage[ComboStep]++;
                    readyAt[0]=Time.time+ComboCadence[ComboStep]*CooldownScale(0);
                    Facing=aim;Visual.PlayMotion((MotionId)((int)MotionId.Attack1+ComboStep),ComboDuration[ComboStep]*CooldownScale(0));
                    World.Melee.Slash(this,aim,ComboStep,ComboDuration[ComboStep]*CooldownScale(0)*.27f);
                    World.Sound.Play(ComboStep==2?SoundCue.SlashFinish:ComboStep==1?SoundCue.SlashBack:SoundCue.Slash,.85f+ComboStep*.08f);break;
                case 1:
                    Facing=aim; dashDirection=aim; dashSpeed=17*(HasAugment(19)?1.2f:1); dashUntil=Time.time+.16f;
                    InvulnerableUntil=Time.time+.10f;
                    World.Melee.Thrust(this,aim,transform.position,.28f*.27f);Visual.PlayMotion(MotionId.Thrust,.28f);
                    World.Sound.Play(SoundCue.Thrust); break;
                case 2:
                    World.Melee.Cancel(this);
                    QueueContact(2,aim,.40f*.27f);Visual.PlayMotion(MotionId.Throw,.40f);World.Sound.Play(SoundCue.Toss);break;
                case 3:
                    CancelParry();if(cleanseDodge)Cleanse();
                    dashDirection=movement.sqrMagnitude>.01f?movement.normalized:Facing;
                    dashSpeed=18; dashUntil=Time.time+.16f; InvulnerableUntil=Time.time+.30f;
                    if(HasAugment(21))Heal(MaxHealth*.1f);
                    pendingSkill=-1;World.Melee.Cancel(this);attackBufferUntil=-100;Visual.PlayMotion(MotionId.Dodge,.28f);
                    World.Fx.Burst(transform.position+Vector3.up*.4f,Art.Mint,5); World.Sound.Play(SoundCue.Dodge); break;
                case 4:
                    spinUntil=Time.time+.85f; nextSpinHit=0;
                    pendingSkill=-1;World.Melee.Cancel(this);Visual.PlayMotion(MotionId.Spin,.85f);
                    World.Fx.Whirlwind(transform,.85f); World.Sound.Play(SoundCue.Ultimate); var cam=World.CameraFor(this);if(cam!=null)cam.Shake(.06f); break;
            }
            return true;
        }
        void QueueContact(int skill,Vector3 aim,float delay){pendingSkill=skill;pendingAim=aim;pendingAt=Time.time+delay;}
        void ResolveContact()
        {
            int skill=pendingSkill;pendingSkill=-1;
            if(skill==2){World.SpawnPeel(this,transform.position,pendingAim);}
        }

        public virtual void ResetCombat()
        {
            for(int i=0;i<readyAt.Length;i++) readyAt[i]=0;
            dashUntil=spinUntil=0; bufferedSkill=-1;pendingSkill=-1;ComboStep=-1;lastCombo=-100;
            attackHeld=false;attackBufferUntil=-100;
            parryUntil=parryReadyAt=hookUntil=hookReadyAt=0;hookTarget=null;DeflectUntil=0;if(parryRing!=null)parryRing.gameObject.SetActive(false);
            Restore(); Visual.gameObject.SetActive(true);Visual.ResetState();
            Facing=Vector3.back; transform.rotation=Quaternion.LookRotation(Facing);
        }
    }
}
