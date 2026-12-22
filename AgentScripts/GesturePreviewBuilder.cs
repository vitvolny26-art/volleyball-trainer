using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class GesturePreviewBuilder
{
 public static string Build(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
  if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/BeachCourt.unity")throw new Exception("Wrong scene");
  var player=GameObject.Find("First Person Player");
  if(!player||!Camera.main)throw new Exception("No player/camera");
  var rig=Camera.main.GetComponentInChildren<VolleyballHandRig>(true);
  if(!rig)throw new Exception("Hands001 not installed");
  if(player.GetComponent<VolleyballGesturePreview>())throw new Exception("Already configured");
  var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GeneratedCourt/DemoVolleyballTexture.asset");
  if(!texture){texture=new Texture2D(1024,512,TextureFormat.RGBA32,true);texture.wrapMode=TextureWrapMode.Repeat;texture.filterMode=FilterMode.Trilinear;texture.anisoLevel=4;
   Color[] colors=new[]{new Color(.97f,.92f,.77f),new Color(.05f,.24f,.77f),new Color(.98f,.77f,.055f)};
   var px=new Color[1024*512];for(int y=0;y<512;y++)for(int x=0;x<1024;x++){
    float u=x/1024f,v=y/512f;float phase=u*6f+.54f*Mathf.Sin(v*Mathf.PI*2f);
    int panel=((Mathf.FloorToInt(phase)%6)+6)%6;float d=Mathf.Abs(phase-Mathf.Round(phase));float seam=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.006f,.03f,d));
    Color c=colors[(panel/2+panel%2)%3];float grain=.96f+.035f*Mathf.PerlinNoise(x*.31f,y*.31f);c*=Mathf.Lerp(.30f,grain,seam);c.a=1;px[y*1024+x]=c;
   }texture.SetPixels(px);texture.Apply();AssetDatabase.CreateAsset(texture,"Assets/GeneratedCourt/DemoVolleyballTexture.asset");}
  var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/GeneratedCourt/DemoVolleyball.mat");if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,"Assets/GeneratedCourt/DemoVolleyball.mat");}
  mat.SetTexture("_BaseMap",texture);mat.color=Color.white;mat.SetFloat("_Smoothness",.38f);mat.SetFloat("_Metallic",0);EditorUtility.SetDirty(mat);
  var ball=GameObject.CreatePrimitive(PrimitiveType.Sphere);ball.name="Gesture Preview Volleyball (visual only)";ball.transform.localScale=Vector3.one*.214f;ball.GetComponent<Renderer>().sharedMaterial=mat;ball.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;UnityEngine.Object.DestroyImmediate(ball.GetComponent<Collider>());
  var component=player.AddComponent<VolleyballGesturePreview>();component.Configure(rig,Camera.main.transform,ball.transform);ball.SetActive(false);EditorUtility.SetDirty(component);
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "Three keyboard previews saved: 1 serve, 2 set, 3 bump. Ball is a 21.4 cm visual prop; no collision or scoring.";
 }
}

