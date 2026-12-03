using UnityEngine;
namespace CNRMovementMod {
public static class MovementEntry {
 public const string Version = "0.1.14";
 public static void Load(){
  if(!PlayerPrefs.HasKey("CNRMovementExperimental")){PlayerPrefs.SetInt("CNRMovementExperimental",1);PlayerPrefs.Save();}
  if(GameObject.Find("CNRMovementExperimentalRoot")!=null)return;
  Debug.Log("[CNRMovement] "+Version+" built into CNRMod; enabled by default");
  var go=new GameObject("CNRMovementExperimentalRoot");
  go.AddComponent<LocalMovementBridge>();UnityEngine.Object.DontDestroyOnLoad(go);
 }
 // Optional local UI can call this; local input only.
 public static void RequestSlide(){LocalMovementBridge b=UnityEngine.Object.FindObjectOfType(typeof(LocalMovementBridge)) as LocalMovementBridge;if(b!=null)b.RequestSlide();}
}
}

