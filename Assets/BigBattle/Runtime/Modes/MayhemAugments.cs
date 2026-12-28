using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    public sealed class AugmentCard
    {
        public int Id,Tier,Hero;public string Name,Description;
        public AugmentCard(int id,int tier,int hero,string name,string description){Id=id;Tier=tier;Hero=hero;Name=name;Description=description;}
    }
    public sealed class MayhemAugments : MonoBehaviour
    {
        // 0-29 are the original Hex Mayhem cards (18 universal + 4 per hero).
        // 30-42 are Rift party cards: 9 universal + hero-specific Naraka-flavoured boons.
        public const int MayhemCardCount=30,RiftCardCount=13;
        public static readonly AugmentCard[] Cards={
            new AugmentCard(0,0,-1,"精密打击","造成的伤害提高 18%。"),new AugmentCard(1,0,-1,"坚韧骨甲","受到的伤害降低 12%。"),
            new AugmentCard(2,0,-1,"寒地健步","移动速度提高 12%。"),new AugmentCard(3,0,-1,"迅捷施法","所有技能冷却缩短 15%。"),
            new AugmentCard(4,1,-1,"巨人之躯","最大生命提高 35%，立即获得新增生命。"),new AugmentCard(5,1,-1,"嗜血打击","对英雄造成实际伤害的 12% 转为治疗。"),
            new AugmentCard(6,1,-1,"破城者","对建筑伤害提高 45%。"),new AugmentCard(7,0,-1,"英雄猎手","对敌方英雄伤害提高 20%。"),
            new AugmentCard(8,1,-1,"终结本能","对生命低于 35% 的目标伤害提高 30%。"),new AugmentCard(9,1,-1,"同袍回响","命中英雄时，治疗 6 范围内友军 12 生命；冷却 4 秒。"),
            new AugmentCard(10,2,-1,"破冰冲击","每命中 6 次引发 2.5 范围、16 伤害的冲击。"),new AugmentCard(11,1,-1,"冰霜触碰","伤害使敌人减速 25%，持续 0.8 秒。"),
            new AugmentCard(12,2,-1,"绝境冰甲","受伤后生命低于 35% 时，后续伤害降低 40%，持续 2 秒；冷却 15 秒。"),new AugmentCard(13,0,-1,"再起之势","复活保护额外持续 2 秒，复活后 4 秒移速提高 30%。"),
            new AugmentCard(14,1,-1,"北境泉涌","脱战 5 秒后，每秒回复最大生命的 1.5%。"),new AugmentCard(15,1,-1,"霜光护盾","获得最大生命 20% 的护盾；复活或脱战 10 秒后补充。"),
            new AugmentCard(16,2,-1,"双重虹光","每第 3 次命中，追加该次实际伤害 25% 的回响，不触发其他强化。"),new AugmentCard(17,0,-1,"孤勇者","6 范围内没有其他友方英雄时，伤害提高 18%、移速提高 8%。"),
            new AugmentCard(18,1,0,"月刃终结","第三段普通攻击伤害提高 35%。"),new AugmentCard(19,1,0,"追风突刺","突刺冷却缩短 35%，突进速度提高 20%。"),
            new AugmentCard(20,2,0,"金叶风暴","旋转连斩伤害提高 40%，作用半径提高 20%。"),new AugmentCard(21,1,0,"金叶护身","每次闪避回复最大生命的 10%。"),
            new AugmentCard(22,2,3,"三魂并进","普通攻击额外射出两枚半伤害骷髅。"),new AugmentCard(23,1,3,"深牢铁索","铁索命中的禁锢延长至 2.8 秒。"),
            new AugmentCard(24,2,3,"亡魂军令","召回亡魂拥有原身 70% 生命、65% 攻击，存在 28 秒。"),new AugmentCard(25,2,3,"灭世锋芒","万魂魔剑剑气伤害提高 40%，仍每目标只命中一次。"),
            new AugmentCard(26,1,8,"爆泡弹仓","待爆泡泡上限由 5 提高至 7。"),new AugmentCard(27,2,8,"十字延展","泡泡每条爆炸臂长度由 5 提高至 7。"),
            new AugmentCard(28,1,8,"连爆狂潮","被其他泡泡提前引爆时，自己的泡泡伤害提高 35%。"),new AugmentCard(29,1,8,"急速引信","之后放下的泡泡引信由 1.8 秒缩短至 1.35 秒。"),
            new AugmentCard(30,1,-1,"振刀大师","振刀冷却缩短 35%；振刀成功回复 12% 最大生命。"),
            new AugmentCard(31,1,-1,"暗域行者","暗域伤害降低 60%；处于暗域中时移速提高 15%。"),
            new AugmentCard(32,1,-1,"飞索猎手","飞索冷却缩短 40%；飞索命中造成 25 额外伤害并减速 1 秒。"),
            new AugmentCard(33,2,-1,"返魂之种","协力每场一次、乱斗每回合额外一次自我返魂。"),
            new AugmentCard(34,1,-1,"魂玉专家","魂玉增益持续时间延长 60%；拾取魂玉回复 12% 已损生命。"),
            new AugmentCard(35,1,-1,"寒霜处决","对受控制或减速的敌人伤害提高 25%。"),
            new AugmentCard(36,2,-1,"极寒回响","振刀成功释放 3.5 范围冰环，造成 30 伤害并减速 1.2 秒。"),
            new AugmentCard(37,1,-1,"嗜战回春","击败敌人回复 7% 最大生命，并缩短所有冷却 1 秒。"),
            new AugmentCard(38,2,-1,"回阳护体","返魂或进入新回合后，获得 2 秒无敌与 20% 最大生命护盾。"),
            new AugmentCard(39,2,0,"拼刀宗师","拼刀判定窗口提高 50%；拼刀成功回复 15% 最大生命。"),
            new AugmentCard(40,1,0,"金叶解控","闪避冷却缩短 35%；闪避可挣脱禁锢并清除减速。"),
            new AugmentCard(41,1,3,"噬魂虹吸","追魂骷髅与铁索伤害提高 25%，命中回复 8 生命。"),
            new AugmentCard(42,1,8,"爆泡回响","每颗己方泡泡引爆时回复 6 生命。")};
        public readonly List<int> Chosen=new List<int>();
        public LaneMatch Match {get;private set;}public RiftRun Rift {get;private set;}public Combatant Owner {get;private set;}
        public bool Active=>Match!=null && !Match.Finished && Owner!=null && Owner.World.IsLane && Owner.World.Lane==Match
            || Rift!=null && !Rift.Finished && Owner!=null && Owner.World.IsRift && Owner.World.Rift==Rift;
        public float Shield {get;private set;}
        public float JadeGuardShield {get;private set;}
        public float JadeDamageRemaining=>Active && Rift!=null?Mathf.Max(0,jadeDamageUntil-Time.time):0;
        public float JadeHasteRemaining=>Active && Rift!=null?Mathf.Max(0,jadeHasteUntil-Time.time):0;
        public float JadeGuardRemaining=>Active && Rift!=null && JadeGuardShield>0?Mathf.Max(0,jadeGuardUntil-Time.time):0;
        float baseHealth,nextHeal,armorUntil,armorReady,nextShield,spawnAt=-100,jadeDamageUntil,jadeHasteUntil,jadeGuardUntil;int hits;static bool proc;
        public static MayhemAugments Attach(BananaPlayer owner,LaneMatch match)
        {var state=owner.GetComponent<MayhemAugments>();if(state==null)state=owner.gameObject.AddComponent<MayhemAugments>();state.Owner=owner;state.Match=match;state.Rift=null;state.baseHealth=owner.MaxHealth;owner.Augments=state;return state;}
        public static MayhemAugments AttachRift(BananaPlayer owner,RiftRun rift)
        {var state=owner.GetComponent<MayhemAugments>();if(state==null)state=owner.gameObject.AddComponent<MayhemAugments>();state.Owner=owner;state.Match=null;state.Rift=rift;state.baseHealth=owner.MaxHealth;owner.Augments=state;return state;}
        public bool Has(int id)=>Active && Chosen.Contains(id);
        public bool Apply(int id)
        {
            if(id<0 || id>=Cards.Length || Chosen.Contains(id) || Cards[id].Hero>=0 && Cards[id].Hero!=Owner.VisualStyle)return false;
            Chosen.Add(id);if(id==4)Owner.SetMaximumHealth(baseHealth*1.35f);if(id==15){Shield=Owner.MaxHealth*.2f;nextShield=Time.time+10;}return true;
        }
        public void AddShield(float amount){if(Active && amount>0)Shield=Mathf.Max(Shield,amount);}
        public void GrantJade(SoulJadeKind kind)
        {
            if(!Active || Rift==null || Owner==null)return;
            float duration=18f*(Has(34)?1.6f:1f);
            if(kind==SoulJadeKind.Flame)jadeDamageUntil=Time.time+duration;
            else if(kind==SoulJadeKind.Gale)jadeHasteUntil=Time.time+duration;
            else if(kind==SoulJadeKind.Guard){JadeGuardShield=Mathf.Max(JadeGuardShield,Owner.MaxHealth*.3f);jadeGuardUntil=Time.time+25f*(Has(34)?1.6f:1f);}
            else Owner.Heal(Owner.MaxHealth*.25f);
            if(Has(34))Owner.Heal((Owner.MaxHealth-Owner.Health)*.12f);
        }
        public void Clear()
        {
            if(Owner!=null && baseHealth>0)Owner.SetMaximumHealth(baseHealth);
            Chosen.Clear();Shield=0;JadeGuardShield=0;hits=0;nextHeal=armorUntil=armorReady=nextShield=0;spawnAt=-100;
            jadeDamageUntil=jadeHasteUntil=jadeGuardUntil=0;
            if(Owner!=null)Owner.Augments=null;Match=null;Rift=null;
        }
        bool Alone()
        {foreach(var actor in Owner.World.Actors)if(actor!=null && actor!=Owner && actor is BananaPlayer && actor.Team==Owner.Team && actor.Alive && actor.gameObject.activeInHierarchy && Vector3.Distance(actor.transform.position,Owner.transform.position)<6)return false;return true;}
        public float Movement
        {
            get
            {
                if(!Active)return 1;float value=(Has(2)?1.12f:1)*(Has(17)&&Alone()?1.08f:1)*(Has(13)&&Time.time-spawnAt<4?1.3f:1);
                if(Rift!=null){if(Time.time<jadeHasteUntil)value*=1.25f;if(Has(31)&&Rift.InStormZone(Owner.transform.position))value*=1.15f;}
                return value;
            }
        }
        public float Cooldown(int skill)
        {
            if(!Active)return 1;float value=(Has(3)?.85f:1)*(Has(19)&&skill==1?.65f:1)*(Has(40)&&skill==3?.65f:1);
            if(Rift!=null && Time.time<jadeHasteUntil)value*=.75f;return value;
        }
        public void OnRespawn()
        {
            spawnAt=Time.time;if(Has(13))Owner.InvulnerableUntil+=2;if(Has(15))Shield=Owner.MaxHealth*.2f;
            if(Has(38)){Owner.InvulnerableUntil=Mathf.Max(Owner.InvulnerableUntil,Time.time+2f);Shield=Mathf.Max(Shield,Owner.MaxHealth*.2f);}
        }
        public float Outgoing(Combatant target,float damage)
        {
            if(!Active || proc)return damage;float scale=Has(0)?1.18f:1;
            if(Has(6)&&target.IsStructure)scale*=1.45f;if(Has(7)&&target is BananaPlayer)scale*=1.2f;
            if(Has(8)&&target.Health<target.MaxHealth*.35f)scale*=1.3f;if(Has(17)&&Alone())scale*=1.18f;
            if(Rift!=null){if(Time.time<jadeDamageUntil)scale*=1.25f;if(Has(35)&&(target.Controlled || target.IsSlowed))scale*=1.25f;}
            return damage*scale;
        }
        public float Incoming(float damage)
        {
            if(!Active)return damage;if(Has(1))damage*=.88f;if(Time.time<armorUntil)damage*=.6f;
            float absorbed=Mathf.Min(Shield,damage);Shield-=absorbed;damage-=absorbed;
            if(Rift!=null && Time.time<jadeGuardUntil && JadeGuardShield>0){float guard=Mathf.Min(JadeGuardShield,damage);JadeGuardShield-=guard;damage-=guard;}
            return Mathf.Max(0,damage);
        }
        public void Damaged()
        {if(Has(12)&&Owner.Health<Owner.MaxHealth*.35f && Time.time>=armorReady){armorUntil=Time.time+2;armorReady=Time.time+15;}}
        public void Hit(Combatant victim,float actual)
        {
            if(!Active || proc || actual<=0)return;hits++;
            if(victim is BananaPlayer && Has(5))Owner.Heal(actual*.12f);
            if(Has(11)&&!victim.IsStructure)victim.Slow(.8f);
            if(victim is BananaPlayer && Has(9) && Time.time>=nextHeal)
            {nextHeal=Time.time+4;foreach(var ally in Owner.World.Actors)if(ally!=null && ally.Team==Owner.Team && !ally.IsStructure && Vector3.Distance(ally.transform.position,Owner.transform.position)<6)ally.Heal(12);Owner.World.Fx.Circle(Owner.transform.position,2,Art.Mint,.3f);}
            try
            {
                proc=true;
                if(Has(16)&&hits%3==0 && victim!=null && victim.Alive)victim.Damage(actual*.25f,Owner,Vector3.zero,0);
                if(Has(10)&&hits%6==0){Owner.World.HitArea(Owner,Owner.transform.position,2.5f,Vector3.forward,-1,16,0);Owner.World.Fx.Circle(Owner.transform.position,2.5f,Art.Yellow,.3f);}
            }
            finally{proc=false;}
        }
        void Update()
        {
            if(!Active || Owner==null || Owner.World.Paused || !Owner.Alive)return;
            if(Has(14)&&Time.time-Owner.LastHitAt>5)Owner.Heal(Owner.MaxHealth*.015f*Time.deltaTime);
            if(Has(15)&&Time.time-Owner.LastHitAt>10 && Time.time>=nextShield){Shield=Owner.MaxHealth*.2f;nextShield=Time.time+10;}
            if(JadeGuardShield>0 && Time.time>=jadeGuardUntil)JadeGuardShield=0;
        }
    }
}
