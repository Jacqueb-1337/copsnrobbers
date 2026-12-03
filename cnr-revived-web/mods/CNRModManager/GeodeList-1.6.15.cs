using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace CNRModManager {
 public partial class ModManagerHook {
  int _geodeMode=0,_geodeSelectedInstalled=-1;
  bool _geodeSearch=true;
  GUIStyle _geodeInput;
  readonly List<int> _geodeVisible=new List<int>();
  void ResetGeodeScroll(){CancelFixedPointer();_scroll=Vector2.zero;_kinetics.Reset();_kinetics.Max=0;}
  void DrawGeodeModes(Rect frame){
   for(int i=0;i<3;i++){
    Rect r=new Rect(frame.x-24,frame.y+55+i*23,20,20);
    if(GeodeFixed.Mode(r,i,_geodeMode==i)){_geodeMode=i;ResetGeodeScroll();}
   }
  }
  bool DrawGeodeList(Rect area){
   bool installed=_tab==0;
   if(_tab==2||_detailModIdx>=0||_configModIdx>=0||_geodeSelectedInstalled>=0)return false;
   float header=0;
   if(_geodeSearch){
    Rect search=new Rect(area.x+3,area.y+2,area.width-6,20);
    GeodeFixed.Panel(search,new Color32(83,65,109,255),new Color32(113,91,139,255));
    if(_geodeInput==null)_geodeInput=GeodeFixed.Input(MakeInputStyle());
    GUI.SetNextControlName("geode-search"); string q=GUI.TextField(new Rect(search.x+5,search.y+1,search.width-31,18),_modSearch,_geodeInput);
    if(q!=_modSearch){_modSearch=q;ResetGeodeScroll();}
    if(string.IsNullOrEmpty(_modSearch)&&GUI.GetNameOfFocusedControl()!="geode-search")
     GeodeFixed.Text(new Rect(search.x+8,search.y+2,search.width-38,16),"Search",10,GeodeFixed.Muted,false);
    if(GeodeFixed.Button(new Rect(search.xMax-23,search.y+2,19,16),"X",false)){_modSearch="";ResetGeodeScroll();GUI.FocusControl(null);}
    header=24;
   }
   if(_pendingUpdates.Count>0&&!_batchRunning){
    Rect banner=new Rect(area.x+3,area.y+header,area.width-6,22);
    GeodeFixed.Panel(banner,new Color32(88,64,118,255),new Color32(139,89,173,255));
    GeodeFixed.Text(new Rect(banner.x+6,banner.y,banner.width-84,22),_pendingUpdates.Count+" updates available",11,GeodeFixed.Gold,false);
    if(GeodeFixed.Button(new Rect(banner.xMax-74,banner.y+2,70,18),"Update all",true))StartBatchUpdate();
    header+=24;
   }
   if(_batchRunning||_batchNeedsRestart){
    Rect banner=new Rect(area.x+3,area.y+header,area.width-6,22);
    GeodeFixed.Text(banner,_batchRunning?"Updating "+_batchDone+" / "+_batchTotal:"Restart required",11,GeodeFixed.Gold,false);
    if(!_batchRunning&&GeodeFixed.Button(new Rect(banner.xMax-74,banner.y+1,70,19),"Restart",true))RestartApp();
    header+=24;
   }
   _geodeVisible.Clear();int count=installed?_installedMods.Count:_browseMods.Count;
   for(int i=0;i<count;i++){
    string name=installed?_installedMods[i].displayName:_browseMods[i].name;
    if(string.IsNullOrEmpty(_modSearch)||(name??"").IndexOf(_modSearch,StringComparison.OrdinalIgnoreCase)>=0)_geodeVisible.Add(i);
   }
   _listViewport=new Rect(area.x,area.y+header,area.width,Mathf.Max(1,area.height-header));
   _scrollTrack=new Rect(area.xMax+5,_listViewport.y+1,7,_listViewport.height-2);
   int columns=_geodeMode==2?4:1;float gap=2,rowHeight=_geodeMode==2?100:_geodeMode==1?40:30;
   float width=(_listViewport.width-gap*(columns+1))/columns;
   float total=Mathf.CeilToInt(_geodeVisible.Count/(float)columns)*(rowHeight+gap)+gap;
   _kinetics.Max=Mathf.Max(0,total-_listViewport.height);_scroll.y=Mathf.Clamp(_scroll.y,0,_kinetics.Max);
   HandleFixedPointer(); GUI.BeginGroup(_listViewport);
   if(_geodeVisible.Count==0){ string msg=installed?"No installed mods":(_browseFetching?_browseStatus:(!string.IsNullOrEmpty(_browseStatus)?_browseStatus:"No mods found")); GeodeFixed.Text(new Rect(4,8,_listViewport.width-8,30),msg,10,GeodeFixed.Muted,true); if(!installed&&!_browseFetching&&FixedListButton(new Rect(_listViewport.width*.5f-38,42,76,23),"Retry",true))StartFetchBrowse(); }
   for(int n=0;n<_geodeVisible.Count;n++){
    Rect row=new Rect(gap+(n%columns)*(width+gap),gap+(n/columns)*(rowHeight+gap)-_scroll.y,width,rowHeight);
    if(row.yMax<0||row.y>_listViewport.height)continue;
    if(installed)DrawGeodeInstalledRow(row,_geodeVisible[n],n);
    else DrawGeodeRepoRow(row,_geodeVisible[n],n);
   }
   GUI.EndGroup();
   return true;
  }
  void GeodeRowBase(Rect r,int n){GeodeFixed.Panel(r,n%2==0?new Color32(54,39,72,255):new Color32(45,32,62,255),new Color32(61,45,80,255));}
  void GeodeRowIcon(Rect r,string name){
   GeodeFixed.Panel(r,new Color32(91,67,122,255),new Color32(155,119,185,255));
   GeodeFixed.Text(r,GeodeSkin.Initials(name),13,Color.white,true);
  }
  void DrawGeodeInstalledRow(Rect r,int i,int n){
   if(i<0||i>=_installedMods.Count)return;
   var m=_installedMods[i];GeodeRowBase(r,n);
   bool core=m.filename.Equals("CNRMod.dll",StringComparison.OrdinalIgnoreCase);
   string latest=GetLatestVersionFromRepo(m.filename);bool update=!string.IsNullOrEmpty(latest)&&!string.IsNullOrEmpty(m.version)&&CompareVersions(m.version,latest)<0;
   int repo=-1;for(int j=0;j<_browseMods.Count;j++)if(string.Equals(_browseMods[j].filename,m.filename,StringComparison.OrdinalIgnoreCase)){repo=j;break;}
   bool grid=_geodeMode==2;float sz=grid?30:r.height-8;
   Rect icon=new Rect(grid?r.center.x-sz/2:r.x+5,r.y+4,sz,sz);GeodeRowIcon(icon,m.displayName);
   Rect title=grid?new Rect(r.x+3,r.y+37,r.width-6,15):new Rect(icon.xMax+6,r.y+2,r.width-sz-106,15);
   GeodeFixed.Text(title,m.displayName,13,Color.white,grid);
   Rect ver=grid?new Rect(r.x+3,r.y+54,r.width-6,14):new Rect(title.x,r.y+16,title.width,13);
   GeodeFixed.Text(ver,"v"+m.version,10,update?GeodeFixed.Gold:GeodeFixed.Green,grid);
   Rect action=grid?new Rect(r.x+7,r.yMax-22,r.width-14,18):new Rect(r.xMax-58,r.center.y-10,53,20);
   if(FixedListButton(action,"View",false)){
    _geodeSelectedInstalled=i;ResetGeodeScroll();
    
   }
  }
  void DrawGeodeRepoRow(Rect r,int i,int n){
   if(i<0||i>=_browseMods.Count)return;RepoMod mod=_browseMods[i];GeodeRowBase(r,n);
   bool installed=IsUiInstalled(mod.filename);string iv=installed?GetUiVersion(mod.filename):"";
   bool current=installed&&!string.IsNullOrEmpty(iv)&&CompareVersions(iv,mod.latestVersion)>=0;
   bool grid=_geodeMode==2;float sz=grid?30:r.height-8;
   Rect icon=new Rect(grid?r.center.x-sz/2:r.x+5,r.y+4,sz,sz);GeodeRowIcon(icon,mod.name);
   Rect title=grid?new Rect(r.x+3,r.y+37,r.width-6,15):new Rect(icon.xMax+6,r.y+2,r.width-sz-119,15);
   GeodeFixed.Text(title,mod.name,13,Color.white,grid);
   Rect ver=grid?new Rect(r.x+3,r.y+52,r.width-6,14):new Rect(title.x,r.y+16,title.width,13);
   GeodeFixed.Text(ver,"v"+mod.latestVersion,10,GeodeFixed.Green,grid);
   if(_geodeMode==1)GeodeFixed.Text(new Rect(title.x,r.y+28,title.width,10),mod.description,9,GeodeFixed.Muted,false);
   Rect get=grid?new Rect(r.x+4,r.yMax-21,r.width-8,17):new Rect(r.xMax-57,r.center.y-10,52,20);
   if(FixedListButton(get,current?"View":installed?"Update":"Get",!current)){
    if(current){_detailModIdx=i;ResetGeodeScroll();}else StartCoroutine(InstallRepoMod(mod));
   }
   if(!grid&&FixedListButton(new Rect(get.x-42,get.y,38,get.height),"Info",false)){_detailModIdx=i;ResetGeodeScroll();}
   if(grid&&FixedListHit(new Rect(r.x,r.y,r.width,r.height-25))){_detailModIdx=i;ResetGeodeScroll();}
  }
  void DrawGeodeInstalledDetail(){
   int i=_geodeSelectedInstalled;if(i<0||i>=_installedMods.Count){_geodeSelectedInstalled=-1;return;}
   var m=_installedMods[i];
   if(GUILayout.Button("Back",MakeBtnStyle(12,Color.white),GUILayout.Width(65))){_geodeSelectedInstalled=-1;_detailModIdx=-1;ResetGeodeScroll();return;}
   GUILayout.Label(m.displayName,MakeLabelStyle(17,Color.white,1));GUILayout.Label("v"+m.version,MakeLabelStyle(12,GeodeFixed.Green));
   bool core=m.filename.Equals("CNRMod.dll",StringComparison.OrdinalIgnoreCase);
   if(!core){
    bool au=GetUiAutoUpdate(m.filename);bool next=GUILayout.Toggle(au,"Auto-update",MakeToggleStyle(12,Color.white));if(next!=au){SetAutoUpdate(m.filename,next);CheckForUpdates();}
    if(GUILayout.Button("Remove",MakeBtnStyle(12,Color.red),GUILayout.Width(85))){try{File.Delete(Path.Combine(ModManagerEntry.ModsDir,m.filename));_geodeSelectedInstalled=-1;_detailModIdx=-1;RefreshInstalledMods();_batchNeedsRestart=true;}catch(Exception e){_statusMsg=e.Message;}return;}
   }
   Type cfg=GetUiConfigType(m.filename);
   if(cfg!=null&&GUILayout.Button("Settings",MakeBtnStyle(12,Color.white),GUILayout.Width(85))){_configModIdx=i;_configType=cfg;_configEntries=LoadConfigEntries(cfg);_configDirty=false;_configNeedsRestart=false;ResetGeodeScroll();}
   if(!string.IsNullOrEmpty(_statusMsg))GUILayout.Label(_statusMsg,MakeLabelStyle(12,GeodeFixed.Gold));
  }
 }
}

