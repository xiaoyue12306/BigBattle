using System.Collections.Generic;
using UnityEngine;

namespace BigBattle
{
    // Modern clean IMGUI kit for ZERO FRONTLINE: rounded white glass / dark navy HUD panels,
    // crisp typography, bars, chips, keycaps and emblem badges. All runtime generated, no fonts committed.
    public static class UiKit
    {
        static Texture2D roundedTex;
        const int RT=64,RR=20;
        static readonly Dictionary<string,GUIStyle> styles=new Dictionary<string,GUIStyle>();
        public static Color Navy=new Color(.045f,.075f,.125f,1f),Ink=new Color(.05f,.09f,.15f,1f),Paper=new Color(.95f,.965f,.975f,1f);
        public static Color Orange=new Color(1f,.62f,.12f,1f),Cyan=new Color(.22f,.82f,1f,1f),Teal=new Color(.25f,.95f,.78f,1f),Red=new Color(1f,.32f,.32f,1f),Muted=new Color(.62f,.7f,.8f,1f);
        public static Color A(Color c,float a){return new Color(c.r,c.g,c.b,a);}
        static void EnsureRounded()
        {
            if(roundedTex!=null)return;
            roundedTex=new Texture2D(RT,RT,TextureFormat.RGBA32,false);roundedTex.wrapMode=TextureWrapMode.Clamp;roundedTex.filterMode=FilterMode.Bilinear;roundedTex.hideFlags=HideFlags.HideAndDontSave;
            var px=new Color32[RT*RT];
            for(int y=0;y<RT;y++)for(int x=0;x<RT;x++)
            {
                float fx=x+.5f,fy=y+.5f;float dx=Mathf.Max(RR-fx,fx-(RT-RR),0f),dy=Mathf.Max(RR-fy,fy-(RT-RR),0f);
                float dist=Mathf.Sqrt(dx*dx+dy*dy);float a=Mathf.Clamp01(RR-dist+.5f);
                px[y*RT+x]=new Color32((byte)255,(byte)255,(byte)255,(byte)(a*255));
            }
            roundedTex.SetPixels32(px);roundedTex.Apply();
        }
        public static void Fill(Rect r,Color c)
        {
            Color old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
        }
        public static void Rounded(Rect r,float radius,Color color)
        {
            EnsureRounded();
            radius=Mathf.Min(radius,Mathf.Min(r.width,r.height)*.5f);
            if(radius<=.6f){Fill(r,color);return;}
            Color old=GUI.color;GUI.color=color;
            float u=RR/(float)RT;float cr=radius;
            float[] xs={r.x,r.x+cr,r.xMax-cr,r.xMax};float[] ys={r.y,r.y+cr,r.yMax-cr,r.yMax};
            float[] us={0,u,1-u,1};float[] vs={1,1-u,u,0};
            for(int iy=0;iy<3;iy++)for(int ix=0;ix<3;ix++)
            {
                var dr=new Rect(xs[ix],ys[iy],Mathf.Max(0,xs[ix+1]-xs[ix]),Mathf.Max(0,ys[iy+1]-ys[iy]));
                if(dr.width<=0||dr.height<=0)continue;
                if(ix==1&&iy==1)GUI.DrawTexture(dr,Texture2D.whiteTexture);
                else
                {
                    float v0=Mathf.Min(vs[iy],vs[iy+1]),v1=Mathf.Max(vs[iy],vs[iy+1]);
                    GUI.DrawTextureWithTexCoords(dr,roundedTex,new Rect(us[ix],v0,us[ix+1]-us[ix],v1-v0),true);
                }
            }
            GUI.color=old;
        }
        public static void Outline(Rect r,Color c,float t=1.5f,float radius=0f)
        {
            if(radius>.6f){Rounded(new Rect(r.x-t,r.y-t,r.width+2*t,r.height+2*t),radius+t,c);return;}
            Fill(new Rect(r.x,r.y,r.width,t),c);Fill(new Rect(r.x,r.yMax-t,r.width,t),c);Fill(new Rect(r.x,r.y,t,r.height),c);Fill(new Rect(r.xMax-t,r.y,t,r.height),c);
        }
        public static void Panel(Rect r,Color fill,float radius=12f,Color? border=null,float bw=1.5f,bool shadow=true)
        {
            if(shadow)Rounded(new Rect(r.x,r.y+4,r.width,r.height),radius,new Color(0,0,0,.28f));
            if(border.HasValue)Rounded(new Rect(r.x-bw,r.y-bw,r.width+bw*2,r.height+bw*2),radius+bw,border.Value);
            Rounded(r,radius,fill);
        }
        public static void Bar(Rect r,float frac,Color back,Color fill)
        {
            frac=Mathf.Clamp01(frac);Rounded(r,Mathf.Min(r.height*.5f,4f),back);
            if(frac>.001f)Rounded(new Rect(r.x,r.y,r.width*frac,r.height),Mathf.Min(r.height*.5f,4f),fill);
        }
        public static void BarSeg(Rect r,float frac,Color back,Color fill,bool leftToRight=true)
        {
            frac=Mathf.Clamp01(frac);Fill(r,back);
            if(frac<=0)return;
            float w=r.width*frac;Fill(leftToRight?new Rect(r.x,r.y,w,r.height):new Rect(r.xMax-w,r.y,w,r.height),fill);
        }
        static GUIStyle Style(int size,TextAnchor anchor,FontStyle style,bool wrap,bool rich,int variant=0)
        {
            string key=size+"|"+anchor+"|"+style+"|"+wrap+"|"+rich+"|"+variant;
            if(styles.TryGetValue(key,out var s)&&s!=null)return s;
            s=new GUIStyle(GUI.skin.label){fontSize=size,alignment=anchor,fontStyle=style,wordWrap=wrap,richText=rich,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0),margin=new RectOffset(0,0,0,0),contentOffset=Vector2.zero};
            styles[key]=s;return s;
        }
        public static void Label(Rect r,string text,int size,Color color,TextAnchor anchor=TextAnchor.MiddleLeft,FontStyle fontStyle=FontStyle.Normal,bool shadow=false)
        {
            if(shadow){var ss=Style(size,anchor,fontStyle,false,true,1);ss.normal.textColor=new Color(0,0,0,.5f);GUI.Label(new Rect(r.x+1.6f,r.y+2f,r.width,r.height),text,ss);}
            var s=Style(size,anchor,fontStyle,false,true,0);s.normal.textColor=color;
            GUI.Label(r,text,s);
        }
        public static void Wrap(Rect r,string text,int size,Color color,TextAnchor anchor=TextAnchor.UpperLeft,FontStyle fontStyle=FontStyle.Normal,float lineHeight=1.15f)
        {
            var s=Style(size,anchor,fontStyle,true,true);s.normal.textColor=color;s.fontSize=size;
            GUI.Label(r,text,s);
        }
        public static void Chip(Rect r,string text,Color bg,Color fg,int fontSize=18,FontStyle style=FontStyle.Bold)
        {
            Rounded(r,Mathf.Min(r.height*.5f,10f),bg);
            Label(r,text,fontSize,fg,TextAnchor.MiddleCenter,style);
        }
        public static void KeyCap(Rect r,string text,Color bg,Color fg,int fontSize=17)
        {
            Rounded(new Rect(r.x,r.y+2,r.width,r.height),6,new Color(0,0,0,.35f));
            Rounded(r,6,bg);
            Rounded(new Rect(r.x+1.2f,r.y+1.2f,r.width-2.4f,r.height*.5f),5,new Color(1,1,1,.08f));
            Label(r,text,fontSize,fg,TextAnchor.MiddleCenter,FontStyle.Bold);
        }
        public static void Emblem(Rect r,string glyph,Color bg,Color fg,float fontSize=34f)
        {
            Rounded(new Rect(r.x,r.y+2,r.width,r.height),Mathf.Min(r.width,r.height)*.24f,new Color(0,0,0,.3f));
            Rounded(r,Mathf.Min(r.width,r.height)*.24f,bg);
            Rounded(new Rect(r.x+2,r.y+2,r.width-4,r.height*.45f),Mathf.Min(r.width,r.height)*.2f,new Color(1,1,1,.12f));
            Label(r,glyph,(int)fontSize,fg,TextAnchor.MiddleCenter,FontStyle.Bold);
        }
        public static void CheckerBg(Rect full,float alpha=.55f)
        {
            Fill(full,new Color(.03f,.055f,.095f,alpha));
        }
        public static void GradientBar(Rect r,Color top,Color bottom)
        {
            int steps=12;for(int i=0;i<steps;i++){float t=i/(float)(steps-1);Fill(new Rect(r.x,r.y+r.height*i/steps,r.width,r.height/steps+.6f),Color.Lerp(bottom,top,t));}
        }
        public static void Cross(Rect r,Color c,float thick=2f)
        {
            Fill(new Rect(r.center.x-thick*.5f,r.y,thick,r.height),c);Fill(new Rect(r.x,r.center.y-thick*.5f,r.width,thick),c);
        }
    }
}
