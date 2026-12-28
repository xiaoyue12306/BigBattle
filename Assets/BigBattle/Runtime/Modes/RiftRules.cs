using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // Pure tuning and draft-pool rules for the local Frostfall Rift party mode.
    public static class RiftRules
    {
        public const float ArenaRadius=21.5f, ParryWindow=.38f, ParryRecovery=1.25f, HookRange=8.6f, HookRecovery=5f, HookSpeed=34f;
        public const int MaxPlayers=5, DraftPicks=3, Rounds=3, WinsNeeded=2;
        public static readonly Color[] PlayerColors={
            new Color(.30f,.77f,.62f), new Color(1f,.40f,.39f), new Color(1f,.79f,.16f),
            new Color(.34f,.72f,1f), new Color(.76f,.50f,1f)
        };
        // Cards 6 (structures) and 9 (team echo in free-for-all) are excluded from
        // the Rift pool; Mayhem keeps its original thirty cards unchanged.
        public static readonly int[] UniversalCards={0,1,2,3,4,5,7,8,9,10,11,12,13,14,15,16,17,30,31,32,33,34,35,36,37,38};
        public static readonly int[] BananaCards={18,19,20,21,39,40};
        public static readonly int[] YueyueCards={22,23,24,25,41};
        public static readonly int[] AliCards={26,27,28,29,42};

        public static Vector3 ClampArena(Vector3 point)
        {
            point.y=0;float length=new Vector2(point.x,point.z).magnitude;
            if(length>ArenaRadius)point*=ArenaRadius/length;
            return point;
        }

        public static float StormRadius(float elapsed,float grace,float shrink,float start,float end)
        {
            if(elapsed<=grace)return start;
            float t=Mathf.Clamp01((elapsed-grace)/Mathf.Max(.01f,shrink));
            return Mathf.Lerp(start,end,t*t*(3f-2f*t));
        }

        public static int[] HeroCards(int style)
        {
            return style==3?YueyueCards:style==8?AliCards:BananaCards;
        }

        public static List<int> CardPool(int style,bool coop,IList<int> chosen=null)
        {
            var pool=new List<int>();
            foreach(int id in UniversalCards)if(coop || id!=9)pool.Add(id);
            pool.AddRange(HeroCards(style));
            if(chosen!=null)pool.RemoveAll(id=>chosen.Contains(id));
            var valid=new List<int>();
            foreach(int id in pool)if(HeroMatches(id,style))valid.Add(id);
            return valid;
        }

        public static bool HeroMatches(int cardId,int style)
        {
            if(cardId<0 || cardId>=MayhemAugments.Cards.Length)return false;
            int hero=MayhemAugments.Cards[cardId].Hero;
            return hero<0 || hero==style;
        }

        public static string HeroName(HeroKind kind)=>kind==HeroKind.Yueyue?"越越大王":kind==HeroKind.Ali?"阿狸":"香蕉刺客";
        public static string FormatName(RiftFormat format)=>format==RiftFormat.Coop?"协力渡劫":"乱斗夺晶";
        public static string JadeName(SoulJadeKind kind)=>kind==SoulJadeKind.Flame?"赤焰魂玉":kind==SoulJadeKind.Gale?"青风魂玉":kind==SoulJadeKind.Guard?"玄甲魂玉":"回春魂玉";
    }
}
