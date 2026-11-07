using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Linq;
[InitializeOnLoad]
public static class FixInterruptGround {
 const string P="Assets/New_Art/Towers/Interrupts/Interrupt_LV1/Prefabs/Interrupt_LV1.prefab";
 const string O="C:/Users/Happy^^/Documents/Codex/2026-09-29/referenced-chatgpt-conversation-this-is-an/work/Turret_Upgrades/InterruptGround";
 static FixInterruptGround(){if(!File.Exists(O+"/Complete.txt"))EditorApplication.delayCall+=Run;}
 static float Bottom(GameObject go){var r=go.GetComponentsInChildren<Renderer>(true);if(r.Length==0)throw new Exception("No renderers");return r.Min(x=>x.bounds.min.y);}
 static void Run(){
  if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Run;return;}
  GameObject go=null;
  try{
   Directory.CreateDirectory(O);File.Copy(P,O+"/Before.prefab",true);
   go=PrefabUtility.LoadPrefabContents(P);
   if(go.transform.childCount!=1)throw new Exception("Expected one visual root");
   var child=go.transform.GetChild(0);
   float before=Bottom(go)-go.transform.position.y;
   Vector3 old=child.localPosition;
   child.position+=Vector3.up*(-before);
   float after=Bottom(go)-go.transform.position.y;
   if(Mathf.Abs(after)>.0001f)throw new Exception("Ground alignment failed "+after);
   var corrected=child.localPosition;
   PrefabUtility.SaveAsPrefabAsset(go,P);
   PrefabUtility.UnloadPrefabContents(go);go=null;
   go=PrefabUtility.LoadPrefabContents(P);
   var check=Bottom(go)-go.transform.position.y;
   if(Mathf.Abs(check)>.0001f)throw new Exception("Reopen ground mismatch "+check);
   File.WriteAllText(O+"/Complete.txt","PASS: rendered bounds ground aligned; saved and reopened.\nBefore bottom="+before+"\nAfter bottom="+check+"\nVisual position before="+old.ToString("F6")+"\nVisual position after="+corrected.ToString("F6")+"\nOuter transform, rotation, scale, mesh, materials, Animator and animation assets unchanged.");
  }catch(Exception e){Directory.CreateDirectory(O);File.WriteAllText(O+"/Error.txt",e.ToString());Debug.LogException(e);}
  finally{if(go!=null)PrefabUtility.UnloadPrefabContents(go);}
 }
}
