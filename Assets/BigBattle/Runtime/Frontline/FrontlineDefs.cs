using UnityEngine;

namespace BigBattle
{
    public enum HeroId { Falcon=0, Bulwark=1, Lumen=2, Vesper=3, Warden=4 }
    public enum Team { Blue=0, Red=1 }
    public enum LocalMode { Coop, Versus }
    public enum FrontlinePhase { HeroSelect, Countdown, Playing, RoundOver, MatchOver }

    public sealed class AbilityInfo
    {
        public string Name, Description; public float Cooldown; public string Key;
        public AbilityInfo(string name,string description,float cooldown,string key){Name=name;Description=description;Cooldown=cooldown;Key=key;}
    }

    public sealed class HeroDef
    {
        public HeroId Id; public string Name, CodeName, Role, RoleEn, Tagline, Description;
        public Color Primary, Secondary, Accent;
        public float MaxHealth, MaxArmor, Speed, Radius, Height, JumpSpeed;
        public string WeaponName, WeaponDesc; public int Ammo; public float Reload, FireInterval;
        public bool HitScan, Beam; public float Damage, HealPerSecond, ProjectileSpeed, Spread, Range, FalloffStart, FalloffEnd, MinFalloff;
        public AbilityInfo Ability1, Ability2, Ultimate;
        public string Glyph;
        public float MaxTotalHealth => MaxHealth + MaxArmor;
    }

    // Pure definitions and rules for ZERO FRONTLINE, an original 5v5 hero shooter.
    public static class FrontlineDefs
    {
        public const int TeamSize=5, RoundsToWin=2, MaxLocalPlayers=2;
        public const float RespawnDelay=5f, SpawnProtection=1.5f, RoundReadyTime=3.0f, RoundOverTime=3.2f;
        public const float PointRadius=6.2f, CaptureSeconds=4.2f, DecaptureSeconds=2.6f, ScoreSeconds=42f, RoundTimeLimit=120f;
        public const float UltimateMax=100f, UltPerDamage=.20f, UltPerHeal=.16f, UltPassivePerSecond=1.1f;
        public const float BulwarkBarrierHp=620f, BulwarkBarrierLife=7f, NanoFieldLife=4.5f, NanoFieldRadius=4.2f, NanoHealPerSecond=32f;
        public const float OverdriveRadius=7.6f, OverdriveDamage=120f, BarrageDuration=2.0f, PhantomDuration=1.25f;
        public const float OvertimeLimit=20f;

        public static readonly Color TeamBlue=new Color(.13f,.52f,1f,1f), TeamRed=new Color(1f,.25f,.28f,1f), Orange=new Color(1f,.62f,.12f,1f), Navy=new Color(.055f,.09f,.145f,1f), Paper=new Color(.94f,.96f,.97f,1f);

