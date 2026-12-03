using System;
using System.Collections.Generic;
using UnityEngine;
namespace CNRModManager {
 // Port of GeodeStyle.cpp, ModsLayer.cpp and SwelvyBG.cpp (Geode c7263c6).
 // Original assets copyright Geode contributors, Boost Software License 1.0; see GEODE-LICENSE.txt.
 internal static class GeodeSkin {
  internal static readonly Color Ink=new Color32(25,17,37,255), White=Color.white, Gold=new Color32(244,212,142,255), Green=new Color32(112,235,41,255);
  static Texture2D top,bottom,side,tab,button,install,black,square,bar,tabOn,tabOff,circle;
  static Texture2D[] waves,icons;
  static GUIStyle card,icon,tabA,tabB,tabBasis;
  static Font font;
  static Dictionary<Texture2D,GUIStyle> surfaces=new Dictionary<Texture2D,GUIStyle>();
  static Texture2D Load(string data){var t=new Texture2D(2,2,TextureFormat.RGBA32,false);t.LoadImage(Convert.FromBase64String(data));t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;t.hideFlags=HideFlags.HideAndDontSave;return t;}
  static Texture2D Tint(Texture2D t,Color c){var a=t.GetPixels();for(int i=0;i<a.Length;i++)a[i]*=c;var r=new Texture2D(t.width,t.height,TextureFormat.RGBA32,false);r.SetPixels(a);r.Apply();r.hideFlags=HideFlags.HideAndDontSave;return r;}
  static Texture2D Flat(Color c){var t=new Texture2D(1,1,TextureFormat.RGBA32,false);t.SetPixel(0,0,c);t.Apply();t.hideFlags=HideFlags.HideAndDontSave;return t;}
  static void Init(){
   if(top!=null)return;
   top=Load(GeodeAssets.Top);bottom=Load(GeodeAssets.Bottom);side=Load(GeodeAssets.Side);tab=Load(GeodeAssets.Tab);
   button=Load(GeodeAssets.Button);install=Load(GeodeAssets.Install);black=Load(GeodeAssets.Black);square=Load(GeodeAssets.Square);bar=Load(GeodeAssets.Bar);circle=Load(GeodeAssets.Circle);
   tabOn=Tint(tab,new Color32(168,147,185,255));tabOff=Tint(tab,new Color32(26,24,29,255));
   var wave0=Load(GeodeAssets.Wave0);var wave1=Load(GeodeAssets.Wave1);var wave2=Load(GeodeAssets.Wave2);var wave3=Load(GeodeAssets.Wave3);
   waves=new[]{wave3,wave0,wave1,wave2,wave1,wave0};foreach(var wave in waves)wave.wrapMode=TextureWrapMode.Repeat;
   icons=new[]{Load(GeodeAssets.Download),Load(GeodeAssets.Globe),Load(GeodeAssets.Repos),Load(GeodeAssets.Close),Load(GeodeAssets.Settings),Load(GeodeAssets.Refresh),Load(GeodeAssets.Search),Load(GeodeAssets.Grid)};
   card=new GUIStyle();card.normal.background=Flat(new Color32(50,36,67,255));card.padding=new RectOffset(7,7,5,5);card.margin=new RectOffset(1,1,0,0);
   try{font=Resources.GetBuiltinResource(typeof(Font),"Arial.ttf") as Font;}catch{}
  }
  internal static Font Font {get{Init();return font;}}
  internal static GUIStyle Card {get{Init();return card;}}
  static void Surface(Rect r,Texture2D t,int b){
   if(Event.current.type!=EventType.Repaint)return;
   GUIStyle s;if(!surfaces.TryGetValue(t,out s)){s=new GUIStyle();s.normal.background=t;s.border=new RectOffset(b,b,b,b);surfaces[t]=s;}s.Draw(r,GUIContent.none,false,false,false,false);
  }
  static void Fill(Rect r,Color color){var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
  internal static void Background(Rect r){
   Init();if(Event.current.type!=EventType.Repaint)return;
   Fill(r,new Color32(244,212,142,255));
   Color32[] colors={new Color32(244,212,142,255),new Color32(245,174,125,255),new Color32(236,137,124,255),new Color32(213,105,133,255),new Color32(173,84,146,255),new Color32(113,74,154,255)};
   float time=Time.realtimeSinceStartup;var old=GUI.color;
   for(int i=0;i<6;i++){float y=r.y+r.height*i/6f-5;GUI.color=colors[i];float phase=(time*(i%2==0?4:-6)/512f)%1f;GUI.DrawTextureWithTexCoords(new Rect(r.x,y,r.width,r.height-y+5),waves[i],new Rect(phase,0,r.width/512f,1));}GUI.color=old;
  }
  internal static void Panel(Rect r){Init();Fill(r,Ink);}
  internal static void Frame(Rect r){
   Init();GUI.DrawTexture(new Rect(r.x-13,r.y-40,r.width+26,60),top);
   GUI.DrawTexture(new Rect(r.x-7,r.y+9,16.5f,r.height-13),side);
   GUI.DrawTextureWithTexCoords(new Rect(r.xMax-9,r.y+9,16.5f,r.height-13),side,new Rect(1,0,-1,1));
   GUI.DrawTexture(new Rect(r.x-4,r.yMax-3,r.width+8,35),bottom);
  }
  internal static void Rail(Rect r){Init();Fill(r,Ink);}
  internal static void Select(Rect r){Init();Surface(r,bar,7);}
  internal static void Apply(GUIStyle s,int kind,Color accent){
   Init();if(font!=null)s.font=font;
   if(kind==0){var t=GeodeFixed.Surface(accent.g>.7f&&accent.r<.55f?new Color32(45,110,222,255):new Color32(29,25,34,255),new Color32(157,153,166,255)).normal.background;s.normal.background=t;s.hover.background=t;s.active.background=t;s.focused.background=t;s.border=new RectOffset(7,7,7,7);s.padding=new RectOffset(6,6,3,3);s.fontStyle=FontStyle.Bold;s.normal.textColor=White;s.hover.textColor=Gold;s.active.textColor=White;s.alignment=TextAnchor.MiddleCenter;}
   else if(kind==3){var field=GeodeFixed.Surface(new Color32(83,65,109,255),new Color32(113,91,139,255)).normal.background;s.normal.background=s.focused.background=s.hover.background=field;s.border=new RectOffset(7,7,7,7);s.padding=new RectOffset(8,8,5,5);s.normal.textColor=White;s.focused.textColor=White;}
  }
  internal static string Initials(string n){if(string.IsNullOrEmpty(n))return "?";return n.Substring(0,Mathf.Min(2,n.Length)).ToUpperInvariant();}
  internal static GUIStyle Icon(GUIStyle basis){Init();if(icon==null){icon=new GUIStyle(basis);icon.normal.background=tabOn;icon.border=new RectOffset(8,8,8,8);icon.alignment=TextAnchor.MiddleCenter;icon.fontSize=12;}return icon;}
  internal static GUIStyle Tab(GUIStyle basis,bool active){Init();if(tabBasis!=basis){tabBasis=basis;tabA=tabB=null;}if(active&&tabA!=null)return tabA;if(!active&&tabB!=null)return tabB;var s=new GUIStyle(basis);s.normal.background=active?tabOn:tabOff;s.hover.background=tabOn;s.active.background=tabOff;s.focused.background=s.normal.background;s.normal.textColor=White;s.padding=new RectOffset(23,4,0,0);if(active)tabA=s;else tabB=s;return s;}
  internal static void TabIcon(Rect r,int i){Init();GUI.DrawTexture(new Rect(r.x+7,r.y+(r.height-17)/2,17,17),icons[i],ScaleMode.ScaleToFit);}
  internal static bool Utility(Rect r,int i){Init();bool click=GUI.Button(r,GUIContent.none,GUIStyle.none);float s=GUIUtility.hotControl!=0&&Event.current.mousePosition.x>=r.x&&Event.current.mousePosition.x<=r.xMax&&Event.current.mousePosition.y>=r.y&&Event.current.mousePosition.y<=r.yMax?.91f:1f;Rect q=new Rect(r.center.x-r.width*s/2,r.center.y-r.height*s/2,r.width*s,r.height*s);GUI.DrawTexture(q,circle);GUI.DrawTexture(new Rect(q.x+q.width*.24f,q.y+q.height*.24f,q.width*.52f,q.height*.52f),icons[i],ScaleMode.ScaleToFit);return click;}
 }
}

