using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // Command consumed by HeroActor each frame (from camera+input or a bot brain).
    public struct HeroCommand
    {
        public Vector2 Move;
        public bool HasAim;public float AimYaw,AimPitch;
        public Vector3 AimOrigin,AimDir;public bool HasRay;
        public bool Fire,AltFire,Jump,Ability1,Ability2,Ultimate,Reload;
        public bool AltHeld;
    }

    // Roguelike run state: 3 战区, random modifiers, persistent local/bot augments and totals.
    public sealed class FrontlineRun
    {
        public const int Rounds=3;
        public int Seed;public System.Random Rng;
        public HeroId P1Hero=HeroId.Falcon;
        public HeroId P2Hero=HeroId.Lumen;
        public bool P2Joined;
        public InputKind P1Kind=InputKind.KeyboardMouse;
        public InputKind P2Kind=InputKind.Keyboard2;
        public int P2XboxSlot=0;
        public int RoundIndex=0;
        public RoundModifier[] Modifiers=new RoundModifier[Rounds];
        public readonly List<int>[] HumanPerks={new List<int>(),new List<int>()};
        public readonly List<int>[][] BotPerks={new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()},new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()}};
        public int[] HumanKills={0,0},HumanDeaths={0,0},HumanAssists={0,0},HumanFirstBloods={0,0},HumanMultikills={0,0},HumanBestStreak={0,0};
        public float[] HumanDamage={0f,0f},HumanHealing={0f,0f},HumanObjectiveTime={0f,0f};
        public int[] RoundBlueScore={0,0,0},RoundRedScore={0,0,0};
        public bool RunWon;public int RoundsCleared;
        public readonly List<string> History=new List<string>();

        public void NewRun(int seed, HeroId p1, HeroId p2, bool p2Joined, InputKind p1Kind, InputKind p2Kind, int p2Slot)
        {
            Seed=seed;Rng=new System.Random(seed);
            P1Hero=p1;P2Hero=p2;P2Joined=p2Joined;P1Kind=p1Kind;P2Kind=p2Kind;P2XboxSlot=p2Slot;
            Modifiers=Roguelike.RollRunModifiers(Rng);
            RoundIndex=0;RunWon=false;RoundsCleared=0;History.Clear();
            for(int i=0;i<2;i++){HumanPerks[i].Clear();HumanKills[i]=0;HumanDeaths[i]=0;HumanDamage[i]=0f;HumanHealing[i]=0f;HumanAssists[i]=0;HumanFirstBloods[i]=0;HumanMultikills[i]=0;HumanBestStreak[i]=0;HumanObjectiveTime[i]=0f;}
            for(int t=0;t<2;t++)for(int s=0;s<5;s++)BotPerks[t][s].Clear();
            for(int i=0;i<Rounds;i++){RoundBlueScore[i]=0;RoundRedScore[i]=0;}
        }
        public ModifierDef CurrentModifier=>Roguelike.Modifier(Modifiers[Mathf.Clamp(RoundIndex,0,Rounds-1)]);
        public List<AugmentDef> RollDraftForPlayer(int playerIndex)
        {
            return Roguelike.RollDraft(Rng,HumanPerks[Mathf.Clamp(playerIndex,0,1)]);
        }
        public void PickForPlayer(int playerIndex,int augmentId){HumanPerks[Mathf.Clamp(playerIndex,0,1)].Add(augmentId);}
        public void RollBotAugments()
        {
            for(int t=0;t<2;t++)for(int s=0;s<5;s++)
            {
                if(t==0&&s<LocalHumanCount())continue;
                var owned=new HashSet<int>(BotPerks[t][s]);
                var offers=Roguelike.RollDraft(Rng,owned,1);
                if(offers.Count>0)BotPerks[t][s].Add(offers[0].Id);
            }
        }
        public int LocalHumanCount()=>P2Joined?2:1;
        public void RecordRound(int blueScore,int redScore,bool blueWon,string note="")
        {
            RoundBlueScore[RoundIndex]=blueScore;RoundRedScore[RoundIndex]=redScore;
            History.Add(string.Format("战区 {0} · {1} · {2} {3}:{4}{5}",RoundIndex+1,Roguelike.Modifier(Modifiers[RoundIndex]).Name,blueWon?"胜利":"失败",blueScore,redScore,string.IsNullOrEmpty(note)?"":" "+note));
            if(blueWon){RoundsCleared++;RoundIndex++;}
            else RunWon=false;
        }
    }
}