        public static readonly HeroDef[] Heroes=
        {
            new HeroDef{
                Id=HeroId.Falcon,Name="雷隼",CodeName="FALCON",Role="突击",RoleEn="DAMAGE",Glyph="隼",
                Tagline="高速脉冲步枪 · 机动突袭 · 追踪导弹雨",
                Description="前极地侦察队长。凭借矢量推进器与脉冲步枪在战场快速转移，用追踪微型导弹和天降火雨撕开防线。",
                Primary=new Color(.9f,.92f,.95f),Secondary=new Color(.07f,.3f,.72f),Accent=new Color(.18f,.82f,1f),
                MaxHealth=200,MaxArmor=0,Speed=6.3f,Radius=.42f,Height=1.82f,JumpSpeed=5.8f,
                WeaponName="VK-9 脉冲步枪",WeaponDesc="高精度全息瞄具 · 中距离连射 · 可装填",Ammo=34,Reload=1.2f,FireInterval=.105f,HitScan=true,
                Damage=17f,ProjectileSpeed=0,Spread=.55f,Range=70f,FalloffStart=24f,FalloffEnd=48f,MinFalloff=.65f,
                Ability1=new AbilityInfo("推进冲刺","瞬间向移动方向冲刺，可空中使用。",3.5f,"Shift"),
                Ability2=new AbilityInfo("追猎导弹","释放 4 枚追踪微型导弹，自动锁定附近敌人。",8f,"E"),
                Ultimate=new AbilityInfo("天降火雨","持续 2 秒向准星区域倾泻 14 枚高爆火箭。",0f,"Q")
            },
            new HeroDef{
                Id=HeroId.Bulwark,Name="磐石",CodeName="BULWARK",Role="重装",RoleEn="TANK",Glyph="磐",
                Tagline="重型等离子机炮 · 硬光壁垒 · 震地冲锋",
                Description="极地基地防线工程师。厚重的动力装甲与硬光屏障能挡住整条火力线，过载震爆可将敌人集群一举击溃。",
                Primary=new Color(.88f,.4f,.1f),Secondary=new Color(.34f,.39f,.45f),Accent=new Color(1f,.65f,.16f),
                MaxHealth=300,MaxArmor=300,Speed=5.05f,Radius=.62f,Height=2.08f,JumpSpeed=5.2f,
                WeaponName="MK-IV 等离子机炮",WeaponDesc="大口径散射等离子弹 · 压制火力 · 持续射击",Ammo=48,Reload=1.9f,FireInterval=.115f,HitScan=false,
                Damage=8.5f,ProjectileSpeed=54f,Spread=2.3f,Range=48f,FalloffStart=20f,FalloffEnd=40f,MinFalloff=.6f,
                Ability1=new AbilityInfo("硬光屏障","展开 620 生命的硬光屏障，阻挡敌方火力与移动 7 秒。",9f,"Shift"),
                Ability2=new AbilityInfo("震地冲锋","向前冲撞，对沿途敌人造成伤害、击退并眩晕。",8f,"E"),
                Ultimate=new AbilityInfo("过载震爆","蓄能后引爆冲击波，重创并眩晕周围所有敌人。",0f,"Q")
            },
            new HeroDef{
                Id=HeroId.Lumen,Name="极光",CodeName="LUMEN",Role="支援",RoleEn="SUPPORT",Glyph="曦",
                Tagline="生物光束 · 纳米治疗场 · 极光复苏",
                Description="极地医疗官。生物光束可治疗友军或灼伤敌人，纳米力场持续恢复队友，极光复苏能让倒下的战友重返战场。",
                Primary=new Color(.9f,.93f,.9f),Secondary=new Color(.05f,.5f,.45f),Accent=new Color(.25f,1f,.82f),
                MaxHealth=200,MaxArmor=0,Speed=5.7f,Radius=.42f,Height=1.8f,JumpSpeed=5.4f,
                WeaponName="生物光束发射器",WeaponDesc="治疗友军 / 灼伤敌人，能量自动回充",Ammo=0,Reload=0f,FireInterval=.05f,HitScan=false,Beam=true,
                Damage=36f,HealPerSecond=44f,ProjectileSpeed=0,Spread=0f,Range=22f,FalloffStart=99f,FalloffEnd=99f,MinFalloff=1f,
                Ability1=new AbilityInfo("纳米力场","投掷纳米罐生成治疗力场，持续恢复范围内友军生命。",9f,"Shift"),
                Ability2=new AbilityInfo("守护跃迁","向移动方向瞬移并获得临时护盾与少量治疗。",7f,"E"),
                Ultimate=new AbilityInfo("极光复苏","复活附近倒下的友军并大幅治疗周围所有队友。",0f,"Q")
            },
            new HeroDef{
                Id=HeroId.Vesper,Name="夜刃",CodeName="VESPER",Role="侧翼",RoleEn="FLANKER",Glyph="刃",
                Tagline="暗影脉冲弩 · 瞬影步 · 回旋护刃 · 千影斩",
                Description="代号夜刃的渗透特工。暗影脉冲弩射速极快，能瞬间折跃到目标身后，以护刃反射伤害，并用千影斩在敌阵中穿梭收割。",
                Primary=new Color(.1f,.11f,.17f),Secondary=new Color(.34f,.2f,.62f),Accent=new Color(.22f,.92f,1f),
                MaxHealth=200,MaxArmor=0,Speed=6.5f,Radius=.42f,Height=1.8f,JumpSpeed=5.8f,
                WeaponName="暗影脉冲弩",WeaponDesc="双联能量弩 · 高速脉冲弹 · 近距离爆发",Ammo=26,Reload=1.15f,FireInterval=.135f,HitScan=false,
                Damage=17f,ProjectileSpeed=64f,Spread=.75f,Range=52f,FalloffStart=99f,FalloffEnd=99f,MinFalloff=1f,
                Ability1=new AbilityInfo("影袭","朝准星方向瞬移最多 10 米，期间短暂无敌。",6f,"Shift"),
                Ability2=new AbilityInfo("回旋护刃","1.2 秒内抵消来袭伤害，并将伤害反弹给攻击者。",8f,"E"),
                Ultimate=new AbilityInfo("千影斩","化作残影连续斩击 9 米内的敌人，期间无法被选中。",0f,"Q")
            }
        };

