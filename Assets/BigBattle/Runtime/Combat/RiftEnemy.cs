using UnityEngine;

namespace BigBattle
{
    // Frost Rift minion / elite ice beast / three-jie boss. Uses the shared
    // damage pipeline, world clamp and timers so pause and hit-pause stay exact.
    public sealed class RiftEnemy : Combatant
    {
        public int Kind { get; private set; }
        public bool Boss => Kind == 3;
        public string DisplayName => Boss ? "霜渊劫主" : Kind == 2 ? "霜鬼勇士" : Kind == 1 ? "霜鬼术士" : "霜鬼";
        RiftRun run;float nextAttack,windupAt,nextSpecial;bool winding,ranged,special;float warningRadius,attackDamage;Vector3 strikePoint;Combatant locked;GameObject warning;
        public override float BaseAttackDamage=>Kind==3?25:Kind==2?18:11;

        public void Setup(GameRoot world,RiftRun mode,int team,int kind,Vector3 position,float health,float attackScale)
        {
            run=mode;Kind=kind;AttackScale=attackScale;
            Initialize(world,team,health,1);Radius=kind==3?1.5f:kind==2?.74f:.42f;
            if(kind==3)transform.localScale=Vector3.one*2.1f;
            transform.position=World.Clamp(position);transform.rotation=Quaternion.LookRotation((-transform.position).sqrMagnitude>.01f?-transform.position:Vector3.forward);
            Art.Ring("Rift enemy ring",transform,kind==3?1.05f:kind==2?.68f:.52f,.06f,team==9?new Color(.78f,.78f,.9f):Art.Coral).transform.localPosition=Vector3.zero;
            warning=Art.Ring("Rift enemy warning",world.Transients,1f,.085f,kind==3?new Color(.9f,.35f,.82f):Art.Coral);warning.SetActive(false);
            nextAttack=Time.time+.7f+Random.Range(0f,.5f);nextSpecial=Time.time+6f;
        }
        void CancelWindup(){winding=false;ranged=false;special=false;if(warning!=null)warning.SetActive(false);}
        float MoveSpeed=>Kind==0?2.55f:Kind==1?1.95f:Kind==3?1.75f:1.7f;
        void Update(){
            if(World==null || World.Paused || run==null || World.Rift!=run || run.Finished || run.Phase!=RiftPhase.Combat || World.State!=SessionState.Battle)return;
            if(!Alive){CancelWindup();return;}
            if(Time.time<StunnedUntil || Time.time<BoundUntil){CancelWindup();Visual.Animate(0,false);return;}
            Combatant target=World.NearestEnemy(this,60);
            if(target==null){CancelWindup();Visual.Animate(0,false);return;}
            Vector3 delta=target.transform.position-transform.position;delta.y=0;float distance=delta.magnitude;Vector3 toward=delta.sqrMagnitude>.001f?delta.normalized:transform.forward;
            if(delta.sqrMagnitude>.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(toward),Time.deltaTime*10);
            if(winding){if(Time.time>=windupAt)ResolveAttack();Visual.Animate(0,false);return;}
            float centerDistance=new Vector2(transform.position.x,transform.position.z).magnitude;
            bool fleeStorm=!Boss && run.StormActive && centerDistance>run.StormRadius-1.3f;
            if(fleeStorm && distance>1.25f){MoveToward(Vector3.zero,MoveSpeed);Visual.Animate(1,false);return;}
            switch(Kind)
            {
                case 0:
                    if(distance<=1.65f && Time.time>=nextAttack)StartArea(transform.position+toward*.75f,1.1f,11f*AttackScale,.45f,Time.time+1.05f,false);
                    else if(distance>1.25f)MoveToward(target.transform.position,MoveSpeed);
                    break;
                case 1:
                    if(distance<3.4f)MoveToward(transform.position-toward*2,MoveSpeed);
                    else if(distance>5.8f)MoveToward(target.transform.position,MoveSpeed);
                    if(distance>=1.6f && distance<=7.6f && Time.time>=nextAttack){winding=true;ranged=true;special=false;locked=target;windupAt=Time.time+.32f;nextAttack=windupAt+1.35f;Visual.Swing();}
                    break;
                case 2:
                    if(distance<=2.35f && Time.time>=nextAttack)StartArea(target.transform.position,2.25f,18f*AttackScale,.82f,Time.time+2f,false);
                    else if(distance>1.75f)MoveToward(target.transform.position,MoveSpeed);
                    break;
                default:
                    if(Time.time>=nextSpecial && distance<12f){StartArea(target.transform.position,3.4f,23f*AttackScale,1.15f,Time.time+7.4f,true);nextSpecial=Time.time+7.4f;nextAttack=Mathf.Max(nextAttack,Time.time+1.2f);}
                    else if(distance<=2.9f && Time.time>=nextAttack)StartArea(target.transform.position,2.8f,25f*AttackScale,.78f,Time.time+1.85f,false);
                    else if(distance>2.4f)MoveToward(target.transform.position,MoveSpeed);
                    break;
            }
            Visual.Animate(distance>AttackRange && !winding?1:0,false);
        }
        float AttackRange=>Kind==0?1.65f:Kind==1?6f:Kind==2?2.35f:2.9f;
        void StartArea(Vector3 point,float radius,float damage,float windup,float next,bool specialAttack)
        {
            winding=true;ranged=false;special=specialAttack;strikePoint=World.Clamp(point);warningRadius=radius;attackDamage=damage;windupAt=Time.time+windup;nextAttack=next;
            if(warning!=null){warning.transform.position=strikePoint+Vector3.up*.045f;warning.transform.localScale=new Vector3(radius,1,radius);warning.SetActive(true);}
        }
        void ResolveAttack()
        {
            winding=false;if(warning!=null)warning.SetActive(false);
            if(ranged)
            {
                if(locked!=null && locked.Alive && locked.gameObject.activeInHierarchy && Vector3.Distance(locked.transform.position,transform.position)<9f)LaneBolt.Spawn(World,this,locked,11f*AttackScale);
                ranged=false;return;
            }
            float radius=warningRadius;float damage=attackDamage;bool wasSpecial=special;special=false;
            World.HitArea(this,strikePoint,radius,Vector3.forward,-1,damage,wasSpecial?.3f:.14f);
            World.Fx.Circle(strikePoint,radius,wasSpecial?new Color(.9f,.38f,.82f):Art.Coral,wasSpecial?.5f:.2f);
            if(wasSpecial)World.Sound.Play(SoundCue.Ultimate,.45f);
        }
        void MoveToward(Vector3 goal,float speed)
        {
            Vector3 delta=goal-transform.position;delta.y=0;if(delta.sqrMagnitude<.001f)return;
            Vector3 separation=Vector3.zero;
            foreach(Combatant other in World.Actors)
            {
                if(other==null || other==this || other.Team!=Team || other.IsStructure)continue;
                Vector3 away=transform.position-other.transform.position;away.y=0;
                if(away.sqrMagnitude<1.1f && away.sqrMagnitude>.001f)separation+=away.normalized;
            }
            Vector3 velocity=(delta.normalized+separation*.55f);if(velocity.sqrMagnitude<.001f)return;
            transform.position=World.Clamp(transform.position+velocity.normalized*speed*MovementScale*Time.deltaTime);
        }
        protected override void OnDestroy(){if(warning!=null)Destroy(warning);base.OnDestroy();}
    }
}
