using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class Hands001Builder
{
 const string Source="Assets/ThirdParty/ParaArms/";
 public static string Build(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");
  if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/BeachCourt.unity")throw new Exception("Open BeachCourt first");
  if(GameObject.Find("HANDS001 Arm Rig"))throw new Exception("Already built");
  var cam=Camera.main;if(!cam)throw new Exception("Missing Eye Camera");
  var old=cam.transform.Find("Arm Viewmodel - replaceable rig");if(!old)throw new Exception("Previous arm rig missing");
  old.gameObject.SetActive(false);
  var anchor=new GameObject("HANDS001 Arm Rig");anchor.transform.SetParent(cam.transform,false);
  anchor.transform.localPosition=new Vector3(0,-.28f,-.04f);
  anchor.transform.localRotation=Quaternion.identity;
  var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"FPS ARMS RIG 1.fbx");if(!asset)throw new Exception("Missing CC0 arms");
  var inst=(GameObject)PrefabUtility.InstantiatePrefab(asset);inst.name="Para athletic arms";inst.transform.SetParent(anchor.transform,false);
  var path="Assets/GeneratedCourt/HANDS001 Skin.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
  AssetDatabase.ImportAsset(Source+"new_diff.png",ImportAssetOptions.ForceSynchronousImport); var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"new_diff.png"); if(!tex)throw new Exception("Missing skin texture");mat.SetTexture("_BaseMap",tex);mat.color=new Color(1f,.96f,.91f);mat.SetFloat("_Smoothness",.27f);mat.SetFloat("_Metallic",0);EditorUtility.SetDirty(mat);
  int bones=0,verts=0,tris=0;
  foreach(var s in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
   s.sharedMaterial=mat;s.shadowCastingMode=ShadowCastingMode.Off;s.receiveShadows=false;s.updateWhenOffscreen=true;bones+=s.bones.Length;verts+=s.sharedMesh.vertexCount;tris+=s.sharedMesh.triangles.Length/3;
  }
  foreach(var c in inst.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
  foreach(var a in inst.GetComponentsInChildren<Animator>(true))a.enabled=false;
  var rigType=Type.GetType("VolleyballHandRig, Assembly-CSharp"); if(rigType==null)throw new Exception("Compile VolleyballHandRig first");var rig=anchor.AddComponent(rigType);var rigSO=new SerializedObject(rig);rigSO.FindProperty("rightReadyWrist").vector3Value=new Vector3(.23f,-.21f,.43f);rigSO.FindProperty("leftReadyWrist").vector3Value=new Vector3(-.23f,-.21f,.43f);rigSO.ApplyModifiedProperties();EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
  return "Arms installed. "+bones+" bones, "+verts+" vertices, "+tris+" triangles, texture "+tex.width+"x"+tex.height;
 }
}



