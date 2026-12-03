using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace CNRMods {
 public partial class EconomyHook {
  sealed class ResourceRow {
   public string Name, Status, PreviewPath;
   public int Type, Total, Cached;
   public bool Category, Required, Available;
   public OfficialMapEntry Map;
  }
  readonly List<ResourceRow> _resourceRows=new List<ResourceRow>();
  readonly ResourceScroll _resourceMotion=new ResourceScroll();
  bool _resourceDown,_resourceDrag,_resourceBar,_resourceTap;
  Vector2 _resourceStart,_resourceEnd;
  float _resourcePrev,_resourceOpened,_resourceNextScan,_resourceLastStep,_resourceClosing=-1f,_resourceClosingFrom; int _resourceMode;
  int _resourceMissing;
  Rect _resourceViewport,_resourceRail;
  static readonly Color RInk=new Color32(25,17,37,255), RGold=new Color32(255,213,106,255), RMuted=new Color32(182,169,195,255), RGreen=new Color32(119,225,108,255);
  void ResetResourcePanel(){
   _resourceDown=_resourceDrag=_resourceBar=_resourceTap=false;_resourceMotion.Reset();
   _resourceClosing=-1f;_resourceOpened=Time.realtimeSinceStartup;_resourceNextScan=0;_resourceLastStep=_resourceOpened;_resourceRows.Clear();
  }
  void AddResourceCategory(string title,int type,int total){
   if(total==0)return;
   _resourceRows.Add(new ResourceRow{Name=title,Type=type,Category=true,Total=total,Cached=DlCountCached(type)});
  }
  void AddResourceItem(string name,bool cached,string status,string preview){
   _resourceRows.Add(new ResourceRow{Name=name,Available=cached,Status=status,PreviewPath=preview});
  }
  void ScanResourceRows(){
   _resourceRows.Clear();_resourceMissing=DlCountMissing();
   AddResourceCategory("Maps",0,ContentManager.OfficialMaps.Length);
   if(_dlExpandMaps)foreach(var m in ContentManager.OfficialMaps){
    bool cached=File.Exists(ContentManager.MapCacheDir+m.Id+".json");
    bool req=!string.IsNullOrEmpty(_dlHighlightMapId)&&string.Equals(m.Id,_dlHighlightMapId,StringComparison.OrdinalIgnoreCase);
    _resourceRows.Add(new ResourceRow{Name=string.IsNullOrEmpty(m.Name)?m.Id:m.Name,Map=m,Required=req,Available=cached,Status=cached?"Cached":req?"Required":"Missing"});
   }
   AddResourceCategory("Textures",1,ContentManager.OfficialTextures.Length);
   if(_dlExpandTex)foreach(var t in ContentManager.OfficialTextures){
    bool cached=File.Exists(ContentManager.TexCacheDir+t.Id+".png");AddResourceItem(t.Id,cached,cached?"Cached":"Missing",ContentManager.TexCacheDir+t.Id+".png");
   }
   AddResourceCategory("Skins",2,ContentManager.OfficialSkins.Length);
   if(_dlExpandSkins)foreach(var s in ContentManager.OfficialSkins){
    bool cached=File.Exists(ContentManager.SkinCacheDir+s.Id+".png");
    string status=!cached?"Missing":PlayerPrefs.GetString("CNR_EquippedDLCSkin","")==s.Id?"Equipped":PlayerPrefs.GetInt("CNR_DLC_owned_"+s.Id,0)!=0?"Owned":"Go to Shop";
    AddResourceItem(string.IsNullOrEmpty(s.DisplayName)?s.Id:s.DisplayName,cached,status,ContentManager.SkinCacheDir+s.Id+".png");
   }
   AddResourceCategory("Guns",3,ContentManager.OfficialGuns.Length);
   if(_dlExpandGuns)foreach(var g in ContentManager.OfficialGuns){
    bool cached=File.Exists(ContentManager.GunCacheDir+g.Id+(g.Url.EndsWith(".png")?".png":".json"));
    AddResourceItem(string.IsNullOrEmpty(g.DisplayName)?g.Id:g.DisplayName,cached,cached?"Cached":"Missing",ContentManager.GunCacheDir+g.Id+".png");
   }
   _resourceNextScan=Time.realtimeSinceStartup+.5f;
  }
  void ResourcePointer(){
   Event e=Event.current;Vector2 p=e.mousePosition;float now=Time.realtimeSinceStartup;
   _resourceTap=false;
   if(e.type==EventType.MouseDown&&e.button==0){
    _resourceDown=_resourceDrag=_resourceBar=false;
    _resourceBar=_resourceMotion.Max>0&&_resourceRail.Contains(p);
    if(!_resourceBar&&!_resourceViewport.Contains(p))return;
    _resourceDown=true;_resourceStart=p;_resourcePrev=p.y;_resourceMotion.Begin(now);
    if(_resourceBar)ResourceBar(p.y);e.Use();
   }else if(e.type==EventType.MouseDrag&&_resourceDown){
    if(!_resourceDrag&&(p-_resourceStart).sqrMagnitude>=25)_resourceDrag=true;
    if(_resourceBar)ResourceBar(p.y);
    else if(_resourceDrag){_dlScroll.y=_resourceMotion.Drag(_dlScroll.y,_resourcePrev-p.y,now);_resourcePrev=p.y;}
    e.Use();
   }else if(e.type==EventType.MouseUp&&_resourceDown){
    _resourceEnd=p;_resourceTap=!_resourceBar&&!_resourceDrag&&(p-_resourceStart).sqrMagnitude<25&&_resourceViewport.Contains(p);
    _resourceDown=false;_resourceMotion.Release(now);e.Use();
   }
  }
  void ResourceBar(float y){_dlScroll.y=Mathf.Clamp01((y-_resourceRail.y)/Mathf.Max(1,_resourceRail.height))*_resourceMotion.Max;}
  bool ResourceHit(Rect r){
   if(!_resourceTap)return false;
   Vector2 o=new Vector2(_resourceViewport.x,_resourceViewport.y);
   if(!r.Contains(_resourceStart-o)||!r.Contains(_resourceEnd-o))return false;
   _resourceTap=false;return true;
  }
  void ResourceFill(Rect r,Color c){if(Event.current.type!=EventType.Repaint)return;Color old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
  void ResourceCard(Rect r,Color c,Color edge){ResourceFill(r,edge);ResourceFill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),c);}
  readonly Dictionary<int,GUIStyle> _resourceLabels=new Dictionary<int,GUIStyle>();
  void ResourceText(Rect r,string value,int size,Color color,TextAnchor align,bool bold){
   int key=size*100+(int)align*2+(bold?1:0);
   GUIStyle st;
   if(!_resourceLabels.TryGetValue(key,out st)){
    st=new GUIStyle(GUI.skin.label);st.fontSize=size;st.alignment=align;st.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;st.clipping=TextClipping.Clip;st.padding=new RectOffset(0,0,0,0);_resourceLabels[key]=st;
   }
   st.normal.textColor=color;GUI.Label(r,value??"",st);
  }
  bool ResourceButton(Rect r,string label,bool enabled,bool list){
   ResourceCard(r,enabled?new Color32(56,98,180,255):new Color32(53,43,65,255),enabled?new Color32(146,181,244,255):new Color32(90,78,106,255));
   ResourceText(r,label,11,enabled?Color.white:RMuted,TextAnchor.MiddleCenter,true);
   if(!enabled)return false;
   return list?ResourceHit(r):GUI.Button(r,GUIContent.none,GUIStyle.none);
  }
  void ResourceProgress(Rect r,float p,Color color){
   ResourceFill(r,new Color32(15,10,25,255));ResourceFill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(p),r.height),color);
  }
  void ResourceClose(){
   if(_resourceClosing>=0)return;_resourceClosing=Time.realtimeSinceStartup;_resourceClosingFrom=Mathf.Clamp01((_resourceClosing-_resourceOpened)/.24f);_resourceDown=false;_resourceTap=false;_resourceMotion.Reset();
  }
  void DrawResourcePanel(){
   float now=Time.realtimeSinceStartup;
   if(_resourceOpened<=0)ResetResourcePanel();
   if(!_resourceDown&&Event.current.type==EventType.Repaint&&now>=_resourceNextScan)ScanResourceRows();
   float vw=ECO_REF_W,vh=Screen.height/(Screen.width/ECO_REF_W);
   float w=Mathf.Min(468f,vw-20),h=Mathf.Min(244f,vh-18);
   Rect f=new Rect((vw-w)*.5f,(vh-h)*.5f,w,h);
   _dlWinRect=f;
   Matrix4x4 old=GUI.matrix;
   float t=_resourceClosing>=0?Mathf.Clamp01(_resourceClosingFrom-(now-_resourceClosing)/.24f):Mathf.Clamp01((now-_resourceOpened)/.24f); if(_resourceClosing>=0&&t<=0){_showDownloads=false;_ecoLastToggle=Time.unscaledTime;_dlHighlightMapId="";return;} if(_resourceClosing>=0&&(Event.current.isMouse||Event.current.isKey))Event.current.Use();float q=t-1f;
   float scale=.82f+.18f*(1+2.1f*q*q*q+1.1f*q*q);
   GUIUtility.ScaleAroundPivot(new Vector2(scale,scale),f.center);
   ResourceCard(f,RInk,new Color32(135,109,167,255));
   ResourceFill(new Rect(f.x+12,f.y,f.width-24,3),RGold);
   ResourceFill(new Rect(f.x+12,f.yMax-3,f.width-24,3),RGold);
   ResourceText(new Rect(f.x+14,f.y+7,w-70,24),"Resource Downloader",18,Color.white,TextAnchor.MiddleLeft,true);
   if(ResourceButton(new Rect(f.xMax-37,f.y+8,24,22),"X",true,false)){ResourceClose();GUI.matrix=old;return;}
   DrawResourceModes(f); float y=f.y+37;
   if(ResourceButton(new Rect(f.x+12,y,70,25),"Refresh",!_dlBatchRunning&&Time.unscaledTime-_dlRefreshTime>5,false)){
    _dlRefreshTime=Time.unscaledTime;ContentManager.RequestRefresh();_resourceNextScan=0;
   }
   string all=_resourceMissing==0?"All automatic resources cached":"Download All ("+_resourceMissing+")";
   if(ResourceButton(new Rect(f.x+88,y,w-100,25),_dlBatchRunning?"Downloading "+_dlBatchDone+"/"+_dlBatchTotal:all,!_dlBatchRunning&&_resourceMissing>0,false))StartCoroutine(BatchDownload(-1));
   y+=31;
   if(_dlBatchRunning){
    ResourceText(new Rect(f.x+14,y,w-28,16),_dlBatchCurrent,10,RMuted,TextAnchor.MiddleLeft,false);
    ResourceProgress(new Rect(f.x+14,y+18,w-28,4),_dlBatchTotal>0?(_dlBatchDone+Mathf.Clamp01(_dlProgress01))/_dlBatchTotal:0,RGreen);y+=27;
   }
   if(!string.IsNullOrEmpty(_dlLastError)){
    ResourceText(new Rect(f.x+14,y,w-28,16),_dlLastError,10,RGold,TextAnchor.MiddleLeft,false);y+=18;
   }
   _resourceViewport=new Rect(f.x+12,y,w-30,Mathf.Max(25,f.yMax-y-13));
   _resourceRail=new Rect(_resourceViewport.xMax+4,y,8,_resourceViewport.height);
   float total=LayoutResourceRows(_resourceViewport.width);
   _resourceMotion.Max=Mathf.Max(0,total-_resourceViewport.height);
   if(Event.current.type==EventType.Repaint){
    if(!_resourceDown)_dlScroll.y=_resourceMotion.Step(_dlScroll.y,now-_resourceLastStep);
    _resourceLastStep=now;
   }
   _dlScroll.y=Mathf.Clamp(_dlScroll.y,0,_resourceMotion.Max);
   ResourcePointer();
   GUI.BeginGroup(_resourceViewport);
   for(int i=0;i<_resourceRows.Count;i++){Rect rr=_resourceRects[i];rr.y-=_dlScroll.y;if(rr.yMax>=0&&rr.y<_resourceViewport.height)DrawResourceRow(_resourceRows[i],rr);}
   if(_resourceRows.Count==0)ResourceText(new Rect(0,12,_resourceViewport.width,30),ContentManager.Ready?"No resources available":"Loading resource manifest...",13,RMuted,TextAnchor.MiddleCenter,true);
   GUI.EndGroup();_resourceTap=false;
   if(_resourceMotion.Max>0){
    ResourceFill(_resourceRail,new Color32(46,32,61,255));
    float thumb=Mathf.Max(16,_resourceRail.height*_resourceViewport.height/total);
    ResourceFill(new Rect(_resourceRail.x,_resourceRail.y+(_resourceRail.height-thumb)*_dlScroll.y/_resourceMotion.Max,8,thumb),RMuted);
   }
   GUI.matrix=old;
   if(Event.current.isMouse||Event.current.isKey)Event.current.Use();
  }
  void DrawResourceRow(ResourceRow row,Rect r){
   Color edge=new Color32(91,69,112,255);
   if(row.Category){
    ResourceCard(r,new Color32(54,38,73,255),edge);
    bool expanded=DlGetExpanded(row.Type);
    ResourceText(new Rect(r.x+8,r.y+2,17,19),expanded?"-":"+",15,RGold,TextAnchor.MiddleCenter,true);
    ResourceText(new Rect(r.x+29,r.y+1,r.width-145,20),row.Name,14,Color.white,TextAnchor.MiddleLeft,true);
    string count=row.Cached+"/"+row.Total+" cached";
    ResourceText(new Rect(r.x+29,r.y+20,r.width-145,12),count,10,RMuted,TextAnchor.MiddleLeft,false);
    Rect action=new Rect(r.xMax-107,r.y+7,99,22);
    if(row.Cached<row.Total){
     if(ResourceButton(action,"Download",!_dlBatchRunning,true))StartCoroutine(BatchDownload(row.Type));
    }else ResourceText(action,"Complete",11,RGreen,TextAnchor.MiddleCenter,true);
    if(ResourceHit(new Rect(r.x,r.y,r.width-112,r.height))){DlSetExpanded(row.Type,!expanded);_resourceNextScan=0;_resourceMotion.Reset();}
   }else DrawResourceItem(row,r,edge);
  }
  void DrawResourceItem(ResourceRow row,Rect r,Color edge){
   ResourceCard(r,new Color32(37,27,52,255),row.Required?RGold:edge);
   Color c=row.Required?RGold:row.Available?RGreen:RMuted;
   Rect action;
   string name=(row.Required?"Required: ":"")+row.Name;
   if(_resourceMode==2){
    DrawResourcePreview(row,new Rect(r.x+4,r.y+4,r.width-8,53));
    ResourceText(new Rect(r.x+4,r.y+58,r.width-8,17),name,10,c,TextAnchor.MiddleCenter,row.Required);
    action=new Rect(r.x+5,r.yMax-23,r.width-10,19);
   }else{
    float thumb=r.height-6;
    DrawResourcePreview(row,new Rect(r.x+3,r.y+3,thumb,thumb));
    ResourceText(new Rect(r.x+thumb+10,r.y,r.width-thumb-124,r.height),name,_resourceMode==1?13:11,c,TextAnchor.MiddleLeft,row.Required);
    action=new Rect(r.xMax-107,r.y+3,99,r.height-6);
   }
   if(row.Map!=null&&!row.Available&&!string.IsNullOrEmpty(row.Map.Url)){
    if(ResourceButton(action,"Download",!_dlBatchRunning,true))StartCoroutine(DownloadSingleMap(row.Map));
   }else ResourceText(action,row.Status,10,c,TextAnchor.MiddleCenter,true);
  }
 }
}
