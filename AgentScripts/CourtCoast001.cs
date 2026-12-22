using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class CourtCoast001
{
 public static string Apply(){
  if(EditorApplication.isPlaying)throw new System.Exception("Stop Play Mode");
  AssetDatabase.ImportAsset("Assets/GeneratedCourt/CourtOcean.shader",ImportAssetOptions.ForceSynchronousImport);
  var beach=GameObject.Find("Court001 beach terrain").GetComponent<MeshFilter>().sharedMesh;
  var v=beach.vertices;
  for(int i=0;i<v.Length;i++){float x=v[i].x,z=v[i].z;if(x>12.5f){
   float shift=.60f*Mathf.Sin(z*.13f)+.35f*Mathf.Sin(z*.41f)+.15f*Mathf.Sin(z*.88f);float u=x-shift;
   float away=Mathf.Max(Mathf.Abs(z)-14f,Mathf.Max(-u-10f,u-10f));float dune=Mathf.Clamp01(away*.15f)*(.18f+.36f*Mathf.PerlinNoise(u*.09f,z*.08f));float coast=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((u-13)/5));v[i].y=dune*coast-Mathf.SmoothStep(0,.27f,Mathf.Clamp01((u-13)/5));}}
  beach.vertices=v;beach.RecalculateNormals();beach.RecalculateBounds();EditorUtility.SetDirty(beach);
  var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/GeneratedCourt/Court001 sea.mat");var shader=Shader.Find("VolleyballTrainer/CourtOcean");if(!shader)throw new System.Exception("Missing ocean shader");mat.shader=shader;mat.SetColor("_Shallow",new Color(.14f,.52f,.52f));mat.SetColor("_Deep",new Color(.03f,.22f,.33f));EditorUtility.SetDirty(mat);
  GameObject.Find("Court001 shore foam").GetComponent<Renderer>().enabled=false;
  EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();return "World-space coastal contour and animated low-amplitude water ripples saved.";
 }
}

