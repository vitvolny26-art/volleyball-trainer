using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class CourtVisuals002
{
 const string Art="Assets/ThirdParty/PolyHaven/", Dir="Assets/GeneratedCourt/";
 static Texture2D Import(string filename,int max,bool normal=false,bool readable=false,bool panorama=false)
 {
  var p=Art+filename;AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport);
  var i=AssetImporter.GetAtPath(p) as TextureImporter;
  if(i==null)throw new Exception("Missing "+filename);
  i.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
  i.maxTextureSize=max;i.mipmapEnabled=true;i.anisoLevel=12;i.filterMode=FilterMode.Trilinear;i.isReadable=readable;
  i.wrapMode=panorama?TextureWrapMode.Clamp:TextureWrapMode.Repeat;i.textureCompression=TextureImporterCompression.CompressedHQ;i.SaveAndReimport();
  return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
 }
 static void Quality()
 {
  var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");var s=new SerializedObject(asset);
  foreach(var pair in new[]{("m_MSAA",1),("m_MainLightShadowmapResolution",1024),("m_ShadowCascadeCount",1),("m_SoftShadowQuality",1)}){var p=s.FindProperty(pair.Item1);if(p!=null)p.intValue=pair.Item2;}
  foreach(var key in new[]{"m_RequireDepthTexture","m_RequireOpaqueTexture","m_AdditionalLightShadowsSupported"}){var p=s.FindProperty(key);if(p!=null)p.boolValue=false;}
  s.FindProperty("m_ShadowDistance").floatValue=30;s.FindProperty("m_RenderScale").floatValue=1;s.ApplyModifiedProperties();
  var renderer=AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
  foreach(var f in renderer.rendererFeatures)if(f&&f.name.Contains("AmbientOcclusion")){f.SetActive(false);EditorUtility.SetDirty(f);}
  var c=Camera.main.GetUniversalAdditionalCameraData();c.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
  EditorUtility.SetDirty(c);EditorUtility.SetDirty(asset);EditorUtility.SetDirty(renderer);
  PlayerSettings.defaultScreenWidth=1920;PlayerSettings.defaultScreenHeight=1080;PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
 }
 static float Ground(float x,float z) {
  float away=Mathf.Max(Mathf.Abs(z)-14f,Mathf.Max(-x-10f,x-10f));float dune=Mathf.Clamp01(away*.15f)*(.18f+.36f*Mathf.PerlinNoise(x*.09f,z*.08f));
  float coast=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((x-13)/5));return dune*coast-Mathf.SmoothStep(0,.27f,Mathf.Clamp01((x-13)/5));
 }
 static void Plants(Transform root){
  var diff=Import("grass_diffuse.jpg",1024,false,true);var alpha=Import("grass_alpha.jpg",1024,false,true);
  var path=Dir+"Court002GrassAtlas.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  if(!tex){tex=new Texture2D(diff.width,diff.height,TextureFormat.RGBA32,true);tex.anisoLevel=8;tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;var dc=diff.GetPixels32();var ac=alpha.GetPixels32();for(int i=0;i<dc.Length;i++)dc[i].a=ac[i].r;tex.SetPixels32(dc);tex.Apply();AssetDatabase.CreateAsset(tex,path);}
  var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Court002Grass.mat");if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,Dir+"Court002Grass.mat");}
  mat.SetTexture("_BaseMap",tex);mat.SetColor("_BaseColor",new Color(1.3f,1.35f,1.05f));mat.SetFloat("_Cutoff",.35f);mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cull",0);mat.SetFloat("_Smoothness",.03f);mat.EnableKeyword("_ALPHATEST_ON");mat.SetOverrideTag("RenderType","TransparentCutout");mat.renderQueue=2450;EditorUtility.SetDirty(mat);
  foreach(var name in new[]{"Court001 dune tufts 83","Court001 dune tufts 107","Court001 dune tufts 22"}){var g=GameObject.Find(name);if(g)g.GetComponent<Renderer>().enabled=false;}
  var rects=new[]{new Vector4(.035f,.700f,.320f,.865f),new Vector4(.040f,.452f,.205f,.595f),new Vector4(.275f,.454f,.473f,.601f),new Vector4(.525f,.449f,.716f,.656f),new Vector4(.675f,.751f,.958f,.896f)};
  var v=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();var r=new System.Random(227);
  // Clusters are world-space and intentionally outside the playing / movement rectangle.
  for(int j=0;j<90;j++){
   float z=(float)(15.5+r.NextDouble()*13)*(r.NextDouble()<.5?-1:1);float x=(float)(-21+r.NextDouble()*14);
   if(j%5==0)x=(float)(6.7+r.NextDouble()*4.6);
   var pos=new Vector3(x,Ground(x,z)-.06f,z);float height=.32f+(float)r.NextDouble()*.45f;
   int count=3+r.Next(3);for(int k=0;k<count;k++){
    var rc=rects[r.Next(rects.Length)];float a=(float)(r.NextDouble()*Math.PI*2);var f=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var center=pos+new Vector3((float)(r.NextDouble()-.5)*.24f,0,(float)(r.NextDouble()-.5)*.24f);float w=height*(1.0f+(float)r.NextDouble()*.6f);
    var d=f*w*.5f;int i=v.Count;v.Add(center-d);v.Add(center+d);v.Add(center+d*.75f+Vector3.up*height);v.Add(center-d*.75f+Vector3.up*height);u.Add(new Vector2(rc.x,rc.y));u.Add(new Vector2(rc.z,rc.y));u.Add(new Vector2(rc.z,rc.w));u.Add(new Vector2(rc.x,rc.w));t.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
   }
  }
  var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Dir+"Court002GrassClusters.asset");if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Dir+"Court002GrassClusters.asset");}
  mesh.Clear();mesh.vertices=v.ToArray();mesh.uv=u.ToArray();mesh.triangles=t.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
  var obj=new GameObject("COURT002 Natural Grass Clusters");obj.transform.SetParent(root,false);obj.AddComponent<MeshFilter>().sharedMesh=mesh;var mr=obj.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=ShadowCastingMode.Off;
 }
 public static string Apply(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
  if(GameObject.Find("COURT002 Visuals"))throw new Exception("Already applied");
  if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/BeachCourt.unity")throw new Exception("Wrong scene");
  var root=new GameObject("COURT002 Visuals").transform;root.SetParent(GameObject.Find("Beach Court 16 x 8 m").transform,false);
  Quality();
  var diffuse=Import("sand03_diffuse_4k.jpg",4096);var normal=Import("sand03_normal_4k.jpg",4096,true);
  var sand=GameObject.Find("Court001 beach terrain").GetComponent<Renderer>().sharedMaterial;sand.SetTexture("_BaseMap",diffuse);sand.SetTexture("_BumpMap",normal);sand.SetTextureScale("_BaseMap",new Vector2(.75f,.75f));sand.SetColor("_BaseColor",new Color(1.7f,1.58f,1.40f));sand.EnableKeyword("_NORMALMAP");sand.SetFloat("_BumpScale",.48f);EditorUtility.SetDirty(sand);
  var pano=Import("mondello_panorama_8k.jpg",8192,false,false,true);var sky=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Court002Panorama.mat");
  if(!sky){sky=new Material(Shader.Find("Skybox/Panoramic"));AssetDatabase.CreateAsset(sky,Dir+"Court002Panorama.mat");}
  sky.SetTexture("_MainTex",pano);sky.SetFloat("_Exposure",1.24f);sky.SetFloat("_Rotation",180f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
  var sun=RenderSettings.sun;sun.transform.rotation=Quaternion.LookRotation(-new Vector3(-.8f,.45f,.40f).normalized);sun.intensity=2.2f; RenderSettings.ambientSkyColor=new Color(.78f,.85f,.97f); RenderSettings.ambientEquatorColor=new Color(.85f,.83f,.77f);sun.color=new Color(1f,.94f,.84f);
  var macro=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"beach_ripples.jpg");sand.SetTexture("_DetailAlbedoMap",macro);sand.SetTextureScale("_DetailAlbedoMap",new Vector2(.20f,.20f));sand.SetFloat("_DetailAlbedoMapScale",.28f);sand.EnableKeyword("_DETAIL_SCALED");EditorUtility.SetDirty(sand);foreach(var t in root.parent.GetComponentsInChildren<Transform>()){if(t.name=="Sideline"||t.name=="End line"){t.localPosition=new Vector3(t.localPosition.x,.022f,t.localPosition.z);var r=t.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}}var line=AssetDatabase.LoadAssetAtPath<Material>(Dir+"Court line.mat");line.color=new Color(.025f,.14f,.46f);EditorUtility.SetDirty(line);Plants(root);EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "COURT002 saved: panorama="+pano.width+"x"+pano.height+", sand="+diffuse.width+"x"+diffuse.height+", normal="+normal.width+"x"+normal.height;
 }
}



