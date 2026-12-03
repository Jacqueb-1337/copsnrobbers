using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace CNRMods {
 public partial class EconomyHook {
  readonly List<Rect> _resourceRects=new List<Rect>();
  float LayoutResourceRows(float width){
   _resourceRects.Clear();float y=0;int col=0;
   const float gap=3;int cols=4;float cw=(width-12-gap*(cols-1))/cols;
   foreach(ResourceRow row in _resourceRows){
    if(row.Category){
     if(col!=0){y+=104;col=0;}
     _resourceRects.Add(new Rect(0,y,width,36));y+=39;
    }else if(_resourceMode==2){
     _resourceRects.Add(new Rect(12+col*(cw+gap),y,cw,101));
     if(++col==cols){col=0;y+=104;}
    }else{
     float height=_resourceMode==1?48:30;
     _resourceRects.Add(new Rect(12,y,width-12,height-3));y+=height;
    }
   }
   return y+(col!=0?104:0);
  }
  void DrawResourceModes(Rect f){
   for(int i=0;i<3;i++){
    Rect r=new Rect(f.xMax-119+i*26,f.y+8,24,22);
    ResourceCard(r,i==_resourceMode?(Color)new Color32(86,66,120,255):RInk,i==_resourceMode?RGold:RMuted);
    Color c=i==_resourceMode?RGold:RMuted;
    int n=i==0?3:2;
    for(int j=0;j<n;j++){
     float yy=r.y+4+j*(i==0?5:8);
     if(i==2){ResourceFill(new Rect(r.x+4,yy,7,6),c);ResourceFill(new Rect(r.x+13,yy,7,6),c);}
     else {ResourceFill(new Rect(r.x+4,yy,i==0?3:6,i==0?3:6),c);ResourceFill(new Rect(r.x+(i==0?9:12),yy+1,i==0?11:8,2),c);}
    }
    if(GUI.Button(r,GUIContent.none,GUIStyle.none)&&i!=_resourceMode){_resourceMode=i;_dlScroll=Vector2.zero;_resourceMotion.Reset();_resourceDown=_resourceTap=false;}
   }
  }

  sealed class ResourcePreview { public Texture2D Texture; public long Stamp; }
  readonly Dictionary<string,ResourcePreview> _resourcePreviews=new Dictionary<string,ResourcePreview>();
  Texture2D GetResourcePreview(ResourceRow row){
   if(row.Map!=null)return ContentManager.GetMapThumbnail(row.Map.Id);
   string path=row.PreviewPath;
   if(string.IsNullOrEmpty(path)||!File.Exists(path))return null;
   try{
    long stamp=File.GetLastWriteTimeUtc(path).Ticks;
    ResourcePreview prev;
    if(_resourcePreviews.TryGetValue(path,out prev)){
     if(prev.Stamp==stamp)return prev.Texture;
     if(prev.Texture!=null)Destroy(prev.Texture);_resourcePreviews.Remove(path);
    }
    if(_resourcePreviews.Count>=32){
     string key=null;foreach(var pair in _resourcePreviews){key=pair.Key;break;}
     if(key!=null){if(_resourcePreviews[key].Texture!=null)Destroy(_resourcePreviews[key].Texture);_resourcePreviews.Remove(key);}
    }
    Texture2D tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
    if(!tex.LoadImage(File.ReadAllBytes(path))){Destroy(tex);tex=null;}
    if(tex!=null){tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;tex.hideFlags=HideFlags.HideAndDontSave;}
    _resourcePreviews[path]=new ResourcePreview{Texture=tex,Stamp=stamp};return tex;
   }catch{return null;}
  }
  void DrawResourcePreview(ResourceRow row,Rect r){
   ResourceCard(r,new Color32(61,43,82,255),new Color32(94,72,117,255));
   if(Event.current.type!=EventType.Repaint)return;
   Texture2D tex=GetResourcePreview(row);
   if(tex!=null)GUI.DrawTexture(new Rect(r.x+2,r.y+2,r.width-4,r.height-4),tex,ScaleMode.ScaleToFit);
   else ResourceText(r,string.IsNullOrEmpty(row.Name)?"?":row.Name.Substring(0,Mathf.Min(2,row.Name.Length)).ToUpperInvariant(),r.height>35?18:10,RMuted,TextAnchor.MiddleCenter,true);
  }
 }
}
