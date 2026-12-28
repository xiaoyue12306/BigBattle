using UnityEngine;

namespace BigBattle
{
    // Complete IMGUI front-end for Frostfall Rift: couch lobby, independent
    // per-player augment draft, clipped split-screen HUDs, world labels,
    // minimap, pause menu and run results. No mouse required.
    public sealed class RiftHud : MonoBehaviour
    {
        GameRoot world;
        Font font;
        Texture2D rounded,circle;
        GUIStyle panel,label;
        float scale,offsetX,offsetY;
        const float W=1600,H=900;
        static readonly Color Paper=new Color(.97f,.975f,.96f,.97f);
        static readonly Color Muted=new Color(.56f,.66f,.72f);
        static readonly Color Ink=Art.Ink;
        static readonly Color Ice=new Color(.55f,.88f,1f);
        static readonly Color Deep=new Color(.045f,.075f,.13f,.94f);
        static readonly Color PanelBg=new Color(.075f,.125f,.20f,.95f);
        static readonly Color Gold=new Color(1f,.79f,.2f);
        static readonly Color Rose=new Color(.98f,.42f,.72f);
        static readonly Color Mint=Art.Mint;
        static readonly Color Coral=Art.Coral;

        public void Setup(GameRoot game)
        {
            world=game;
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},24);
            rounded=new Texture2D(32,32,TextureFormat.RGBA32,false);rounded.name="Rift rounded UI";
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float dx=Mathf.Max(0,Mathf.Abs(x-15.5f)-7.5f),dy=Mathf.Max(0,Mathf.Abs(y-15.5f)-7.5f);
                rounded.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(8-Mathf.Sqrt(dx*dx+dy*dy))));
            }
            rounded.Apply();
            circle=new Texture2D(64,64,TextureFormat.RGBA32,false);circle.name="Rift circle UI";circle.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<64;y++)for(int x=0;x<64;x++)
            {
                float d=Vector2.Distance(new Vector2(x+0.5f,y+0.5f),new Vector2(32,32));
                circle.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(31.5f-d)));
            }
            circle.Apply();
            panel=new GUIStyle{border=new RectOffset(12,12,12,12)};panel.normal.background=rounded;
            label=new GUIStyle{font=font,richText=false,wordWrap=false};
        }

        void Box(Rect rect,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(rect.height<24 || rect.width<24){Fill(rect,color);return;}
            GUI.color=color;panel.Draw(rect,GUIContent.none,false,false,false,false);GUI.color=Color.white;
        }
        void Fill(Rect rect,Color color)
        {
            if(Event.current.type!=EventType.Repaint)return;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
        }
        void Disc(Vector2 center,float radius,Color color)
        {
            if(Event.current.type!=EventType.Repaint || radius<=0)return;GUI.color=color;GUI.DrawTexture(new Rect(center.x-radius,center.y-radius,radius*2,radius*2),circle);GUI.color=Color.white;
        }
        // IMGUI has no erase; ring is faked by drawing a disc then dark inner disc.
        void MapRing(Vector2 center,float radius,float thickness,Color color,Color background){Disc(center,radius,color);Disc(center,Mathf.Max(0,radius-thickness),background);}
        void Text(Rect rect,string text,int size,Color color,TextAnchor anchor=TextAnchor.MiddleLeft,bool bold=false,bool wrap=false)
        {
            label.fontSize=size;label.normal.textColor=color;label.alignment=anchor;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;label.wordWrap=wrap;
            GUI.Label(rect,text,label);label.wordWrap=false;
        }
        void ShadowText(Rect rect,string text,int size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter,bool bold=true)
        {
            Text(new Rect(rect.x+1,rect.y+1,rect.width,rect.height),text,size,new Color(0,0,0,.75f),anchor,bold);
            Text(rect,text,size,color,anchor,bold);
        }
        void Canvas()
        {
            scale=Mathf.Min(Screen.width/W,Screen.height/H);offsetX=(Screen.width-W*scale)*.5f;offsetY=(Screen.height-H*scale)*.5f;
            GUI.matrix=Matrix4x4.TRS(new Vector3(offsetX,offsetY,0),Quaternion.identity,new Vector3(scale,scale,1));
        }
        void ResetMatrix(){GUI.matrix=Matrix4x4.identity;}

        void OnGUI()
        {
            if(world==null || panel==null)return;
            if(world.RiftLobbyData!=null){Canvas();DrawLobby(world.RiftLobbyData);ResetMatrix();return;}
            if(!world.IsRift || world.Rift==null)return;
            var rift=world.Rift;
            bool combatView=rift.Phase==RiftPhase.Combat && world.State==SessionState.Battle && !world.Paused;
            if(combatView)
            {
                foreach(var p in rift.Humans)
                {
                    if(p.Camera==null || p.Camera.Camera==null)continue;
                    DrawViewport(p,rift);
                }
            }
            Canvas();
            if(rift.Phase==RiftPhase.Draft)DrawDraft(rift);
            else if(world.State==SessionState.Victory || world.State==SessionState.Defeat)DrawResults(rift);
            else if(world.Paused)DrawPause(rift);
            ResetMatrix();
        }
        void DrawNotice()
        {
            if(Time.unscaledTime>=world.Fx.NoticeUntil || string.IsNullOrEmpty(world.Fx.NoticeText))return;
            float width=Mathf.Min(1000,240+world.Fx.NoticeText.Length*20);
            Box(new Rect((W-width)*.5f,22,width,44),new Color(.05f,.10f,.17f,.92f));
            Text(new Rect((W-width)*.5f+14,22,width-28,44),world.Fx.NoticeText,18,Ice,TextAnchor.MiddleCenter,true);
        }

        // ---------------- Lobby ----------------
        void DrawLobby(RiftLobby lobby)
        {
            Fill(new Rect(0,0,W,H),new Color(.03f,.055f,.10f,.985f));
            Disc(new Vector2(130,90),250,new Color(.16f,.35f,.55f,.14f));Disc(new Vector2(1480,120),230,new Color(.55f,.22f,.48f,.11f));Disc(new Vector2(800,820),420,new Color(.12f,.30f,.46f,.09f));
            Text(new Rect(0,34,W,68),"冰渊劫境",54,new Color(.88f,.96f,1f),TextAnchor.MiddleCenter,true);
            Text(new Rect(0,104,W,32),"本地同屏 1–5 人  ·  英雄联盟式清兵与据点  ×  肉鸽三选一  ×  永劫无间式振刀 / 暗域 / 返魂",20,new Color(.58f,.80f,.94f),TextAnchor.MiddleCenter);
            // Format switch
            float fmtW=760,fmtX=(W-fmtW)*.5f;
            Box(new Rect(fmtX,150,fmtW,58),PanelBg);
            bool coop=lobby.Format==RiftFormat.Coop;
            Box(new Rect(fmtX+8,158,fmtW*.5f-10,42),coop?new Color(.16f,.48f,.55f,.95f):new Color(.1f,.16f,.25f,.8f));
            Box(new Rect(fmtX+fmtW*.5f+2,158,fmtW*.5f-10,42),!coop?new Color(.55f,.24f,.42f,.95f):new Color(.1f,.16f,.25f,.8f));
            Text(new Rect(fmtX+8,158,fmtW*.5f-10,42),"协力渡劫"+(coop?"  ·  当前":""),22,coop?Paper:Muted,TextAnchor.MiddleCenter,true);
            Text(new Rect(fmtX+fmtW*.5f+2,158,fmtW*.5f-10,42),"乱斗夺晶"+(!coop?"  ·  当前":""),22,!coop?Paper:Muted,TextAnchor.MiddleCenter,true);
            Text(new Rect(170,216,1260,28),coop?"1–5 人协力 · 三劫：霜鬼潮 → 劫将 → 霜渊劫主 · 队友靠近返魂花将其唤回 · 魂玉与三选一强化随劫成长":"2–5 人乱斗（单人会自动加入一名 AI 宿敌）· 三局两胜 · 每回合一次自我返魂 · 暗域缩圈 · 魂玉与三选一强化",17,new Color(.72f,.82f,.9f),TextAnchor.MiddleCenter);
            // Five seat cards
            float cardW=284,gap=15,total=cardW*5+gap*4,startX=(W-total)*.5f,cardY=262,cardH=420;
            for(int slot=0;slot<RiftRules.MaxPlayers;slot++)
            {
                float x=startX+slot*(cardW+gap);var p=slot<lobby.Players.Count?lobby.Players[slot]:null;
                if(p==null){DrawEmptySeat(x,cardY,cardW,cardH,slot,lobby);continue;}
                Color color=p.Color;
                Box(new Rect(x-3,cardY-3,cardW+6,cardH+6),p.Ready?Gold:new Color(.22f,.32f,.44f,.9f));
                Box(new Rect(x,cardY,cardW,cardH),new Color(.065f,.11f,.18f,.98f));
                Fill(new Rect(x,cardY,cardW,7),color);
                Box(new Rect(x+12,cardY+18,58,34),color);Text(new Rect(x+12,cardY+18,58,34),"P"+(slot+1),21,Ink,TextAnchor.MiddleCenter,true);
                Text(new Rect(x+80,cardY+19,cardW-92,32),p.Ready?"已准备":"选择英雄",17,p.Ready?Gold:new Color(.7f,.82f,.9f),TextAnchor.MiddleLeft,true);
                string heroName=RiftRules.HeroName(p.Hero);
                Text(new Rect(x+10,cardY+58,cardW-20,46),heroName,34,new Color(.96f,.98f,1f),TextAnchor.MiddleCenter,true);
                string tagline=p.Hero==HeroKind.Banana?"双刃连招 · 拼刀 · 突进":p.Hero==HeroKind.Yueyue?"追魂铁索 · 亡魂 · 万魂魔剑":"泡泡连锁 · 十字爆破";
                Text(new Rect(x+10,cardY+104,cardW-20,24),tagline,15,new Color(.62f,.78f,.9f),TextAnchor.MiddleCenter);
                Text(new Rect(x+10,cardY+136,cardW-20,26),"◀  左右切换  ▶",14,color,TextAnchor.MiddleCenter,true);
                Fill(new Rect(x+18,cardY+170,cardW-36,1),new Color(.35f,.45f,.55f,.5f));
                Text(new Rect(x+16,cardY+180,cardW-32,24),p.DeviceName,15,new Color(.86f,.92f,.97f),TextAnchor.MiddleLeft,true);
                string[] controls=slot==0?PrimaryControls(p):SeatControls(p);
                for(int line=0;line<controls.Length;line++)Text(new Rect(x+16,cardY+208+line*24,cardW-30,22),controls[line],13,new Color(.66f,.77f,.86f),TextAnchor.MiddleLeft);
                Box(new Rect(x+18,cardY+314,cardW-36,44),p.Ready?new Color(.83f,.65f,.16f,.95f):new Color(.15f,.25f,.36f,.95f));
                Text(new Rect(x+18,cardY+314,cardW-36,44),p.Ready?"已准备 · 确认可取消":ReadyPrompt(p),17,p.Ready?Ink:Paper,TextAnchor.MiddleCenter,true);
                Text(new Rect(x+16,cardY+366,cardW-32,22),slot==0?(p.Binding.Kind==InputKind.Xbox?"Y 随机英雄 · 十字左 切换模式":"R 随机英雄 · H 切换模式"):(p.Binding.Kind==InputKind.Xbox?"Y 随机英雄":"小键盘9 随机英雄"),12,new Color(.58f,.7f,.82f),TextAnchor.MiddleCenter);
                Text(new Rect(x+16,cardY+388,cardW-32,22),slot==0?"Esc / Menu 取消并返回练习":(p.Binding.Kind==InputKind.Xbox?"View 离开队伍":p.Binding.KeyboardLayout==1?"小键盘减号 离开队伍":"Backspace 离开队伍"),12,Muted,TextAnchor.MiddleCenter);
            }
            if(!string.IsNullOrEmpty(lobby.Tip))Text(new Rect(240,690,1120,28),lobby.Tip,18,Gold,TextAnchor.MiddleCenter,true);
            if(lobby.Countdown>0)
            {
                Box(new Rect(600,730,400,58),new Color(.09f,.17f,.27f,.97f));
                Text(new Rect(600,730,400,58),"劫境开启  "+Mathf.CeilToInt(lobby.Countdown),28,Gold,TextAnchor.MiddleCenter,true);
            }
            else
            {
                Text(new Rect(120,728,1360,28),lobby.Players.Count==1?"单人也可出发：按 Enter / A 准备，1 秒后开启劫境":"所有玩家准备后自动开启 · 单人协力 / 双人乱斗 / 最多五人同屏",20,new Color(.86f,.92f,.98f),TextAnchor.MiddleCenter,true);
                Text(new Rect(120,768,1360,24),"加入：Xbox 按 A 或 Start  ·  第二键盘（方向键+小键盘）按 小键盘 Enter  ·  P1 用手柄时普通键盘按 空格 加入",16,new Color(.6f,.74f,.86f),TextAnchor.MiddleCenter);
                Text(new Rect(120,798,1360,24),"P1：左右 / 上下切换英雄 · R / Y 随机英雄 · H / 十字键左 切换协力 / 乱斗 · Enter / A 准备 · Esc 取消",16,new Color(.6f,.74f,.86f),TextAnchor.MiddleCenter);
                Text(new Rect(120,838,1360,24),"键位：P1 WASD + J K L 空格 I · 振刀 Q · 飞索 E    ｜    P2 方向键 + 小键盘 1 2 3 0 5 · 振刀 4 · 飞索 6    ｜    Xbox：X A B LB Y · 振刀 RB · 飞索 RT",15,new Color(.5f,.64f,.76f),TextAnchor.MiddleCenter);
            }
        }
        string[] PrimaryControls(RiftPlayer p)
        {
            if(p.Binding.Kind==InputKind.Xbox)return new[]{"左摇杆移动 · X 普攻 · Y 终极","A 突刺 · B 香蕉皮 / 泡泡 · LB 闪避","RB 振刀 · RT 飞索 · Start 暂停"};
            return new[]{"WASD 移动 · J 普攻 · I 终极","K 突刺 · L 香蕉皮 / 泡泡 · 空格 闪避","Q 振刀 · E 飞索 · Esc 暂停"};
        }
        string[] SeatControls(RiftPlayer p)
        {
            if(p.Binding.Kind==InputKind.Xbox)return new[]{"左摇杆移动 · X 普攻 · Y 终极","A 突刺 · B 香蕉皮 / 泡泡 · LB 闪避","RB 振刀 · RT 飞索 · Start 暂停"};
            return new[]{"方向键移动 · 小键盘1 普攻 · 5 终极","小键盘2 突刺 · 3 香蕉皮/泡泡 · 0 闪避","小键盘4 振刀 · 6 飞索 · Esc 暂停"};
        }
        string ReadyPrompt(RiftPlayer p)=>p.Binding.Kind==InputKind.Xbox?"A 准备":p.Binding.KeyboardLayout==1?"小键盘Enter 准备":"Enter 准备";
        string DraftPrompt(RiftPlayer p)=>p.Binding.Kind==InputKind.Xbox?"上下选牌 · Y 刷新("+p.OfferRerolls+") · A 确认":p.Binding.KeyboardLayout==1?"上下选牌 · 9 刷新("+p.OfferRerolls+") · 小键盘Enter 确认":"上下选牌 · R 刷新("+p.OfferRerolls+") · Enter 确认";
        void DrawEmptySeat(float x,float y,float w,float h,int slot,RiftLobby lobby)
        {
            Box(new Rect(x,y,w,h),new Color(.06f,.10f,.16f,.72f));
            Fill(new Rect(x+20,y+22,w-40,2),new Color(.25f,.35f,.46f,.6f));
            Text(new Rect(x,y+46,w,38),"空位 P"+(slot+1),24,new Color(.48f,.6f,.72f),TextAnchor.MiddleCenter,true);
            string hint=slot==1?"Xbox：按 A / Start 加入\n第二键盘：按 小键盘 Enter\n（P1 用手柄时普通键盘按 空格）":"Xbox：按 A / Start 加入\n或 第二键盘按 小键盘 Enter";
            Text(new Rect(x+18,y+128,w-36,90),hint,15,new Color(.5f,.62f,.74f),TextAnchor.MiddleCenter,false,true);
            Text(new Rect(x+12,y+h-58,w-24,30),lobby.Format==RiftFormat.Coop?"随时可加入协力":"乱斗 2 人起 · 最多 5 人",13,new Color(.42f,.55f,.68f),TextAnchor.MiddleCenter);
        }

        // ---------------- Split-screen viewport HUD ----------------
        void DrawViewport(RiftPlayer p,RiftRun rift)
        {
            Camera cam=p.Camera.Camera;Rect pixel=cam.pixelRect;
            float clipX=pixel.x,clipY=Screen.height-(pixel.y+pixel.height),clipW=pixel.width,clipH=pixel.height;
            if(clipX<0){clipW+=clipX;clipX=0;}if(clipY<0){clipH+=clipY;clipY=0;}
            if(clipW<24 || clipH<24)return;
            float viewScale=Mathf.Min(clipH/450f,clipW/640f);if(viewScale<=0)return;
            float vw=clipW/viewScale,vh=clipH/viewScale;
            // Each viewport HUD is laid out entirely inside its own virtual canvas,
            // so an explicit translation+scale matrix is robust without IMGUI groups.
            GUI.matrix=Matrix4x4.TRS(new Vector3(clipX,clipY,0),Quaternion.identity,new Vector3(viewScale,viewScale,1));
            // Viewport divider
            Fill(new Rect(0,0,vw,1.5f),new Color(.02f,.03f,.05f,.9f));Fill(new Rect(0,0,1.5f,vh),new Color(.02f,.03f,.05f,.9f));
            var actor=p.Actor;
            if(actor!=null)
            {
                DrawWorldLabels(p,cam,pixel,viewScale,vw,vh,rift);
                DrawWorldInventory(p,rift,actor,vw,vh);
                bool downed=p.Downed || p.Eliminated || !actor.gameObject.activeInHierarchy || !actor.Alive;
                if(!downed && rift.InStormZone(actor.transform.position))DrawDangerFrame(vw,vh,Rose,.34f,.75f);
                else if(!downed && actor.Health<actor.MaxHealth*.3f)DrawDangerFrame(vw,vh,Coral,.22f,.45f);
                DrawPlayerPanel(p,rift,actor,vw,vh);
                DrawObjectivePanel(p,rift,vw,vh);
                DrawMinimap(p,rift,vw,vh);
                DrawSkillBar(p,rift,actor,vw,vh);
                if(p.Downed || p.Eliminated || !actor.Alive)DrawDownedBanner(p,rift,vw,vh);
                else DrawCombatPrompts(p,rift,actor,vw,vh);
                DrawViewportNotice(vw,vh,rift);
            }
            GUI.matrix=Matrix4x4.identity;
        }
        void DrawViewportNotice(float vw,float vh,RiftRun rift)
        {
            if(Time.unscaledTime>=world.Fx.NoticeUntil || string.IsNullOrEmpty(world.Fx.NoticeText))return;
            float w=Mathf.Min(360,vw*.6f),x=(vw-w)*.5f,y=vh-100f;
            Box(new Rect(x,y,w,24),new Color(.04f,.09f,.15f,.88f));
            Text(new Rect(x+5,y,w-10,24),world.Fx.NoticeText,12,Ice,TextAnchor.MiddleCenter,true);
        }
        void DrawDangerFrame(float vw,float vh,Color color,float thick,float alpha)
        {
            float pulse=.65f+.35f*Mathf.Sin(Time.unscaledTime*7f);color.a=alpha*pulse;
            Fill(new Rect(0,0,vw,thick),color);Fill(new Rect(0,vh-thick,vw,thick),color);Fill(new Rect(0,0,thick,vh),color);Fill(new Rect(vw-thick,0,thick,vh),color);
        }
        void DrawPlayerPanel(RiftPlayer p,RiftRun rift,BananaPlayer actor,float vw,float vh)
        {
            float w=Mathf.Min(250,vw*.56f),x=10,y=10;
            Box(new Rect(x,y,w,64),new Color(.04f,.08f,.14f,.86f));
            Box(new Rect(x+8,y+8,34,34),p.Color);Text(new Rect(x+8,y+8,34,34),"P"+(p.Slot+1),20,Ink,TextAnchor.MiddleCenter,true);
            Text(new Rect(x+48,y+5,w-54,30),"P"+(p.Slot+1)+" · "+actor.HeroName,16,Paper,TextAnchor.MiddleLeft,true);
            float barX=x+10,barW=w-20,barY=y+39,barH=10;
            Fill(new Rect(barX,barY,barW,barH),new Color(.16f,.22f,.28f,.95f));
            float hp=Mathf.Clamp01(actor.Health/Mathf.Max(1,actor.MaxHealth));
            Fill(new Rect(barX,barY,barW*hp,barH),hp>.35f?Mint:Coral);
            float shield=actor.Augments!=null?actor.Augments.Shield:0;
            if(shield>0){float sw=Mathf.Min(barW*(1-hp),barW*shield/Mathf.Max(1,actor.MaxHealth));if(sw>0)Fill(new Rect(barX+barW*hp,barY-2,sw,4),Ice);}
            Text(new Rect(barX,y+47,barW,17),Mathf.CeilToInt(actor.Health)+" / "+Mathf.CeilToInt(actor.MaxHealth),11,Paper,TextAnchor.MiddleLeft,true);
            string resource="";
            if(actor is YueyuePlayer){var mage=(YueyuePlayer)actor;resource="魂印 "+mage.Souls+" / 3"+(mage.Phasing?" · 虚无":mage.Charging?" · 蓄力":"");}
            else if(actor is AliPlayer){resource="在场泡泡 "+world.PendingBubblesFor(actor)+" / "+(actor.HasAugment(26)?7:5);}
            else resource=actor.ComboActive?"连招 "+(actor.ComboStep+1)+" / 3":"";
            if(resource.Length>0)Text(new Rect(barX,y+47,barW,17),resource,11,Ice,TextAnchor.MiddleRight,true);
        }
        void DrawObjectivePanel(RiftPlayer p,RiftRun rift,float vw,float vh)
        {
            float panelW=Mathf.Min(250,vw*.56f),mapW=Mathf.Min(106,vw*.23f,vh*.27f);
            float left=10+panelW+8,right=vw-10-mapW-8;
            float w=Mathf.Min(300,Mathf.Max(130,right-left)),x=(left+right-w)*.5f,y=10;
            Box(new Rect(x,y,w,48),new Color(.04f,.08f,.14f,.86f));
            string line=rift.Format==RiftFormat.Coop?"第 "+rift.Round+" / 3 劫 · 余敌 "+rift.CoopRemaining:"三局两胜 · 第 "+rift.Round+" 局 · 胜场 "+p.RoundWins;
            Text(new Rect(x+8,y+2,w-16,26),line,15,Paper,TextAnchor.MiddleCenter,true);
            string storm;
            if(!rift.StormActive)storm="暗域 "+Mathf.CeilToInt(rift.StormGraceRemaining)+" 秒后收缩";
            else if(rift.StormShrinking)storm="暗域收缩中 · 半径 "+rift.StormRadius.ToString("0.0");
            else if(rift.StormFinalPhase)storm="终局暗域 · 半径 "+rift.StormRadius.ToString("0.0");
            else storm="暗域暂稳 · 半径 "+rift.StormRadius.ToString("0.0");
            if(rift.Format==RiftFormat.Versus){int alive=0;foreach(var other in rift.Players)if(!other.Eliminated)alive++;line="存活 "+alive+" / "+rift.Players.Count+" · "+storm;}
            Text(new Rect(x+8,y+25,w-16,20),line,12,!rift.StormActive?new Color(.68f,.84f,.94f):rift.StormShrinking?Rose:Ice,TextAnchor.MiddleCenter);
            if(rift.Boss!=null && rift.Boss.Alive && rift.Boss.gameObject.activeInHierarchy)
            {
                float bw=Mathf.Min(360,vw*.62f),bx=(vw-bw)*.5f,by=62;
                Box(new Rect(bx,by,bw,30),new Color(.11f,.05f,.13f,.88f));
                float ratio=Mathf.Clamp01(rift.Boss.Health/rift.Boss.MaxHealth);Fill(new Rect(bx+4,by+20,bw-8,6),new Color(.25f,.16f,.3f));Fill(new Rect(bx+4,by+20,(bw-8)*ratio,6),Rose);
                Text(new Rect(bx+6,by-1,bw-12,20),"霜渊劫主  "+Mathf.CeilToInt(rift.Boss.Health)+" / "+Mathf.CeilToInt(rift.Boss.MaxHealth),13,Paper,TextAnchor.MiddleCenter,true);
            }
        }
        void DrawMinimap(RiftPlayer p,RiftRun rift,float vw,float vh)
        {
            float size=Mathf.Min(106,vw*.23f,vh*.27f),x=vw-size-10,y=10;Vector2 center=new Vector2(x+size*.5f,y+size*.5f);float radius=size*.48f;
            Disc(center,radius+3,new Color(.75f,.9f,1f,.85f));Disc(center,radius,new Color(.045f,.085f,.15f,.94f));
            float safe=Mathf.Clamp01(rift.StormRadius/RiftRules.ArenaRadius)*radius;
            if(rift.StormActive){Disc(center,safe,new Color(.48f,.82f,1f,.2f));MapRing(center,safe,1.6f,Rose,new Color(.07f,.1f,.17f,.62f));}
            else MapRing(center,radius-1,1.3f,new Color(.45f,.65f,.8f,.7f),new Color(.045f,.085f,.15f,.9f));
            foreach(var pickup in rift.Pickups){if(pickup==null)continue;Disc(MapPoint(center,radius,pickup.transform.position),2.2f,RiftPickup.ColorFor(pickup.Kind));}
            foreach(var other in rift.Players){if(other==p || other.Actor==null || other.Downed || other.Eliminated)continue;if(other.Bloom!=null)Disc(MapPoint(center,radius,other.SoulbloomPosition),3.4f,Ice);else if(other.Actor.Alive && other.Actor.gameObject.activeInHierarchy)Disc(MapPoint(center,radius,other.Actor.transform.position),3.6f,other.Color);}
            foreach(var actor in world.Actors){if(actor==null || actor==p.Actor || !actor.Alive || !actor.gameObject.activeInHierarchy || rift.PlayerFor(actor)!=null)continue;if(actor is RiftEnemy)Disc(MapPoint(center,radius,actor.transform.position),actor is RiftEnemy && ((RiftEnemy)actor).Boss?4.6f:2.3f,actor.Team==9?new Color(.78f,.82f,.93f):Coral);else if(actor is BananaPlayer)Disc(MapPoint(center,radius,actor.transform.position),3.8f,Coral);}
            Vector3 selfPosition=p.Actor!=null?p.Actor.transform.position:p.SoulbloomPosition;
            Vector2 self=MapPoint(center,radius,selfPosition);Disc(self,5f,Paper);Disc(self,3.2f,p.Downed?Ice:p.Color);
            Text(new Rect(x,y+size-12,size,16),"风暴圈",10,new Color(.8f,.88f,.95f),TextAnchor.MiddleCenter);
        }
        Vector2 MapPoint(Vector2 center,float radius,Vector3 position)
        {
            Vector2 flat=new Vector2(position.x,position.z)/RiftRules.ArenaRadius;return center+new Vector2(flat.x,-flat.y)*radius;
        }
        void DrawWorldInventory(RiftPlayer p,RiftRun rift,BananaPlayer actor,float vw,float vh)
        {
            float x=10,y=78,w=Mathf.Min(250,vw*.56f);
            string names="";int count=0;
            if(actor.Augments!=null)foreach(int id in actor.Augments.Chosen){if(count++>0)names+=" · ";names+=MayhemAugments.Cards[id].Name;}
            if(names.Length==0)names="尚无强化 · 选牌时三选一";
            Box(new Rect(x,y,w,54),new Color(.04f,.08f,.14f,.72f));
            Text(new Rect(x+8,y+3,w-16,32),names,11,new Color(.8f,.9f,1f),TextAnchor.MiddleLeft,false,true);
            string buffs="";if(actor.Augments!=null){var a=actor.Augments;if(a.JadeDamageRemaining>0)buffs+="赤焰 "+Mathf.CeilToInt(a.JadeDamageRemaining)+"s  ";if(a.JadeHasteRemaining>0)buffs+="青风 "+Mathf.CeilToInt(a.JadeHasteRemaining)+"s  ";if(a.JadeGuardRemaining>0)buffs+="玄甲 "+Mathf.CeilToInt(a.JadeGuardRemaining)+"s";}
            if(buffs.Length>0)Text(new Rect(x+8,y+33,w-16,18),buffs,11,Gold,TextAnchor.MiddleLeft,true);
        }
        void DrawSkillBar(RiftPlayer p,RiftRun rift,BananaPlayer actor,float vw,float vh)
        {
            int count=7;float gap=4f,chipW=Mathf.Min(90,(vw-20-(count-1)*gap)/count),chipH=62f;
            float total=count*chipW+(count-1)*gap,startX=(vw-total)*.5f,y=vh-chipH-8f;
            string[] keys=p.Binding.Kind==InputKind.Xbox?new[]{"X","A","B","LB","Y","RB","RT"}:p.Binding.KeyboardLayout==1?new[]{"1","2","3","0","5","4","6"}:new[]{"J","K","L","空","I","Q","E"};
            string[] icons={"斩","刺","皮","闪","旋","振","索"};
            float nameSize=vw<600?9f:10.5f,keySize=Mathf.Clamp(chipW*.2f,9,12);
            for(int i=0;i<count;i++)
            {
                float x=startX+i*(chipW+gap);bool extra=i>=5;float remaining;bool disabled=actor is AliPlayer && i>0 && i<5;bool active=false;
                string name;
                if(i<5){name=actor.ActionNames[i];remaining=disabled?0:actor.Remaining(i);}
                else if(i==5){name="振刀";remaining=actor.Parrying?0:actor.ParryReadyIn;active=actor.Parrying;}
                else{name="飞索";remaining=actor.Hooking?0:actor.HookReadyIn;active=actor.Hooking;}
                Box(new Rect(x,y,chipW,chipH),active?new Color(.24f,.52f,.7f,.94f):new Color(.04f,.08f,.14f,.86f));
                Fill(new Rect(x+5,y+5,chipW*.42f,15),i==3?Mint:i==5?new Color(.66f,.9f,1f):i==6?new Color(.95f,.72f,.32f):Gold);
                Text(new Rect(x+5,y+5,chipW*.42f,15),keys[i],Mathf.RoundToInt(keySize),Ink,TextAnchor.MiddleCenter,true);
                string mid=disabled?"—":remaining>.05f?(remaining<10?remaining.ToString("0.0"):remaining.ToString("0")):(extra?icons[i]:"●");
                Text(new Rect(x+4,y+20,chipW-8,21),mid,remaining>.05f?Mathf.Clamp(Mathf.RoundToInt(chipW*.25f),11,16):Mathf.Clamp(Mathf.RoundToInt(chipW*.3f),13,19),disabled||remaining>.05f?Muted:i>=5?Ice:Paper,TextAnchor.MiddleCenter,true);
                Text(new Rect(x+2,y+41,chipW-4,18),disabled?"未配置":name,Mathf.RoundToInt(nameSize),disabled?Muted:new Color(.86f,.93f,1f),TextAnchor.MiddleCenter,true);
                if(remaining>0 && !active)
                {
                    float cooldown=i<5?actor.Cooldown(i):i==5?RiftRules.ParryRecovery*(actor.HasAugment(30)?.65f:1)*(actor.HasAugment(3)?.85f:1):RiftRules.HookRecovery*(actor.HasAugment(32)?.6f:1)*(actor.HasAugment(3)?.85f:1);
                    float filled=cooldown>.001f?Mathf.Clamp01(1-remaining/cooldown):1;
                    Fill(new Rect(x+4,y+chipH-4,(chipW-8)*filled,2.5f),active?Ice:Mint);
                }
                else if(active)Fill(new Rect(x+4,y+chipH-4,chipW-8,2.5f),Ice);
            }
        }
        void DrawCombatPrompts(RiftPlayer p,RiftRun rift,BananaPlayer actor,float vw,float vh)
        {
            if(actor is YueyuePlayer)
            {
                var mage=(YueyuePlayer)actor;
                if(mage.Charging)
                {
                    float w=Mathf.Min(330,vw*.6f),x=(vw-w)*.5f,y=vh-134f;
                    Box(new Rect(x,y,w,34),new Color(.05f,.08f,.13f,.9f));
                    bool full=mage.ChargeProgress>=1;
                    Text(new Rect(x+8,y,w-16,18),full?"万魂魔剑已蓄满 · 松开释放":"万魂归剑蓄力 "+mage.ChargeProgress.ToString("0%")+" · 松开释放",13,full?Gold:Ice,TextAnchor.MiddleCenter,true);
                    Fill(new Rect(x+8,y+23,w-16,5),new Color(.15f,.22f,.28f));Fill(new Rect(x+8,y+23,(w-16)*mage.ChargeProgress,5),Ice);
                }
            }
            if(actor.Parrying){float w=Mathf.Min(190,vw*.34f);Box(new Rect((vw-w)*.5f,vh-134f,w,26),new Color(.15f,.38f,.55f,.9f));Text(new Rect((vw-w)*.5f,vh-134f,w,26),"振刀架势 · 格挡下一次攻击",13,Paper,TextAnchor.MiddleCenter,true);}
            if(actor.ComboActive && !(actor is AliPlayer)){float w=Mathf.Min(210,vw*.36f);Box(new Rect((vw-w)*.5f,vh-134f,w,26),new Color(.06f,.12f,.18f,.85f));Text(new Rect((vw-w)*.5f,vh-134f,w,26),BananaPlayer.ComboNames[actor.ComboStep]+" · 第"+actor.ComboStep+"段",12,actor.ComboStep==2?Gold:Ice,TextAnchor.MiddleCenter,true);}
            // Reviving a nearby teammate
            if(rift.Format==RiftFormat.Coop)
            {
                foreach(var other in rift.Humans)
                {
                    if(!other.Downed || other.Eliminated || other.AutoReviveAt>0 || other==p)continue;
                    if(Vector3.Distance(actor.transform.position,other.SoulbloomPosition)<=rift.CoopReviveRange)
                    {
                        float w=Mathf.Min(340,vw*.64f),x=(vw-w)*.5f,y=vh-136f;
                        Box(new Rect(x,y,w,28),new Color(.05f,.14f,.2f,.9f));
                        Text(new Rect(x+6,y,w-12,28),"正在引导返魂 "+other.Label+" · "+Mathf.CeilToInt(Mathf.Clamp01(other.ReviveProgress)*100)+"% · 保持靠近",13,Ice,TextAnchor.MiddleCenter,true);break;
                    }
                }
            }
        }
        void DrawDownedBanner(RiftPlayer p,RiftRun rift,float vw,float vh)
        {
            float w=Mathf.Min(370,vw*.74f),h=86,x=(vw-w)*.5f,y=(vh-h)*.5f;
            Box(new Rect(x,y,w,h),new Color(.04f,.075f,.13f,.92f));
            string title;Color tint=Ice;
            if(p.Downed && p.AutoReviveAt>0){title="返魂中 · "+Mathf.Max(0,p.AutoReviveAt-Time.time).ToString("0.0")+" 秒后重生";}
            else if(p.Downed && !p.Eliminated){title="魂冢 · 队友靠近返魂花";float remain=Mathf.Max(0,p.SoulbloomUntil-Time.time);Text(new Rect(x+12,y+12,w-24,28),title,19,Ice,TextAnchor.MiddleCenter,true);Text(new Rect(x+12,y+42,w-24,18),"剩余 "+Mathf.CeilToInt(remain)+" 秒 · 引导 "+Mathf.CeilToInt(Mathf.Clamp01(p.ReviveProgress)*100)+"%",13,new Color(.7f,.84f,.95f),TextAnchor.MiddleCenter);Fill(new Rect(x+30,y+66,w-60,7),new Color(.16f,.24f,.32f));Fill(new Rect(x+30,y+66,(w-60)*Mathf.Clamp01(p.ReviveProgress),7),Ice);return;}
            else if(p.Eliminated && rift.Format==RiftFormat.Versus){title="已淘汰 · 观战中 · 等待下一局";tint=Rose;}
            else{title="等待下一劫返场";tint=Muted;}
            Text(new Rect(x+12,y+14,w-24,34),title,20,tint,TextAnchor.MiddleCenter,true);
            Text(new Rect(x+12,y+50,w-24,22),rift.Format==RiftFormat.Versus?"每回合可用一次自我返魂":"队友站到返魂花旁 2.2 秒即可唤回",13,new Color(.7f,.82f,.93f),TextAnchor.MiddleCenter);
        }
        void DrawWorldLabels(RiftPlayer viewer,Camera camera,Rect pixel,float viewScale,float vw,float vh,RiftRun rift)
        {
            foreach(var actor in world.Actors.ToArray())
            {
                if(actor==null || !actor.Alive || !actor.gameObject.activeInHierarchy || actor==viewer.Actor)continue;
                if(actor.IsDummy)continue;
                bool isPlayerActor=false;RiftPlayer owner=null;
                foreach(var rp in rift.Players)if(rp.Actor==actor){owner=rp;isPlayerActor=true;break;}
                bool enemyHero=actor is BananaPlayer && !isPlayerActor;
                if(!isPlayerActor && !enemyHero && !(actor is RiftEnemy) && !(actor is SpiritAlly))continue;
                Vector3 point=actor.transform.position+Vector3.up*(actor is RiftEnemy && ((RiftEnemy)actor).Boss?3.6f:actor is RiftEnemy?1.7f:2.0f);
                Vector2 screen=Project(camera,pixel,viewScale,point);
                if(screen.x<72 || screen.y<18 || screen.x>vw-72 || screen.y>vh-30)continue;
                Color tint=isPlayerActor?owner.Color:actor.Team==9?new Color(.78f,.8f,.92f):Coral;
                float width=actor is RiftEnemy && ((RiftEnemy)actor).Boss?84f:48f;
                Fill(new Rect(screen.x-width*.5f,screen.y,width,5),new Color(.04f,.06f,.09f,.8f));
                float hp=Mathf.Clamp01(actor.Health/actor.MaxHealth);Fill(new Rect(screen.x-width*.5f+1,screen.y+1,(width-2)*hp,3),tint);
                string name=isPlayerActor?owner.Label+" "+owner.HeroName:enemyHero?"劫将 · "+((BananaPlayer)actor).HeroName:actor is RiftEnemy?((RiftEnemy)actor).Boss?"霜渊劫主":((RiftEnemy)actor).Kind==2?(actor.Team==9?"冰原守卫":"霜鬼勇士"):"":actor is SpiritAlly?"亡魂":"";
                if(owner==viewer)name="";
                if(!string.IsNullOrEmpty(name))ShadowText(new Rect(screen.x-70,screen.y-21,140,18),name,11,tint,TextAnchor.MiddleCenter,true);
                if(Time.time<actor.BoundUntil)ShadowText(new Rect(screen.x-40,screen.y-38,80,16),"禁锢",11,new Color(.55f,.9f,1f));
                if(actor is YueyuePlayer && ((YueyuePlayer)actor).Charging)ShadowText(new Rect(screen.x-45,screen.y-38,90,16),"魔剑蓄力",11,Gold);
            }
            foreach(var other in rift.Players)
            {
                if(other==viewer || other.Bloom==null)continue;
                Vector3 point=other.SoulbloomPosition+Vector3.up*1.85f;Vector2 screen=Project(camera,pixel,viewScale,point);
                if(screen.x<62 || screen.y<18 || screen.x>vw-62 || screen.y>vh-36)continue;
                string text=other.AutoReviveAt>0?other.Label+" 返魂 "+Mathf.Max(0,other.AutoReviveAt-Time.time).ToString("0.0")+"s":other.Label+" 魂冢 "+Mathf.CeilToInt(Mathf.Max(0,other.SoulbloomUntil-Time.time))+"s";
                Fill(new Rect(screen.x-58,screen.y,116,20),new Color(.04f,.1f,.16f,.84f));
                ShadowText(new Rect(screen.x-58,screen.y,116,20),text,11,Ice,TextAnchor.MiddleCenter,true);
                if(other.AutoReviveAt<=0){Fill(new Rect(screen.x-54,screen.y+21,108,5),new Color(.15f,.22f,.3f,.9f));Fill(new Rect(screen.x-54,screen.y+21,108*Mathf.Clamp01(other.ReviveProgress),5),Ice);}
            }
            foreach(var item in world.Fx.Numbers)
            {
                Vector2 screen=Project(camera,pixel,viewScale,item.Position+Vector3.up*Mathf.Clamp01((Time.time-item.Born)*2f)*.5f);
                if(screen.x<42 || screen.y<16 || screen.x>vw-42 || screen.y>vh-16)continue;
                ShadowText(new Rect(screen.x-40,screen.y-19,80,22),item.Text,15,item.Color,TextAnchor.MiddleCenter,true);
            }
        }
        Vector2 Project(Camera camera,Rect pixel,float viewScale,Vector3 point)
        {
            Vector3 screen=camera.WorldToScreenPoint(point);
            return new Vector2((screen.x-pixel.x)/viewScale,(pixel.y+pixel.height-screen.y)/viewScale);
        }

        // ---------------- Draft ----------------
        void DrawDraft(RiftRun rift)
        {
            Fill(new Rect(0,0,W,H),new Color(.022f,.045f,.085f,.93f));
            Disc(new Vector2(130,120),260,new Color(.17f,.4f,.6f,.12f));Disc(new Vector2(1470,150),240,new Color(.56f,.24f,.5f,.1f));
            Text(new Rect(0,34,W,58),"劫境赐福 · 选择强化",42,new Color(.87f,.95f,1f),TextAnchor.MiddleCenter,true);
            string sub=rift.Round==0?"开局赐福 · 三劫之旅的第一张牌":"第 "+rift.Round+" 劫后赐福 · 继续深入冰渊";
            Text(new Rect(0,96,W,30),sub+"  ·  每位玩家独立三选一  ·  选牌期间战斗暂停  ·  本轮可刷新一次",18,new Color(.58f,.78f,.92f),TextAnchor.MiddleCenter);
            int count=rift.Humans.Count;float gap=14,colW=Mathf.Min(500,(1520-gap*(count-1))/Mathf.Max(1,count));float total=count*colW+gap*(count-1);float startX=(W-total)*.5f,top=146,panelH=676;
            for(int index=0;index<count;index++)
            {
                var p=rift.Humans[index];float x=startX+index*(colW+gap);
                Box(new Rect(x-2,top-2,colW+4,panelH+4),p.OfferLocked?Gold:new Color(.22f,.34f,.46f,.85f));
                Box(new Rect(x,top,colW,panelH),new Color(.06f,.105f,.175f,.97f));
                Fill(new Rect(x,top,colW,6),p.Color);
                Box(new Rect(x+12,top+16,50,32),p.Color);Text(new Rect(x+12,top+16,50,32),"P"+(p.Slot+1),18,Ink,TextAnchor.MiddleCenter,true);
                Text(new Rect(x+72,top+14,colW-150,34),p.HeroName+"  ·  "+(p.OfferLocked?"已锁定":"选择中"),19,p.OfferLocked?Gold:Paper,TextAnchor.MiddleLeft,true);
                Text(new Rect(x+72,top+42,colW-80,20),p.DeviceName,11,Muted,TextAnchor.MiddleLeft);
                float cardH=Mathf.Min(156,(panelH-124)/3f-8),cardY=top+72;
                for(int i=0;i<3;i++)
                {
                    var card=p.Offer!=null?p.Offer[i]:null;float cy=cardY+i*(cardH+8);bool selected=i==p.OfferSelection;
                    if(card==null)continue;
                    Color tier=card.Tier==0?new Color(.66f,.8f,.92f):card.Tier==1?Gold:new Color(.72f,.55f,1f);
                    bool dim=p.OfferLocked && !selected;
                    Box(new Rect(x+8,cy-2,colW-16,cardH+4),p.OfferLocked?(selected?Gold:new Color(.2f,.28f,.36f)):selected?tier:new Color(.2f,.3f,.4f,.8f));
                    Box(new Rect(x+11,cy+1,colW-22,cardH-2),dim?new Color(.07f,.1f,.15f,.95f):new Color(.1f,.17f,.27f,.98f));
                    Fill(new Rect(x+11,cy+1,5,cardH-2),tier);
                    Text(new Rect(x+24,cy+5,colW-44,20),(card.Tier==0?"白银":card.Tier==1?"黄金":"棱彩")+(card.Hero>=0?" · "+p.HeroName+"专属":" · 通用强化"),12,tier,TextAnchor.MiddleLeft,true);
                    Text(new Rect(x+24,cy+24,colW-44,30),card.Name,Mathf.RoundToInt(Mathf.Clamp(cardH*.21f,17,23)),dim?Muted:Paper,TextAnchor.MiddleLeft,true);
                    Text(new Rect(x+24,cy+54,colW-42,cardH-60),card.Description,Mathf.RoundToInt(Mathf.Clamp(cardH*.105f,12,15)),dim?new Color(.5f,.58f,.66f):new Color(.76f,.86f,.94f),TextAnchor.UpperLeft,false,true);
                }
                if(p.OfferLocked)
                {
                    Text(new Rect(x+10,top+panelH-44,colW-20,34),"已确认 · 等待其他玩家",15,Gold,TextAnchor.MiddleCenter,true);
                }
                else
                {
                    Text(new Rect(x+10,top+panelH-46,colW-20,34),DraftPrompt(p),Mathf.RoundToInt(Mathf.Clamp(colW*.04f,10,13)),new Color(.76f,.88f,.98f),TextAnchor.MiddleCenter,true);
                }
            }
            string footer=count==1?"用你的设备上下选牌 · 刷新一次 · 确认获得强化  ·  P1 Esc / Menu 放弃劫境":"每位玩家用各自设备独立选择 · 全部确认后立即开战  ·  P1 Esc / Menu 放弃劫境";
            Text(new Rect(0,846,W,30),footer,18,new Color(.84f,.9f,.96f),TextAnchor.MiddleCenter,true);
            if(rift.Players.Count>rift.Humans.Count)Text(new Rect(0,872,W,22),"宿敌已自动选取强化",12,Muted,TextAnchor.MiddleCenter);
        }

        // ---------------- Pause / results ----------------
        void DrawPause(RiftRun rift)
        {
            Fill(new Rect(0,0,W,H),new Color(.03f,.06f,.11f,.68f));
            Box(new Rect(520,180,560,520),new Color(.06f,.105f,.17f,.98f));
            Fill(new Rect(520,180,560,6),Ice);
            Text(new Rect(540,200,520,48),"劫境暂停",32,Paper,TextAnchor.MiddleCenter,true);
            Text(new Rect(540,250,520,24),"W/S 或方向键选择 · Enter / A 确认 · Esc / Menu 继续",14,Muted,TextAnchor.MiddleCenter);
            string[] options={"继续游戏","放弃劫境并返回练习","音效："+(world.Sound.Muted?"关":"开"),"退出游戏"};
            for(int i=0;i<options.Length;i++)
            {
                Rect rect=new Rect(565,300+i*66,470,52);bool selected=i==world.MenuSelection;
                Box(rect,selected?Gold:new Color(.11f,.18f,.27f,.95f));
                Text(rect,(selected?"›  ":"")+options[i],21,selected?Ink:Paper,TextAnchor.MiddleCenter,true);
            }
            Text(new Rect(560,624,480,44),"任意玩家的 Pause / Menu 均可暂停；放弃后返回花园练习。",13,Muted,TextAnchor.MiddleCenter,false,true);
        }
        void DrawResults(RiftRun rift)
        {
            Fill(new Rect(0,0,W,H),new Color(.02f,.045f,.085f,.86f));
            Box(new Rect(150,86,1300,738),new Color(.06f,.105f,.17f,.985f));
            Fill(new Rect(150,86,1300,7),rift.Victory?Gold:Rose);
            bool coop=rift.Format==RiftFormat.Coop;
            string title=coop?(rift.Victory?"渡劫成功":"劫境失守"):(rift.OverallWinner!=null?(rift.OverallWinner.IsHuman?rift.OverallWinner.Label+" · 天选胜出":"宿敌夺魁"):"乱斗结束");
            Text(new Rect(180,108,1240,60),title,46,rift.Victory||rift.OverallWinner!=null?Gold:Rose,TextAnchor.MiddleCenter,true);
            string subtitle=coop?(rift.Victory?"三劫已渡 · 霜渊劫主伏诛":"全员倒下 · 下一次配合会更好"):"三局两胜 · 第 "+Mathf.Max(1,rift.Round)+" 局结束";
            Text(new Rect(180,172,1240,30),subtitle+"    ·    用时 "+Mathf.FloorToInt(world.BattleSeconds)+" 秒    ·    "+RiftRules.FormatName(rift.Format),18,new Color(.62f,.8f,.93f),TextAnchor.MiddleCenter);
            float tableX=195,tableY=232,tableW=1210,rowH=66;
            Fill(new Rect(tableX,tableY,tableW,32),new Color(.11f,.19f,.29f,.95f));
            Text(new Rect(tableX+18,tableY,190,32),"玩家 / 英雄",14,Ice,TextAnchor.MiddleLeft,true);
            Text(new Rect(tableX+250,tableY,90,32),"胜场",14,Ice,TextAnchor.MiddleCenter,true);
            Text(new Rect(tableX+350,tableY,90,32),"击败",14,Ice,TextAnchor.MiddleCenter,true);
            Text(new Rect(tableX+450,tableY,130,32),"造成伤害",14,Ice,TextAnchor.MiddleCenter,true);
            Text(new Rect(tableX+590,tableY,100,32),"返魂",14,Ice,TextAnchor.MiddleCenter,true);
            Text(new Rect(tableX+700,tableY,90,32),"振刀",14,Ice,TextAnchor.MiddleCenter,true);
            Text(new Rect(tableX+800,tableY,400,32),"本局强化",14,Ice,TextAnchor.MiddleLeft,true);
            for(int i=0;i<rift.Players.Count;i++)
            {
                var p=rift.Players[i];float y=tableY+34+i*(rowH+4);
                Box(new Rect(tableX,y,tableW,rowH),new Color(.085f,.14f,.225f,.95f));
                Fill(new Rect(tableX,y,5,rowH),p.Color);
                Box(new Rect(tableX+16,y+15,36,36),p.Color);Text(new Rect(tableX+16,y+15,36,36),p.IsHuman?"P"+(p.Slot+1):"敌",19,Ink,TextAnchor.MiddleCenter,true);
                Text(new Rect(tableX+62,y+8,190,28),p.Label+" · "+p.HeroName,18,Paper,TextAnchor.MiddleLeft,true);
                Text(new Rect(tableX+62,y+36,190,22),p.IsHuman?p.DeviceName:"AI 宿敌",11,Muted,TextAnchor.MiddleLeft);
                Text(new Rect(tableX+250,y,90,rowH),p.RoundWins.ToString(),20,Gold,TextAnchor.MiddleCenter,true);
                Text(new Rect(tableX+350,y,90,rowH),p.Kills.ToString(),20,Paper,TextAnchor.MiddleCenter,true);
                Text(new Rect(tableX+450,y,130,rowH),Mathf.RoundToInt(p.DamageDealt).ToString(),20,Paper,TextAnchor.MiddleCenter,true);
                Text(new Rect(tableX+590,y,100,rowH),p.Revives.ToString(),20,Paper,TextAnchor.MiddleCenter,true);
                Text(new Rect(tableX+700,y,90,rowH),p.Deflects.ToString(),20,Ice,TextAnchor.MiddleCenter,true);
                string names="";if(p.Actor!=null && p.Actor.Augments!=null)foreach(int id in p.Actor.Augments.Chosen)names+=(names.Length>0?" · ":"")+MayhemAugments.Cards[id].Name;
                Text(new Rect(tableX+800,y+4,398,rowH-8),names.Length>0?names:"无强化",13,new Color(.74f,.85f,.94f),TextAnchor.MiddleLeft,false,true);
            }
            Box(new Rect(560,700,480,56),Gold);Text(new Rect(560,700,480,56),"Enter / A  返回大厅再来一局",23,Ink,TextAnchor.MiddleCenter,true);
            Text(new Rect(560,766,480,26),"F / View 返回花园练习",15,new Color(.72f,.84f,.94f),TextAnchor.MiddleCenter);
            Text(new Rect(300,814,1000,22),"本局强化与魂玉只在当前劫境生效；每局结束都会回到大厅重置。",13,Muted,TextAnchor.MiddleCenter);
        }
        void OnDestroy(){if(rounded!=null)Destroy(rounded);if(circle!=null)Destroy(circle);if(font!=null)Destroy(font);}
    }
}
