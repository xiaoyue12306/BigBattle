using UnityEngine;

namespace BigBattle
{
    // AI controller driving a real HeroActor through the same HeroCommand interface as local players.
    // Bots contest the control point, strafe, aim at targets, use hero abilities and pick up role behaviour.
    public sealed class HeroBot
    {
        readonly ControlMatch match;readonly HeroActor actor;readonly bool boss;
        readonly System.Random rng;
        HeroActor target;float nextRetargetAt;
        float aimYaw,aimPitch,targetYaw,targetPitch;
        float strafeSign=1f,nextStrafeSwitchAt,nextThinkTargetAt;
        float aimNoisePhase,aimErrorDeg=2.2f;
        float nextPageAt,reactionUntil;
        Vector3 lastCheckPos;float nextStuckCheckAt,avoidUntil;Vector3 avoidDir;
        float nextHealScanAt;HeroActor healTarget;
        float nextAbility1At,nextAbility2At,nextUltAt;
        float nextJumpAt;
        Vector3 orbitOffset;
        public HeroBot(ControlMatch match,HeroActor actor,bool boss=false)
        {
            this.match=match;this.actor=actor;this.boss=boss;
            rng=new System.Random(9103+actor.ActorId*277+(int)actor.Team*97);
            aimYaw=actor.AimYaw;aimPitch=actor.AimPitch;targetYaw=aimYaw;targetPitch=aimPitch;
            strafeSign=rng.NextDouble()<.5?-1f:1f;nextStrafeSwitchAt=1.2f+((float)rng.NextDouble())*1.5f;
            aimNoisePhase=(float)((float)rng.NextDouble())*10f;
            float a=(float)(((float)rng.NextDouble())*Mathf.PI*2);orbitOffset=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            lastCheckPos=actor.Position;nextStuckCheckAt=1f;
            aimErrorDeg=boss?1.1f:actor.Team==Team.Blue?2.0f:2.4f;
            if(actor.HeroId==HeroId.Lumen)aimErrorDeg*=.8f;
        }
        public void Think(float dt)
        {
            float now=match.Now;actor.Now=now;
            if(!actor.Alive){actor.BotCommand=default(HeroCommand);actor.BotHasCommand=true;return;}
            if(now>=nextRetargetAt){nextRetargetAt=now+.35f+((float)rng.NextDouble())*.2f;PickTarget(now);}
            HeroActor aimAt=target;
            if(actor.HeroId==HeroId.Lumen&&!boss)
            {
                if(now>=nextHealScanAt){nextHealScanAt=now+.25f;ScanHealTarget(now);}
                if(healTarget!=null&&healTarget.Alive&&healTarget.HealthFraction<.94f)aimAt=healTarget;
            }
            Vector3 rayOrigin=actor.Center;
            Vector3 lookPoint;
            if(aimAt!=null){lookPoint=aimAt.Center;}
            else
            {
                Vector3 focus=new Vector3(0,1f,0);lookPoint=focus;
            }
            Vector3 to=lookPoint-rayOrigin;float dist=to.magnitude;
            if(dist<.2f){to=FollowCameraMath.FlatForward(aimYaw);dist=1f;}
            Vector3 dir=to/dist;
            float wantYaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
            float wantPitch=-Mathf.Asin(Mathf.Clamp(dir.y,-.99f,.99f))*Mathf.Rad2Deg;
            // Smooth aim wobble keeps bots from feeling robotic and gives local players a chance.
            aimNoisePhase+=dt*(boss?1.2f:1.8f);
            float noiseYaw=Mathf.PerlinNoise(aimNoisePhase,actor.ActorId*.37f)*2f-1f;
            float noisePitch=Mathf.PerlinNoise(aimNoisePhase+7.3f,actor.ActorId*.71f)*2f-1f;
            float err=aimErrorDeg*(aimAt!=null&&aimAt.IsHuman?.85f:1f);
            wantYaw+=noiseYaw*err;wantPitch+=noisePitch*err*.7f;
            targetYaw=wantYaw;targetPitch=Mathf.Clamp(wantPitch,-42f,38f);
            float turnRate=(boss?130f:380f)*dt;
            aimYaw=Mathf.MoveTowardsAngle(aimYaw,targetYaw,turnRate);
            aimPitch=Mathf.MoveTowards(aimPitch,targetPitch,(boss?90f:260f)*dt);
            Vector3 aimDir=FollowCameraMath.LookDirection(aimYaw,aimPitch);
            var cmd=new HeroCommand{HasAim=true,AimYaw=aimYaw,AimPitch=aimPitch,HasRay=true,AimOrigin=rayOrigin,AimDir=aimDir};
            // ---- Movement ----
            bool visible=target!=null&&target.Alive&&!target.Untargetable&&match.HasCombatLos(actor,target);
            float tDist=target!=null?Vector3.Distance(actor.Position,target.Position):999f;
            Vector3 worldMove=Vector3.zero;
            bool wantRetreat=false;
            float pref=PreferredRange(actor.HeroId);
            if(boss)
            {
                Vector3 goal=new Vector3(0,0,0);
                Vector3 d=goal-actor.Position;d.y=0;
                if(d.magnitude>2.2f)worldMove=d.normalized;
                else
                {
                    Vector3 side=Vector3.Cross(Vector3.up,d.sqrMagnitude>.01f?d.normalized:Vector3.forward);
                    worldMove=side*strafeSign*.6f;
                }
                if(now>=nextStrafeSwitchAt){nextStrafeSwitchAt=now+2.2f+((float)rng.NextDouble())*2f;strafeSign=-strafeSign;}
            }
            else if(actor.HeroId==HeroId.Lumen&&healTarget!=null&&healTarget!=target&&aimAt==healTarget)
            {
                Vector3 tp=healTarget.Position;Vector3 d=tp-actor.Position;d.y=0;
                if(d.magnitude>12f)worldMove=d.normalized*.85f;
                else worldMove=Vector3.Cross(Vector3.up,d.normalized)*strafeSign*.45f;
            }
            else if(target!=null)
            {
                if(actor.HeroId==HeroId.Lumen&&actor.HealthFraction<.45f)wantRetreat=true;
                Vector3 toT=target.Position-actor.Position;toT.y=0;float flatDist=toT.magnitude;
                Vector3 toward=flatDist>.01f?toT/flatDist:FollowCameraMath.FlatForward(aimYaw);
                Vector3 side=Vector3.Cross(Vector3.up,toward)*strafeSign;
                bool pointUrgent=match.PointOwner!=0&&Vector2.Distance(new Vector2(actor.Position.x,actor.Position.z),Vector2.zero)>FrontlineDefs.PointRadius+3f&&visible;
                if(wantRetreat)
                {
                    worldMove=-toward+side*.4f;
                    if(actor.HeroId==HeroId.Lumen&&actor.CooldownRemaining2<=0&&flatDist<5.5f)cmd.Ability2=true;
                }
                else if(!visible)
                {
                    Vector3 objective=ObjectivePoint();Vector3 d=objective-actor.Position;d.y=0;
                    worldMove=d.magnitude>.8f?d.normalized:Vector3.zero;
                }
                else if(flatDist>pref+2.5f||pointUrgent&&flatDist>pref+5f)
                {
                    worldMove=toward+side*.35f;
                    if(flatDist>pref+9f&&actor.HeroId==HeroId.Falcon&&actor.CooldownRemaining1<=0&&now>=nextAbility1At){cmd.Ability1=true;nextAbility1At=now+1.2f;}
                    if(actor.HeroId==HeroId.Vesper&&flatDist>6f&&flatDist<11.5f&&actor.CooldownRemaining1<=0&&now>=nextAbility1At){cmd.Ability1=true;nextAbility1At=now+1.5f;}
                    if(actor.HeroId==HeroId.Bulwark&&flatDist>4f&&flatDist<9f&&actor.CooldownRemaining2<=0&&now>=nextAbility2At){cmd.Ability2=true;nextAbility2At=now+1.5f;worldMove=toward;}
                }
                else if(flatDist<pref-2.2f)
                {
                    worldMove=-toward*.75f+side*.75f;
                    if(actor.HeroId==HeroId.Vesper&&flatDist<8.5f&&actor.CooldownRemaining2<=0&&actor.Now-actor.LastDamagedAt<1.4f&&now>=nextAbility2At){cmd.Ability2=true;nextAbility2At=now+1.8f;}
                }
                else
                {
                    worldMove=side*.9f+toward*.08f;
                    if(actor.HeroId==HeroId.Vesper&&actor.CooldownRemaining2<=0&&flatDist<8f&&actor.Now-actor.LastDamagedAt<1.4f&&now>=nextAbility2At){cmd.Ability2=true;nextAbility2At=now+1.8f;}
                }
                if(actor.HeroId==HeroId.Lumen&&actor.CooldownRemaining2<=0&&(flatDist<4f||actor.HealthFraction<.4f)&&now>=nextAbility2At){cmd.Ability2=true;nextAbility2At=now+1.6f;if(flatDist<4f)worldMove=-toward;}
            }
            else
            {
                Vector3 objective=ObjectivePoint();Vector3 d=objective-actor.Position;d.y=0;
                if(d.magnitude>.8f)worldMove=d.normalized;
            }
            // Keep objective in mind when idle or target is far from point.
            if(!boss&&actor.HeroId!=HeroId.Lumen||!boss&&healTarget==null)
            {
                float distCenter=new Vector2(actor.Position.x,actor.Position.z).magnitude;
                if(distCenter>13f&&(target==null||!visible||match.PointOwner!=0&&tDist>pref+6f))
                {
                    Vector3 op=ObjectivePoint()-actor.Position;op.y=0;if(op.magnitude>.5f)worldMove=Vector3.Lerp(worldMove,op.normalized,.75f);
                }
            }
            // Periodic strafing direction change.
            if(now>=nextStrafeSwitchAt){nextStrafeSwitchAt=now+1.4f+((float)rng.NextDouble())*1.8f;strafeSign=-strafeSign;
                if(actor.HasPerk(AugId.JetBoots)&&rng.NextDouble()<.25f)cmd.Jump=true;
            }
            // Unstick steering.
            if(now>=nextStuckCheckAt)
            {
                nextStuckCheckAt=now+.5f;float moved=Vector3.Distance(actor.Position,lastCheckPos);lastCheckPos=actor.Position;
                if(moved<.28f&&worldMove.sqrMagnitude>.2f&&!actor.Casting)
                {
                    Vector3 perp=Vector3.Cross(Vector3.up,worldMove.normalized)*(rng.NextDouble()<.5?-1f:1f);
                    avoidDir=perp;avoidUntil=now+.85f;
                }
            }
            if(now<avoidUntil)worldMove=avoidDir;
            if(worldMove.sqrMagnitude>.01f)
            {
                worldMove.y=0;worldMove.Normalize();
                Vector3 f=FollowCameraMath.FlatForward(aimYaw),r=FollowCameraMath.FlatRight(aimYaw);
                cmd.Move=Vector2.ClampMagnitude(new Vector2(Vector3.Dot(worldMove,r),Vector3.Dot(worldMove,f)),1f);
            }
            // ---- Firing ----
            float range=actor.Def.Range;
            if(boss)
            {
                if(visible&&tDist<=34f&&now>=reactionUntil)cmd.Fire=true;
            }
            else if(actor.HeroId==HeroId.Lumen)
            {
                bool healingAim=healTarget!=null&&healTarget.Alive&&healTarget.HealthFraction<.94f&&aimAt==healTarget;
                if(healingAim)cmd.Fire=true;
                else if(visible&&tDist<=Mathf.Min(range,20f)&&now>=reactionUntil)cmd.Fire=true;
            }
            else
            {
                if(visible&&tDist<=Mathf.Min(range,actor.HeroId==HeroId.Vesper?26f:38f)&&now>=reactionUntil)cmd.Fire=true;
                // Don't keep firing at allies in the way (beams handle their own targeting; projectiles pass allies).
            }
            if(reactionUntil==0f)reactionUntil=now+.3f+(float)((float)rng.NextDouble())*.25f;
            // ---- Abilities ----
            if(!boss&&!actor.Casting&&now>=Mathf.Max(nextAbility1At,nextAbility2At)&&actor.StunUntil<now)
            {
                switch(actor.HeroId)
                {
                    case HeroId.Falcon:
                        if(cmd.Ability2==false&&visible&&tDist<20f&&actor.CooldownRemaining2<=0&&now>=nextAbility2At){cmd.Ability2=true;nextAbility2At=now+2.2f;}
                        if(actor.UltReady&&visible&&tDist<15f&&CountEnemiesNear(actor.Position,15f)>=1&&now>=nextUltAt){cmd.Ultimate=true;nextUltAt=now+3f;}
                        break;
                    case HeroId.Bulwark:
                        if(visible&&tDist>=4.5f&&tDist<=17f&&actor.CooldownRemaining1<=0&&now>=nextAbility1At&&match.Barriers.Count==0){cmd.Ability1=true;nextAbility1At=now+2.5f;}
                        if(visible&&tDist>=3f&&tDist<=8.5f&&actor.CooldownRemaining2<=0&&now>=nextAbility2At){cmd.Ability2=true;nextAbility2At=now+2.2f;cmd.Move=Vector2.up;}
                        if(actor.UltReady&&CountEnemiesNear(actor.Position,6.5f)>=1&&now>=nextUltAt){cmd.Ultimate=true;nextUltAt=now+3f;}
                        break;
                    case HeroId.Lumen:
                        int lowAllies=CountAlliesLow(actor.Position,13f,.68f);
                        if((actor.HealthFraction<.62f||lowAllies>0)&&actor.CooldownRemaining1<=0&&now>=nextAbility1At&&now>1f){cmd.Ability1=true;nextAbility1At=now+2.5f;}
                        int deadAllies=CountDeadAllies(actor.Position,28f);
                        if(actor.UltReady&&(deadAllies>0||(lowAllies>=2)||actor.HealthFraction<.42f)&&now>=nextUltAt){cmd.Ultimate=true;nextUltAt=now+3f;}
                        break;
                    case HeroId.Vesper:
                        if(visible&&tDist>=4.5f&&tDist<=10.5f&&actor.CooldownRemaining1<=0&&now>=nextAbility1At&&actor.ShotCounter>1){cmd.Ability1=true;nextAbility1At=now+2.2f;}
                        if(actor.UltReady&&CountEnemiesNear(actor.Position,9.5f)>=1&&now>=nextUltAt){cmd.Ultimate=true;nextUltAt=now+3f;}
                        break;
                }
            }
            actor.BotCommand=cmd;actor.BotHasCommand=true;
        }
        float PreferredRange(HeroId id)
        {
            switch(id){case HeroId.Bulwark:return 6f;case HeroId.Falcon:return 11f;case HeroId.Lumen:return 13f;default:return 5.5f;}
        }
        Vector3 ObjectivePoint()
        {
            float radius=actor.Team==Team.Blue?2.6f:3.2f;
            // Defenders hold slightly closer to their side of the point after capturing.
            if(match.PointOwner==(int)actor.Team)radius=3.4f+(actor.SlotIndex%2)*.6f;
            return new Vector3(orbitOffset.x*radius,0,orbitOffset.z*radius);
        }
        void PickTarget(float now)
        {
            HeroActor best=null;float bestScore=1e9f;
            for(int i=0;i<match.Actors.Count;i++)
            {
                var a=match.Actors[i];if(a==null||a.Team==actor.Team||!a.Alive||a.Untargetable)continue;
                float d=Vector3.Distance(actor.Position,a.Position);
                if(d>44f)continue;
                bool los=match.HasCombatLos(actor,a);
                float score=d+(los?0f:18f)+(a.IsBoss?-6f:0f);
                float centerA=new Vector2(a.Position.x,a.Position.z).magnitude;
                if(centerA<=FrontlineDefs.PointRadius)score-=5f;
                if(a.HealthFraction<.4f)score-=4f;
                if(a==target)score-=3f; // hysteresis
                if(score<bestScore){bestScore=score;best=a;}
            }
            if(best!=null&&best!=target)reactionUntil=Mathf.Max(reactionUntil,now+.22f+(float)((float)rng.NextDouble())*.2f);
            target=best;
        }
        void ScanHealTarget(float now)
        {
            healTarget=null;float best=1e9f;
            for(int i=0;i<match.Actors.Count;i++)
            {
                var a=match.Actors[i];if(a==null||a.Team!=actor.Team||a==actor||!a.Alive)continue;
                if(a.HealthFraction>=.85f)continue;
                float d=Vector3.Distance(actor.Position,a.Position);
                if(d>18f)continue;
                if(!match.HasCombatLos(actor,a))continue;
                float score=d+a.HealthFraction*22f;
                if(a.IsHuman)score-=2f;
                if(score<best){best=score;healTarget=a;}
            }
        }
        int CountEnemiesNear(Vector3 pos,float radius)
        {
            int n=0;for(int i=0;i<match.Actors.Count;i++){var a=match.Actors[i];if(a==null||a.Team==actor.Team||!a.Alive||a.Untargetable)continue;if(Vector3.Distance(a.Position,pos)<=radius)n++;}return n;
        }
        int CountAlliesLow(Vector3 pos,float radius,float frac)
        {
            int n=0;for(int i=0;i<match.Actors.Count;i++){var a=match.Actors[i];if(a==null||a.Team!=actor.Team||!a.Alive)continue;if(Vector3.Distance(a.Position,pos)<=radius&&a.HealthFraction<frac)n++;}return n;
        }
        int CountDeadAllies(Vector3 pos,float radius)
        {
            int n=0;for(int i=0;i<match.Actors.Count;i++){var a=match.Actors[i];if(a==null||a.Team!=actor.Team||a.Alive||a.IsBoss)continue;if(Vector3.Distance(a.Position,pos)<=radius||a.SoulAvailable||true){if(Vector3.Distance(a.Position,pos)<=radius)n++;}}return n;
        }
    }
}
