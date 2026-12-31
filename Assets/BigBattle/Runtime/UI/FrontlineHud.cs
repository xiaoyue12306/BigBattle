using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // All ZERO FRONTLINE IMGUI screens: hero select gallery, split-screen in-match HUD
    // (crosshair/hitmarkers, health/abilities/ult, radar, objective, roster, kill feed, world markers),
    // pause, roguelike augment draft, results.
    public sealed class FrontlineHud : MonoBehaviour
    {
        GameRoot root;
        static readonly Color Glass=new Color(.035f,.06f,.105f,.84f),GlassSoft=new Color(.035f,.06f,.105f,.68f),LineCol=new Color(1,1,1,.16f);
        Texture2D radialTex;

        public void Bind(GameRoot r){root=r;}
        Color HeroColor(HeroDef d)=>Color.Lerp(d.Secondary,d.Primary,.25f);
        Color TeamCol(Team t)=>FrontlineDefs.TeamColor(t);

        void OnGUI()
        {
            if(root==null)return;
            var saved=GUI.matrix;var savedColor=GUI.color;
            try
            {
                switch(root.Phase)
                {
                    case GamePhase.HeroSelect:DrawHeroSelect();break;
                    case GamePhase.Draft:DrawDraft();break;
                    case GamePhase.Results:DrawResults();break;
                    default:
                        if(root.Match!=null)
                        {
                            int humans=root.Run.LocalHumanCount();
                            for(int i=0;i<humans&&i<2;i++)
                            {
                                var cam=i==0?root.Cam1:root.Cam2;if(cam==null||!cam.gameObject.activeSelf||root.Match.Humans[i]==null)continue;
                                DrawPlayerHud(i,cam,root.Match.Humans[i]);
                            }
                            if(root.Paused)DrawPause();
                            else if(root.Phase==GamePhase.Countdown)DrawCountdown();
                            else if(root.Phase==GamePhase.RoundOver)DrawRoundOver();
                        }
                        break;
                }
            }
            catch(System.Exception e){if(Time.frameCount%120==0)Debug.LogWarning("[FrontlineHud] "+e.Message);}
            GUI.matrix=saved;GUI.color=savedColor;
        }
        void BeginCanvas(float x,float y,float scale,float w,float h)
        {
            GUI.matrix=Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.identity,new Vector3(scale,scale,1));
        }
        void BeginOverlay(float dim)
        {
            GUI.matrix=Matrix4x4.identity;
            UiKit.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.02f,.035f,.07f,dim));
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            float ox=(Screen.width-1600f*scale)*.5f,oy=(Screen.height-900f*scale)*.5f;
            BeginCanvas(ox,oy,scale,1600,900);
        }
        void RotFill(Rect r,float deg,Color c)
        {
            var m=GUI.matrix;Vector2 p=r.center;GUIUtility.RotateAroundPivot(deg,p);UiKit.Fill(r,c);GUI.matrix=m;
        }
        static string FormatTime(float seconds)
        {
            int s=Mathf.Max(0,Mathf.CeilToInt(seconds));return (s/60).ToString("00")+":"+(s%60).ToString("00");
        }

        // ================= HERO SELECT =================
        void DrawHeroSelect()
        {
            GUI.matrix=Matrix4x4.identity;
            // Left readability veil.
            float vw=Screen.width,vh=Screen.height;
            UiKit.Fill(new Rect(0,0,440f/1600f*vw,vh),new Color(.025f,.045f,.085f,.66f));
            float scale=Mathf.Min(vw/1600f,vh/900f);float ox=(vw-1600f*scale)*.5f,oy=(vh-900f*scale)*.5f;
            // Full-bleed vignette top/bottom for UI contrast.
            UiKit.Fill(new Rect(0,0,vw,vh*.06f),new Color(.01f,.02f,.04f,.5f));
            UiKit.Fill(new Rect(0,vh*.94f,vw,vh*.06f),new Color(.01f,.02f,.04f,.45f));
            BeginCanvas(ox,oy,scale,1600,900);
            // Brand block.
            UiKit.Fill(new Rect(36,30,6,66),UiKit.Orange);
            UiKit.Label(new Rect(54,26,420,22),"BIGBATTLE // ZERO FRONTLINE",17,new Color(.85f,.9f,.97f,.92f),TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(52,46,460,46),"零度前线 · 冰渊行动",38,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold,true);
            UiKit.Label(new Rect(54,92,440,22),"写实英雄射击 × 肉鸽三选一 × 本地同屏双人",15,new Color(.78f,.86f,.95f),TextAnchor.MiddleLeft,FontStyle.Normal);
            // Patch / seed chip top right.
            UiKit.Panel(new Rect(460,26,300,40),GlassSoft,12f,LineCol,1f);
            UiKit.Rounded(new Rect(472,37,8,18),4,UiKit.Orange);
            UiKit.Label(new Rect(488,26,264,40),"v1.4.0 · 本地 1–2 人分屏 · 5v5 占点肉鸽",13,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
            // Hero cards.
            for(int i=0;i<4;i++)
            {
                var def=FrontlineDefs.Heroes[i];
                bool sel=i==root.P1HeroIndex;
                bool p2sel=root.P2Joined&&i==root.P2HeroIndex;
                var r=new Rect(36,148+i*132,368,120);
                Color primary=def.Primary,secondary=def.Secondary,accent=def.Accent;
                Color cardFill=sel?new Color(.95f,.965f,.975f,.96f):new Color(.04f,.07f,.12f,.78f);
                Color cardEdge=sel?UiKit.Orange:(p2sel?UiKit.Cyan:new Color(1,1,1,.14f));
                UiKit.Panel(r,cardFill,14f,cardEdge,sel?2.5f:1.2f,true);
                if(sel)UiKit.Rounded(new Rect(r.x+2,r.y+12,6,r.height-24),3,UiKit.Orange);
                UiKit.Emblem(new Rect(r.x+18,r.y+22,76,76),def.Glyph,Color.Lerp(secondary,Color.black,.18f),accent,34);
                Color nameCol=sel?UiKit.Ink:Color.white;
                Color subCol=sel?new Color(.25f,.31f,.4f):new Color(.68f,.77f,.88f);
                UiKit.Label(new Rect(r.x+108,r.y+12,160,38),def.Name,29,nameCol,TextAnchor.MiddleLeft,FontStyle.Bold);
                UiKit.Label(new Rect(r.x+108,r.y+48,190,22),def.CodeName,16,sel?new Color(.35f,.42f,.52f):new Color(.72f,.82f,.94f),TextAnchor.MiddleLeft,FontStyle.Bold);
                Color roleBg=sel?Color.Lerp(secondary,Color.black,.12f):Color.Lerp(secondary,Color.black,.25f);
                UiKit.Chip(new Rect(r.x+230,r.y+16,78,24),def.Role,roleBg,Color.white,14);
                UiKit.Label(new Rect(r.x+108,r.y+72,250,18),def.RoleEn+" · 生命 "+((int)def.MaxHealth+((int)def.MaxArmor>0?" + 护甲 "+(int)def.MaxArmor:"")),13,subCol,TextAnchor.MiddleLeft,FontStyle.Normal);
                UiKit.Label(new Rect(r.x+108,r.y+92,250,18),def.Tagline,12,sel?new Color(.32f,.39f,.48f):new Color(.6f,.69f,.8f),TextAnchor.MiddleLeft,FontStyle.Normal);
                if(sel)UiKit.Chip(new Rect(r.xMax-58,r.y+10,44,22),"P1",UiKit.Orange,Color.white,12);
                else if(p2sel)UiKit.Chip(new Rect(r.xMax-58,r.y+10,44,22),"P2",new Color(.16f,.62f,.9f),Color.white,12);
            }
            // Controls & party panel bottom-left.
            var cp=new Rect(36,684,368,186);
            UiKit.Panel(cp,Glass,14f,LineCol,1f);
            UiKit.Label(new Rect(cp.x+16,cp.y+10,180,20),"本地小队 / PARTY",13,UiKit.Orange,TextAnchor.MiddleLeft,FontStyle.Bold);
            // P1 row.
            UiKit.KeyCap(new Rect(cp.x+16,cp.y+38,56,28),"P1",UiKit.Orange,Color.white,15);
            UiKit.Label(new Rect(cp.x+80,cp.y+36,150,22),"输入: "+root.P1Input.DeviceLabel,14,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.KeyCap(new Rect(cp.x+286,cp.y+39,66,26),"Tab",new Color(1,1,1,.14f),Color.white,13);
            UiKit.Label(new Rect(cp.x+80,cp.y+58,200,18),root.P1Ready?"● 已准备就绪":"A/D 或 ←→ 选择英雄 · Enter 准备",13,root.P1Ready?new Color(.4f,1f,.7f):new Color(.72f,.8f,.92f),TextAnchor.MiddleLeft,FontStyle.Normal);
            UiKit.Fill(new Rect(cp.x+16,cp.y+84,cp.width-32,1),LineCol);
            // P2 row.
            UiKit.KeyCap(new Rect(cp.x+16,cp.y+96,56,28),"P2",root.P2Joined?UiKit.Cyan:new Color(1,1,1,.14f),root.P2Joined?Color.white:new Color(.7f,.78f,.88f),15);
            if(!root.P2Joined)
            {
                UiKit.Label(new Rect(cp.x+80,cp.y+94,270,22),"等待加入",14,new Color(.85f,.9f,.96f),TextAnchor.MiddleLeft,FontStyle.Bold);
                UiKit.Wrap(new Rect(cp.x+16,cp.y+130,336,48),"连接 Xbox 手柄按 A，或按小键盘 0 以键盘 2 加入。分屏协力 5v5，共享同一个肉鸽行动。",13,new Color(.7f,.8f,.93f),TextAnchor.UpperLeft,FontStyle.Normal);
            }
            else
            {
                UiKit.Label(new Rect(cp.x+80,cp.y+94,220,22),FrontlineDefs.Heroes[root.P2HeroIndex].Name+" · "+root.P2Input.DeviceLabel,14,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
                UiKit.Wrap(new Rect(cp.x+80,cp.y+116,278,28),root.P2Ready?"● 已准备就绪":"←→ 选英雄 · A / 小键盘0 准备 · Back / ÷ 切设备",11,root.P2Ready?new Color(.4f,1f,.7f):new Color(.72f,.8f,.92f),TextAnchor.UpperLeft,FontStyle.Normal);
                UiKit.Wrap(new Rect(cp.x+16,cp.y+146,336,34),"P2 将使用同一队伍协力作战，并获得独立的三选一强化与返魂魂灯。",12,new Color(.63f,.73f,.86f),TextAnchor.UpperLeft,FontStyle.Normal);
            }
            // Right detail panel.
            var def1=FrontlineDefs.Heroes[root.P1HeroIndex];
            var dp=new Rect(1140,36,424,836);
            UiKit.Panel(dp,new Color(.03f,.052f,.095f,.88f),16f,new Color(1,1,1,.16f),1.4f,true);
            UiKit.Rounded(new Rect(dp.x+22,dp.y+20,5,16),2,UiKit.Orange);
            UiKit.Label(new Rect(dp.x+34,dp.y+16,200,22),"英雄档案 / HERO DOSSIER",13,UiKit.Orange,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(dp.x+22,dp.y+42,300,58),def1.Name,46,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold,true);
            UiKit.Label(new Rect(dp.x+178,dp.y+62,220,28),def1.CodeName,22,new Color(.66f,.79f,.93f),TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Chip(new Rect(dp.x+22,dp.y+106,74,26),def1.Role,Color.Lerp(def1.Secondary,Color.black,.1f),Color.white,15);
            UiKit.Label(new Rect(dp.x+100,dp.y+106,312,26),def1.RoleEn+" · "+def1.Tagline,12,def1.Accent,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Wrap(new Rect(dp.x+22,dp.y+144,380,74),def1.Description,15,new Color(.84f,.89f,.95f),TextAnchor.UpperLeft,FontStyle.Normal);
            UiKit.Fill(new Rect(dp.x+22,dp.y+226,380,1),LineCol);
            UiKit.Label(new Rect(dp.x+22,dp.y+236,220,20),"技能模组 / ABILITIES",12,new Color(.6f,.72f,.86f),TextAnchor.MiddleLeft,FontStyle.Bold);
            DrawAbilityRow(dp.x+22,dp.y+254,380,"左键",def1.WeaponName,def1.WeaponDesc,def1.Accent);
            DrawAbilityRow(dp.x+22,dp.y+318,380,"Shift",def1.Ability1.Name,def1.Ability1.Description,def1.Accent);
            DrawAbilityRow(dp.x+22,dp.y+382,380,"E",def1.Ability2.Name,def1.Ability2.Description,def1.Accent);
            DrawAbilityRow(dp.x+22,dp.y+446,380,"Q",def1.Ultimate.Name,def1.Ultimate.Description,UiKit.Orange);
            // Stats row.
            var st=new Rect(dp.x+22,dp.y+520,380,66);
            UiKit.Panel(st,new Color(1,1,1,.055f),10f,new Color(1,1,1,.1f),1f,false);
            DrawStat(st.x+10,st.y+10,"生命",((int)def1.MaxHealth).ToString());
            DrawStat(st.x+104,st.y+10,"护甲",((int)def1.MaxArmor).ToString());
            DrawStat(st.x+198,st.y+10,"移速",def1.Speed.ToString("0.0"));
            DrawStat(st.x+296,st.y+10,"定位",def1.Role);
            // Hero selector dots.
            for(int i=0;i<4;i++)
            {
                float a=i==root.P1HeroIndex?1f:.32f;
                UiKit.Fill(new Rect(dp.x+22+i*66,dp.y+598,54,4),Color.Lerp(new Color(.6f,.7f,.82f),UiKit.Orange,a));
            }
            // Control summary & roguelike brief.
            UiKit.Wrap(new Rect(dp.x+22,dp.y+610,380,42),"操作: "+DeviceControlSummary(root.P1Input.Kind),12,new Color(.72f,.82f,.93f),TextAnchor.UpperLeft,FontStyle.Normal);
            UiKit.Wrap(new Rect(dp.x+22,dp.y+658,380,44),"肉鸽行动：3 个战区 · 战后三选一强化 · 空投补给 · 魂灯返魂 · 暗域收缩 · 终局首领",12,new Color(.62f,.73f,.86f),TextAnchor.UpperLeft,FontStyle.Normal);
            // Start banner.
            bool bothReady=root.P1Ready&&(!root.P2Joined||root.P2Ready);
            var startR=new Rect(dp.x+22,dp.y+744,380,66);
            Color startFill=bothReady?UiKit.Orange:new Color(1,1,1,.09f);
            UiKit.Panel(startR,startFill,12f,bothReady?new Color(1f,.85f,.55f):LineCol,1.5f,false);
            if(bothReady)UiKit.Label(startR,"小队集结完毕 · 进入第一战区",22,new Color(.08f,.1f,.14f),TextAnchor.MiddleCenter,FontStyle.Bold);
            else
            {
                string txt=!root.P1Ready?"P1 按 Enter / 空格 / 手柄 A 准备":"等待 P2 准备（A / 小键盘 0）";
                UiKit.Label(new Rect(startR.x,startR.y+8,startR.width,24),txt,17,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
                UiKit.Label(new Rect(startR.x,startR.y+34,startR.width,22),"1 人即刻出发 · 2 人加入后自动分屏协力",13,new Color(.72f,.82f,.93f),TextAnchor.MiddleCenter,FontStyle.Normal);
            }
            // Notice.
            if(!string.IsNullOrEmpty(root.NoticeText)&&Time.unscaledTime<root.NoticeUntil)
                UiKit.Chip(new Rect(640,74,400,32),root.NoticeText,new Color(.05f,.09f,.15f,.88f),UiKit.Orange,15);
        }
        void DrawAbilityRow(float x,float y,float w,string key,string name,string desc,Color accent)
        {
            var bg=new Rect(x,y,w,60);
            UiKit.Rounded(bg,9,new Color(1,1,1,.045f));
            UiKit.KeyCap(new Rect(x+8,y+13,56,28),key,accent,new Color(.06f,.08f,.12f),14);
            UiKit.Label(new Rect(x+74,y+3,w-80,24),name,18,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Wrap(new Rect(x+74,y+25,w-84,34),desc,12,new Color(.72f,.81f,.92f),TextAnchor.UpperLeft,FontStyle.Normal);
        }
        void DrawStat(float x,float y,string label,string val)
        {
            UiKit.Label(new Rect(x,y,84,16),label,11,new Color(.58f,.7f,.84f),TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(x,y+17,88,26),val,20,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
        }
        static string DeviceControlSummary(InputKind k)
        {
            if(k==InputKind.Xbox)return "左摇杆移动 · 右摇杆瞄准 · RT 开火 · LT 精准 · A 跳跃 · LB/RB 技能 · Y 终极 · X 装填";
            if(k==InputKind.Keyboard2)return "方向键移动 · 小键盘8/4/6/5 瞄准 · 小键盘0 开火 · . 精准 · 1/2 技能 · 3 终极";
            return "WASD 移动 · 鼠标瞄准 · 左键开火 · 右键精准 · 空格跳跃 · Shift/E 技能 · Q 终极 · R 装填";
        }

        // ================= IN-MATCH HUD =================
        void DrawPlayerHud(int playerIndex,HeroCamera cam,HeroActor actor)
        {
            var m=root.Match;if(m==null||cam==null||cam.Cam==null)return;
            var rect=cam.Cam.rect;
            float ax=rect.x*Screen.width,ay=(1f-rect.y-rect.height)*Screen.height,aw=rect.width*Screen.width,ah=rect.height*Screen.height;
            if(aw<20||ah<20)return;
            float scale=ah/900f;float W=aw/scale,H=900f;bool compact=W<1100f;
            BeginCanvas(ax,ay,scale,W,H);
            // Torn edges for split view separators.
            if(root.Run.P2Joined&&root.Run.LocalHumanCount()==2)
            {
                float divX=playerIndex==0?W-1f:0f;UiKit.Fill(new Rect(divX,0,2,12),new Color(0,0,0,.55f));UiKit.Fill(new Rect(divX,888,2,12),new Color(0,0,0,.55f));
            }
            DrawWorldLabels(playerIndex,cam,actor,W,H,compact);
            // Damage / low health / storm edge feedback.
            Color hpTint=new Color(1f,.18f,.18f,0f);
            if(actor.Alive&&actor.Health/Mathf.Max(1f,actor.MaxHealth)<.35f)hpTint.a=.10f+.07f*Mathf.Sin(Time.unscaledTime*7f);
            if(Time.unscaledTime<m.DamageFlashUntil[playerIndex])hpTint.a=Mathf.Max(hpTint.a,.22f);
            if(hpTint.a>.005f){float e=Mathf.Min(W,H)*.14f;UiKit.Fill(new Rect(0,0,W,e),new Color(1,.1f,.1f,hpTint.a*.7f));UiKit.Fill(new Rect(0,H-e,W,e),new Color(1,.1f,.1f,hpTint.a*.7f));UiKit.Fill(new Rect(0,0,e,H),new Color(1,.1f,.1f,hpTint.a));UiKit.Fill(new Rect(W-e,0,e,H),new Color(1,.1f,.1f,hpTint.a));}
            if(Time.unscaledTime<m.HealFlashUntil[playerIndex]){float e=Mathf.Min(W,H)*.09f;UiKit.Fill(new Rect(0,H-e,W,e),new Color(.25f,1f,.82f,.12f));UiKit.Fill(new Rect(0,0,W,e*.5f),new Color(.25f,1f,.82f,.08f));}
            if(Roguelike.InStorm(actor.Position,m.StormRadius))
            {
                float e=Mathf.Min(W,H)*.13f;float pulse=.16f+.09f*Mathf.Sin(Time.unscaledTime*8f);
                UiKit.Fill(new Rect(0,0,W,e),new Color(.6f,.3f,1f,pulse));UiKit.Fill(new Rect(0,H-e,W,e),new Color(.6f,.3f,1f,pulse));
                UiKit.Fill(new Rect(0,0,e,H),new Color(.6f,.3f,1f,pulse*1.3f));UiKit.Fill(new Rect(W-e,0,e,H),new Color(.6f,.3f,1f,pulse*1.3f));
            }
            // Crosshair.
            if(actor.Alive&&(root.Phase==GamePhase.Playing||root.Phase==GamePhase.Countdown))DrawCrosshair(playerIndex,actor,W,H);
            // Top-left radar.
            float radarSize=compact?136f:188f;DrawRadar(new Rect(14,14,radarSize,radarSize),playerIndex,actor,compact);
            // Top-right roster + kill feed.
            float rosterW=compact?178f:242f;float rosterX=W-14f-rosterW;float feedY=DrawRoster(new Rect(rosterX,14,rosterW,0),actor,compact);
            DrawKillFeed(new Rect(rosterX,feedY+8,rosterW,160),compact);
            // Objective panel.
            float leftBound=14f+radarSize+12f,rightBound=rosterX-12f;
            float objW=Mathf.Min(540f,rightBound-leftBound);float objX=Mathf.Clamp((W-objW)*.5f,leftBound,Mathf.Max(leftBound,rightBound-objW));float objY=14f;
            float objBottom=DrawObjective(new Rect(objX,objY,objW,0),playerIndex,actor,compact);
            // Boss bar & announcement.
            float extraY=objBottom+10;
            if(m.Boss!=null&&m.Boss.Alive)extraY=DrawBossBar(new Rect(objX,extraY,objW,48),m.Boss,compact)+10;
            if(root.Phase==GamePhase.Playing&&!string.IsNullOrEmpty(m.Announcement)&&Time.unscaledTime<m.AnnouncementUntil)
            {
                UiKit.Chip(new Rect(W*.5f-210,extraY,420,32),m.Announcement,new Color(.04f,.065f,.11f,.86f),m.AnnouncementColor,16);
            }
            // Bottom panels.
            float bottomY=H-14f;
            float panelH=compact?94f:104f;
            float healthW=compact?240f:364f;DrawHealthPanel(new Rect(14,bottomY-panelH,healthW,panelH),actor,compact);
            float weaponW=compact?176f:236f;DrawWeaponPanel(new Rect(W-14f-weaponW,bottomY-panelH,weaponW,panelH),actor,compact);
            float clusterW=compact?300f:390f;float clusterX=Mathf.Clamp((W-clusterW)*.5f,14f+healthW+8f,W-14f-weaponW-8f-clusterW);
            DrawAbilityCluster(new Rect(clusterX,bottomY-panelH,clusterW,panelH),playerIndex,actor,compact);
            // Dead overlay.
            if(!actor.Alive&&root.Phase==GamePhase.Playing)DrawDeathCard(playerIndex,actor,W,H,compact);
        }

        void DrawWorldLabels(int playerIndex,HeroCamera cam,HeroActor actor,float W,float H,bool compact)
        {
            var m=root.Match;if(m==null)return;
            Camera c=cam.Cam;
            for(int i=0;i<m.Actors.Count;i++)
            {
                var a=m.Actors[i];if(!a.Alive)continue;
                if(a==actor||a.IsBoss)continue;
                bool ally=a.Team==actor.Team;
                if(!ally&&!(m.Now-a.LastDamagedAt<3.2f)&&Vector3.Distance(a.Position,actor.Position)>22f)continue;
                Vector3 wp=a.Head+Vector3.up*(a.IsBoss?1.3f:.32f);
                Vector3 vp=c.WorldToViewportPoint(wp);if(vp.z<=.2f)continue;
                float x=vp.x*W,y=(1f-vp.y)*H;if(x<-30||x>W+30||y<-20||y>H+10)continue;
                float barW=ally?50f:44f;float dist=Vector3.Distance(a.Position,actor.Position);
                Color tc=TeamCol(a.Team);
                if(ally)
                {
                    if(a.IsHuman)
                    {
                        Color fill=new Color(.03f,.05f,.09f,.62f);
                        UiKit.Rounded(new Rect(x-32,y-36,64,28),6,fill);
                        UiKit.Label(new Rect(x-28,y-34,56,14),a.PlayerIndex==0?"P1":"P2",11,a.PlayerIndex==0?UiKit.Orange:UiKit.Cyan,TextAnchor.MiddleCenter,FontStyle.Bold);
                        UiKit.Bar(new Rect(x-barW*.5f,y-16,barW,5),a.HealthFraction,new Color(0,0,0,.55f),Color.Lerp(tc,Color.white,.4f));
                    }
                    else
                    {
                        UiKit.Bar(new Rect(x-barW*.5f,y-6,barW,4),a.HealthFraction,new Color(.02f,.04f,.07f,.55f),Color.Lerp(tc,Color.white,.25f));
                    }
                }
                else
                {
                    Color fill=new Color(.03f,.05f,.09f,.68f);
                    UiKit.Rounded(new Rect(x-barW*.5f-5,y-30,barW+10,27),5,fill);
                    UiKit.Label(new Rect(x-barW*.5f-4,y-29,barW+8,14),a.Def.Name,10,new Color(1f,.66f,.62f),TextAnchor.MiddleCenter,FontStyle.Bold);
                    UiKit.Bar(new Rect(x-barW*.5f,y-13,barW,5),a.HealthFraction,new Color(0,0,0,.6f),new Color(1f,.34f,.32f));
                    UiKit.Label(new Rect(x-barW*.5f-6,y-46,barW+12,13),Mathf.RoundToInt(dist)+"m",10,new Color(1,1,1,.7f),TextAnchor.MiddleCenter,FontStyle.Normal);
                }
            }
            // Soulblooms and supply drops.
            for(int i=0;i<m.Souls.Count;i++)
            {
                var s=m.Souls[i];if(s.Actor.Alive||s.Actor.Team!=actor.Team)continue;
                Vector3 vp=c.WorldToViewportPoint(s.Pos+Vector3.up*1.7f);if(vp.z<=.2f)continue;
                float x=vp.x*W,y=(1-vp.y)*H;if(x<-40||x>W+40||y<-30||y>H+20)continue;
                float rem=Mathf.Max(0,s.Until-m.Now);float frac=Mathf.Clamp01(s.Actor.ReviveProgress/Roguelike.ReviveTime);
                var rr=new Rect(x-50,y-22,100,42);
                UiKit.Rounded(rr,8,new Color(.03f,.08f,.12f,.82f));UiKit.Rounded(new Rect(rr.x-1,rr.y-1,rr.width+2,rr.height+2),9,new Color(.3f,1f,.85f,.55f));
                UiKit.Label(new Rect(rr.x,rr.y+3,100,18),"返魂 · "+rem.ToString("0.0")+"s",13,new Color(.55f,1f,.9f),TextAnchor.MiddleCenter,FontStyle.Bold);
                UiKit.Bar(new Rect(rr.x+10,rr.y+25,80,6),frac,new Color(0,0,0,.5f),frac>0?new Color(.5f,1f,.85f):new Color(.3f,.6f,.7f));
                UiKit.Label(new Rect(rr.x,rr.y+42,100,14),Mathf.RoundToInt(Vector3.Distance(s.Pos,actor.Position))+"m · 靠近返魂",10,new Color(.82f,.93f,1f),TextAnchor.MiddleCenter,FontStyle.Normal);
            }
            for(int i=0;i<m.Pickups.Count;i++)
            {
                var p=m.Pickups[i];if(p.Age<p.FallTime)continue;
                float pd=Vector3.Distance(p.Pos,actor.Position);if(pd>26f)continue;
                Vector3 vp=c.WorldToViewportPoint(p.Pos+Vector3.up*1.7f);if(vp.z<=.2f)continue;
                float x=vp.x*W,y=(1-vp.y)*H;if(x<-30||x>W+30||y<-20||y>H+10)continue;
                Color pc=Roguelike.PickupColors[(int)p.Type];
                UiKit.Rounded(new Rect(x-38,y-14,76,28),7,new Color(.03f,.055f,.095f,.82f));
                UiKit.Rounded(new Rect(x-36,y-4,8,8),2,pc);
                UiKit.Label(new Rect(x-24,y-14,64,26),Roguelike.PickupNames[(int)p.Type],11,pc,TextAnchor.MiddleLeft,FontStyle.Bold);
                UiKit.Label(new Rect(x-38,y+14,76,14),Mathf.RoundToInt(pd)+"m",10,new Color(1,1,1,.7f),TextAnchor.MiddleCenter,FontStyle.Normal);
            }
        }

        void DrawRadar(Rect r,int playerIndex,HeroActor actor,bool compact)
        {
            var m=root.Match;var map=root.Map;
            UiKit.Panel(r,GlassSoft,12f,LineCol,1f,true);
            float pad=9f;float top=22f;var plot=new Rect(r.x+pad,r.y+top,r.width-pad*2,r.height-top-pad);
            UiKit.Label(new Rect(r.x+12,r.y+4,120,16),"战术雷达",11,new Color(.75f,.84f,.94f),TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(r.xMax-78,r.y+4,68,16),(m.PointOwner==0?"蓝方控制":m.PointOwner==1?"红方控制":"争夺中"),10,m.PointOwner==0?UiKit.Cyan:m.PointOwner==1?UiKit.Red:UiKit.Orange,TextAnchor.MiddleRight,FontStyle.Bold);
            UiKit.Rounded(plot,6,new Color(.02f,.035f,.06f,.7f));
            Vector2 MapPt(Vector3 wp)=>new Vector2(plot.center.x+wp.x*(plot.width/48f),plot.center.y-wp.z*(plot.height/70f));
            // Obstacles.
            for(int i=0;i<map.Obstacles.Count;i++)
            {
                var o=map.Obstacles[i];Vector2 a=MapPt(new Vector3(o.MinX,0,o.MaxZ)),b=MapPt(new Vector3(o.MaxX,0,o.MinZ));
                UiKit.Fill(new Rect(a.x,a.y,Mathf.Max(1.5f,b.x-a.x),Mathf.Max(1.5f,b.y-a.y)),new Color(.8f,.88f,.98f,.2f));
            }
            // Spawn strips.
            UiKit.Fill(new Rect(plot.center.x-plot.width*.28f,plot.yMax-4,plot.width*.56f,2),new Color(.2f,.6f,1f,.6f));
            UiKit.Fill(new Rect(plot.center.x-plot.width*.28f,plot.y+2,plot.width*.56f,2),new Color(1f,.35f,.32f,.6f));
            // Point.
            Vector2 pc=MapPt(Vector3.zero);float pr=FrontlineDefs.PointRadius*(plot.width/48f);
            Color pcol=m.PointOwner==0?UiKit.Cyan:m.PointOwner==1?UiKit.Red:new Color(.85f,.92f,1f,.8f);
            UiKit.Rounded(new Rect(pc.x-pr,pc.y-pr,pr*2,pr*2),pr,pcol.a<1?pcol:new Color(pcol.r,pcol.g,pcol.b,.24f));
            UiKit.Rounded(new Rect(pc.x-3,pc.y-3,6,6),3,Color.white);
            if(m.CaptureTeam>=0&&m.CaptureProgress>.5f){Color cc=m.CaptureTeam==0?UiKit.Cyan:UiKit.Red;UiKit.Rounded(new Rect(pc.x-pr-2,pc.y-pr-2,pr*2+4,pr*2+4),pr+2,new Color(cc.r,cc.g,cc.b,.33f));}
            // Pickups.
            for(int i=0;i<m.Pickups.Count;i++)
            {
                var p=m.Pickups[i];if(p.Age<p.FallTime)continue;Vector2 pp=MapPt(p.Pos);
                UiKit.Rounded(new Rect(pp.x-2.5f,pp.y-2.5f,5,5),2.5f,Roguelike.PickupColors[(int)p.Type]);
            }
            // Souls of allies.
            for(int i=0;i<m.Souls.Count;i++)
            {
                var s=m.Souls[i];if(s.Actor.Alive||s.Actor.Team!=actor.Team)continue;Vector2 pp=MapPt(s.Pos);
                UiKit.Rounded(new Rect(pp.x-4,pp.y-4,8,8),4,new Color(.4f,1f,.85f,.95f));
                UiKit.Rounded(new Rect(pp.x-1.5f,pp.y-1.5f,3,3),1.5f,new Color(.05f,.15f,.15f));
            }
            // Actors.
            for(int i=0;i<m.Actors.Count;i++)
            {
                var a=m.Actors[i];if(!a.Alive)continue;
                bool ally=a.Team==actor.Team;
                if(!ally)
                {
                    float d=Vector3.Distance(a.Position,actor.Position);
                    bool recent=(m.Now-a.LastHitDealtAt<2.2f)||(m.Now-a.LastDamagedAt<3f)||d<17f||a.IsBoss;
                    if(!recent)continue;
                }
                Vector2 ap=MapPt(a.Position);
                float size=a.IsBoss?9f:a==actor?7f:5f;
                Color col=ally?(a==actor?(a.PlayerIndex==0?UiKit.Orange:UiKit.Cyan):new Color(.35f,.72f,1f)):new Color(1f,.35f,.32f);
                if(ally)UiKit.Rounded(new Rect(ap.x-size-1,ap.y-size-1,size*2+2,size*2+2),size+1,new Color(.04f,.07f,.11f,.9f));
                UiKit.Rounded(new Rect(ap.x-size,ap.y-size,size*2,size*2),size,col);
                if(a==actor)UiKit.Rounded(new Rect(ap.x-2,ap.y-2,4,4),2,Color.white);
            }
            UiKit.Rounded(new Rect(plot.x,plot.y,plot.width,plot.height),6,new Color(1,1,1,0));
        }

        float DrawRoster(Rect r,HeroActor viewer,bool compact)
        {
            var m=root.Match;float rowH=compact?24f:28f;float header=22f;float h=header+m.BlueTeam.Count*rowH+8f;r.height=h;
            UiKit.Panel(r,GlassSoft,12f,LineCol,1f,true);
            UiKit.Label(new Rect(r.x+12,r.y+4,120,16),"蓝队 / ALLIES",11,new Color(.62f,.82f,1f),TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(r.xMax-84,r.y+4,72,16),((int)m.ScoreBlue)+" : "+((int)m.ScoreRed),11,Color.white,TextAnchor.MiddleRight,FontStyle.Bold);
            for(int i=0;i<m.BlueTeam.Count;i++)
            {
                var a=m.BlueTeam[i];float y=r.y+header+i*rowH;
                bool me=a==viewer;
                if(me)UiKit.Rounded(new Rect(r.x+5,y-1,r.width-10,rowH-2),6,new Color(1,1,1,.09f));
                // Local player stripe.
                if(a.IsHuman)UiKit.Fill(new Rect(r.x+6,y+3,3,rowH-8),a.PlayerIndex==0?UiKit.Orange:UiKit.Cyan);
                var def=a.Def;
                UiKit.Emblem(new Rect(r.x+12,y+2,rowH-6,rowH-6),def.Glyph,Color.Lerp(def.Secondary,Color.black,.15f),a.Alive?def.Accent:new Color(.45f,.5f,.56f),compact?12:14);
                string nm=a.IsHuman?(a.PlayerIndex==0?(compact?"P1 "+def.Name:"P1 · "+def.Name):(compact?"P2 "+def.Name:"P2 · "+def.Name)):def.Name;
                Color nc=a.Alive?(me?Color.white:new Color(.9f,.94f,.98f)):new Color(.55f,.6f,.68f);
                UiKit.Label(new Rect(r.x+12+rowH-2,y-1,r.width-rowH-48,rowH),nm,compact?12:13,nc,TextAnchor.MiddleLeft,FontStyle.Bold);
                if(a.Alive)UiKit.Bar(new Rect(r.xMax-40,y+rowH*.5f-3,30,6),a.HealthFraction,new Color(0,0,0,.5f),a.HealthFraction<.35f?UiKit.Orange:new Color(.35f,.72f,1f));
                else UiKit.Label(new Rect(r.xMax-48,y-1,42,rowH),Mathf.Max(0,Mathf.CeilToInt(a.RespawnAt-m.Now))+"s",11,new Color(1f,.55f,.5f),TextAnchor.MiddleRight,FontStyle.Bold);
            }
            return r.yMax;
        }
        void DrawKillFeed(Rect r,bool compact)
        {
            var m=root.Match;float y=r.y;int count=0;
            for(int i=0;i<m.Feed.Count&&count<4;i++)
            {
                var f=m.Feed[i];float age=Time.unscaledTime-f.Time;if(age>5.5f)continue;
                float a=Mathf.Clamp01(1f-(age-4f)/1.5f);
                var row=new Rect(r.x,y,r.width,24);
                UiKit.Rounded(row,6,new Color(.025f,.045f,.08f,.7f*a));
                UiKit.Label(new Rect(r.x+8,y,72,24),f.Killer,compact?11:12,new Color(f.KillerColor.r,f.KillerColor.g,f.KillerColor.b,a),TextAnchor.MiddleLeft,FontStyle.Bold);
                UiKit.Label(new Rect(r.x+r.width*.5f-14,y,28,24),"▶",compact?11:10,new Color(1,.62f,.12f,a),TextAnchor.MiddleCenter,FontStyle.Bold);
                UiKit.Label(new Rect(r.xMax-84,y,76,24),f.Victim,compact?11:12,new Color(f.VictimColor.r,f.VictimColor.g,f.VictimColor.b,a),TextAnchor.MiddleRight,FontStyle.Bold);
                y+=27;count++;
            }
        }
        float DrawObjective(Rect r,int playerIndex,HeroActor actor,bool compact)
        {
            var m=root.Match;r.height=compact?88f:92f;
            Color own=m.PointOwner==0?UiKit.Cyan:m.PointOwner==1?UiKit.Red:new Color(.8f,.88f,1f,.7f);
            UiKit.Panel(r,Glass,14f,new Color(own.r,own.g,own.b,.35f),1.3f,true);
            var mod=m.ModDef;
            string modName=mod!=null?mod.Name:"标准部署";
            UiKit.Label(new Rect(r.x+14,r.y+5,compact?220:280,22),"战区 "+(root.Run.RoundIndex+1)+"/3 · "+modName,compact?13:15,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
            string timerTxt=m.Overtime?("加时 "+m.OvertimeElapsed.ToString("0.0")+"s"):(FormatTime(m.RoundElapsed)+" / "+FormatTime(FrontlineDefs.RoundTimeLimit));
            UiKit.Label(new Rect(r.xMax-132,r.y+5,118,22),timerTxt,12,m.Overtime?UiKit.Orange:new Color(.8f,.86f,.94f),TextAnchor.MiddleRight,FontStyle.Bold);
            float emblemSize=compact?36f:40f;
            var emRect=new Rect(r.center.x-emblemSize*.5f,r.y+28f,emblemSize,emblemSize);
            float barW=(r.width-emblemSize-56f)*.5f;
            var lb=new Rect(r.x+14,r.y+44,barW,11);var rb=new Rect(r.xMax-14-barW,r.y+44,barW,11);
            UiKit.Label(new Rect(lb.x,r.y+26,barW,16),"蓝队 "+(int)m.ScoreBlue+"%",compact?11:12,new Color(.7f,.88f,1f),TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(rb.x,r.y+26,barW,16),"红队 "+(int)m.ScoreRed+"%",compact?11:12,new Color(1f,.72f,.7f),TextAnchor.MiddleRight,FontStyle.Bold);
            UiKit.Bar(lb,m.ScoreBlue/100f,new Color(0,0,0,.5f),UiKit.Cyan);
            UiKit.Bar(rb,m.ScoreRed/100f,new Color(0,0,0,.5f),UiKit.Red);
            Color ebg=m.PointOwner==0?new Color(.1f,.42f,.85f):m.PointOwner==1?new Color(.82f,.24f,.22f):new Color(.12f,.18f,.28f);
            UiKit.Emblem(emRect,"A",ebg,Color.white,compact?20:22);
            string status;Color sc;
            if(m.Overtime){status=(m.CaptureTeam==0?"蓝队":"红队")+"加时占领中 "+(int)m.CaptureProgress+"%！";sc=m.CaptureTeam==0?UiKit.Cyan:new Color(1f,.58f,.55f);}
            else if(m.BlueOnPoint>0&&m.RedOnPoint>0){status="争夺中！";sc=UiKit.Orange;}
            else if(m.CaptureTeam>=0&&m.CaptureProgress>0.5f){status=(m.CaptureTeam==0?"蓝队":"红队")+"正在占领 "+(int)m.CaptureProgress+"%";sc=TeamCol((Team)m.CaptureTeam);}
            else if(m.PointOwner==0){status="蓝队控制核心 · 控制度上升中";sc=UiKit.Cyan;}
            else if(m.PointOwner==1){status="红队控制核心 · 夺回目标点！";sc=new Color(1f,.58f,.55f);}
            else status="前往核心点占领 A";sc=new Color(.88f,.93f,1f);
            UiKit.Label(new Rect(r.x,r.yMax-21,r.width,17),status,compact?11:12,sc,TextAnchor.MiddleCenter,FontStyle.Bold);
            if(m.CaptureTeam>=0&&m.CaptureProgress>0f)
            {
                float cw=Mathf.Min(140f,r.width*.28f);Color cc=TeamCol((Team)m.CaptureTeam);
                UiKit.Bar(new Rect(r.center.x-cw*.5f,r.yMax-4,cw,3),m.CaptureProgress/100f,new Color(0,0,0,.5f),cc);
            }
            float bottom=r.yMax;
            if(mod!=null&&mod.StormStart>=0f&&m.StormRadius<40f)
            {
                bool inside=Roguelike.InStorm(actor.Position,m.StormRadius);
                string stxt=inside?"⚠ 暗域侵蚀！立刻返回安全区":"暗域收缩中 · 安全半径 "+Mathf.RoundToInt(m.StormRadius)+"m";
                Color stc=inside?(Mathf.FloorToInt(Time.unscaledTime*4f)%2==0?new Color(1f,.45f,.4f):new Color(1f,.8f,.6f)):new Color(.8f,.72f,1f);
                UiKit.Chip(new Rect(r.center.x-150,bottom+6,300,24),stxt,new Color(.08f,.06f,.16f,.82f),stc,13);
                bottom+=34;
            }
            return bottom;
        }
        float DrawBossBar(Rect r,HeroActor boss,bool compact)
        {
            r.height=44;UiKit.Panel(r,new Color(.06f,.05f,.09f,.86f),10f,new Color(.45f,.85f,1f,.5f),1.2f,true);
            UiKit.Label(new Rect(r.x+12,r.y+4,200,18),"冰渊巨像 · WARDEN"+(boss.Health<boss.MaxHealth*.4f?" · 狂暴":""),compact?12:13,new Color(.75f,.92f,1f),TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(r.xMax-100,r.y+4,88,18),Mathf.CeilToInt(boss.PoolTotal)+" / "+(int)(boss.MaxHealth+boss.MaxArmor),11,new Color(.85f,.9f,1f),TextAnchor.MiddleRight,FontStyle.Bold);
            var bar=new Rect(r.x+12,r.y+25,r.width-24,10);UiKit.Fill(bar,new Color(0,0,0,.55f));
            float total=Mathf.Max(1f,boss.MaxHealth+boss.MaxArmor);
            float hw=bar.width*(boss.Health/total),aw=bar.width*(boss.Armor/total);
            UiKit.Fill(new Rect(bar.x,bar.y,hw,bar.height),new Color(1f,.38f,.34f));
            UiKit.Fill(new Rect(bar.x+hw,bar.y,aw,bar.height),new Color(.55f,.85f,1f));
            if(boss.Overshield>0)UiKit.Fill(new Rect(bar.x,bar.y-2,bar.width*Mathf.Clamp01(boss.Overshield/total),2),new Color(.6f,.95f,1f));
            return r.yMax;
        }

        void DrawHealthPanel(Rect r,HeroActor actor,bool compact)
        {
            UiKit.Panel(r,Glass,14f,LineCol,1.2f,true);
            var def=actor.Def;
            float emb=compact?62f:74f;
            UiKit.Emblem(new Rect(r.x+12,r.y+(r.height-emb)*.5f,emb,emb),def.Glyph,Color.Lerp(def.Secondary,Color.black,.15f),def.Accent,compact?24:28);
            float tx=r.x+12+emb+10;float tw=r.xMax-tx-12;
            string title=(actor.IsHuman?(actor.PlayerIndex==0?"P1":"P2")+" · ":"")+def.Name;
            UiKit.Label(new Rect(tx,r.y+8,tw,24),title,compact?16:18,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(tx,r.y+30,tw,16),def.Role+" · "+def.RoleEn,compact?10:11,new Color(.64f,.76f,.9f),TextAnchor.MiddleLeft,FontStyle.Bold);
            float barY=r.y+r.height-(compact?34f:38f);float barH=compact?14f:16f;
            float total=Mathf.Max(1f,actor.MaxHealth+actor.MaxArmor);
            var bar=new Rect(tx,barY,tw,barH);
            UiKit.Fill(bar,new Color(0,0,0,.55f));
            float hw=tw*Mathf.Clamp01(actor.Health/total);float aw=tw*Mathf.Clamp01(actor.Armor/total);
            bool low=actor.Health/Mathf.Max(1f,actor.MaxHealth)<.35f;
            Color hcol=low?new Color(1f,.48f,.32f):new Color(.94f,.97f,1f);
            UiKit.Fill(new Rect(bar.x,bar.y,hw,barH),hcol);
            if(aw>.5f)UiKit.Fill(new Rect(bar.x+hw,bar.y,aw,barH),new Color(.62f,.8f,1f));
            // tiny segment marks every 100.
            for(float s=100f;s<total;s+=100f)UiKit.Fill(new Rect(bar.x+tw*(s/total)-.5f,bar.y,1,barH),new Color(0,0,0,.35f));
            if(actor.Overshield>0)
            {
                float ow=tw*Mathf.Clamp01(actor.Overshield/total);
                UiKit.Fill(new Rect(bar.x,bar.y-5,Mathf.Max(3,ow),4),new Color(.45f,.9f,1f));
            }
            string hpText=Mathf.CeilToInt(actor.Health)+" / "+(int)actor.MaxHealth;
            if(actor.MaxArmor>0)hpText+="  +  "+(int)Mathf.CeilToInt(actor.Armor)+" 护甲";
            if(actor.Overshield>0)hpText+="  +  "+(int)Mathf.CeilToInt(actor.Overshield)+" 护盾";
            UiKit.Label(new Rect(tx,barY-18,tw,16),hpText,compact?11:12,new Color(.86f,.92f,1f),TextAnchor.MiddleRight,FontStyle.Bold);
            // Active status buffs tiny row.
            string st="";
            if(actor.IsBoss)st="首领";
            if(actor.Now<actor.InvulnerableUntil)st+=(st.Length>0?" · ":"")+"保护";
            if(actor.UltActive&&actor.HeroId==HeroId.Vesper)st+=(st.Length>0?" · ":"")+"无敌";
            if(actor.Deflecting)st+=(st.Length>0?" · ":"")+"护刃";
            if(st.Length>0)UiKit.Label(new Rect(tx,r.y+r.height-(compact?50f:56f),tw,15),st,10,UiKit.Teal,TextAnchor.MiddleLeft,FontStyle.Bold);
        }

        void DrawWeaponPanel(Rect r,HeroActor actor,bool compact)
        {
            UiKit.Panel(r,Glass,14f,LineCol,1.2f,true);
            var def=actor.Def;var kind=root.P1Input!=null?(actor.IsHuman&&actor.PlayerIndex==1?root.P2Input.Kind:root.P1Input.Kind):InputKind.KeyboardMouse;
            UiKit.Label(new Rect(r.x+12,r.y+8,r.width-24,18),def.WeaponName,compact?11:12,new Color(.68f,.8f,.93f),TextAnchor.MiddleLeft,FontStyle.Bold);
            if(def.Beam)
            {
                float ef=actor.EnergyFraction;
                UiKit.Label(new Rect(r.x+12,r.y+24,r.width-24,42),(int)Mathf.Round(ef*100)+"%",compact?30:36,ef<.2f?UiKit.Orange:Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
                UiKit.Bar(new Rect(r.x+12,r.y+r.height-24,r.width-24,9),ef,new Color(0,0,0,.5f),ef<.2f?UiKit.Orange:new Color(.3f,1f,.82f));
                UiKit.Label(new Rect(r.x+r.width-80,r.y+38,68,20),"生物能量",10,new Color(.66f,.78f,.9f),TextAnchor.MiddleRight,FontStyle.Bold);
            }
            else
            {
                bool low=actor.Ammo<=Mathf.Max(1,actor.MaxAmmoNow/5);
                string ammo=actor.Ammo.ToString()+" / "+actor.MaxAmmoNow;
                UiKit.Label(new Rect(r.x+12,r.y+24,r.width-24,44),ammo,compact?28:36,low?UiKit.Orange:Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
                string rk=kind==InputKind.Xbox?"X 装填":kind==InputKind.Keyboard2?"+ 装填":"R 装填";
                UiKit.Label(new Rect(r.x+r.width-94,r.y+r.height-26,84,18),rk,11,new Color(.7f,.8f,.93f),TextAnchor.MiddleRight,FontStyle.Bold);
                if(actor.ReloadingNow)UiKit.Bar(new Rect(r.x+12,r.y+r.height-22,r.width-100,7),actor.ReloadFraction01,new Color(0,0,0,.5f),UiKit.Orange);
                else UiKit.Bar(new Rect(r.x+12,r.y+r.height-22,r.width-100,7),actor.Ammo/(float)Mathf.Max(1,actor.MaxAmmoNow),new Color(0,0,0,.5f),new Color(.7f,.8f,.95f));
            }
        }

        void DrawAbilityCluster(Rect r,int playerIndex,HeroActor actor,bool compact)
        {
            var m=root.Match;if(m==null)return;
            var def=actor.Def;var kind=(actor.IsHuman&&actor.PlayerIndex==1&&root.P2Input!=null)?root.P2Input.Kind:root.P1Input.Kind;
            string k1=kind==InputKind.Xbox?"LB":kind==InputKind.Keyboard2?(compact?"小1":"小键盘1"):"Shift";
            string k2=kind==InputKind.Xbox?"RB":kind==InputKind.Keyboard2?(compact?"小2":"小键盘2"):"E";
            string kq=kind==InputKind.Xbox?"Y":kind==InputKind.Keyboard2?(compact?"小3":"小键盘3"):"Q";
            float gap=compact?8f:10f;float cw=(r.width-gap*2f)/3f;
            DrawAbilityCard(new Rect(r.x,r.y,cw,r.height),k1,def.Ability1.Name,actor.Cooldown1ReadyAt-actor.Now,Roguelike.Cooldown(def.Ability1.Cooldown,m.ModDef,actor.HasPerk(AugId.CooldownEngine)?1:0),def.Accent,compact,false);
            DrawAbilityCard(new Rect(r.x+cw+gap,r.y,cw,r.height),k2,def.Ability2.Name,actor.Cooldown2ReadyAt-actor.Now,Roguelike.Cooldown(def.Ability2.Cooldown,m.ModDef,actor.HasPerk(AugId.CooldownEngine)?1:0),def.Accent,compact,false);
            DrawUltCard(new Rect(r.x+(cw+gap)*2f,r.y,cw,r.height),kq,def.Ultimate.Name,actor,compact);
        }
        void DrawAbilityCard(Rect r,string key,string name,float remaining,float total,Color accent,bool compact,bool ult)
        {
            bool ready=remaining<=0f;
            UiKit.Panel(r,Glass,12f,ready?new Color(accent.r,accent.g,accent.b,.4f):LineCol,1.1f,true);
            UiKit.KeyCap(new Rect(r.x+8,r.y+8,compact?38:44,24),key,ready?new Color(.92f,.95f,.98f):new Color(.45f,.5f,.58f),ready?new Color(.06f,.08f,.12f):new Color(.8f,.85f,.9f),compact?11:12);
            UiKit.Label(new Rect(r.x+8,r.y+36,r.width-14,18),name,compact?12:13,ready?Color.white:new Color(.68f,.76f,.86f),TextAnchor.MiddleLeft,FontStyle.Bold);
            if(ready)
            {
                UiKit.Fill(new Rect(r.x+10,r.yMax-10,r.width-20,3),accent);
                UiKit.Label(new Rect(r.x+8,r.y+56,r.width-14,20),"就绪",compact?11:12,accent,TextAnchor.MiddleLeft,FontStyle.Bold);
            }
            else
            {
                float frac=Mathf.Clamp01(remaining/Mathf.Max(.1f,total));
                UiKit.Fill(new Rect(r.x+8,r.yMax-16,r.width-16,6),new Color(0,0,0,.55f));
                UiKit.Fill(new Rect(r.x+8,r.yMax-16,(r.width-16)*(1f-frac),6),new Color(.75f,.82f,.9f,.65f));
                UiKit.Label(new Rect(r.x+8,r.y+54,r.width-14,24),remaining.ToString("0.0")+"s",compact?16:18,new Color(.92f,.95f,.98f),TextAnchor.MiddleLeft,FontStyle.Bold);
            }
        }
        void DrawUltCard(Rect r,string key,string name,HeroActor actor,bool compact)
        {
            float pct=Mathf.Clamp01(actor.UltimateCharge/Mathf.Max(1f,actor.UltThresholdNow));bool ready=actor.UltReady;
            Color edge=ready?UiKit.Orange:new Color(1,1,1,.16f);
            UiKit.Panel(r,ready?new Color(.16f,.1f,.04f,.88f):Glass,12f,edge,ready?1.8f:1.1f,true);
            UiKit.KeyCap(new Rect(r.x+8,r.y+8,compact?38:44,24),key,ready?UiKit.Orange:new Color(.5f,.56f,.64f),ready?new Color(.08f,.08f,.1f):new Color(.85f,.9f,.95f),compact?11:12);
            UiKit.Label(new Rect(r.x+8,r.y+36,r.width-14,18),name,compact?12:13,ready?UiKit.Orange:new Color(.75f,.82f,.9f),TextAnchor.MiddleLeft,FontStyle.Bold);
            if(ready)UiKit.Label(new Rect(r.x+8,r.y+56,r.width-14,22),"终极就绪!",compact?14:15,UiKit.Orange,TextAnchor.MiddleLeft,FontStyle.Bold);
            else UiKit.Label(new Rect(r.x+8,r.y+54,r.width-14,24),Mathf.FloorToInt(pct*100)+"%",compact?16:18,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Bar(new Rect(r.x+8,r.yMax-12,r.width-16,5),ready?1f:pct,new Color(0,0,0,.55f),ready?UiKit.Orange:new Color(.9f,.95f,1f,.85f));
        }

        void DrawCrosshair(int playerIndex,HeroActor actor,float W,float H)
        {
            var m=root.Match;float cx=W*.5f,cy=H*.5f;
            Color c=new Color(1,1,1,.94f);Color shadow=new Color(0,0,0,.45f);
            float spread=actor.SpreadNow;bool firing=actor.IsMoving;
            float gap=6f+spread*4.2f+(firing?2.5f:0f);
            switch(actor.HeroId)
            {
                case HeroId.Falcon:
                    FilledTick(cx,cy,gap,7,c);
                    UiKit.Fill(new Rect(cx-2,cy-2,4,4),c);
                    break;
                case HeroId.Bulwark:
                    gap=10f+spread*3.2f;
                    for(int i=0;i<4;i++){float a=i*90f*Mathf.Deg2Rad;float ox=Mathf.Cos(a),oy=Mathf.Sin(a);RotFill(new Rect(cx+ox*(gap+10)-3,cy+oy*(gap+10)-1.3f,6,2.6f),i*90f,c);}
                    UiKit.Fill(new Rect(cx-2,cy-2,4,4),c);
                    break;
                case HeroId.Lumen:
                    Color lc=new Color(.5f,1f,.88f,.95f);
                    DrawRing(cx,cy,11f,lc,2f);
                    UiKit.Fill(new Rect(cx-1.8f,cy-1.8f,3.6f,3.6f),lc);
                    break;
                case HeroId.Vesper:
                    gap=5f+spread*4f;
                    UiKit.Fill(new Rect(cx-gap-8,cy-1.2f,8,2.4f),c);UiKit.Fill(new Rect(cx+gap,cy-1.2f,8,2.4f),c);
                    UiKit.Fill(new Rect(cx-1.2f,cy-gap-6,2.4f,6),c);
                    UiKit.Fill(new Rect(cx-2,cy-2,4,4),new Color(.5f,.95f,1f,.95f));
                    break;
            }
            // Reload progress under reticle.
            if(actor.ReloadingNow)
            {
                UiKit.Bar(new Rect(cx-62,cy+42,124,6),actor.ReloadFraction01,new Color(0,0,0,.55f),UiKit.Orange);
                UiKit.Label(new Rect(cx-80,cy+50,160,20),"装填中",13,new Color(.95f,.97f,1f),TextAnchor.MiddleCenter,FontStyle.Bold,true);
            }
            else if(actor.HeroId==HeroId.Lumen&&actor.EnergyFraction<=.2f)
            {
                UiKit.Label(new Rect(cx-90,cy+40,180,20),"生物能量不足",13,UiKit.Orange,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            }
            // Hit marker.
            var hm=m.Hitmarkers[playerIndex];
            if(hm.Time>0f)
            {
                float age=m.Now-hm.Time;
                if(age>=0f&&age<.3f)
                {
                    float k=1f-age/.3f;Color hc=hm.Kill?new Color(1f,.45f,.32f,k):hm.Crit?new Color(1f,.85f,.4f,k):new Color(1,1,1,k*.95f);
                    float g=hm.Kill?9f:8f,len=hm.Kill?9f:7f;
                    for(int s=0;s<4;s++){float signX=(s%2==0?1:-1),signY=(s<2?1:-1);RotFill(new Rect(cx+signX*g-len*.5f,cy+signY*g-1.2f,len,2.4f),signX*signY*45f,hc);}
                }
            }
            // Incoming damage direction arc (v1.4.0).
            float dmgAge=m.Now-actor.LastDamagedAt;
            if(actor.Alive&&actor.LastAttacker!=null&&dmgAge>=0f&&dmgAge<.75f)
            {
                var heroCam=playerIndex==1&&root.Cam2!=null&&root.Cam2.gameObject.activeSelf?root.Cam2:root.Cam1;
                float camYaw=heroCam!=null&&heroCam.Cam!=null?heroCam.Cam.transform.eulerAngles.y:actor.AimYaw;
                Vector3 toAtt=actor.LastAttacker.Position-actor.Position;
                float worldAng=Mathf.Atan2(toAtt.x,toAtt.z)*Mathf.Rad2Deg;
                float rel=Mathf.DeltaAngle(camYaw,worldAng);
                float alpha=Mathf.Clamp01(1f-dmgAge/.75f)*.9f;float rad=88f;
                for(int k=-2;k<=2;k++)
                {
                    float ang=(rel+k*7f)*Mathf.Deg2Rad;
                    float px=cx+Mathf.Sin(ang)*rad,py=cy-Mathf.Cos(ang)*rad;
                    RotFill(new Rect(px-9,py-2.2f,18,4.4f),-(rel+k*7f),new Color(1f,.3f,.26f,alpha));
                }
            }
        }
        static void FilledTick(float cx,float cy,float gap,float len,Color c)
        {
            UiKit.Fill(new Rect(cx-gap-len-1,cy-2.2f,len+2,4.4f),new Color(0,0,0,.4f));UiKit.Fill(new Rect(cx+gap-1,cy-2.2f,len+2,4.4f),new Color(0,0,0,.4f));
            UiKit.Fill(new Rect(cx-gap-len,cy-1.2f,len,2.4f),c);UiKit.Fill(new Rect(cx+gap,cy-1.2f,len,2.4f),c);
            UiKit.Fill(new Rect(cx-1.2f,cy-gap-len,len,1),new Color(0,0,0,0));
        }
        void DrawRing(float cx,float cy,float radius,Color c,float thickness)
        {
            int seg=20;for(int i=0;i<seg;i++)
            {
                float a=i/(float)seg*Mathf.PI*2;float x=cx+Mathf.Cos(a)*radius,y=cy+Mathf.Sin(a)*radius;
                RotFill(new Rect(x-thickness*.5f,y-thickness*.5f,Mathf.Max(thickness,2.4f),Mathf.Max(thickness,2.4f)),a*Mathf.Rad2Deg+45f,c);
            }
        }

        void DrawDeathCard(int playerIndex,HeroActor actor,float W,float H,bool compact)
        {
            var m=root.Match;float rem=Mathf.Max(0,actor.RespawnAt-m.Now);
            float cw=compact?300f:340f;var r=new Rect(W*.5f-cw*.5f,H*.5f-10,cw,104);
            UiKit.Panel(r,new Color(.04f,.06f,.1f,.88f),14f,new Color(1f,.4f,.35f,.45f),1.4f,true);
            UiKit.Label(new Rect(r.x,r.y+10,r.width,34),"已阵亡",compact?24:28,new Color(1f,.55f,.48f),TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(r.x,r.y+44,r.width,24),"重生倒计时 "+rem.ToString("0.0")+" 秒",compact?15:17,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            if(actor.SoulAvailable&&m.Now<actor.SoulUntil)
            {
                var s=FindSoul(actor);float frac=s!=null?Mathf.Clamp01(actor.ReviveProgress/Roguelike.ReviveTime):0f;
                UiKit.Label(new Rect(r.x,r.y+68,r.width,18),"魂灯尚存 "+Mathf.Max(0,actor.SoulUntil-m.Now).ToString("0.0")+"s · 队友靠近可立即返魂",compact?12:13,new Color(.55f,1f,.88f),TextAnchor.MiddleCenter,FontStyle.Bold);
                UiKit.Bar(new Rect(r.x+50,r.y+92,r.width-100,5),frac,new Color(0,0,0,.5f),new Color(.5f,1f,.85f));
            }
            else UiKit.Label(new Rect(r.x,r.y+72,r.width,18),"魂灯已消散 · 将在出生点重新部署",compact?12:13,new Color(.7f,.8f,.92f),TextAnchor.MiddleCenter,FontStyle.Normal);
        }
        static SoulItem FindSoul(HeroActor actor)
        {
            var list=GameRoot.Instance.Match.Souls;for(int i=0;i<list.Count;i++)if(list[i].Actor==actor)return list[i];return null;
        }

        // ================= GLOBAL IN-MATCH OVERLAYS =================
        void DrawCountdown()
        {
            var m=root.Match;if(m==null)return;
            BeginOverlay(.16f);
            UiKit.Label(new Rect(0,214,1600,34),"战区 "+(root.Run.RoundIndex+1)+" / 3 · "+(m.ModDef!=null?m.ModDef.Name:"标准部署"),26,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            int num=Mathf.Max(1,Mathf.CeilToInt(root.CountdownRemaining));
            UiKit.Label(new Rect(0,250,1600,200),num.ToString(),168,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            UiKit.Label(new Rect(0,452,1600,36),"准备战斗 · 占领核心点 A",28,UiKit.Orange,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            if(m.ModDef!=null)UiKit.Wrap(new Rect(400,500,800,60),m.ModDef.Desc,19,new Color(.9f,.94f,.98f),TextAnchor.UpperCenter,FontStyle.Normal);
            if(Roguelike.TipLines!=null&&Roguelike.TipLines.Length>0)
            {
                string tip=Roguelike.TipLines[Mathf.Abs(root.Run.Seed+root.Run.RoundIndex*13)%Roguelike.TipLines.Length];
                UiKit.Label(new Rect(0,574,1600,26),"小贴士 · "+tip,16,new Color(.72f,.86f,.96f),TextAnchor.MiddleCenter,FontStyle.Normal,true);
            }
            // Key reminders along the bottom.
            string tips="P1: "+DeviceSummaryShort(root.P1Input.Kind)+(root.Run.P2Joined?"    |    P2: "+DeviceSummaryShort(root.P2Input.Kind):"");
            UiKit.Chip(new Rect(260,810,1080,38),tips,new Color(.03f,.055f,.095f,.82f),new Color(.84f,.9f,.97f),15);
        }
        static string DeviceSummaryShort(InputKind k)
        {
            if(k==InputKind.Xbox)return "左摇杆移动 · 右摇杆瞄准 · RT 开火 · LB/RB 技能 · Y 终极";
            if(k==InputKind.Keyboard2)return "方向键移动 · 小键盘瞄准/开火 · 1/2 技能 · 3 终极";
            return "WASD 移动 · 鼠标瞄准 · 左键开火 · Shift/E 技能 · Q 终极";
        }
        void DrawRoundOver()
        {
            var m=root.Match;if(m==null)return;
            bool win=m.BlueWonRound;
            BeginOverlay(.32f);
            var card=new Rect(430,236,740,372);
            UiKit.Panel(card,new Color(.03f,.055f,.1f,.94f),20f,win?new Color(.3f,.78f,1f,.7f):new Color(1f,.4f,.35f,.65f),2f,true);
            UiKit.Label(new Rect(card.x,card.y+30,card.width,26),"ROUND RESULT",16,new Color(.65f,.78f,.92f),TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(card.x,card.y+62,card.width,84),win?"回合胜利":"回合失败",66,win?new Color(.6f,.88f,1f):new Color(1f,.55f,.48f),TextAnchor.MiddleCenter,FontStyle.Bold,true);
            UiKit.Label(new Rect(card.x,card.y+164,card.width,44),Mathf.RoundToInt(m.ScoreBlue)+"  :  "+Mathf.RoundToInt(m.ScoreRed),44,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            string reasonTxt=string.IsNullOrEmpty(m.RoundEndReason)?"控制核心争夺":m.RoundEndReason;
            UiKit.Label(new Rect(card.x,card.y+222,card.width,26),(m.ModDef!=null?m.ModDef.Name:"标准部署")+" · "+reasonTxt+" · "+(win?"蓝队":"红队")+"获胜",17,new Color(.8f,.87f,.95f),TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(card.x,card.y+262,card.width,46),win?(root.Run.RoundIndex>=FrontlineRun.Rounds?"行动成功！冰渊巨像已被击破":"即将进入战后强化三选一"):"小队在战区中失利 · 行动结束",17,win?UiKit.Orange:new Color(1f,.65f,.6f),TextAnchor.MiddleCenter,FontStyle.Bold);
            for(int i=0;i<3;i++)
            {
                Color c=i<root.Run.RoundIndex?new Color(.35f,.75f,1f):new Color(1,1,1,.18f);
                UiKit.Rounded(new Rect(card.x+card.width*.5f-70+i*50,card.y+322,38,7),3.5f,c);
            }
            UiKit.Label(new Rect(0,840,1600,26),"本地小队已暂停在回合结算画面",13,new Color(.7f,.8f,.92f),TextAnchor.MiddleCenter,FontStyle.Normal);
        }
        void DrawPause()
        {
            BeginOverlay(.58f);
            var card=new Rect(520,120,560,670);
            UiKit.Panel(card,new Color(.03f,.052f,.095f,.96f),18f,LineCol,1.5f,true);
            UiKit.Label(new Rect(card.x,card.y+28,card.width,24),"PAUSED / 暂停",15,UiKit.Orange,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(card.x,card.y+56,card.width,54),"行动暂停",42,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            string[] items={"继续战斗","重新开始当前战区","返回英雄选择","音效: "+(root.Sound.Muted?"关闭":"开启"),"退出游戏"};
            for(int i=0;i<items.Length;i++)
            {
                var r=new Rect(card.x+46,card.y+146+i*72,card.width-92,58);bool sel=i==root.PauseIndex;
                UiKit.Rounded(r,12,sel?UiKit.Orange:new Color(1,1,1,.06f));
                if(sel)UiKit.Label(new Rect(r.x+20,r.y,r.width-40,r.height),"▶",18,new Color(.08f,.09f,.12f),TextAnchor.MiddleLeft,FontStyle.Bold);
                UiKit.Label(r,items[i],24,sel?new Color(.07f,.08f,.11f):Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            }
            UiKit.Label(new Rect(card.x,card.y+card.height-74,card.width,24),"W/S 或 ↑↓ 选择 · Enter / 空格 / A 确认 · Esc 继续",14,new Color(.75f,.84f,.94f),TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(card.x,card.y+card.height-46,card.width,22),"战区 "+(root.Run.RoundIndex+1)+"/3 · "+(root.Match!=null&&root.Match.ModDef!=null?root.Match.ModDef.Name:""),13,new Color(.6f,.72f,.86f),TextAnchor.MiddleCenter,FontStyle.Normal);
        }

        // ================= DRAFT (ROGUELIKE 3-CHOICE) =================
        void DrawDraft()
        {
            BeginOverlay(.66f);
            var m=root.Match;
            int roundNum=Mathf.Clamp(root.Run.RoundIndex,0,3); // round just cleared = index-? RecordRound increments on win, so cleared round = RoundIndex
            UiKit.Label(new Rect(0,54,1600,24),"FROSTLINE ROGUELIKE · 战后强化",15,UiKit.Orange,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(0,82,1600,56),"战区肃清 · 三选一强化模组",44,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            string sub="强化将保留至本次行动结束 · 敌方也会同步获得随机强化";
            UiKit.Label(new Rect(0,142,1600,24),sub,16,new Color(.76f,.85f,.95f),TextAnchor.MiddleCenter,FontStyle.Normal);
            bool p2=root.DraftPlayerIndex==1;
            UiKit.Chip(new Rect(690,180,220,34),p2?"P2 选择强化":"P1 选择强化",p2?new Color(.12f,.55f,.85f):UiKit.Orange,Color.white,17);
            if(!string.IsNullOrEmpty(root.LastDraftPickText)&&root.Run.P2Joined&&p2)
                UiKit.Label(new Rect(0,220,1600,22),root.LastDraftPickText,15,new Color(.72f,.95f,.88f),TextAnchor.MiddleCenter,FontStyle.Bold);
            var offer=root.DraftOffer;
            if(offer!=null)
            {
                int count=offer.Count;float cw=360f,ch=430f,gap=24f;float totalW=count*cw+(count-1)*gap;float x0=(1600-totalW)*.5f;float baseY=266f;
                for(int i=0;i<count;i++)
                {
                    var a=offer[i];bool sel=i==Mathf.Clamp(root.DraftChoice,0,count-1);
                    var r=new Rect(x0+i*(cw+gap),baseY+(sel?-14f:0f),cw,ch);
                    Color rc=Roguelike.RarityColors[(int)a.Rarity];
                    Color fill=sel?new Color(.95f,.965f,.975f,.98f):new Color(.035f,.06f,.105f,.9f);
                    Color ink=sel?UiKit.Ink:Color.white;Color subC=sel?new Color(.24f,.3f,.4f):new Color(.7f,.8f,.92f);
                    UiKit.Panel(r,fill,18f,sel?Color.Lerp(rc,Color.white,.15f):new Color(rc.r,rc.g,rc.b,.55f),sel?3f:1.5f,true);
                    UiKit.Rounded(new Rect(r.x+2,r.y+2,r.width-4,10),5,rc);
                    UiKit.Chip(new Rect(r.x+22,r.y+26,88,28),Roguelike.RarityNames[(int)a.Rarity],Color.Lerp(rc,Color.black,.12f),Color.white,15);
                    UiKit.Chip(new Rect(r.x+116,r.y+26,66,28),Roguelike.AugmentTag(a.Id),new Color(rc.r*.28f,rc.g*.28f,rc.b*.28f,.9f),Color.Lerp(rc,Color.white,.45f),14);
                    UiKit.Label(new Rect(r.xMax-78,r.y+26,58,28),p2?"P2":"P1",16,subC,TextAnchor.MiddleRight,FontStyle.Bold);
                    UiKit.Emblem(new Rect(r.center.x-58,r.y+74,116,116),a.Icon,Color.Lerp(rc,Color.black,sel?.35f:.55f),Color.white,48);
                    UiKit.Label(new Rect(r.x+16,r.y+206,r.width-32,44),a.Name,32,ink,TextAnchor.MiddleCenter,FontStyle.Bold);
                    UiKit.Fill(new Rect(r.x+60,r.y+256,r.width-120,1.5f),new Color(ink.r,ink.g,ink.b,.16f));
                    UiKit.Wrap(new Rect(r.x+34,r.y+274,r.width-68,100),a.Desc,19,subC,TextAnchor.UpperCenter,FontStyle.Normal);
                    string hint=sel?(p2?(root.P2Input.Kind==InputKind.Xbox?"A 确认选择":"小键盘0 确认选择"):(root.P1Input.Kind==InputKind.Xbox?"A 确认选择":"Enter 确认选择")):" ";
                    UiKit.Label(new Rect(r.x,r.yMax-44,r.width,24),hint,15,sel?Color.Lerp(rc,Color.black,.25f):subC,TextAnchor.MiddleCenter,FontStyle.Bold);
                    if(sel)UiKit.Label(new Rect(r.x,r.yMax-24,r.width,18),"当前选中",11,sel?new Color(.35f,.42f,.5f):subC,TextAnchor.MiddleCenter,FontStyle.Bold);
                }
                string nav=p2?(root.P2Input.Kind==InputKind.Xbox?"十字键 切换 · A 确认":"小键盘4/6 切换 · 小键盘0 确认"):(root.P1Input.Kind==InputKind.Xbox?"十字键 切换 · A 确认":"A/D 或 ←→ 切换 · Enter 确认");
                UiKit.Label(new Rect(0,728,1600,24),nav,16,new Color(.84f,.9f,.97f),TextAnchor.MiddleCenter,FontStyle.Bold);
                // Owned augments of the drafting player.
                var owned=root.Run.HumanPerks[root.DraftPlayerIndex];
                UiKit.Label(new Rect(0,772,1600,20),"当前持有强化 ("+owned.Count+"):",13,new Color(.62f,.74f,.88f),TextAnchor.MiddleCenter,FontStyle.Bold);
                DrawOwnedChips(owned,808,1600);
            }
        }
        void DrawOwnedChips(List<int> owned,float y,float width)
        {
            if(owned.Count==0){UiKit.Label(new Rect(0,y,width,24),"暂无 · 从本回合开始构筑你的流派",13,new Color(.6f,.7f,.84f),TextAnchor.MiddleCenter,FontStyle.Normal);return;}
            float ch=28,gap=8;int show=Mathf.Min(owned.Count,10);int start=owned.Count-show;
            var names=new List<string>();float total=0;
            for(int i=start;i<owned.Count;i++){var a=Roguelike.Augment(owned[i]);names.Add(a.Name);total+=a.Name.Length*13f+24;if(i<owned.Count-1)total+=gap;}
            float x=(width-total)*.5f;
            for(int i=0;i<show;i++)
            {
                var a=Roguelike.Augment(owned[start+i]);float w=a.Name.Length*13f+24;
                UiKit.Chip(new Rect(x,y,w,ch),a.Name,new Color(Roguelike.RarityColors[(int)a.Rarity].r,Roguelike.RarityColors[(int)a.Rarity].g,Roguelike.RarityColors[(int)a.Rarity].b,.85f),new Color(.05f,.07f,.1f),13);x+=w+gap;
            }
        }

        // ================= RESULTS =================
        void DrawResults()
        {
            BeginOverlay(.72f);
            bool win=root.ResultsWin;var run=root.Run;
            Color theme=win?UiKit.Orange:new Color(1f,.42f,.38f);
            UiKit.Label(new Rect(0,44,1600,24),"OPERATION REPORT · 行动报告",15,theme,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(0,72,1600,84),win?"行动成功":"行动失败",70,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            UiKit.Label(new Rect(0,160,1600,30),win?"冰渊巨像被击破，极地研究站恢复控制。":"小队在战区中失利，本次行动终止。",19,new Color(.82f,.89f,.96f),TextAnchor.MiddleCenter,FontStyle.Normal);
            UiKit.Chip(new Rect(650,202,300,30),"行动编号 #"+run.Seed+" · 通过战区 "+run.RoundsCleared+"/3",new Color(.06f,.1f,.16f,.85f),new Color(.8f,.88f,.96f),14);
            // History.
            var hist=new Rect(180,252,520,420);UiKit.Panel(hist,new Color(.03f,.052f,.09f,.88f),14f,LineCol,1.2f,true);
            UiKit.Label(new Rect(hist.x+20,hist.y+14,300,22),"战区记录",17,UiKit.Orange,TextAnchor.MiddleLeft,FontStyle.Bold);
            for(int i=0;i<3;i++)
            {
                float y=hist.y+52+i*64;var mod=Roguelike.Modifier(run.Modifiers[i]);bool done=i<run.RoundsCleared||(i==run.RoundIndex&&!win&&run.RoundRedScore[i]>0)||run.RoundBlueScore[i]>0||run.RoundRedScore[i]>0;
                UiKit.Rounded(new Rect(hist.x+16,y,hist.width-32,54),9,new Color(1,1,1,.05f));
                UiKit.Emblem(new Rect(hist.x+26,y+9,36,36),(i+1).ToString(),i<run.RoundsCleared?new Color(.2f,.55f,.95f):new Color(.25f,.3f,.38f),Color.white,18);
                UiKit.Label(new Rect(hist.x+74,y+4,300,22),"战区 "+(i+1)+" · "+mod.Name,17,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
                int bs=run.RoundBlueScore[i],rs=run.RoundRedScore[i];
                string res=bs==0&&rs==0?"— · 尚未挑战":(i<run.RoundsCleared?"蓝队胜利":"红队胜利");
                bool ot=run.History.Exists(h=>h.Contains("战区 "+(i+1)+" ·")&&h.Contains("加时"));
                UiKit.Label(new Rect(hist.x+74,y+26,380,20),res+"   蓝 "+bs+" : "+rs+" 红"+(ot?"  · 加时":""),13,bs>rs?new Color(.6f,.85f,1f):new Color(.82f,.86f,.92f),TextAnchor.MiddleLeft,FontStyle.Normal);
            }
            // Stats table.
            var stats=new Rect(724,252,700,420);UiKit.Panel(stats,new Color(.03f,.052f,.09f,.88f),14f,LineCol,1.2f,true);
            UiKit.Label(new Rect(stats.x+20,stats.y+14,300,22),"小队数据",17,UiKit.Orange,TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(stats.x+40,stats.y+52,230,20),"成员",12,new Color(.6f,.72f,.86f),TextAnchor.MiddleLeft,FontStyle.Bold);
            UiKit.Label(new Rect(stats.x+330,stats.y+52,90,20),"击杀 / 阵亡",12,new Color(.6f,.72f,.86f),TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(stats.x+440,stats.y+52,90,20),"造成伤害",12,new Color(.6f,.72f,.86f),TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(stats.x+560,stats.y+52,96,20),"治疗量",12,new Color(.6f,.72f,.86f),TextAnchor.MiddleCenter,FontStyle.Bold);
            int humans=run.LocalHumanCount();
            float[] mvpScore=new float[2];int mvpIdx=-1;float mvpBest=-1f;
            for(int i=0;i<humans;i++)
            {
                mvpScore[i]=run.HumanKills[i]*100f+run.HumanAssists[i]*45f+run.HumanDamage[i]*.5f+run.HumanHealing[i]*.4f+run.HumanObjectiveTime[i]*25f+run.HumanMultikills[i]*80f+run.HumanFirstBloods[i]*30f;
                if(mvpScore[i]>mvpBest){mvpBest=mvpScore[i];mvpIdx=i;}
            }
            for(int i=0;i<humans;i++)
            {
                float y=stats.y+84+i*72;var def=FrontlineDefs.Get(i==0?run.P1Hero:run.P2Hero);
                UiKit.Rounded(new Rect(stats.x+20,y,stats.width-40,64),10,new Color(1,1,1,.055f));
                UiKit.Emblem(new Rect(stats.x+32,y+11,42,42),def.Glyph,Color.Lerp(def.Secondary,Color.black,.15f),def.Accent,20);
                UiKit.Label(new Rect(stats.x+86,y+5,190,24),(i==0?"P1":"P2")+" · "+def.Name,18,Color.white,TextAnchor.MiddleLeft,FontStyle.Bold);
                UiKit.Label(new Rect(stats.x+86,y+27,200,18),def.Role+" · "+(i==0?DeviceName(run.P1Kind):DeviceName(run.P2Kind)),11,new Color(.65f,.77f,.9f),TextAnchor.MiddleLeft,FontStyle.Normal);
                UiKit.Label(new Rect(stats.x+86,y+43,stats.width-120,16),"助攻 "+run.HumanAssists[i]+" · 占点 "+run.HumanObjectiveTime[i].ToString("0.0")+"s · 首杀 "+run.HumanFirstBloods[i]+" · 多杀 "+run.HumanMultikills[i]+" · 最长连杀 "+run.HumanBestStreak[i],11,new Color(.72f,.82f,.94f),TextAnchor.MiddleLeft,FontStyle.Normal);
                UiKit.Label(new Rect(stats.x+310,y+16,130,34),run.HumanKills[i]+" / "+run.HumanDeaths[i],21,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
                UiKit.Label(new Rect(stats.x+430,y+16,110,34),Mathf.RoundToInt(run.HumanDamage[i]).ToString(),21,new Color(1f,.72f,.5f),TextAnchor.MiddleCenter,FontStyle.Bold);
                UiKit.Label(new Rect(stats.x+540,y+16,124,34),Mathf.RoundToInt(run.HumanHealing[i]).ToString(),21,new Color(.55f,1f,.85f),TextAnchor.MiddleCenter,FontStyle.Bold);
                if(i==mvpIdx)UiKit.Chip(new Rect(stats.x+238,y+7,52,22),"MVP",UiKit.Orange,new Color(.07f,.08f,.11f),12);
            }
            // Owned augments summary.
            UiKit.Label(new Rect(stats.x+22,stats.y+250,300,20),"最终强化构筑",13,new Color(.62f,.74f,.88f),TextAnchor.MiddleLeft,FontStyle.Bold);
            float yy=stats.y+280;
            for(int p=0;p<humans;p++)
            {
                var owned=run.HumanPerks[p];var def=FrontlineDefs.Get(p==0?run.P1Hero:run.P2Hero);
                string line=(p==0?"P1 ":"P2 ")+def.Name+": ";
                if(owned.Count==0)line+="无强化";
                else{for(int k=0;k<owned.Count;k++){if(k>0)line+=" · ";line+=Roguelike.Augment(owned[k]).Name;}}
                if(owned.Count>0&&line.Length>42)line=line.Substring(0,41)+"…";
                UiKit.Label(new Rect(stats.x+22,yy,stats.width-44,24),line,14,new Color(.85f,.9f,.97f),TextAnchor.MiddleLeft,FontStyle.Normal);
                yy+=28;
            }
            // Buttons.
            var b1=new Rect(540,720,250,62);UiKit.Panel(b1,UiKit.Orange,12f,new Color(1f,.85f,.55f),1.5f,true);
            UiKit.Label(b1,"Enter / A  返回英雄选择",19,new Color(.07f,.08f,.11f),TextAnchor.MiddleCenter,FontStyle.Bold);
            var b2=new Rect(810,720,250,62);UiKit.Panel(b2,new Color(1,1,1,.09f),12f,LineCol,1.3f,true);
            string rk=run.P1Kind==InputKind.Xbox?"X  相同阵容再来一次":run.P1Kind==InputKind.Keyboard2?"小键盘+  再来一次":"R  相同阵容再来一次";
            UiKit.Label(b2,rk,18,Color.white,TextAnchor.MiddleCenter,FontStyle.Bold);
            UiKit.Label(new Rect(0,808,1600,24),"感谢游玩 BIGBATTLE: ZERO FRONTLINE · 原创写实英雄射击 × 肉鸽 × 多人同屏",14,new Color(.65f,.76f,.9f),TextAnchor.MiddleCenter,FontStyle.Normal);
        }
        static string DeviceName(InputKind k)=>k==InputKind.Xbox?"Xbox 手柄":k==InputKind.Keyboard2?"键盘 2":"键盘 + 鼠标";
    }
}
