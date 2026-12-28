using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    public enum RiftFormat { Coop, Versus }
    public enum SoulJadeKind { Flame, Gale, Guard, Bloom }
    public enum RiftPhase { Combat, Draft, Ended }

    // One local seat in Frostfall Rift: input device, hero, camera, run stats,
    // draft state and the downed / soulbloom bookkeeping for 返魂.
    public sealed class RiftPlayer
    {
        public int Slot, Team;
        public bool IsHuman = true;
        public InputBinding Binding;
        public LocalInput Input;
        public HeroKind Hero;
        public BananaPlayer Actor;
        public ArenaCamera Camera;
        public RiftFighterBot Bot;
        public Color Color = Color.white;
        public bool Ready;
        public int RoundWins, Kills, Deaths, Revives, Deflects;
        public float DamageDealt;
        public AugmentCard[] Offer;
        public int OfferSelection, OfferRerolls;
        public bool OfferLocked;
        public bool Downed, Eliminated, BonusRebirthUsed;
        public int RebirthsLeft;
        public float AutoReviveAt, SoulbloomUntil, ReviveProgress, DownedAt, EliminatedAt;
        public Vector3 SoulbloomPosition;
        public RiftSoulbloom Bloom;
        public string Label => IsHuman ? "P" + (Slot + 1) : "宿敌";
        public string HeroName => RiftRules.HeroName(Hero);
        public string DeviceName => IsHuman && Input != null ? LocalInput.PartyDeviceName(Binding) : "AI";
    }

    public sealed class RiftSeat
    {
        public InputBinding Binding;
        public HeroKind Hero;
    }
}
