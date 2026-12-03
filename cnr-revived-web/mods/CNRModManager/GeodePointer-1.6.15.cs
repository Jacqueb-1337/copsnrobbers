using UnityEngine;
namespace CNRModManager {
 public partial class ModManagerHook {
  bool _fixedDown,_fixedDrag,_fixedBar,_fixedTap;
  Vector2 _fixedStart,_fixedEnd;
  float _fixedPrev;
  bool IsFixedList(){return _tab!=2&&_detailModIdx<0&&_configModIdx<0&&_geodeSelectedInstalled<0;}
  void CancelFixedPointer(){_fixedDown=_fixedDrag=_fixedBar=_fixedTap=false;}
  void HandleFixedPointer(){
   Event e=Event.current;Vector2 p=e.mousePosition;float now=Time.realtimeSinceStartup;
   _fixedTap=false;
   if(e.type==EventType.MouseDown&&e.button==0){
    CancelFixedPointer();
    _fixedBar=_kinetics.Max>0&&_scrollTrack.Contains(p);
    if(!_fixedBar&&!_listViewport.Contains(p))return;
    _fixedDown=true;_fixedStart=p;_fixedPrev=p.y;_kinetics.Begin(now);
    if(_fixedBar)FixedBar(p.y);e.Use();
   }else if(e.type==EventType.MouseDrag&&_fixedDown){
    if(!_fixedDrag&&(p-_fixedStart).sqrMagnitude>=36)_fixedDrag=true;
    if(_fixedBar)FixedBar(p.y);
    else if(_fixedDrag){_scroll.y=_kinetics.Drag(_scroll.y,_fixedPrev-p.y,now);_fixedPrev=p.y;}
    e.Use();
   }else if(e.type==EventType.MouseUp&&_fixedDown){
    _fixedEnd=p;_fixedTap=!_fixedBar&&!_fixedDrag&&(p-_fixedStart).sqrMagnitude<36&&_listViewport.Contains(p);
    _fixedDown=false;_kinetics.Release(now);e.Use();
   }
  }
  void FixedBar(float y){_scroll.y=Mathf.Clamp01((y-_scrollTrack.y)/Mathf.Max(1,_scrollTrack.height))*_kinetics.Max;}
  bool FixedListHit(Rect r){
   if(!_fixedTap)return false;
   Vector2 o=new Vector2(_listViewport.x,_listViewport.y);
   if(!r.Contains(_fixedStart-o)||!r.Contains(_fixedEnd-o))return false;
   _fixedTap=false;return true;
  }
  bool FixedListButton(Rect r,string label,bool blue){GeodeFixed.Button(r,label,blue);return FixedListHit(r);}
 }
}
