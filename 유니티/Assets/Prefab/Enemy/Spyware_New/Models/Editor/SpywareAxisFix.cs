using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
[InitializeOnLoad] public static class SpywareAxisFix {
 static SpywareAxisFix(){EditorApplication.delayCall+=Run;}
 static void Run(){
 string report=@"C:/Users/Happy^^/Documents/Codex/2026-09-29/referenced-chatgpt-conversation-this-is-an/work/Spyware_AxisFix/result2.txt";
 if(File.Exists(report))return;
 if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;EditorApplication.delayCall+=Run;return;}
 try{
 var p="Assets/Boss 1/Models/Spyware.fbx";
 var importer=(ModelImporter)AssetImporter.GetAtPath(p);
 if(importer.bakeAxisConversion || !importer.preserveHierarchy){importer.bakeAxisConversion=false;importer.preserveHierarchy=true;importer.SaveAndReimport();}
 var go=AssetDatabase.LoadAssetAtPath<GameObject>(p);
 var clips=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
 string s="Model root: "+go.transform.localEulerAngles+"\nAvailable: "+string.Join(",",clips.Select(c=>c.name))+"\n";
 foreach(string name in new[]{"Move","Attack","Die"}){
 var src=clips.FirstOrDefault(c=>c.name==name || c.name.EndsWith("|"+name));
 if(src==null)throw new System.Exception("Missing take "+name);
 var dst=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Boss 1/Animations/"+name+".anim");
 EditorUtility.CopySerialized(src,dst);dst.name=name;EditorUtility.SetDirty(dst);
 var instance=Object.Instantiate(go);instance.hideFlags=HideFlags.HideAndDontSave;
 foreach(var t in new[]{0f,src.length*.25f,src.length*.5f,src.length*.75f,src.length}){
 dst.SampleAnimation(instance,t);
 s+=name+" "+t+" root="+instance.transform.localEulerAngles+"\n";
 if(Quaternion.Angle(instance.transform.localRotation,Quaternion.identity)>.1f)throw new System.Exception("Root not zero: "+s);
 }
 Object.DestroyImmediate(instance);
 }
 AssetDatabase.SaveAssets();File.WriteAllText(report,"PASS\n"+s);
 }catch(System.Exception e){File.WriteAllText(report,"ERROR\n"+e);}
 }
}

