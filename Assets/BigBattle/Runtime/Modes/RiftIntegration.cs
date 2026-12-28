using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    public sealed partial class GameRoot
    {
        public RiftRun Rift {get;private set;}
        public RiftLobby RiftLobbyData {get;private set;}
        public bool IsRift=>ActiveMode==MatchMode.Rift && Rift!=null;
        public bool InRiftLobby=>RiftLobbyData!=null;
        GameObject riftMap;

        public void OpenRiftLobby()
        {
            if(PreviewOnly){Fx.Notice("女巫当前为外观预览 · 选择其他英雄进入冰渊劫境");return;}
            if(IsRift)return;
            EnterPractice();
            RiftLobbyData=new RiftLobby(this);RiftLobbyData.Open();
        }
        public void CancelRiftLobby()
        {
            RiftLobbyData=null;Input.ReturnToSolo();EnterPractice();
        }
        public void LaunchRift(List<RiftSeat> seats,RiftFormat format)
        {
            if(seats==null || seats.Count==0 || seats.Count>RiftRules.MaxPlayers)return;
            var members=new List<RiftPlayer>();
            if(RiftLobbyData!=null){foreach(var p in RiftLobbyData.Players)members.Add(p);RiftLobbyData=null;}
            else
            {
                for(int i=0;i<seats.Count;i++)
                {
                    InputBinding binding=seats[i].Binding;LocalInput input=i==0?Input:new LocalInput(binding,false);
                    members.Add(new RiftPlayer{Slot=i,IsHuman=true,Binding=binding,Input=input,Hero=seats[i].Hero,Color=RiftRules.PlayerColors[i%RiftRules.PlayerColors.Length]});
                }
            }
            BeginRift(members,format);
        }
        public RiftRun BeginRift(HeroKind[] heroes,RiftFormat format)
        {
            if(heroes==null || heroes.Length==0)return null;
            Input.ConfigureForParty(null);
            var members=new List<RiftPlayer>();
            for(int i=0;i<heroes.Length && i<RiftRules.MaxPlayers;i++)
            {
                InputBinding binding;LocalInput input;
                if(i==0){binding=Input.Binding;input=Input;}
                else
                {
                    binding=new InputBinding{Kind=InputKind.Keyboard,DeviceIndex=0,KeyboardLayout=1};
                    var extra=new LocalInput(binding,false);extra.Injected=Input.Injected;input=extra;
                }
                members.Add(new RiftPlayer{Slot=i,IsHuman=true,Binding=binding,Input=input,Hero=heroes[i],Color=RiftRules.PlayerColors[i%RiftRules.PlayerColors.Length]});
            }
            return BeginRift(members,format);
        }
        public RiftRun BeginRift(List<RiftPlayer> members,RiftFormat format)
        {
            if(PreviewOnly || members==null || members.Count==0 || members.Count>RiftRules.MaxPlayers)return null;
            var p1=members[0];p1.Hero=p1.Hero==HeroKind.Yueyue?HeroKind.Yueyue:p1.Hero==HeroKind.Ali?HeroKind.Ali:HeroKind.Banana;
            Input.ConfigureForParty(members[0].Binding);
            p1.Input=Input;p1.Binding=Input.Binding;
            if(SelectedHero!=p1.Hero)SelectHero(p1.Hero);else EnterPractice();
            RiftLobbyData=null;MayhemLobby=false;
            PreferredMode=MatchMode.Rift;ActiveMode=MatchMode.Rift;State=SessionState.Battle;
            if(riftMap==null){riftMap=new GameObject("Frostfall Rift frost altar • original geometry");riftMap.transform.SetParent(transform);riftMap.AddComponent<RiftArena>().Build();}
            gardenMap.SetActive(false);if(laneMap!=null)laneMap.SetActive(false);riftMap.SetActive(true);
            var go=new GameObject("Frostfall Rift party run");go.transform.SetParent(transform);
            Rift=go.AddComponent<RiftRun>();Rift.Setup(this,members,format);
            Fx.Notice("冰渊劫境 · "+RiftRules.FormatName(format)+" · 选择劫境赐福");
            return Rift;
        }
        void ClearRift()
        {
            RiftLobbyData=null;bool hadRift=Rift!=null;
            if(Rift!=null){Rift.Shutdown();Rift=null;}
            if(riftMap!=null)riftMap.SetActive(false);
            ActiveMode=MatchMode.Garden;
            if(hadRift)Input.ReturnToSolo();
            if(gardenMap!=null)gardenMap.SetActive(true);
        }
        public void ClearRiftTransients()
        {
            Melee.Clear();
            if(bubbles!=null){bubbles.Clear();bubbles=null;}
            if(Transients!=null)foreach(Transform child in Transients){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            if(Fx!=null)Fx.Clear();
        }
        public void FinishRift(bool victory)
        {
            if(State==SessionState.Victory || State==SessionState.Defeat)return;
            State=victory?SessionState.Victory:SessionState.Defeat;Paused=false;ApplyClock();
            if(Rift!=null)foreach(var p in Rift.Players)if(p.Input!=null)p.Input.StopRumble();
        }
        void ActivateRiftPauseMenu()
        {
            if(Rift==null)return;
            switch(MenuSelection)
            {
                case 0:SetPaused(false);break;
                case 1:EnterPractice();break;
                case 2:Sound.Muted=!Sound.Muted;break;
                case 3:
                    Input.StopRumble();
                    #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
                    #else
                    Application.Quit();
                    #endif
                    break;
            }
        }
        void UpdateRift()
        {
            var rift=Rift;if(rift==null){EnterPractice();return;}
            if(State==SessionState.Victory || State==SessionState.Defeat)
            {
                var result=Input.Read();
                if(result.Confirm){ReopenRiftLobbyFromResult();}
                else if(result.Session){EnterPractice();}
                return;
            }
            if(rift.Phase==RiftPhase.Draft){rift.TickDraftInputs();return;}
            rift.ReadInputs();
            if(Paused)
            {
                var f=rift.Frame(0);
                if(f.Pause){SetPaused(false);return;}
                if(f.MenuStep!=0)MenuSelection=(MenuSelection+f.MenuStep+4)%4;
                if(f.Confirm)ActivateRiftPauseMenu();
                return;
            }
            if(rift.AnyPause()){SetPaused(true);return;}
            rift.TickInputs();
            if(rift.Phase==RiftPhase.Combat && !rift.Finished)BattleSeconds+=Time.deltaTime;
        }
        void ReopenRiftLobbyFromResult()
        {
            if(Rift==null){OpenRiftLobby();return;}
            var seats=Rift.SeatSnapshot();var format=Rift.Format;
            EnterPractice();
            RiftLobbyData=new RiftLobby(this);RiftLobbyData.Open(seats,format);
        }
        public bool IsLocalHuman(Combatant actor)
        {
            if(actor==null)return false;
            if(IsRift && Rift!=null)return actor.PlayerSlot>=0;
            return actor==Player;
        }
        public ArenaCamera CameraFor(Combatant actor)
        {
            if(IsRift && Rift!=null){var p=Rift.LocalPlayerFor(actor);return p!=null?p.Camera:null;}
            return CameraRig;
        }
        public LocalInput InputFor(Combatant actor)
        {
            if(IsRift && Rift!=null){var p=Rift.LocalPlayerFor(actor);return p!=null?p.Input:null;}
            return actor==Player?Input:null;
        }
        public Color TeamColor(int team)
        {
            if(IsRift && Rift!=null)
            {
                if(Rift.Format==RiftFormat.Coop)return team==0?Art.Mint:Art.Coral;
                foreach(var p in Rift.Players)if(p.Team==team)return p.Color;
                return Art.Coral;
            }
            return team==0?Art.Mint:Art.Coral;
        }
    }
}
