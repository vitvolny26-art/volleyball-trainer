using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class CourtVisuals001Finish
{
 const string Dir="Assets/GeneratedCourt/";
 static Material Make(string name, Color c){
  var path=Dir+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.color=c;m.SetFloat("_Smoothness",.12f);EditorUtility.SetDirty(m);return m;
 }
 static void MeshObject(string name,Transform root,Vector3[] verts,int[] tris,Vector2[] uv,Material mat){
  var p=Dir+name+".asset";var m=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(!m){m=new Mesh();AssetDatabase.CreateAsset(m,p);}m.Clear();m.vertices=verts;m.triangles=tris;m.uv=uv;m.RecalculateNormals();m.RecalculateBounds();EditorUtility.SetDirty(m);
  var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=m;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
 }
 static void AddNet(Transform root){
  var old=GameObject.Find("Net mesh 10 cm");old.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;old.GetComponent<MeshRenderer>().enabled=false;
  // Analytic coverage on a mipmapped alpha texture keeps the fine 10cm squares visible at distance.
  string path=Dir+"Court001NetCoverage.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  if(!tex){tex=new Texture2D(2048,256,TextureFormat.RGBA32,true);tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=8;var pixels=new Color[2048*256];for(int y=0;y<256;y++)for(int x=0;x<2048;x++){
    float a=(x+.5f)*85/2048f;float b=(y+.5f)*9/256f;float dx=Mathf.Abs(a-Mathf.Round(a));float dy=Mathf.Abs(b-Mathf.Round(b));float alpha=Mathf.Max(1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.028f,.075f,dx)),1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.028f,.075f,dy)));pixels[y*2048+x]=new Color(.095f,.115f,.135f,alpha);
  }tex.SetPixels(pixels);tex.Apply();AssetDatabase.CreateAsset(tex,path);}
  var mPath=Dir+"Court001NetTransparent.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(mPath);
  if(!mat){mat=new Material(Shader.Find("VolleyballTrainer/NetCoverage"));AssetDatabase.CreateAsset(mat,mPath);}
  mat.SetTexture("_BaseMap",tex);mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);mat.SetFloat("_SrcBlendAlpha",1);mat.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);mat.SetFloat("_ZWrite",0);mat.SetFloat("_Cull",0);mat.SetOverrideTag("RenderType","Transparent");mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=(int)RenderQueue.Transparent;EditorUtility.SetDirty(mat);
  MeshObject("Court001 net coverage mesh",root,new[]{new Vector3(-4.25f,1.48f,0),new Vector3(4.25f,1.48f,0),new Vector3(4.25f,2.36f,0),new Vector3(-4.25f,2.36f,0)},new[]{0,2,1,0,3,2},new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},mat);
 }
 static float Ground(float x,float z){
    float away=Mathf.Max(Mathf.Abs(z)-14f,Mathf.Max(-x-10f,x-10f));
    float dune=Mathf.Clamp01(away*.15f)*(.18f+.36f*Mathf.PerlinNoise(x*.09f,z*.08f));
    float coast=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((x-13)/5));
    return (dune*coast)-Mathf.SmoothStep(0,.27f,Mathf.Clamp01((x-13)/5));
 }
 static void Grass(Transform root,int seed,Color color,int count,float minH,float maxH){
  var r=new System.Random(seed);var verts=new List<Vector3>();var tris=new List<int>();var uvs=new List<Vector2>();
  for(int j=0;j<count;j++){
   float z=(float)(17+r.NextDouble()*18)*(r.NextDouble()<.5?-1:1);float x=(float)(-19+r.NextDouble()*13);
   if(j%4==0){x=(float)(6+r.NextDouble()*6);z+=(z<0?-1:1)*3;}
   // many irregular tuft locations outside the court and free movement zone.
   int bladeCount=8+r.Next(15);
   for(int k=0;k<bladeCount;k++){
    float px=x+(float)(r.NextDouble()-.5)*.8f,pz=z+(float)(r.NextDouble()-.5)*.8f;
    float angle=(float)(r.NextDouble()*Math.PI*2),width=.022f+(float)r.NextDouble()*.024f,h=minH+(maxH-minH)*(float)r.NextDouble();
    var side=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*width;
    var lean=new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle))*h*(.2f+(float)r.NextDouble()*.35f);
    var b=new Vector3(px,Ground(px,pz)-.02f,pz);var mid=b+Vector3.up*h*.55f+lean*.4f;var end=b+Vector3.up*h+lean;
    int i=verts.Count;verts.Add(b-side);verts.Add(b+side);verts.Add(mid+side*.55f);verts.Add(mid-side*.55f);verts.Add(end);
    uvs.Add(Vector2.zero);uvs.Add(Vector2.right);uvs.Add(Vector2.one);uvs.Add(Vector2.up);uvs.Add(new Vector2(.5f,1));
    tris.AddRange(new[]{i,i+2,i+1,i,i+3,i+2,i+3,i+4,i+2});
   }
  }
  var mat=Make("Court001 plant "+seed,color);mat.SetFloat("_Cull",0);EditorUtility.SetDirty(mat);
  MeshObject("Court001 dune tufts "+seed,root,verts.ToArray(),tris.ToArray(),uvs.ToArray(),mat);
 }
 public static string Apply(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");var root=GameObject.Find("COURT001 Visuals").transform;
  if(GameObject.Find("COURT001 Finish"))throw new Exception("Already finished");
  var finish=new GameObject("COURT001 Finish").transform;finish.SetParent(root,false);
  AddNet(finish);
  var p="Assets/ThirdParty/PolyHaven/beach_ripples.jpg";
  var ti=(TextureImporter)AssetImporter.GetAtPath(p);ti.maxTextureSize=2048;ti.anisoLevel=8;ti.mipmapEnabled=true;ti.SaveAndReimport();
  var sand=GameObject.Find("Court001 beach terrain").GetComponent<Renderer>().sharedMaterial;
  sand.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(p));sand.SetTextureScale("_BaseMap",new Vector2(.20f,.20f));sand.color=new Color(1f,.98f,.90f);sand.SetFloat("_BumpScale",.43f);EditorUtility.SetDirty(sand);
  var sky=RenderSettings.skybox;sky.SetFloat("_Exposure",1.09f);EditorUtility.SetDirty(sky);RenderSettings.sun.intensity=1.8f;RenderSettings.fogColor=new Color(.58f,.71f,.82f);RenderSettings.fogDensity=.007f;
  Grass(finish,83,new Color(.34f,.39f,.20f),64,.23f,.58f);
  Grass(finish,107,new Color(.42f,.45f,.27f),45,.16f,.48f);
  Grass(finish,22,new Color(.57f,.51f,.31f),37,.20f,.47f);
  // A sparse foam line follows the shoreline. It is not game collision geometry.
  var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
  for(int i=0;i<240;i++){float z=-90+i*.75f;float x=16.95f+.21f*Mathf.Sin(z*.32f)+.10f*Mathf.Sin(z*1.1f);float w=.035f+.08f*Mathf.Pow(.5f+.5f*Mathf.Sin(z*.82f),2);float y=-.13f; int k=verts.Count;verts.Add(new Vector3(x,y,z));verts.Add(new Vector3(x+w,y,z));uv.Add(Vector2.zero);uv.Add(Vector2.one);if(i>0)tris.AddRange(new[]{k-2,k,k-1,k-1,k,k+1});}
  MeshObject("Court001 shore foam",finish,verts.ToArray(),tris.ToArray(),uv.ToArray(),Make("Court001 foam",new Color(.72f,.81f,.79f)));
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "Court001 finish saved; scanned sand, AA fine net, world-fixed sky, dune vegetation and coast.";
 }
}


