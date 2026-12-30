using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BigBattle
{
    // Real-time showcase capture for ZERO FRONTLINE: hero select turntable, staged 2P co-op fight,
    // final boss round and draft overlay. Writes PNG frames to Artifacts/FrontlinePreview/frames.
    // Run: BigBattle.exe --frontline-preview -screen-fullscreen 0 -screen-width 1600 -screen-height 900
    public sealed class FrontlinePreview : MonoBehaviour
    {
        GameRoot root;string outDir;int frameIndex;int shotIndex;
        IEnumerator Start()
        {
            root=GameRoot.Instance;
            string rootDir=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..",".."));
            outDir=Path.Combine(rootDir,"Artifacts","FrontlinePreview");Directory.CreateDirectory(outDir);
            Directory.CreateDirectory(Path.Combine(outDir,"frames"));Directory.CreateDirectory(Path.Combine(outDir,"stills"));
            yield return new WaitForSecondsRealtime(.5f);
            // 1. Hero select showcase (four heroes on the turntable).
            for(int h=0;h<4;h++)
            {
                while(root.P1HeroIndex!=h){root.CycleP1(1);}
                for(int k=0;k<7;k++){yield return CaptureFrame();yield return new WaitForSecondsRealtime(.1f);}
                yield return CaptureStill("select_"+FrontlineDefs.Heroes[h].CodeName.ToLowerInvariant());
            }
            root.EnterHeroSelect(false);Time.timeScale=1f;yield return null;
            // 2. Staged two-player co-op fight on the control point (AI-driven local heroes).
            root.AutoPlayHumans=true;root.AutoDraft=false;root.ManualSim=false;
            root.DebugStartCustomRun(20260101,HeroId.Falcon,HeroId.Lumen,true,r=>{r.Modifiers=new[]{RoundModifier.SupplyStorm,RoundModifier.EliteHunt,RoundModifier.FinalBoss};},true);
            root.DebugBeginPlaying();
            StageArena(root.Match,false);
            yield return new WaitForSecondsRealtime(.35f);
            for(int k=0;k<68;k++){yield return CaptureFrame();yield return new WaitForSecondsRealtime(.1f);}
            yield return CaptureStill("gameplay_split");
            // 3. Final boss showcase.
            root.EnterHeroSelect(false);Time.timeScale=1f;yield return null;
            root.AutoPlayHumans=true;root.ManualSim=false;
            root.DebugStartCustomRun(20260102,HeroId.Falcon,HeroId.Lumen,true,r=>{r.Modifiers=new[]{RoundModifier.Storm,RoundModifier.SupplyStorm,RoundModifier.FinalBoss};r.RoundIndex=2;},true);
            root.DebugBeginPlaying();
            var bm=root.Match;StageArena(bm,true);
            yield return new WaitForSecondsRealtime(.35f);
            for(int k=0;k<42;k++){yield return CaptureFrame();yield return new WaitForSecondsRealtime(.1f);}
            yield return CaptureStill("boss_fight");
            // 4. Roguelike draft overlay.
            root.DebugEnterDraft();
            root.AutoDraft=false;
            yield return new WaitForSecondsRealtime(.3f);
            for(int k=0;k<10;k++){yield return CaptureFrame();yield return new WaitForSecondsRealtime(.1f);}
            yield return CaptureStill("draft");
            root.EnterHeroSelect(false);Time.timeScale=1f;
            File.WriteAllText(Path.Combine(outDir,"summary.txt"),"frames="+frameIndex+"\nstills="+shotIndex+"\ndevice="+SystemInfo.graphicsDeviceName+"\napi="+SystemInfo.graphicsDeviceType+"\n");
            yield return new WaitForSecondsRealtime(.2f);
            Application.Quit(0);
        }
        void StageArena(ControlMatch m,bool boss)
        {
            if(m==null)return;
            var p1=m.Humans[0];var p2=m.Humans.Length>1?m.Humans[1]:null;
            if(p1!=null){p1.DebugTeleport(-2.4f,-8.5f,0f);p1.DebugSetUlt(100f);}
            if(p2!=null){p2.DebugTeleport(2.2f,-6.8f,0f);p2.DebugSetUlt(100f);}
            for(int i=0;i<m.BlueTeam.Count;i++)
            {
                var a=m.BlueTeam[i];if(a==p1||a==p2)continue;
                float x=-4.5f+i*2.2f,z=-4.2f+(i%2)*1.8f;a.DebugTeleport(x,z,0f);a.DebugSetUlt(i%2==0?85f:40f);
            }
            for(int i=0;i<m.RedTeam.Count;i++)
            {
                var a=m.RedTeam[i];
                if(a.IsBoss){a.DebugTeleport(0f,3.6f,180f);continue;}
                float x=-4.6f+i*2.3f,z=1.2f+(i%2)*1.8f;a.DebugTeleport(x,z,180f);a.DebugSetUlt(i==1?80f:35f);
            }
            for(int i=0;i<m.Actors.Count;i++)m.Actors[i].InvulnerableUntil=0f;
            m.SpawnPickup(PickupType.Medkit,new Vector3(-6.5f,0,-2.5f));
            m.SpawnPickup(PickupType.Rage,new Vector3(6.2f,0,-1.5f));
            m.SpawnPickup(PickupType.UltCore,new Vector3(0.5f,0,-9.2f));
        }
        IEnumerator CaptureFrame()
        {
            yield return new WaitForEndOfFrame();
            var tex=ScreenCapture.CaptureScreenshotAsTexture();if(tex==null)yield break;
            File.WriteAllBytes(Path.Combine(outDir,"frames",string.Format("frame_{0:D3}.png",frameIndex)),tex.EncodeToPNG());
            frameIndex++;Destroy(tex);
        }
        IEnumerator CaptureStill(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex=ScreenCapture.CaptureScreenshotAsTexture();if(tex==null)yield break;
            File.WriteAllBytes(Path.Combine(outDir,"stills",name+".png"),tex.EncodeToPNG());
            shotIndex++;Destroy(tex);
        }
    }
}
