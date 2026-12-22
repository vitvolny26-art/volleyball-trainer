using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class HandSurface002A
{
    const string MeshPath="Assets/GeneratedCourt/HANDS002A SmoothSkin.asset";
    static Vector3Int Key(Vector3 p)=>new Vector3Int(Mathf.RoundToInt(p.x*100000),Mathf.RoundToInt(p.y*100000),Mathf.RoundToInt(p.z*100000));
    static BoneWeight Blend(BoneWeight a,BoneWeight b){
        var d=new Dictionary<int,float>();
        void Add(int i,float w){if(w<=0)return;d.TryGetValue(i,out float old);d[i]=old+.5f*w;}
        Add(a.boneIndex0,a.weight0);Add(a.boneIndex1,a.weight1);Add(a.boneIndex2,a.weight2);Add(a.boneIndex3,a.weight3);
        Add(b.boneIndex0,b.weight0);Add(b.boneIndex1,b.weight1);Add(b.boneIndex2,b.weight2);Add(b.boneIndex3,b.weight3);
        var list=new List<KeyValuePair<int,float>>(d);list.Sort((x,y)=>y.Value.CompareTo(x.Value));
        while(list.Count<4)list.Add(new KeyValuePair<int,float>(0,0));float sum=list[0].Value+list[1].Value+list[2].Value+list[3].Value;
        return new BoneWeight{boneIndex0=list[0].Key,boneIndex1=list[1].Key,boneIndex2=list[2].Key,boneIndex3=list[3].Key,weight0=list[0].Value/sum,weight1=list[1].Value/sum,weight2=list[2].Value/sum,weight3=list[3].Value/sum};
    }
    public static string Build(){
        if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
        var root=GameObject.Find("HANDS001 Arm Rig");if(!root)throw new Exception("Missing arms");
        var renderer=root.GetComponentInChildren<SkinnedMeshRenderer>(true);var src=renderer.sharedMesh;
        if(AssetDatabase.GetAssetPath(src)==MeshPath)throw new Exception("Already refined");
        if(src.subMeshCount!=1)throw new Exception("Expected one submesh");
        var p=src.vertices;var normal=src.normals;var uv=src.uv;var tan=src.tangents;var weights=src.boneWeights;var tri=src.triangles;
        if(p.Length!=normal.Length||p.Length!=uv.Length||p.Length!=weights.Length)throw new Exception("Missing vertex data");
        var positions=new List<Vector3>(p);var normals=new List<Vector3>(normal);var tex=new List<Vector2>(uv);var bone=new List<BoneWeight>(weights);var tangents=new List<Vector4>(tan);
        var welded=new Dictionary<Vector3Int,Vector3>();for(int i=0;i<p.Length;i++){var k=Key(p[i]);welded.TryGetValue(k,out Vector3 n);welded[k]=n+normal[i];}
        var edge=new Dictionary<long,int>();
        int Mid(int a,int b){
            if(a>b){int tmp=a;a=b;b=tmp;}long key=((long)a<<32)|(uint)b;if(edge.TryGetValue(key,out int index))return index;
            Vector3 m=(p[a]+p[b])*.5f,na=welded[Key(p[a])].normalized,nb=welded[Key(p[b])].normalized;
            Vector3 curve=-(Vector3.Dot(m-p[a],na)*na+Vector3.Dot(m-p[b],nb)*nb)*.5f;
            // Small surface-only correction; preserve original geometry, skin and UV seams.
            curve=Vector3.ClampMagnitude(curve,Vector3.Distance(p[a],p[b])*.12f);
            index=positions.Count;positions.Add(m+curve);
            var n=(normal[a]+normal[b]).normalized;normals.Add(n);tex.Add((uv[a]+uv[b])*.5f);
            bone.Add(Blend(weights[a],weights[b]));
            if(tan.Length==p.Length){Vector3 t=((Vector3)tan[a]+(Vector3)tan[b]).normalized;t=Vector3.ProjectOnPlane(t,n).normalized;tangents.Add(new Vector4(t.x,t.y,t.z,tan[a].w));}
            edge[key]=index;return index;
        }
        var indices=new List<int>(tri.Length*4);
        for(int i=0;i<tri.Length;i+=3){int a=tri[i],b=tri[i+1],c=tri[i+2],ab=Mid(a,b),bc=Mid(b,c),ca=Mid(c,a);
            indices.AddRange(new[]{a,ab,ca,ab,b,bc,ca,bc,c,ab,bc,ca});}
        var outMesh=new Mesh{name="HANDS002A SmoothSkin",indexFormat=IndexFormat.UInt32};
        outMesh.SetVertices(positions);outMesh.SetNormals(normals);outMesh.SetUVs(0,tex);outMesh.boneWeights=bone.ToArray();outMesh.bindposes=src.bindposes;
        if(tangents.Count==positions.Count)outMesh.SetTangents(tangents);
        outMesh.SetTriangles(indices,0);if(tangents.Count!=positions.Count)outMesh.RecalculateTangents();outMesh.RecalculateBounds();
        AssetDatabase.CreateAsset(outMesh,MeshPath);renderer.sharedMesh=outMesh;EditorUtility.SetDirty(renderer);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
        return src.vertexCount+" -> "+outMesh.vertexCount+" vertices; "+tri.Length/3+" -> "+indices.Count/3+" triangles; "+outMesh.bindposes.Length+" bindposes";
    }
}