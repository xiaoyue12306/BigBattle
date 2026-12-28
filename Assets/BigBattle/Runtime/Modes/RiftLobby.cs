using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // Couch lobby: P1 keeps the current device; extra players claim Xbox slots
    // (A / Start) or the second keyboard layout (numpad Enter). Up to five seats.
    public sealed class RiftLobby
    {
        public readonly List<RiftPlayer> Players = new List<RiftPlayer>();
        public GameRoot World { get; private set; }
        public RiftFormat Format { get; private set; } = RiftFormat.Coop;
        public float Countdown { get; private set; } = -1f;
        public string Tip { get; private set; } = "";
        readonly float[] lastMoveX = new float[RiftRules.MaxPlayers];
        readonly ushort[] xPrevious = new ushort[4];

        public RiftLobby(GameRoot game) { World = game; }

        static bool IsCombat(HeroKind kind) => kind == HeroKind.Banana || kind == HeroKind.Yueyue || kind == HeroKind.Ali;

        public void Open(List<RiftSeat> seeds = null, RiftFormat format = RiftFormat.Coop)
        {
            Players.Clear(); Format = format; Countdown = -1f; Tip = "";
            InputBinding? fixedBinding = seeds != null && seeds.Count > 0 ? (InputBinding?)seeds[0].Binding : null;
            World.Input.ConfigureForParty(fixedBinding);
            var p1 = new RiftPlayer { Slot = 0, Team = 0, IsHuman = true, Input = World.Input, Binding = World.Input.Binding, Color = RiftRules.PlayerColors[0] };
            p1.Hero = seeds != null && seeds.Count > 0 && IsCombat(seeds[0].Hero) ? seeds[0].Hero : (IsCombat(World.SelectedHero) ? World.SelectedHero : HeroKind.Banana);
            Players.Add(p1);
            if (seeds != null) for (int i = 1; i < seeds.Count && Players.Count < RiftRules.MaxPlayers; i++) AddSeat(seeds[i].Binding, seeds[i].Hero, false);
            for (int slot = 0; slot < 4; slot++) { XInput.State state; xPrevious[slot] = XInput.TryRead(slot, out state) ? state.Gamepad.Buttons : (ushort)0; }
            for (int i = 0; i < lastMoveX.Length; i++) lastMoveX[i] = 0;
        }

        public RiftPlayer AddSeat(InputBinding binding, HeroKind hero, bool ready = false)
        {
            if (Players.Count >= RiftRules.MaxPlayers) return null;
            if (binding.Kind == InputKind.Xbox && (binding.DeviceIndex < 0 || binding.DeviceIndex > 3)) return null;
            if (binding.Kind == InputKind.Keyboard && binding.KeyboardLayout != 0 && binding.KeyboardLayout != 1) return null;
            foreach (var p in Players)
                if (p.Binding.Kind == binding.Kind && (binding.Kind == InputKind.Xbox ? p.Binding.DeviceIndex == binding.DeviceIndex : p.Binding.KeyboardLayout == binding.KeyboardLayout)) return null;
            int slot = Players.Count;
            var input = new LocalInput(binding, false);
            if (!IsCombat(hero))
            {
                int baseIndex = System.Array.IndexOf(GameRoot.BattleHeroes, Players[0].Hero);
                hero = GameRoot.BattleHeroes[(Mathf.Max(0, baseIndex) + slot) % 3];
            }
            var player = new RiftPlayer { Slot = slot, Team = slot, IsHuman = true, Input = input, Binding = binding, Hero = hero, Ready = ready, Color = RiftRules.PlayerColors[slot % RiftRules.PlayerColors.Length] };
            Players.Add(player); lastMoveX[slot] = 0;
            return player;
        }

        public bool TryJoin(InputBinding binding)
        {
            if (Players.Count >= RiftRules.MaxPlayers) { Tip = "最多 5 名本地玩家"; return false; }
            var player = AddSeat(binding, HeroKind.Banana);
            if (player == null) { Tip = "该设备已经在队伍中"; return false; }
            Countdown = -1f; Tip = "P" + (player.Slot + 1) + " 已加入 · 左右切换英雄 · 确认准备";
            return true;
        }

        public void Remove(RiftPlayer player)
        {
            if (player == null || player.Slot == 0 || !Players.Contains(player)) return;
            int index = Players.IndexOf(player); player.Ready = false; Players.RemoveAt(index);
            for (int i = index; i < Players.Count; i++)
            {
                Players[i].Slot = i; Players[i].Team = i; Players[i].Color = RiftRules.PlayerColors[i % RiftRules.PlayerColors.Length];
            }
            Countdown = -1f; Tip = "";
        }

        public void CycleHero(RiftPlayer player, int step)
        {
            if (player == null) return;
            int index = System.Array.IndexOf(GameRoot.BattleHeroes, player.Hero);
            player.Hero = GameRoot.BattleHeroes[(index + step + 3) % 3]; player.Ready = false; Countdown = -1f; Tip = "";
        }

        public void RandomizeHero(RiftPlayer player)
        {
            if (player == null) return;
            player.Hero = GameRoot.BattleHeroes[Random.Range(0, 3)]; player.Ready = false; Countdown = -1f; Tip = "";
        }

        public void ToggleFormat()
        {
            Format = Format == RiftFormat.Coop ? RiftFormat.Versus : RiftFormat.Coop;
            foreach (var p in Players) p.Ready = false;
            Countdown = -1f; Tip = "";
        }

        public void SetReady(RiftPlayer player, bool ready) { if (player != null) player.Ready = ready; }

        public bool AllReady
        {
            get
            {
                if (Players.Count == 0) return false;
                foreach (var p in Players) if (!p.Ready) return false;
                return true;
            }
        }

        public List<RiftSeat> Seats()
        {
            var seats = new List<RiftSeat>();
            foreach (var p in Players) seats.Add(new RiftSeat { Binding = p.Binding, Hero = p.Hero });
            return seats;
        }

        void PollJoins()
        {
            for (int slot = 0; slot < 4; slot++)
            {
                XInput.State state; bool connected = XInput.TryRead(slot, out state); ushort buttons = connected ? state.Gamepad.Buttons : (ushort)0;
                bool claimedByPrimary = World.Input.Binding.Kind == InputKind.Xbox && World.Input.Binding.DeviceIndex == slot;
                bool pressed = (buttons & (XInput.A | XInput.Start)) != 0 && (xPrevious[slot] & (XInput.A | XInput.Start)) == 0;
                if (!claimedByPrimary && connected && pressed) TryJoin(new InputBinding { Kind = InputKind.Xbox, DeviceIndex = slot });
                xPrevious[slot] = buttons;
            }
            bool keyboard0 = false, keyboard1 = false;
            foreach (var p in Players) if (p.Binding.Kind == InputKind.Keyboard) { if (p.Binding.KeyboardLayout == 0) keyboard0 = true; else keyboard1 = true; }
            if (!keyboard0 && Input.GetKeyDown(KeyCode.Space)) TryJoin(new InputBinding { Kind = InputKind.Keyboard, KeyboardLayout = 0 });
            if (!keyboard1 && Input.GetKeyDown(KeyCode.KeypadEnter)) TryJoin(new InputBinding { Kind = InputKind.Keyboard, KeyboardLayout = 1 });
        }

        public void Tick()
        {
            if (World == null) return;
            PollJoins();
            for (int i = Players.Count - 1; i >= 0; i--)
            {
                if (i >= Players.Count) continue;
                var p = Players[i]; if (p.Input == null) continue;
                var frame = p.Input.Read();
                if (i == 0 && frame.Pause) { World.CancelRiftLobby(); return; }
                if (i > 0 && frame.Back) { Remove(p); continue; }
                if (frame.Confirm) p.Ready = !p.Ready;
                if (frame.MenuStep != 0) CycleHero(p, frame.MenuStep);
                float x = frame.Move.x;
                if (Mathf.Abs(x) > .6f && Mathf.Abs(lastMoveX[i]) <= .6f) CycleHero(p, x > 0 ? 1 : -1);
                lastMoveX[i] = x;
                if (frame.Reroll) RandomizeHero(p);
                if (i == 0 && frame.PracticeCharge) ToggleFormat();
            }
            if (AllReady)
            {
                if (Countdown < 0) Countdown = 1.15f;
                Countdown -= Time.unscaledDeltaTime;
                if (Countdown <= 0f)
                {
                    var seats = Seats(); var format = Format; Countdown = -1f;
                    World.LaunchRift(seats, format); return;
                }
            }
            else Countdown = -1f;
        }
    }
}
