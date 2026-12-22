using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class CourtVisuals001
{
 const string Dir="Assets/GeneratedCourt";
 const string Art="Assets/ThirdParty/PolyHaven/";
 static Material MaterialAsset(string n, Color c,float s,float metal=0) {
  var path=Dir+"/"+n+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);} 
  m.color=c;m.SetFloat("_Smoothness",s);m.SetFloat("_Metallic",metal);EditorUtility.SetDirty(m);return m;
 }
 static Texture2D Texture(string name, bool normal=false) {
  var path=Art+name;AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
  var i=AssetImporter.GetAtPath(path) as TextureImporter;
  if(i==null)throw new Exception("Missing texture "+name);
  if(normal)i.textureType=TextureImporterType.NormalMap;
  i.maxTextureSize=2048;i.mipmapEnabled=true;i.anisoLevel=8;
  if(name.EndsWith(".hdr")){i.wrapMode=TextureWrapMode.Clamp;i.textureShape=TextureImporterShape.Texture2D;}
  else i.wrapMode=TextureWrapMode.Repeat;
  i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 static GameObject Primitive(string n,PrimitiveType type,Transform parent,Vector3 position,Vector3 scale,Material material,Quaternion? rot=null){
  var o=GameObject.CreatePrimitive(type);o.name=n;o.transform.SetParent(parent,false);o.transform.localPosition=position;o.transform.localScale=scale;o.transform.localRotation=rot??Quaternion.identity;
  UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>());o.GetComponent<Renderer>().sharedMaterial=material;return o;
 }
 static void Rod(string n,Transform parent,Vector3 a,Vector3 b,float dia,Material mat){
  Primitive(n,PrimitiveType.Cylinder,parent,(a+b)*.5f,new Vector3(dia,(b-a).magnitude*.5f,dia),mat,Quaternion.FromToRotation(Vector3.up,b-a));
 }
 static GameObject GridMesh(string name,Transform root,int nx,int nz,float minX,float maxX,float minZ,float maxZ,Func<float,float,float> height,Material mat){
  var verts=new Vector3[(nx+1)*(nz+1)];var uv=new Vector2[verts.Length];var tris=new int[nx*nz*6];int t=0;
  for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){int i=z*(nx+1)+x;float px=Mathf.Lerp(minX,maxX,x/(float)nx), pz=Mathf.Lerp(minZ,maxZ,z/(float)nz);verts[i]=new Vector3(px,height(px,pz),pz);uv[i]=new Vector2(px/1.5f,pz/1.5f);if(x<nx&&z<nz){int j=i+nx+1;tris[t++]=i;tris[t++]=j;tris[t++]=i+1;tris[t++]=i+1;tris[t++]=j;tris[t++]=j+1;}}
  var path=Dir+"/"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
  if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);} mesh.Clear();mesh.name=name;mesh.vertices=verts;mesh.uv=uv;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
  var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;return go;
 }
 static void Net(Transform old,Transform parent){
  var navy=MaterialAsset("Court001 marine blue",new Color(.025f,.13f,.32f),.36f);
  var steel=MaterialAsset("Court001 galvanized steel",new Color(.66f,.69f,.70f),.58f,.8f);
  var tape=MaterialAsset("Court001 ivory tape",new Color(.91f,.92f,.86f),.18f);
  var cord=MaterialAsset("Court001 braided cord",new Color(.09f,.12f,.15f),.14f);
  var red=MaterialAsset("Court001 antenna red",new Color(.63f,.045f,.035f),.24f);
  foreach(var r in old.GetComponentsInChildren<Renderer>())r.enabled=false;
  // Load-bearing geometry and old colliders remain exactly in place.
  foreach(float x in new[]{-4.9f,4.9f}){
   Rod("Galvanized upright",parent,new Vector3(x,0,0),new Vector3(x,2.77f,0),.10f,steel);
   Rod("Rounded impact pad",parent,new Vector3(x,.08f,0),new Vector3(x,1.88f,0),.28f,navy);
   Primitive("Pad cap",PrimitiveType.Sphere,parent,new Vector3(x,1.88f,0),new Vector3(.28f,.075f,.28f),navy);
   foreach(float y in new[]{.22f,1.12f,1.73f})Rod("Pad fastening strap",parent,new Vector3(x,y-.025f,0),new Vector3(x,y+.025f,0),.286f,cord);
   Primitive("Post cap",PrimitiveType.Sphere,parent,new Vector3(x,2.77f,0),Vector3.one*.102f,steel);
   float e=Mathf.Sign(x)*4.25f;
   Rod("Top tension cable",parent,new Vector3(x,2.48f,0),new Vector3(e,2.4f,0),.009f,steel);
   Rod("Bottom tension cable",parent,new Vector3(x,1.56f,0),new Vector3(e,1.455f,0),.008f,steel);
  }
  Primitive("Net upper tape",PrimitiveType.Cube,parent,new Vector3(0,2.395f,0),new Vector3(8.5f,.07f,.025f),tape);
  Primitive("Net lower tape",PrimitiveType.Cube,parent,new Vector3(0,1.455f,0),new Vector3(8.5f,.05f,.023f),tape);
  foreach(float x in new[]{-4f,4f}){
   Primitive("Side strip",PrimitiveType.Cube,parent,new Vector3(x,1.925f,0),new Vector3(.05f,.90f,.017f),tape);
   for(int i=0;i<8;i++)Rod("Antenna stripe",parent,new Vector3(x,2.43f+i*.1f,0),new Vector3(x,2.53f+i*.1f,0),.01f,i%2==0?red:tape);
  }
  // 10 cm meshes; two pixel wide visual rope at regulation distance with AA.
  var meshRoot=new GameObject("Net mesh 10 cm").transform;meshRoot.SetParent(parent,false);
  for(int i=0;i<=85;i++){float x=-4.25f+i*.10f;Rod("V",meshRoot,new Vector3(x,1.48f,0),new Vector3(x,2.36f,0),.007f,cord);}
  for(int i=0;i<=8;i++){float y=1.52f+i*.10f;Rod("H",meshRoot,new Vector3(-4.25f,y,0),new Vector3(4.25f,y,0),.007f,cord);}
  // Combine the many static strands into a single draw call.
  var parts=meshRoot.GetComponentsInChildren<MeshFilter>();var instances=new CombineInstance[parts.Length];
  for(int i=0;i<parts.Length;i++){instances[i].mesh=parts[i].sharedMesh;instances[i].transform=meshRoot.worldToLocalMatrix*parts[i].transform.localToWorldMatrix;parts[i].gameObject.SetActive(false);}
  var mPath=Dir+"/Court001Net.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(mPath);if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,mPath);}mesh.Clear();mesh.CombineMeshes(instances,true,true);EditorUtility.SetDirty(mesh);meshRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;meshRoot.gameObject.AddComponent<MeshRenderer>().sharedMaterial=cord;
 }
 public static string Apply(){
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");
  if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!="Assets/Scenes/BeachCourt.unity")throw new Exception("Open BeachCourt first");
  if(GameObject.Find("COURT001 Visuals"))throw new Exception("Already applied, do not overwrite.");
  var root=GameObject.Find("Beach Court 16 x 8 m");var g=GameObject.Find("Sand ground");var oldNet=GameObject.Find("Regulation net 2.43m");
  if(!root||!g||!oldNet||!Camera.main)throw new Exception("Base scene not found");
  var visuals=new GameObject("COURT001 Visuals").transform;visuals.SetParent(root.transform,false);
  var sand=MaterialAsset("Court001 scanned sand",new Color(.98f,.95f,.89f),.06f);
  sand.SetTexture("_BaseMap",Texture("sand_diffuse.jpg"));sand.SetTexture("_BumpMap",Texture("sand_normal.jpg",true));sand.EnableKeyword("_NORMALMAP");sand.SetFloat("_BumpScale",.8f);EditorUtility.SetDirty(sand);
  g.GetComponent<Renderer>().enabled=false; // retain original flat collider.
  // Mesh stays level inside the entire free zone; no terrain enters the court.
  GridMesh("Court001 beach terrain",visuals,120,190,-102f,18f,-95f,95f,(x,z)=>{
    float away=Mathf.Max(Mathf.Abs(z)-14f,Mathf.Max(-x-10f,x-10f));
    float dune=Mathf.Clamp01(away*.15f)*(.18f+.36f*Mathf.PerlinNoise(x*.09f,z*.08f));
    float coast=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((x-13)/5));
    return (dune*coast)-Mathf.SmoothStep(0,.27f,Mathf.Clamp01((x-13)/5));
  },sand);
  // Only ocean to the right of the play area; sand meets it on a shallow slope.
  var water=MaterialAsset("Court001 sea",new Color(.045f,.375f,.46f),.78f,.15f);
  GridMesh("Court001 ocean",visuals,100,150,16.3f,216f,-150f,150f,(x,z)=>-.18f+.022f*Mathf.Sin(z*.57f+x*.83f)+.014f*Mathf.Sin(x*1.6f-z*.38f),water);
  // Sky is a world-fixed panorama (not tied to a player heading).
  var skyTex=Texture("sky.hdr");var skyPath=Dir+"/Court001HDRI.mat";var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
  if(!sky){sky=new Material(Shader.Find("Skybox/Panoramic"));AssetDatabase.CreateAsset(sky,skyPath);}
  sky.SetTexture("_MainTex",skyTex);sky.SetFloat("_Exposure",.7f);sky.SetFloat("_Rotation",25f);RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Trilight;
  RenderSettings.ambientSkyColor=new Color(.64f,.75f,.91f);RenderSettings.ambientEquatorColor=new Color(.81f,.78f,.68f);RenderSettings.ambientGroundColor=new Color(.52f,.45f,.34f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.009f;RenderSettings.fogColor=new Color(.66f,.77f,.83f);
  var sun=RenderSettings.sun;sun.color=new Color(1,.95f,.84f);sun.intensity=1.45f;sun.transform.rotation=Quaternion.Euler(49,-38,0);sun.shadows=LightShadows.Soft;
  var rp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;if(rp){rp.msaaSampleCount=4;rp.renderScale=1f;rp.shadowDistance=30f;EditorUtility.SetDirty(rp);}
  Net(oldNet.transform,visuals);
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
  return "COURT001 saved, regulation geometry/colliders and player unchanged; real CC0 textures: "+sand.GetTexture("_BaseMap").name+" + "+sand.GetTexture("_BumpMap").name+"; "+skyTex.name;
 }
}

