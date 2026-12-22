using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using Newtonsoft.Json.Linq;

public static class Training001Builder
{
    static byte[] data;
    static JObject json;
    static int bin;
    static int Int(JToken value,int fallback=0)=>value==null?fallback:(int)value;
    static float F(JToken v,float f=0)=>v==null?f:(float)v;
    static Vector3 Vec(JToken a,Vector3 fallback){if(a==null)return fallback;return new Vector3(F(a[0]),F(a[1]),F(a[2]));}
    static int Dim(string type)=>type=="SCALAR"?1:type=="VEC2"?2:type=="VEC3"?3:type=="VEC4"?4:type=="MAT4"?16:throw new Exception(type);
    static int Size(int type)=>type==5126||type==5125?4:type==5123||type==5122?2:1;
    static float Read(int accessor,int i,int component){
        var a=json["accessors"][accessor];var v=json["bufferViews"][(int)a["bufferView"]];
        int t=(int)a["componentType"],stride=Int(v["byteStride"],Size(t)*Dim((string)a["type"]));
        int pos=bin+Int(v["byteOffset"])+Int(a["byteOffset"])+i*stride+component*Size(t);
        float val=t==5126?BitConverter.ToSingle(data,pos):t==5125?BitConverter.ToUInt32(data,pos):t==5123?BitConverter.ToUInt16(data,pos):t==5122?BitConverter.ToInt16(data,pos):data[pos];
        if(a["normalized"]?.Value<bool>()==true)val/=t==5123?65535f:255f;return val;
    }
    static int Count(int acc)=>(int)json["accessors"][acc]["count"];
    static Material MakeMaterial(string name,Color color){
        string path="Assets/GeneratedCourt/LessonOpponent_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",name=="Skin"?.25f:.16f);EditorUtility.SetDirty(m);return m;
    }
    static TrainingOpponent ImportOpponent(){
        string file="Assets/ThirdParty/QuaterniusOpponent/Opponent.glb";
        data=File.ReadAllBytes(file);if(System.Text.Encoding.ASCII.GetString(data,0,4)!="glTF")throw new Exception("Invalid GLB");
        int len=BitConverter.ToInt32(data,12);json=JObject.Parse(System.Text.Encoding.UTF8.GetString(data,20,len));bin=20+len+8;
        var root=new GameObject("TRAINING001 Opponent");var model=new GameObject("Quaternius male CC0");model.transform.SetParent(root.transform,false);
        var src=(JArray)json["nodes"];var nodes=new Transform[src.Count];
        for(int i=0;i<nodes.Length;i++)nodes[i]=new GameObject((string)src[i]["name"]??("Node"+i)).transform;
        for(int i=0;i<nodes.Length;i++)if(src[i]["children"] is JArray children)foreach(var c in children)nodes[(int)c].SetParent(nodes[i],false);
        for(int i=0;i<nodes.Length;i++){
            if(!nodes[i].parent)nodes[i].SetParent(model.transform,false);
            var p=Vec(src[i]["translation"],Vector3.zero);nodes[i].localPosition=new Vector3(p.x,p.y,-p.z);
            var q=src[i]["rotation"];nodes[i].localRotation=q==null?Quaternion.identity:new Quaternion(-F(q[0]),-F(q[1]),F(q[2]),F(q[3]));
            nodes[i].localScale=Vec(src[i]["scale"],Vector3.one);
        }
        var vertices=new List<Vector3>();var normals=new List<Vector3>();var weights=new List<BoneWeight>();var tris=new List<int[]>();var materials=new List<Material>();
        Color[] colors={new Color(.075f,.33f,.64f),new Color(.64f,.41f,.26f),new Color(.085f,.11f,.17f),new Color(.025f,.025f,.025f),new Color(.72f,.73f,.70f),new Color(.14f,.10f,.065f)};
        foreach(var prim in (JArray)json["meshes"][0]["primitives"]){
            int offset=vertices.Count;var a=prim["attributes"];int p=(int)a["POSITION"],n=(int)a["NORMAL"],w=(int)a["WEIGHTS_0"],j=(int)a["JOINTS_0"];
            for(int i=0;i<Count(p);i++){
                vertices.Add(new Vector3(Read(p,i,0),Read(p,i,1),-Read(p,i,2)));
                normals.Add(new Vector3(Read(n,i,0),Read(n,i,1),-Read(n,i,2)));
                float w0=Read(w,i,0),w1=Read(w,i,1),w2=Read(w,i,2),w3=Read(w,i,3),sum=w0+w1+w2+w3;
                if(sum<.001f){w0=1;sum=1;}
                weights.Add(new BoneWeight{boneIndex0=(int)Read(j,i,0),boneIndex1=(int)Read(j,i,1),boneIndex2=(int)Read(j,i,2),boneIndex3=(int)Read(j,i,3),weight0=w0/sum,weight1=w1/sum,weight2=w2/sum,weight3=w3/sum});
            }
            int ind=(int)prim["indices"];int[] tri=new int[Count(ind)];
            for(int i=0;i<tri.Length;i+=3){tri[i]=offset+(int)Read(ind,i,0);tri[i+1]=offset+(int)Read(ind,i+2,0);tri[i+2]=offset+(int)Read(ind,i+1,0);}
            tris.Add(tri);int m=Int(prim["material"]);materials.Add(MakeMaterial((string)json["materials"][m]["name"],colors[Mathf.Clamp(m,0,colors.Length-1)]));
        }
        int meshNode=0;for(int i=0;i<src.Count;i++)if(src[i]["mesh"]!=null){meshNode=i;break;}
        var sm=nodes[meshNode].gameObject.AddComponent<SkinnedMeshRenderer>();var skin=json["skins"][0];var joints=(JArray)skin["joints"];
        Transform[] bones=new Transform[joints.Count];Matrix4x4[] bindposes=new Matrix4x4[joints.Count];
        for(int i=0;i<bones.Length;i++){bones[i]=nodes[(int)joints[i]];bindposes[i]=OriginalBind((int)skin["inverseBindMatrices"],i);}
        var mesh=new Mesh{name="LessonOpponent CC0 skinned",indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.boneWeights=weights.ToArray();mesh.bindposes=bindposes;
        mesh.subMeshCount=tris.Count;for(int i=0;i<tris.Count;i++)mesh.SetTriangles(tris[i],i);mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh,"Assets/GeneratedCourt/LessonOpponentMesh.asset");
        sm.sharedMesh=mesh;sm.bones=bones;sm.rootBone=nodes[Int(skin["skeleton"])];sm.sharedMaterials=materials.ToArray();sm.updateWhenOffscreen=true;
        // Scale the author mesh once to a regulation-sized 1.83m adult opponent.
        Bounds bounds=sm.bounds;float height=bounds.size.y;if(height<.05f||height>50)throw new Exception("Invalid opponent height "+height);
        float scale=1.83f/height;model.transform.localScale=Vector3.one*scale;model.transform.localPosition=Vector3.up*(-bounds.min.y*scale);
        var opponent=root.AddComponent<TrainingOpponent>();opponent.Configure(model.transform,-1f);
        opponent.Show(false,false);
        return opponent;
    }
    // The exported node transforms are an animation pose, not necessarily
    // the bind pose. Preserve the author's inverse-bind matrices exactly,
    // reflected from glTF right-handed coordinates to Unity.
    static Matrix4x4 OriginalBind(int accessor,int i){
        var m=new Matrix4x4();
        for(int row=0;row<4;row++)for(int col=0;col<4;col++)
            m[row,col]=Read(accessor,i,col*4+row)*(row==2?-1f:1f)*(col==2?-1f:1f);
        return m;
    }
    public static string CorrectBindposes(){
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");
        data=File.ReadAllBytes("Assets/ThirdParty/QuaterniusOpponent/Opponent.glb");
        int len=BitConverter.ToInt32(data,12);json=JObject.Parse(System.Text.Encoding.UTF8.GetString(data,20,len));bin=20+len+8;
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/GeneratedCourt/LessonOpponentMesh.asset");
        var old=mesh.bindposes;for(int i=0;i<old.Length;i++)old[i]=OriginalBind((int)json["skins"][0]["inverseBindMatrices"],i);
        mesh.bindposes=old;EditorUtility.SetDirty(mesh);AssetDatabase.SaveAssets();return "Original bind matrices restored: "+old.Length;
    }
    public static string Build(){
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode");
        var p=UnityEngine.Object.FindAnyObjectByType<CourtPlayer>();var preview=p.GetComponent<VolleyballGesturePreview>();
        if(!p||!preview||!Camera.main)throw new Exception("Wrong scene");
        if(p.GetComponent<VolleyballTraining>())throw new Exception("Training already configured");
        var opponent=ImportOpponent();
        var training=p.gameObject.AddComponent<VolleyballTraining>();training.Configure(preview,p,Camera.main.transform,opponent);
        EditorUtility.SetDirty(training);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
        return "TRAINING001 saved: 3 lessons, first-to-15, animated CC0 opponent, court unchanged";
    }
}