using System;
using System.Collections.Generic;
using UnityEngine;
namespace CNRModManager {
 // Fixed-coordinate renderer; upstream proportions from Geode ModListItem.cpp and ModsLayer.cpp.
 internal static class GeodeFixed {
  internal static readonly Color White=Color.white, Gold=new Color32(255,206,68,255), Green=new Color32(112,235,41,255), Muted=new Color32(175,169,182,255);
  static Texture2D glyphs; static Dictionary<int,GUIStyle> surfaces=new Dictionary<int,GUIStyle>();
  internal static GUIStyle Surface(Color32 fill,Color32 outline){
   int key=fill.GetHashCode()^outline.GetHashCode()*397;GUIStyle st;if(surfaces.TryGetValue(key,out st))return st;
   const int n=32;var t=new Texture2D(n,n,TextureFormat.RGBA32,false);var pixels=new Color[n*n];
   for(int y=0;y<n;y++)for(int x=0;x<n;x++){
    float dx=Mathf.Max(0,Mathf.Abs(x-15.5f)-9),dy=Mathf.Max(0,Mathf.Abs(y-15.5f)-9),dist=Mathf.Sqrt(dx*dx+dy*dy);
    float alpha=Mathf.Clamp01(6.8f-dist);Color c=dist>4.9f||x<2||x>29||y<2||y>29?outline:fill;c.a*=alpha;pixels[y*n+x]=c;
   }
   t.SetPixels(pixels);t.Apply();t.hideFlags=HideFlags.HideAndDontSave;st=new GUIStyle();st.normal.background=t;st.border=new RectOffset(7,7,7,7);surfaces[key]=st;return st;
  }
  internal static void Panel(Rect r,Color32 fill,Color32 border){if(Event.current.type==EventType.Repaint)Surface(fill,border).Draw(r,GUIContent.none,false,false,false,false);}
  internal static void Text(Rect r,string str,float size,Color color,bool center){
   if(Event.current.type!=EventType.Repaint||string.IsNullOrEmpty(str))return;
   if(glyphs==null){glyphs=new Texture2D(2,2,TextureFormat.RGBA32,false);glyphs.LoadImage(Convert.FromBase64String(GeodeGlyphs.Data));glyphs.filterMode=FilterMode.Bilinear;glyphs.hideFlags=HideFlags.HideAndDontSave;}
   float k=size/40f,len=0;
   foreach(char ch in str){int i=ch-32;len+=(i>=0&&i<95?GeodeGlyphs.Widths[i]:22)*k;}
   if(len>r.width){k*=r.width/len;len=r.width;}
   float x=r.x+(center?(r.width-len)*.5f:0),y=r.center.y-29*k;
   Color old=GUI.color;GUI.color=color;
   foreach(char ch in str){int i=ch-32;if(i<0||i>=95)i=31;if(ch!=' '){Rect uv=new Rect((i%16)/16f,1-(i/16+1)/6f,1/16f,1/6f);GUI.DrawTextureWithTexCoords(new Rect(x-2*k,y,64*k,64*k),glyphs,uv);}x+=GeodeGlyphs.Widths[i]*k;}GUI.color=old;
  }
  internal static bool Button(Rect r,string title,bool blue){
   bool click=GUI.Button(r,GUIContent.none,GUIStyle.none);
   Panel(r,blue?new Color32(45,110,222,255):new Color32(29,25,34,255),blue?new Color32(135,184,239,255):new Color32(157,153,166,255));
   Text(new Rect(r.x+3,r.y,r.width-6,r.height),title,12,White,true);return click;
  }
  internal static bool Tab(Rect r,string title,int i,bool selected){
   bool click=GUI.Button(r,GUIContent.none,GUIStyle.none);
   Panel(r,selected?new Color32(89,77,103,255):new Color32(26,24,29,255),selected?new Color32(168,147,185,255):new Color32(13,11,16,255));
   GeodeSkin.TabIcon(r,i);Text(new Rect(r.x+24,r.y,r.width-29,r.height),title,11,White,true);return click;
  }
  internal static bool Mode(Rect r,int mode,bool selected){
   bool click=GUI.Button(r,GUIContent.none,GUIStyle.none);
   Panel(r,selected?new Color32(25,153,163,255):new Color32(29,25,34,255),new Color32(203,195,212,255));
   Color old=GUI.color;GUI.color=Color.white;
   int cols=mode==2?2:1,rows=mode==0?3:2;
   for(int y=0;y<rows;y++)for(int x=0;x<cols;x++)GUI.DrawTexture(new Rect(r.x+4+x*(r.width-7)/cols,r.y+4+y*(r.height-7)/rows,(r.width-8)/cols-1,(r.height-8)/rows-1),Texture2D.whiteTexture);
   GUI.color=old;return click;
  }
  internal static GUIStyle Input(GUIStyle basis){var s=new GUIStyle(basis);s.normal.background=s.focused.background=s.hover.background=null;s.border=new RectOffset();s.padding=new RectOffset(5,5,3,3);s.fontSize=12;s.normal.textColor=s.focused.textColor=Color.white;return s;}
 }
}

