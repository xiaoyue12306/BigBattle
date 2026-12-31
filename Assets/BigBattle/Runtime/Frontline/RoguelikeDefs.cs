using System;
using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    public enum Rarity { Common=0, Rare=1, Epic=2 }
    public enum PickupType { Grapple=0, Medkit=1, UltCore=2, Overshield=3, Rage=4, CooldownChip=5, Haste=6 }
    public enum RoundModifier { Standard=0, Blizzard=1, SupplyStorm=2, Overclock=3, Storm=4, EliteHunt=5, FinalBoss=6 }

    public sealed class AugmentDef
    {
        public int Id; public string Name, Desc, Icon; public Rarity Rarity;
        public AugmentDef(int id,string name,string desc,Rarity rarity,string icon){Id=id;Name=name;Desc=desc;Rarity=rarity;Icon=icon;}
    }

    public sealed class ModifierDef
    {
        public RoundModifier Id; public string Name, Short, Desc; public Color Tint;
        public float EnemyHpScale=1f, EnemyDmgScale=1f, CooldownScale=1f, UltGainScale=1f, MoveScale=1f;
        public float DropInterval=9f, StormStart=-1f, StormEnd=-1f, StormMinRadius=7.5f;
        public bool Boss;
    }

    public static class AugId
    {
        public const int TwinMag=0, Overclock=1, Sharpened=2, LeechRounds=3, SplashRounds=4, SmartRounds=5, KillerRhythm=6, CritCore=7,
            ChainLightning=8, Ricochet=9, CooldownEngine=10, EchoCast=11, UltraCapacitor=12, DoubleCast=13, NaniteRepair=14, PlatedArmor=15,
            Berserker=16, Unyielding=17, PhaseShield=18, FleetFeet=19, JetBoots=20, ShieldConverter=21, FieldMedic=22, SoulSiphon=23,
            GrappleMaster=24, LootRadar=25, LoadedDice=26, FrostRounds=27, Incendiary=28, Thorns=29, Magnet=30, Multishot=31,
            InfiniteReserve=32, Warlord=33, RiftBlessing=34, ChaosPact=35;
    }

    public static class Roguelike
    {
        public const int AugmentCount=36;
        public const float StormDps=12f, StormArenaRadius=42f, ReviveInteractRadius=1.7f, ReviveTime=1.1f, BossSpawnRadius=0f;
        public static readonly string[] RarityNames={"普通","稀有","史诗"};
        public static readonly Color[] RarityColors={new Color(.78f,.84f,.9f),new Color(.22f,.68f,1f),new Color(1f,.58f,.14f)};

        public static readonly AugmentDef[] Augments=
        {
            new AugmentDef(AugId.TwinMag,"双生弹匣","弹药上限 +50%，装填时间 -20%。",Rarity.Common,"匣"),
            new AugmentDef(AugId.Overclock,"高速循环","射击间隔 -18%。",Rarity.Common,"速"),
            new AugmentDef(AugId.Sharpened,"锐利弹头","造成伤害 +18%。",Rarity.Rare,"锋"),
            new AugmentDef(AugId.LeechRounds,"吸血弹","造成伤害的 12% 转化为自身治疗。",Rarity.Common,"噬"),
            new AugmentDef(AugId.SplashRounds,"爆裂弹","命中时对 2.4 米内其他敌人造成 25% 溅射伤害。",Rarity.Rare,"爆"),
            new AugmentDef(AugId.SmartRounds,"追踪芯片","每第 4 发攻击附带一枚 22 伤害的追踪能量弹。",Rarity.Rare,"导"),
            new AugmentDef(AugId.KillerRhythm,"致命节奏","击杀后 4 秒内射速 +30%、移动速度 +20%。",Rarity.Epic,"律"),
            new AugmentDef(AugId.CritCore,"暴击核心","攻击有 25% 几率造成 1.8 倍伤害。",Rarity.Rare,"暴"),
            new AugmentDef(AugId.ChainLightning,"连锁电弧","命中有 25% 几率电击 7 米内另一名敌人 18 伤害。",Rarity.Rare,"链"),
            new AugmentDef(AugId.Ricochet,"弹射弹","命中后有 35% 几率弹射 7 米内另一名敌人，造成 45% 伤害。",Rarity.Common,"弹"),
            new AugmentDef(AugId.CooldownEngine,"冷却引擎","技能冷却时间 -30%。",Rarity.Common,"冷"),
            new AugmentDef(AugId.EchoCast,"技能回响","释放技能有 25% 几率立即刷新该技能冷却。",Rarity.Rare,"响"),
            new AugmentDef(AugId.UltraCapacitor,"终极电容","终极充能速度 +40%，每回合开始额外获得 20% 充能。",Rarity.Common,"容"),
            new AugmentDef(AugId.DoubleCast,"双倍释放","释放技能 2 有 30% 几率不进入冷却。",Rarity.Rare,"双"),
            new AugmentDef(AugId.NaniteRepair,"纳米修复","3.5 秒未受伤后每秒恢复 16 点生命。",Rarity.Common,"修"),
            new AugmentDef(AugId.PlatedArmor,"强化装甲","最大护甲 +100，并立即获得该护甲。",Rarity.Common,"甲"),
            new AugmentDef(AugId.Berserker,"狂战士","生命低于 40% 时伤害 +30%、移动速度 +12%。",Rarity.Rare,"狂"),
            new AugmentDef(AugId.Unyielding,"不屈","每回合一次：受到致命伤害时保留 1 点生命，无敌 2 秒并震退周围敌人。",Rarity.Epic,"毅"),
            new AugmentDef(AugId.PhaseShield,"相位护盾","5 秒未受伤后获得 60 点临时护盾，每 8 秒可充能一次。",Rarity.Rare,"相"),
            new AugmentDef(AugId.FleetFeet,"迅捷步法","移动速度 +15%。",Rarity.Common,"捷"),
            new AugmentDef(AugId.JetBoots,"喷射靴","获得空中二段跳能力。",Rarity.Common,"跃"),
            new AugmentDef(AugId.ShieldConverter,"护盾转化","受到治疗的 25% 会转化为临时护盾。",Rarity.Rare,"转"),
            new AugmentDef(AugId.FieldMedic,"战地医疗","所有治疗效果 +35%，返魂速度 +50%。",Rarity.Common,"医"),
            new AugmentDef(AugId.SoulSiphon,"灵魂虹吸","击杀敌人恢复 50 点生命，并立刻减少 2 秒技能冷却。",Rarity.Rare,"虹"),
            new AugmentDef(AugId.GrappleMaster,"飞索大师","补给舱效果 +50%，每回合开局额外空投一个补给舱。",Rarity.Epic,"索"),
            new AugmentDef(AugId.LootRadar,"贪婪雷达","补给舱刷新间隔缩短 35%。",Rarity.Common,"贪"),
            new AugmentDef(AugId.LoadedDice,"命运骰子","所有随机触发几率 +15%，移动速度 +6%。",Rarity.Rare,"运"),
            new AugmentDef(AugId.FrostRounds,"冰霜弹","攻击使命中的敌人减速 22%，持续 1.2 秒。",Rarity.Common,"霜"),
            new AugmentDef(AugId.Incendiary,"灼烧弹","攻击点燃目标，2.5 秒内额外造成 20 点伤害。",Rarity.Rare,"燃"),
            new AugmentDef(AugId.Thorns,"反伤护甲","受到伤害时有 25% 几率电击攻击者 12 点伤害。",Rarity.Common,"棘"),
            new AugmentDef(AugId.Magnet,"磁力吸收","补给拾取范围 +80%，被动终极充能 +50%。",Rarity.Common,"磁"),
            new AugmentDef(AugId.Multishot,"多重射击","开火有 25% 几率额外发射一发（不消耗弹药）。",Rarity.Epic,"连"),
            new AugmentDef(AugId.InfiniteReserve,"无限备弹","弹药每秒自动恢复 1 发；极光能量恢复 +40%。",Rarity.Common,"备"),
            new AugmentDef(AugId.Warlord,"战神之怒","终极技能充能需求 -25%，终极持续时间 +40%。",Rarity.Epic,"战"),
            new AugmentDef(AugId.RiftBlessing,"冰渊祝福","返魂恢复 75% 生命并给予 80 点护盾；自身重生时间 -30%。",Rarity.Rare,"魂"),
            new AugmentDef(AugId.ChaosPact,"混沌契约","造成伤害 +25%、受到伤害 +15%；击杀时随机刷新一个技能冷却。",Rarity.Epic,"契")
        };

        public static readonly ModifierDef[] Modifiers=
        {
            new ModifierDef{Id=RoundModifier.Standard,Name="标准部署",Short="标准",Desc="常规战区：占领核心点并率先积累 100% 控制度。",Tint=new Color(.78f,.88f,1f),DropInterval=9f},
            new ModifierDef{Id=RoundModifier.Blizzard,Name="极寒暴风雪",Short="暴风雪",Desc="暴风雪压低视野；周期性寒潮会减速暴露在外的英雄。",Tint=new Color(.72f,.86f,1f),DropInterval=9f,MoveScale=1f},
            new ModifierDef{Id=RoundModifier.SupplyStorm,Name="空投狂潮",Short="空投雨",Desc="补给舱刷新速度大幅提升，极品战利品遍地都是。",Tint=new Color(1f,.82f,.42f),DropInterval=4.6f},
            new ModifierDef{Id=RoundModifier.Overclock,Name="超频反应堆",Short="超频",Desc="所有技能冷却 -35%，终极技能充能速度 +50%。",Tint=new Color(.5f,.95f,.9f),CooldownScale=.65f,UltGainScale=1.5f,DropInterval=9.5f},
            new ModifierDef{Id=RoundModifier.Storm,Name="暗域侵蚀",Short="暗域",Desc="暗域从战场边缘持续收缩，停留在暗域中将持续损失生命。",Tint=new Color(.68f,.5f,1f),DropInterval=8.5f,StormStart=6f,StormEnd=42f,StormMinRadius=7.5f},
            new ModifierDef{Id=RoundModifier.EliteHunt,Name="精英猎杀",Short="精英",Desc="敌方全员获得精英强化；击杀精英敌人会掉落额外补给。",Tint=new Color(1f,.55f,.4f),EnemyHpScale=1.22f,EnemyDmgScale=1.15f,DropInterval=9.5f},
            new ModifierDef{Id=RoundModifier.FinalBoss,Name="最终战区 · 冰渊巨像",Short="首领",Desc="首领「冰渊巨像」率军镇守核心；暗域将在战斗中后期收缩。",Tint=new Color(.95f,.62f,1f),EnemyHpScale=1.1f,EnemyDmgScale=1.08f,DropInterval=7f,StormStart=22f,StormEnd=60f,StormMinRadius=8.5f,Boss=true}
        };

        public static ModifierDef Modifier(RoundModifier id)=>Modifiers[Mathf.Clamp((int)id,0,Modifiers.Length-1)];
        public static AugmentDef Augment(int id)=>Augments[Mathf.Clamp(id,0,Augments.Length-1)];
        public static readonly string[] PickupNames={"飞索钩爪","医疗包","超载核心","护盾电池","狂怒药剂","冷却芯片","疾风靴"};
        public static readonly string[] PickupDescs={"射向准星方向并飞跃过去","立刻恢复 120 点生命","立刻获得 45% 终极充能","获得 100 点临时护盾","8 秒内伤害 +35%","立刻刷新两个技能冷却","6 秒内移动速度 +40%"};
        public static readonly Color[] PickupColors={new Color(.4f,.9f,1f),new Color(.35f,1f,.55f),new Color(1f,.72f,.2f),new Color(.45f,.7f,1f),new Color(1f,.32f,.28f),new Color(.7f,.55f,1f),new Color(.55f,1f,.85f)};
        public static readonly string[] PickupGlyphs={"索","医","核","盾","怒","冷","疾"};

        public static float StormRadius(ModifierDef mod,float elapsed)
        {
            if(mod==null||mod.StormStart<0f)return float.MaxValue;
            if(elapsed<=mod.StormStart)return StormArenaRadius;
            float t=Mathf.Clamp01((elapsed-mod.StormStart)/Mathf.Max(.01f,mod.StormEnd-mod.StormStart));
            return Mathf.Lerp(StormArenaRadius,mod.StormMinRadius,t*t*(3f-2f*t));
        }
        public static bool InStorm(Vector3 position,float stormRadius)
        {
            if(stormRadius>=float.MaxValue*.5f)return false;
            return new Vector2(position.x,position.z).magnitude>stormRadius;
        }
        public static float CritChance(int augmentCount,int critCore,int loadedDice)=>critCore>0?Mathf.Min(.85f,.25f+loadedDice*.15f):0f;
        public static float ProcChance(float baseChance,int loadedDice)=>Mathf.Clamp01(baseChance+loadedDice*.15f);
        public static float Cooldown(float baseCooldown,ModifierDef mod,int cooldownEngine)
        {
            float cd=baseCooldown*(mod!=null?mod.CooldownScale:1f)*(cooldownEngine>0?.7f:1f);return cd;
        }
        public static float UltChargeBonus(ModifierDef mod,int capacitor)
        {
            float gain=(mod!=null?mod.UltGainScale:1f)*(capacitor>0?1.4f:1f);return gain;
        }
        public static float UltThreshold(int warlord)=>warlord>0?75f:100f;
        public static float EffectiveMaxHealth(HeroDef def,int platedArmor)=>def.MaxHealth;
        public static float EffectiveMaxArmor(HeroDef def,int platedArmor)=>def.MaxArmor+(platedArmor>0?100f:0f);
        public static int EffectiveMaxAmmo(int baseAmmo,int twinMag)=>baseAmmo+(twinMag>0?Mathf.CeilToInt(baseAmmo*.5f):0);
        // Weighted 3-card offer excluding already-owned augment ids. Deterministic for a given seed.
        public static List<AugmentDef> RollDraft(System.Random rng,ICollection<int> owned,int count=3)
        {
            var pool=new List<AugmentDef>();
            for(int i=0;i<Augments.Length;i++)if(owned==null||!owned.Contains(i))pool.Add(Augments[i]);
            var result=new List<AugmentDef>();
            var epicBoost=rng!=null?0:0;
            while(result.Count<count&&pool.Count>0)
            {
                float total=0;for(int i=0;i<pool.Count;i++)total+=RarityWeight(pool[i].Rarity);
                float roll=(float)(rng!=null?rng.NextDouble():UnityEngine.Random.value)*total;int pick=0;
                for(int i=0;i<pool.Count;i++){roll-=RarityWeight(pool[i].Rarity);if(roll<=0){pick=i;break;}}
                result.Add(pool[pick]);pool.RemoveAt(pick);
            }
            return result;
        }
        static float RarityWeight(Rarity r)=>r==Rarity.Common?55f:r==Rarity.Rare?32f:13f;
        // Round modifier schedule: rounds 1-2 random non-final, round 3 is always FinalBoss.
        public static RoundModifier RollModifier(System.Random rng,int roundIndex)
        {
            if(roundIndex>=2)return RoundModifier.FinalBoss;
            var pool=new List<RoundModifier>{RoundModifier.Standard,RoundModifier.Blizzard,RoundModifier.SupplyStorm,RoundModifier.Overclock,RoundModifier.Storm,RoundModifier.EliteHunt};
            return pool[rng!=null?rng.Next(pool.Count):UnityEngine.Random.Range(0,pool.Count)];
        }
        public static float SpawnInterval(ModifierDef mod,int lootRadar,int grappleMaster)
        {
            float baseInterval=mod!=null?mod.DropInterval:9f;
            if(lootRadar>0)baseInterval*=.65f;
            return Mathf.Max(2.6f,baseInterval);
        }
        public static float PickupValueScale(int grappleMaster)=>grappleMaster>0?1.5f:1f;
        public static float RespawnDelayFor(int riftBlessing)=>FrontlineDefs.RespawnDelay*(riftBlessing>0?.7f:1f);
        public static float ReviveHealthFraction(int riftBlessing)=>riftBlessing>0?.75f:.5f;
        // Short category tag shown on draft cards (v1.4.0) to help players build synergies.
        public static string AugmentTag(int id)
        {
            switch(id)
            {
                case AugId.TwinMag:case AugId.Overclock:case AugId.Sharpened:case AugId.CritCore:case AugId.Multishot:case AugId.Warlord:return "火力";
                case AugId.LeechRounds:case AugId.NaniteRepair:case AugId.PlatedArmor:case AugId.Berserker:case AugId.Unyielding:case AugId.PhaseShield:case AugId.Thorns:case AugId.ShieldConverter:case AugId.FieldMedic:case AugId.RiftBlessing:return "生存";
                case AugId.SplashRounds:case AugId.SmartRounds:case AugId.ChainLightning:case AugId.Ricochet:case AugId.FrostRounds:case AugId.Incendiary:case AugId.LoadedDice:case AugId.ChaosPact:return "弹道";
                case AugId.KillerRhythm:case AugId.CooldownEngine:case AugId.EchoCast:case AugId.UltraCapacitor:case AugId.DoubleCast:case AugId.SoulSiphon:return "技能";
                case AugId.FleetFeet:case AugId.JetBoots:case AugId.GrappleMaster:case AugId.Magnet:return "机动";
                default:return "辅助";
            }
        }
        public static readonly string[] TipLines={
            "双方同时站在核心点内会暂停占领进度，但已占领方仍会得分",
            "阵亡后 8 秒内队友靠近魂灯即可返魂；机器人队友也会赶来救援",
            "空投补给双方都能拾取——提前落位比抢人头更赚",
            "磐石的硬光屏障会同时阻挡子弹与移动，可以绕后或集火打碎",
            "时间耗尽时若正在占领中立核心点，将进入 20 秒加时赛",
            "击败冰渊巨像立刻 +30% 控制度，但占领核心点才是胜利关键",
            "终极技能充满后会有提示音，留意按键释放时机",
            "暗域收缩时远离紫色风暴墙，圈外伤害无视护甲与护盾"
        };
        public static RoundModifier[] RollRunModifiers(System.Random rng)
        {
            var pool=new List<RoundModifier>{RoundModifier.Standard,RoundModifier.Blizzard,RoundModifier.SupplyStorm,RoundModifier.Overclock,RoundModifier.Storm,RoundModifier.EliteHunt};
            for(int i=pool.Count-1;i>0;i--){int j=rng!=null?rng.Next(i+1):UnityEngine.Random.Range(0,i+1);var tmp=pool[i];pool[i]=pool[j];pool[j]=tmp;}
            return new[]{pool[0],pool[1],RoundModifier.FinalBoss};
        }
    }
}
