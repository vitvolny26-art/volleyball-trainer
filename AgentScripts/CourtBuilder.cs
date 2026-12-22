using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class CourtBuilder
{
    const string Dir = "Assets/GeneratedCourt";
    static Material Mat(string name, Color c, float smooth = 0.1f, bool metal = false)
    {
        string path = Dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        m.color = c; m.SetFloat("_Smoothness",smooth); m.SetFloat("_Metallic",metal ? .65f : 0); EditorUtility.SetDirty(m);
        return m;
    }
    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool collider=false)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=name; g.transform.SetParent(parent,false); g.transform.localPosition=pos; g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=mat;
        if(!collider) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static void Sand(Material mat)
    {
        string path=Dir+"/SandColor.asset";
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!tex)
        {
            tex=new Texture2D(256,256,TextureFormat.RGBA32,true);
            var pixels=new Color[256*256]; var r=new System.Random(42);
            for(int y=0;y<256;y++) for(int x=0;x<256;x++)
            {
                float n=Mathf.PerlinNoise(x*.065f,y*.065f)*.16f+.84f+(float)(r.NextDouble()-.5)*.11f;
                pixels[y*256+x]=new Color(n,n*.94f,n*.82f,1);
            }
            tex.SetPixels(pixels); tex.Apply(); tex.wrapMode=TextureWrapMode.Repeat; tex.filterMode=FilterMode.Bilinear;
            AssetDatabase.CreateAsset(tex,path);
        }
        mat.SetTexture("_BaseMap",tex); mat.SetTextureScale("_BaseMap",new Vector2(26,26)); EditorUtility.SetDirty(mat);
    }
    public static object Build()
    {
        if(EditorApplication.isPlaying) throw new Exception("Stop Play Mode before creating scene.");
        if(!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets","GeneratedCourt");
        QualitySettings.SetQualityLevel(0,true);
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Beach Court 16 x 8 m");
        var sand=Mat("Sand",new Color(.83f,.72f,.55f)); Sand(sand);
        var navy=Mat("Court line",new Color(.05f,.24f,.46f),.25f);
        var pad=Mat("Post padding",new Color(.04f,.20f,.43f),.3f);
        var metal=Mat("Steel",new Color(.48f,.55f,.58f),.55f,true);
        var tape=Mat("Net tape",new Color(.96f,.96f,.92f),.2f);
        var meshMat=Mat("Net cords",new Color(.09f,.12f,.14f));
        Box("Sand ground",root.transform,new Vector3(0,-.15f,0),new Vector3(100,.3f,100),sand,true);
        foreach(float x in new[]{-4f,4f}) Box("Sideline",root.transform,new Vector3(x,0.008f,0),new Vector3(.05f,.012f,16.05f),navy);
        foreach(float z in new[]{-8f,8f}) Box("End line",root.transform,new Vector3(0,0.008f,z),new Vector3(8.05f,.012f,.05f),navy);
        var net=new GameObject("Regulation net 2.43m"); net.transform.SetParent(root.transform,false);
        foreach(float x in new[]{-4.9f,4.9f})
        {
            Box("Steel upright",net.transform,new Vector3(x,1.37f,0),new Vector3(.10f,2.74f,.10f),metal,true);
            Box("Safety padding",net.transform,new Vector3(x,.9f,0),new Vector3(.26f,1.8f,.26f),pad,true);
        }
        Box("Top tape",net.transform,new Vector3(0,2.395f,0),new Vector3(8.5f,.07f,.035f),tape);
        Box("Bottom tape",net.transform,new Vector3(0,1.455f,0),new Vector3(8.5f,.05f,.025f),tape);
        for(int i=0;i<=85;i++) Box("Vertical cord "+i,net.transform,new Vector3(-4.25f+i*.1f,1.925f,0),new Vector3(.012f,.90f,.012f),meshMat);
        for(int i=0;i<=9;i++) Box("Horizontal cord "+i,net.transform,new Vector3(0,1.475f+i*.1f,0),new Vector3(8.5f,.012f,.012f),meshMat);
        var block=net.AddComponent<BoxCollider>(); block.center=new Vector3(0,1.8f,0); block.size=new Vector3(8.5f,1.26f,.04f);
        foreach(float x in new[]{-4f,4f})
        {
            for(int i=0;i<8;i++) Box("Antenna",net.transform,new Vector3(x,2.48f+i*.1f,0),new Vector3(.012f,.10f,.012f),i%2==0?tape:navy);
        }
        var light=new GameObject("Sun").AddComponent<Light>(); light.type=LightType.Directional; light.transform.rotation=Quaternion.Euler(47,-35,0); light.color=new Color(1,.95f,.84f); light.intensity=2.2f; light.shadows=LightShadows.Soft; RenderSettings.sun=light;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Sky.mat");
        if(!sky){ sky=new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(sky,Dir+"/Sky.mat"); }
        sky.SetColor("_SkyTint",new Color(.65f,.68f,.72f)); sky.SetColor("_GroundColor",new Color(.78f,.74f,.65f)); sky.SetFloat("_AtmosphereThickness",1.1f); RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight; RenderSettings.ambientSkyColor=new Color(.67f,.78f,.95f); RenderSettings.ambientEquatorColor=new Color(.79f,.77f,.72f); RenderSettings.ambientGroundColor=new Color(.60f,.53f,.43f);
        var player=new GameObject("First Person Player"); player.transform.position=new Vector3(0,.02f,-9f); 
        var cc=player.AddComponent<CharacterController>(); cc.height=1.8f; cc.radius=.29f; cc.center=new Vector3(0,.9f,0);
        var camObj=new GameObject("Eye Camera"); camObj.tag="MainCamera"; camObj.transform.SetParent(player.transform,false); camObj.transform.localPosition=new Vector3(0,1.7f,0);
        var cam=camObj.AddComponent<Camera>(); cam.nearClipPlane=.025f; cam.farClipPlane=250; cam.fieldOfView=60; cam.clearFlags=CameraClearFlags.Skybox; cam.allowHDR=true; camObj.AddComponent<AudioListener>();
        cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var vol=new GameObject("Global Volume").AddComponent<Volume>(); vol.isGlobal=true;
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Dir+"/BeachVolume.asset");
        if(!profile) {profile=ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile,Dir+"/BeachVolume.asset");}
        if(!profile.TryGet<Tonemapping>(out var tone)) tone=profile.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
        vol.sharedProfile=profile;
        var controllerType=Type.GetType("CourtPlayer, Assembly-CSharp");
        if(controllerType==null) throw new Exception("CourtPlayer runtime script is not compiled");
        var control=player.AddComponent(controllerType); controllerType.GetMethod("SetEyes").Invoke(control,new object[]{camObj.transform});
        var arms=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/WRADArms/arms.fbx");
        int boneCount=0; string armBounds="not imported";
        if(arms)
        {
            var anchor=new GameObject("Arm Viewmodel - replaceable rig"); anchor.transform.SetParent(camObj.transform,false);
            var inst=(GameObject)PrefabUtility.InstantiatePrefab(arms); inst.transform.SetParent(anchor.transform,false);
            var skin=Mat("Temporary arm skin",new Color(1,1,1),.25f);
            skin.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ThirdParty/WRADArms/arm_albedo_pale.png"));
            var renderers=inst.GetComponentsInChildren<Renderer>(true);
            Bounds b=new Bounds(); bool any=false;
            foreach(var r in renderers)
            {
                var a=r.sharedMaterials; for(int i=0;i<a.Length;i++)a[i]=skin; r.sharedMaterials=a;
                r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=false;
                if(r is SkinnedMeshRenderer smr){boneCount+=smr.bones.Length;smr.updateWhenOffscreen=true;}
                if(!any) {b=r.bounds;any=true;} else b.Encapsulate(r.bounds);
            }
            if(any)
            {
                var localCenter=anchor.transform.InverseTransformPoint(b.center);
                var longest=Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z));
                var scale=.86f/Mathf.Max(.001f,longest);
                inst.transform.localScale*=scale; inst.transform.localPosition-=localCenter*scale;
                anchor.transform.localRotation=Quaternion.AngleAxis(-45,Vector3.right)*Quaternion.Euler(0,180,0); anchor.transform.localPosition=new Vector3(0,-.22f,.54f);
                armBounds=b.ToString();
            }
            foreach(var c in inst.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
        }
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/BeachCourt.unity");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/BeachCourt.unity",true)};
        AssetDatabase.SaveAssets(); 
        return new {scene=scene.path,boneCount,armBounds,renderPipeline=GraphicsSettings.currentRenderPipeline.name,cameraHeight=camObj.transform.localPosition.y,quality=QualitySettings.names[QualitySettings.GetQualityLevel()]};
    }
}


