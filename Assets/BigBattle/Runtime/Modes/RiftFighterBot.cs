using UnityEngine;

namespace BigBattle
{
    // Reuses the real player controllers for the solo-brawl rival and for
    // co-op 劫将 elite heroes. It never teleports or deals scripted damage.
    public sealed class RiftFighterBot : MonoBehaviour
    {
        RiftRun run;BananaPlayer hero;float aggression=1,nextDodgeAt,nextParryAt,nextHookAt,phase;
        public bool ExternalInput;
        public void Setup(RiftRun mode,BananaPlayer actor,float level=1f){run=mode;hero=actor;aggression=level;phase=Random.value*6.28f;}
        void Update()
        {
            if(ExternalInput || run==null || hero==null || hero.World==null || hero.World.Rift!=run || run.Finished || run.Phase!=RiftPhase.Combat || hero.World.Paused || hero.World.State!=SessionState.Battle || !hero.gameObject.activeInHierarchy || !hero.Alive)return;
            hero.Tick(Plan());
        }
        public CombatInput Plan()
        {
            if(run==null || run.Finished || run.Phase!=RiftPhase.Combat || hero.World.Paused || !hero.Alive)return default(CombatInput);
            Vector3 position=hero.transform.position;Vector3 toCenter=-position;toCenter.y=0;
            bool flee=run.StormActive && new Vector2(position.x,position.z).magnitude>run.StormRadius-1.5f;
            Combatant target=hero.World.NearestEnemy(hero,32);Vector2 move=Vector2.zero;
            if(target==null)
            {
                if(toCenter.sqrMagnitude>.5f){toCenter.Normalize();move=new Vector2(toCenter.x,toCenter.z);}
                return new CombatInput{Move=move};
            }
            Vector3 delta=target.transform.position-position;delta.y=0;float distance=delta.magnitude;Vector3 direction=distance>.001f?delta/distance:Vector3.forward;
            hero.Face(direction);
            bool ali=hero is AliPlayer,mage=hero is YueyuePlayer;float range=ali?4.2f:mage?7.4f:2.0f;
            if(flee)
            {
                Vector3 safe=toCenter.sqrMagnitude>.001f?toCenter.normalized:Vector3.zero;
                Vector3 goal=distance<2.0f?-direction*.7f+safe:safe;
                if(goal.sqrMagnitude>.001f)move=new Vector2(goal.normalized.x,goal.normalized.z);
            }
            else if(distance>range)move=new Vector2(direction.x,direction.z);
            if(run.StormActive && !flee && move.sqrMagnitude>.01f)
            {
                float limit=run.StormRadius-1.1f;Vector3 probe=position+new Vector3(move.x,0,move.y)*1.6f;
                if(new Vector2(probe.x,probe.z).magnitude>limit && toCenter.sqrMagnitude>.01f){Vector3 safe=toCenter.normalized;move=new Vector2(safe.x,safe.z);}
            }
            var input=new CombatInput{Move=Vector2.ClampMagnitude(move,1f)};
            if(ali)
            {
                if(!flee)
                {
                    // Bubble crosses use world axes in Rift. Line up on X or Z and place.
                    Vector3 local=delta;bool alongZ=Mathf.Abs(local.z)>=Mathf.Abs(local.x);Vector3 axis=alongZ?Vector3.forward:Vector3.right;float sign=alongZ?Mathf.Sign(local.z):Mathf.Sign(local.x);
                    Vector3 align=target.transform.position-axis*(2.4f*sign)-position;align.y=0;
                    input.Move=align.magnitude>.35f?new Vector2(align.normalized.x,align.normalized.z):Vector2.zero;
                    input.Attack=distance<4.6f && (Mathf.Abs(local.x)<.8f || Mathf.Abs(local.z)<.8f);
                }
            }
            else if(mage)
            {
                var caster=(YueyuePlayer)hero;
                input.Attack=!flee && distance<8.4f;
                input.Thrust=!flee && distance>3f && distance<9f && hero.Remaining(1)==0;
                input.Peel=!flee && distance<8.6f && caster.Fallen.Valid && hero.Remaining(2)==0;
                if(distance<3.2f && hero.Remaining(3)==0 && Time.time>=nextDodgeAt){input.Dodge=true;nextDodgeAt=Time.time+3.4f;}
                input.UltimateHeld=caster.Charging?caster.ChargeProgress<1:!caster.NeedsUltimateRelease && !flee && distance<10.5f && caster.Souls>=3 && hero.Remaining(4)==0;
                if(input.UltimateHeld || caster.Charging)input.Move=Vector2.zero;
            }
            else
            {
                input.Attack=!flee && distance<2.2f;
                input.Thrust=!flee && distance>2.0f && distance<4.6f && hero.Remaining(1)==0;
                input.Peel=!flee && distance<4.2f && hero.Remaining(2)==0;
                if(distance<2.4f && hero.Remaining(3)==0 && Time.time>=nextDodgeAt){input.Dodge=true;nextDodgeAt=Time.time+4.6f;}
                input.Ultimate=!flee && distance<2.7f && hero.Remaining(4)==0;
                if(!flee && distance<3.4f && Time.time>=nextParryAt){input.Parry=true;nextParryAt=Time.time+3.0f+Random.value*2.2f*aggression;}
                if(!flee && distance>4.2f && distance<9.4f && hero.HookReadyIn<=0 && Time.time>=nextHookAt){input.Hook=true;nextHookAt=Time.time+3.2f;}
            }
            return input;
        }
    }
}
