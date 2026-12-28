using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BigBattle
{
    // Diagnostic showcase: three local seats driven through the real CombatInput
    // pipeline by RiftFighterBot plans, normal clock/render/split cameras. It
    // never teleports heroes or scripts damage; tunables shorten only the first
    // storm grace & round waves so the 18-second recording shows real pressure.
    [DefaultExecutionOrder(-100)]
    public sealed class RiftCapture : MonoBehaviour
    {
        [Serializable] sealed class Timing { public List<float> seconds=new List<float>(); }
        [Serializable] sealed class Summary { public string result,format; public int round,frames,kills,spawned; public float seconds; public List<string> errors=new List<string>(); }
        GameRoot world;RiftRun rift;readonly List<RiftFighterBot> brains=new List<RiftFighterBot>();string output;float draftWait;Summary summary=new Summary();
        public void Setup(GameRoot game){world=game;}
        void Log(string text,string stack,LogType type){if(type==LogType.Error || type==LogType.Exception)summary.errors.Add(text+"\n"+stack);}
        void Update()
        {
            if(rift==null || world.Rift!=rift)return;
            if(rift.Phase==RiftPhase.Draft)
            {
                draftWait+=Time.unscaledDeltaTime;
                foreach(var p in rift.Humans)if(p.Input!=null){p.Input.Injected=true;p.Input.InjectedFrame=default(CombatInput);}
                if(draftWait>=.7f)
                {
                    draftWait=0;
                    foreach(var p in rift.Humans){if(p.OfferLocked)continue;p.OfferSelection=0;rift.ConfirmDraft(p);}
                }
                return;
            }
            draftWait=0;
            if(rift.Phase!=RiftPhase.Combat || rift.Finished)return;
            for(int i=0;i<rift.Humans.Count && i<brains.Count;i++)
            {
                var p=rift.Humans[i];if(p.Input==null)continue;p.Input.Injected=true;p.Input.InjectedFrame=brains[i].Plan();
            }
        }
        IEnumerator Start()
        {
            while(!UnityEngine.Rendering.SplashScreen.isFinished)yield return null;
            Application.logMessageReceived+=Log;
            output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Artifacts/RiftPreview"));Directory.CreateDirectory(output);
            world.Input.Injected=true;
            world.SelectHero(HeroKind.Banana);yield return null;
            rift=world.BeginRift(new[]{HeroKind.Banana,HeroKind.Yueyue,HeroKind.Ali},RiftFormat.Coop);
            if(rift==null){Debug.LogError("RIFT_PREVIEW_FAIL no run");Application.Quit(1);yield break;}
            rift.CoopMinionQuota=new[]{18,12,0};rift.SpawnInterval=.9f;rift.CoopStormGrace=new[]{6f,18f,20f};rift.CoopStormShrink=new[]{16f,36f,40f};rift.CoopStormEnd=new[]{9f,7f,6.5f};rift.CoopStormDps=new[]{3.5f,7f,8f};rift.JadeSpawnInterval=10f;
            foreach(var p in rift.Humans)
            {
                p.Input.Injected=true;p.Input.InjectedFrame=default(CombatInput);
                var brain=p.Actor.gameObject.AddComponent<RiftFighterBot>();brain.Setup(rift,p.Actor,1f);brain.ExternalInput=true;brains.Add(brain);
            }
            // One still of the real opening draft before the diagnostic auto-picks.
            yield return new WaitForSecondsRealtime(.35f);
            yield return new WaitForEndOfFrame();
            var draft=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,"opening-draft.png"),draft.EncodeToPNG());Destroy(draft);
            var timing=new Timing();var frames=new List<Texture2D>();float began=Time.unscaledTime,next=0;int index=0;
            while(rift!=null && world.IsRift && !rift.Finished && Time.unscaledTime-began<18f)
            {
                float now=Time.unscaledTime-began;if(now<next){yield return null;continue;}
                yield return new WaitForEndOfFrame();frames.Add(ScreenCapture.CaptureScreenshotAsTexture());timing.seconds.Add(Time.unscaledTime-began);next=now+1f/10;
            }
            summary.result=world.State.ToString();summary.format=RiftRules.FormatName(rift.Format);summary.round=rift.Round;summary.seconds=Time.unscaledTime-began;summary.spawned=rift.SpawnedMinions;
            int kills=0;foreach(var p in rift.Players)if(p.IsHuman)kills+=p.Kills;summary.kills=kills;
            world.SetPaused(true);
            foreach(var frame in frames){File.WriteAllBytes(Path.Combine(output,"frame"+(index++).ToString("D4")+".png"),frame.EncodeToPNG());Destroy(frame);}
            summary.frames=index;
            File.WriteAllText(Path.Combine(output,"timing.json"),JsonUtility.ToJson(timing));
            File.WriteAllText(Path.Combine(output,"report.json"),JsonUtility.ToJson(summary,true));
            Debug.Log("RIFT_PREVIEW_OK frames="+index+" round="+summary.round+" kills="+summary.kills+" spawned="+summary.spawned+" errors="+summary.errors.Count);
            Application.Quit(summary.errors.Count==0?0:1);
        }
        void OnDestroy(){Application.logMessageReceived-=Log;}
    }
}