        public static readonly HeroDef BossDef=new HeroDef{
            Id=HeroId.Warden,Name="冰渊巨像",CodeName="WARDEN",Role="首领",RoleEn="BOSS",Glyph="渊",
            Tagline="重型冰核机炮 · 震地脉冲 · 极寒核心",
            Description="极地基地失控的巨型防卫机甲，厚重的冰核装甲与重型武器让它成为最终战区的绝对核心。",
            Primary=new Color(.12f,.14f,.2f),Secondary=new Color(.3f,.36f,.45f),Accent=new Color(.35f,.9f,1f),
            MaxHealth=2400,MaxArmor=600,Speed=3.35f,Radius=1.05f,Height=3.05f,JumpSpeed=0f,
            WeaponName="冰核重炮",WeaponDesc="双联重炮 · 范围爆破 · 无弹匣限制",Ammo=999,Reload=0f,FireInterval=.4f,HitScan=false,
            Damage=19f,ProjectileSpeed=42f,Spread=1.6f,Range=60f,FalloffStart=24f,FalloffEnd=50f,MinFalloff=.7f,
            Ability1=new AbilityInfo("震地脉冲","释放环形冲击波，伤害并击退附近敌人。",6.5f,"-"),
            Ability2=new AbilityInfo("冰晶装甲","首领减伤并免疫控制。",0f,"-"),
            Ultimate=new AbilityInfo("极寒风暴","首领进入狂暴，加速开火。",0f,"-")
        };
        public static HeroDef Get(HeroId id)=>(int)id==(int)HeroId.Warden?BossDef:Heroes[Mathf.Clamp((int)id,0,Heroes.Length-1)];
        public static Color TeamColor(Team team)=>team==Team.Blue?TeamBlue:TeamRed;
        public static Color TeamColor(int team)=>team==0?TeamBlue:TeamRed;
        public static float Falloff(HeroDef def,float distance)
        {
            if(def==null || def.FalloffEnd<=def.FalloffStart)return 1f;
            return Mathf.Lerp(1f,def.MinFalloff,Mathf.InverseLerp(def.FalloffStart,def.FalloffEnd,distance));
        }
        public static float ArmorReduction(bool hasArmor,float amount)=>hasArmor?amount*(1f-0.2f):amount;
        public static float UltimateGainFromDamage(float damage)=>Mathf.Max(0,damage)*UltPerDamage;
        public static float UltimateGainFromHealing(float healing)=>Mathf.Max(0,healing)*UltPerHeal;
        // Overtime (加时赛): when the 120s clock runs out on a neutral point while a team is actively capturing.
        public static bool OvertimeStarts(int pointOwner,int captureTeam,float captureProgress)=>pointOwner<0&&captureTeam>=0&&captureProgress>0f;
        public static string MultiKillLabel(int count)
        {
            if(count>=5)return "五杀团灭";
            if(count==4)return "四杀";
            if(count==3)return "三杀";
            if(count==2)return "双杀";
            return "";
        }
        // Capture model: returns score delta for the current owner and updates capture progress/team.
        // progress is 0..100 toward captureTeam (-1 neutral); ownership is previous owner (-1 none).
        public static bool StepPoint(float dt,int blueOnPoint,int redOnPoint,ref int captureTeam,ref float captureProgress,ref int owner,out float ownerScoreDelta)
        {
            ownerScoreDelta=0f;
            bool justCaptured=false;
            bool contested=blueOnPoint>0&&redOnPoint>0;
            int pushing=contested||(blueOnPoint==0&&redOnPoint==0)?-1:(blueOnPoint>0?0:1);
            if(owner<0)
            {
                if(pushing>=0)
                {
                    float rate=dt/CaptureSeconds*100f;
                    if(captureTeam!=pushing)
                    {
                        if(captureTeam<0){captureTeam=pushing;captureProgress=0f;}
                        else{captureProgress-=rate;if(captureProgress<=0f){captureProgress=0f;captureTeam=pushing;}}
                    }
                    else
                    {
                        captureProgress+=rate;
                        if(captureProgress>=100f){captureProgress=0f;captureTeam=-1;owner=pushing;justCaptured=true;}
                    }
                }
                else if(!contested&&captureTeam>=0)
                {
                    captureProgress-=dt/DecaptureSeconds*100f;
                    if(captureProgress<=0f){captureProgress=0f;captureTeam=-1;}
                }
            }
            else
            {
                if(pushing==owner){captureTeam=-1;captureProgress=0f;}
                else if(pushing>=0)
                {
                    float rate=dt/DecaptureSeconds*100f;
                    if(captureTeam!=pushing)
                    {
                        if(captureTeam<0){captureTeam=pushing;captureProgress=0f;}
                        else{captureProgress-=rate;if(captureProgress<=0f){captureProgress=0f;captureTeam=pushing;}}
                    }
                    else
                    {
                        captureProgress+=rate;
                        if(captureProgress>=100f){owner=-1;captureTeam=-1;captureProgress=0f;}
                    }
                }
                else if(!contested&&captureTeam>=0)
                {
                    captureProgress-=dt/DecaptureSeconds*100f;
                    if(captureProgress<=0f){captureProgress=0f;captureTeam=-1;}
                }
            }
            if(owner>=0)ownerScoreDelta=dt/ScoreSeconds*100f;
            return justCaptured;
        }
    }
}
