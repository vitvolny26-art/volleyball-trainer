using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public static class HandDetails002A
{
    const int N=4096, M=4096;
    const string Dir="Assets/GeneratedCourt/";
    static Color32[] pixels, original, mask;
    static float[] heights;
    static Vector3[] verts;
    static Vector2[] uv;
    static int[] triangles;
    static System.Random rng;
    struct Hit {public Vector3 a,b,c;public Vector2 ua,ub,uc,p;public float d;}
    static float R()=> (float)rng.NextDouble();
    static byte Byte(float x)=>(byte)Mathf.Clamp(Mathf.RoundToInt(x),0,255);
    static Color32 Mix(Color32 a,Color32 b,float t)=>new Color32(Byte(Mathf.Lerp(a.r,b.r,t)),Byte(Mathf.Lerp(a.g,b.g,t)),Byte(Mathf.Lerp(a.b,b.b,t)),255);
    static Color32 Src(Vector2 p){int x=Mathf.Clamp((int)(p.x*1024),0,1023),y=Mathf.Clamp((int)(p.y*1024),0,1023);return original[y*1024+x];}
    static bool Skin(Color32 p)=>p.r>55&&p.g>35&&p.b>20;
    static void Paint(int x,int y,Color32 c,float alpha,float h=0,float polish=0){
        if(x<0||x>=N||y<0||y>=N||alpha<=0)return;int i=y*N+x;if(!Skin(pixels[i]))return;
        pixels[i]=Mix(pixels[i],c,Mathf.Clamp01(alpha));
        int j=(y*M/N)*M+x*M/N;heights[j]+=h*alpha;
        if(polish>0)mask[j]=new Color32(0,0,0,Byte(Mathf.Lerp(mask[j].a,polish,Mathf.Clamp01(alpha))));
    }
    static void Stroke(Vector2 a,Vector2 b,float width,Color32 c,float opacity,float h=0){
        a*=N;b*=N;var delta=b-a;float len=Mathf.Max(delta.sqrMagnitude,.01f);float w=Mathf.Max(.55f,width*N);
        for(int y=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.y,b.y)-w-1));y<=Mathf.Min(N-1,Mathf.CeilToInt(Mathf.Max(a.y,b.y)+w+1));y++)
         for(int x=Mathf.Max(0,Mathf.FloorToInt(Mathf.Min(a.x,b.x)-w-1));x<=Mathf.Min(N-1,Mathf.CeilToInt(Mathf.Max(a.x,b.x)+w+1));x++){
            Vector2 q=new Vector2(x+.5f,y+.5f);float t=Mathf.Clamp01(Vector2.Dot(q-a,delta)/len);
            float d=Vector2.Distance(q,a+t*delta);float alpha=Mathf.Clamp01(w+.5f-d)*opacity;Paint(x,y,c,alpha,h);
        }
    }
    static Vector2 Offset(Hit h,Vector3 v){
        Vector3 e=h.b-h.a,f=h.c-h.a;float aa=Vector3.Dot(e,e),bb=Vector3.Dot(e,f),cc=Vector3.Dot(f,f),det=aa*cc-bb*bb;
        if(det<1e-14f)return Vector2.zero;float de=Vector3.Dot(v,e),df=Vector3.Dot(v,f);
        return (h.ub-h.ua)*((cc*de-bb*df)/det)+(h.uc-h.ua)*((aa*df-bb*de)/det);
    }
    static bool Cast(Vector3 center,Vector3 outward,out Hit hit,float reach=.026f){
        hit=new Hit{d=100};Vector3 o=center+outward*reach,d=-outward;
        for(int i=0;i<triangles.Length;i+=3){
            int ia=triangles[i],ib=triangles[i+1],ic=triangles[i+2];var a=verts[ia];var e1=verts[ib]-a;var e2=verts[ic]-a;
            var h=Vector3.Cross(d,e2);float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<1e-9f)continue;
            var q=o-a;float u=Vector3.Dot(q,h)/det;if(u<0||u>1)continue;
            var k=Vector3.Cross(q,e1);float w=Vector3.Dot(d,k)/det;if(w<0||w+u>1)continue;
            float t=Vector3.Dot(e2,k)/det;if(t<.006f||t>reach+.017f||t>=hit.d)continue;
            hit=new Hit{a=a,b=verts[ib],c=verts[ic],ua=uv[ia],ub=uv[ib],uc=uv[ic],p=uv[ia]*(1-u-w)+uv[ib]*u+uv[ic]*w,d=t};
        }return hit.d<100;
    }
    static void Nail(Hit h,Vector3 direction,Vector3 dorsal,float width,float length){
        Vector2 a=Offset(h,Vector3.Cross(dorsal,direction).normalized*width),b=Offset(h,direction*length);
        float det=a.x*b.y-a.y*b.x;if(Mathf.Abs(det)<1e-7f)return;
        Vector2 p=h.p;int extent=Mathf.CeilToInt(N*(a.magnitude+b.magnitude)*1.15f);
        int cx=(int)(p.x*N),cy=(int)(p.y*N);
        Color32 nail=new Color32(198,162,150,255),tip=new Color32(224,211,195,255),cuticle=new Color32(132,83,68,255);
        for(int y=cy-extent;y<=cy+extent;y++)for(int x=cx-extent;x<=cx+extent;x++){
            Vector2 q=new Vector2((x+.5f)/N,(y+.5f)/N)-p;
            float u=(q.x*b.y-q.y*b.x)/det,v=(a.x*q.y-a.y*q.x)/det;
            float shape=Mathf.Pow(Mathf.Abs(u),3.0f)+Mathf.Pow(Mathf.Abs(v),3.1f);
            if(shape>1.16f)continue;
            float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.15f,.82f,shape));
            if(edge>0){
              Color32 c=Mix(nail,tip,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.95f,v)));
              float inside=Mathf.Clamp01((1.0f-shape)*12f);
              Paint(x,y,cuticle,edge*(1-inside)*.35f,-.008f);
              Paint(x,y,c,edge*inside*.76f,.012f,155);
              // Very subtle longitudinal nail ridges.
              if(inside>.4f){
                  Paint(x,y,new Color32(222,193,184,255),.045f*(.5f+.5f*Mathf.Sin(u*51)),.002f);
                  float lunula=Mathf.Clamp01(1-(u*u*5f+(v+.72f)*(v+.72f)*18f));
                  Paint(x,y,new Color32(218,200,187,255),lunula*.33f,.001f,165);
              }
            }
        }
    }
    // Broad soft colour/height around a dorsal joint, plus the narrow fold lines below.
    static void JointTone(Hit h,Vector2 across,Vector2 along,bool baseKnuckle){
        Vector2 a=across*(baseKnuckle?1.40f:1.05f),b=along*(baseKnuckle?3.5f:2.55f);
        float det=a.x*b.y-a.y*b.x;if(Mathf.Abs(det)<1e-8f)return;
        int ext=Mathf.CeilToInt(N*(a.magnitude+b.magnitude));int cx=(int)(h.p.x*N),cy=(int)(h.p.y*N);
        for(int y=cy-ext;y<=cy+ext;y++)for(int x=cx-ext;x<=cx+ext;x++){
            Vector2 q=new Vector2((x+.5f)/N,(y+.5f)/N)-h.p;
            float u=(q.x*b.y-q.y*b.x)/det,v=(a.x*q.y-a.y*q.x)/det;
            float ring=u*u+v*v;if(ring>=1)continue;
            float tone=(1-ring)*(1-ring);
            Paint(x,y,new Color32(158,105,91,255),tone*(baseKnuckle?.15f:.12f),.004f);
            float highlight=Mathf.Max(0,1-(u*u+(v+.34f)*(v+.34f))*3.6f);
            Paint(x,y,new Color32(220,177,150,255),highlight*.16f,.008f);
        }
    }
    // Project small anatomical paths onto the actual curved skin UV islands.
    // Wide, translucent colour is paired with narrow relief, never a hard drawn line.
    static int SurfacePath(Func<float,Vector3> path,Vector3 outward,float reach,int steps,Color32 tint,float opacity,float width,float height){
        bool have=false;Vector2 last=default;int strokes=0;
        for(int i=0;i<=steps;i++){
            float t=(float)i/steps;
            if(!Cast(path(t),outward,out Hit h,reach)||!Skin(Src(h.p))){have=false;continue;}
            if(have&&Vector2.Distance(last,h.p)<.035f){
                float fade=Mathf.Lerp(.30f,1f,Mathf.Sin(Mathf.PI*t));
                Stroke(last,h.p,width*2.7f,tint,opacity*.20f*fade,height*.35f);
                Stroke(last,h.p,width,tint,opacity*.62f*fade,height);strokes++;
            }
            last=h.p;have=true;
        }
        return strokes;
    }
    static int PalmAndForearmAnatomy(VolleyballHandRig rig,string side){
        Vector3 wrist=rig.BonePosition("hand."+side),knuckle=rig.BonePosition("f_middle.01."+side);
        Vector3 limb=knuckle-wrist,digit=limb.normalized;
        Vector3 across=(rig.BonePosition("f_index.01."+side)-rig.BonePosition("f_pinky.01."+side)).normalized;
        rig.GetPalmFrame(side,out _,out Vector3 palm);
        float width=Vector3.Distance(rig.BonePosition("f_index.01."+side),rig.BonePosition("f_pinky.01."+side))*.5f;
        Color32 crease=new Color32(130,79,64,255),tendon=new Color32(223,180,148,255),vein=new Color32(103,125,108,255);
        Vector3 P(float t,float shift)=>wrist+limb*t+across*(width*shift);
        int n=0;
        // Two major palmar creases and the curved thenar fold.
        n+=SurfacePath(t=>P(.73f-.13f*t+.05f*Mathf.Sin(t*Mathf.PI),Mathf.Lerp(-.88f,.76f,t)),palm,.034f,18,crease,.32f,.00043f,-.020f);
        n+=SurfacePath(t=>P(.41f+.11f*Mathf.Sin(t*Mathf.PI),Mathf.Lerp(-.82f,.70f,t)),palm,.034f,18,crease,.25f,.00038f,-.015f);
        n+=SurfacePath(t=>P(Mathf.Lerp(.12f,.72f,t),.67f-.54f*Mathf.Sin(t*Mathf.PI)),palm,.034f,18,crease,.28f,.00039f,-.016f);
        // Wrist flexion creases.
        n+=SurfacePath(t=>P(.08f+.025f*Mathf.Sin(t*Mathf.PI),Mathf.Lerp(-.74f,.74f,t)),palm,.05f,16,crease,.28f,.00040f,-.018f);
        n+=SurfacePath(t=>P(-.045f+.025f*Mathf.Sin(t*Mathf.PI),Mathf.Lerp(-.66f,.66f,t)),palm,.05f,16,crease,.20f,.00033f,-.010f);
        Vector3 elbow=rig.BonePosition("forearm."+side),axis=(wrist-elbow).normalized;
        Vector3 inner=Vector3.ProjectOnPlane(palm,axis).normalized,transverse=Vector3.Cross(inner,axis).normalized;
        // Subtle branching subcutaneous veins, with irregular paths and taper.
        n+=SurfacePath(t=>Vector3.Lerp(elbow,wrist,Mathf.Lerp(.28f,.89f,t))+transverse*(.012f+.006f*Mathf.Sin(t*5.7f)),inner,.065f,40,vein,.17f,.00058f,.008f);
        n+=SurfacePath(t=>Vector3.Lerp(elbow,wrist,Mathf.Lerp(.47f,.94f,t))+transverse*(-.012f+.005f*Mathf.Sin(t*7.2f+.8f)),inner,.065f,32,vein,.14f,.00047f,.006f);
        // Low-relief flexor tendons along the distal forearm, visible in the cup grip.
        foreach(float offset in new[]{-.008f,.004f,.015f})
            n+=SurfacePath(t=>Vector3.Lerp(elbow,wrist,Mathf.Lerp(.72f,.98f,t))+transverse*offset,inner,.065f,16,tendon,.145f,.00072f,.018f);
        return n;
    }
    static int Hairs(VolleyballHandRig rig,string side){
        Vector3 elbow=rig.BonePosition("forearm."+side),wrist=rig.BonePosition("hand."+side),axis=(wrist-elbow).normalized;
        rig.GetPalmFrame(side,out Vector3 pc,out Vector3 palm);Vector3 dorsal=Vector3.ProjectOnPlane(-palm,axis).normalized;
        float len=Vector3.Distance(elbow,wrist);int count=0;
        for(int i=0;i<triangles.Length;i+=3){
            int ia=triangles[i],ib=triangles[i+1],ic=triangles[i+2];Vector3 a=verts[ia],b=verts[ib],c=verts[ic],mid=(a+b+c)/3;
            float t=Vector3.Dot(mid-elbow,axis)/len;Vector3 radial=mid-(elbow+axis*len*t);
            if(t<.06f||t>.94f||radial.magnitude>.085f||Vector3.Dot(radial.normalized,dorsal)<.05f)continue;
            Vector3 cross=Vector3.Cross(b-a,c-a);float area=cross.magnitude*.5f;if(area<1e-8f)continue;
            var hit=new Hit{a=a,b=b,c=c,ua=uv[ia],ub=uv[ib],uc=uv[ic]};
            float density=36500f*Mathf.Lerp(1f,.65f,t);int n=Mathf.FloorToInt(area*density+R());
            for(int j=0;j<n;j++){
                float u=R(),v=R();if(u+v>1){u=1-u;v=1-v;}
                Vector2 root=hit.ua*(1-u-v)+hit.ub*u+hit.uc*v;if(!Skin(Src(root)))continue;
                Vector3 tangent=Vector3.ProjectOnPlane(axis,cross.normalized).normalized;
                tangent=Quaternion.AngleAxis((R()-.5f)*44f,cross.normalized)*tangent;
                var step=Offset(hit,tangent*Mathf.Lerp(.0038f,.008f,R()));
                if(step.magnitude>.057f||step.magnitude<.001f)continue;
                Color32 col=Mix(new Color32(71,43,33,255),new Color32(119,78,56,255),R());
                float width=Mathf.Clamp(step.magnitude*.021f,.00013f,.00032f);
                Vector2 middle=root+step*.55f+new Vector2(-step.y,step.x)*(.13f*(R()-.5f));
                Stroke(root,middle,width,col,Mathf.Lerp(.24f,.50f,R()),.006f);
                Stroke(middle,root+step,width*.47f,col,.23f,.003f);count++;
            }
        }return count;
    }
    static void SaveTexture(string name,Texture2D t,bool normal=false,bool srgb=true){
        string path=Dir+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        importer.sRGBTexture=srgb;importer.mipmapEnabled=true;importer.maxTextureSize=normal?M:N;importer.textureCompression=TextureImporterCompression.CompressedHQ;
        importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.SaveAndReimport();
    }
    public static string Build(){
        if(!Application.isPlaying)throw new Exception("Run in Play Mode");
        var g=UnityEngine.Object.FindAnyObjectByType<VolleyballGesturePreview>();g.StopPreview();
        var rig=UnityEngine.Object.FindAnyObjectByType<VolleyballHandRig>();rig.SetReadyPose();
        var renderer=rig.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();renderer.BakeMesh(mesh);
        var tr=Matrix4x4.TRS(renderer.transform.position,renderer.transform.rotation,Vector3.one);
        verts=mesh.vertices;for(int i=0;i<verts.Length;i++)verts[i]=tr.MultiplyPoint3x4(verts[i]);
        uv=mesh.uv;triangles=mesh.triangles;UnityEngine.Object.DestroyImmediate(mesh);
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);source.LoadImage(File.ReadAllBytes("Assets/ThirdParty/ParaArms/new_diff.png"));
        if(source.width!=1024||source.height!=1024)throw new Exception("Source atlas changed");
        original=source.GetPixels32();UnityEngine.Object.DestroyImmediate(source);
        pixels=new Color32[N*N];mask=new Color32[M*M];heights=new float[M*M];rng=new System.Random(6262);
        // Keep the source atlas and add high-frequency pores plus low-frequency color variation.
        for(int y=0;y<N;y++){
          float sy=(float)y*1023/(N-1);int iy=(int)sy;float ty=sy-iy;int jy=Mathf.Min(1023,iy+1);
          for(int x=0;x<N;x++){
            float sx=(float)x*1023/(N-1);int ix=(int)sx;float tx=sx-ix;int jx=Mathf.Min(1023,ix+1);
            Color32 a=Mix(original[iy*1024+ix],original[iy*1024+jx],tx),b=Mix(original[jy*1024+ix],original[jy*1024+jx],tx);
            Color32 c=Mix(a,b,ty);if(Skin(c)){
                float fine=(R()-.5f)*6.5f+Mathf.Sin(x*.081f+y*.049f)*1.6f;
                c=new Color32(Byte(c.r+fine+1),Byte(c.g+fine),Byte(c.b+fine-1),255);
            }pixels[y*N+x]=c;
          }
        }
        for(int i=0;i<mask.Length;i++){mask[i]=new Color32(0,0,0,75);heights[i]=(R()-.5f)*.016f;}
        int hairs=0,nails=0,creases=0,anatomy=0;var report=new List<string>();
        foreach(string side in new[]{"R","L"}){
          rig.GetPalmFrame(side,out _,out Vector3 palm);hairs+=Hairs(rig,side);anatomy+=PalmAndForearmAnatomy(rig,side);
          foreach(string digit in new[]{"f_index","f_middle","f_ring","f_pinky","thumb"}){
            var joint=rig.BonePosition(digit+".03."+side);var prev=rig.BonePosition(digit+".02."+side);
            Vector3 direction=(joint-prev).normalized,dorsal=Vector3.ProjectOnPlane(-palm,direction).normalized;
            float seg=Vector3.Distance(joint,prev);Vector3 center=joint+direction*Mathf.Clamp(seg*.43f,.006f,.013f);
            float best=-999;Hit selected=default;Vector3 selectedNormal=dorsal;
            // Original atlas contains nail colour; choose the pale dorsal patch over palmar skin.
            foreach(float angle in new[]{-70f,-40f,-20f,0f,20f,40f,70f}){
              Vector3 outward=Quaternion.AngleAxis(angle,direction)*dorsal;
              if(!Cast(center,outward,out Hit h))continue;var c=Src(h.p);if(!Skin(c))continue;
              float score=c.g+c.b-1.6f*c.r-Mathf.Abs(angle)*.10f;
              if(score>best){best=score;selected=h;selectedNormal=outward;}
            }
            if(best>-999){
              float w=digit=="f_pinky"?.0044f:digit=="thumb"?.007f:.0055f;
              float l=Mathf.Clamp(seg*.47f,.0055f,.0095f);Nail(selected,direction,selectedNormal,w,l);
              nails++;report.Add(side+":"+digit+" "+selected.p.ToString("F3"));
            }
            for(int j=1;j<=3;j++){
              Vector3 q=rig.BonePosition(digit+".0"+j+"."+side);
              if(!Cast(q,dorsal,out Hit h))continue;
              Vector2 across=Offset(h,Vector3.Cross(dorsal,direction).normalized*(digit=="thumb"?.0055f:.0046f));
              Vector2 along=Offset(h,direction*.0014f);
              if(across.magnitude>.035f||across.magnitude<.001f)continue;
              JointTone(h,across,along,j==1);
              var edge=new Color32(117,72,61,255);var light=new Color32(207,160,131,255);
              Stroke(h.p-across,h.p+across,.00043f,edge,.34f,-.023f);
              Stroke(h.p-across*.8f+along,h.p+across*.8f+along,.00039f,edge,.25f,-.015f);
              Stroke(h.p-across*.75f-along*.65f,h.p+across*.75f-along*.65f,.00038f,light,.17f,.008f);
              creases++;
            }
          }
        }
        if(nails<10||hairs<100)throw new Exception("Insufficient surface mapping: "+nails+" nails, "+hairs+" hairs");
        var albedo=new Texture2D(N,N,TextureFormat.RGBA32,false);albedo.SetPixels32(pixels);albedo.Apply(false);
        var normals=new Color32[M*M];for(int y=0;y<M;y++)for(int x=0;x<M;x++){
          int i=y*M+x;float dx=heights[y*M+Mathf.Min(M-1,x+1)]-heights[y*M+Mathf.Max(0,x-1)];
          float dy=heights[Mathf.Min(M-1,y+1)*M+x]-heights[Mathf.Max(0,y-1)*M+x];
          Vector3 n=new Vector3(-dx*3.2f,-dy*3.2f,1).normalized;
          normals[i]=new Color32(Byte((n.x*.5f+.5f)*255),Byte((n.y*.5f+.5f)*255),Byte((n.z*.5f+.5f)*255),255);
        }
        var normal=new Texture2D(M,M,TextureFormat.RGBA32,false,true);normal.SetPixels32(normals);normal.Apply(false);
        var smooth=new Texture2D(M,M,TextureFormat.RGBA32,false,true);smooth.SetPixels32(mask);smooth.Apply(false);
        SaveTexture("HANDS002A Skin4K",albedo);
        SaveTexture("HANDS002A SkinNormal",normal,true,false);
        SaveTexture("HANDS002A SkinSmoothness",smooth,false,false);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"HANDS001 Skin.mat");
        mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"HANDS002A Skin4K.png"));
        mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"HANDS002A SkinNormal.png"));
        mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"HANDS002A SkinSmoothness.png"));
        mat.SetFloat("_BumpScale",.8f);mat.SetFloat("_Smoothness",.88f);mat.SetFloat("_Metallic",0);
        mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();
        pixels=null;original=null;mask=null;heights=null;verts=null;uv=null;triangles=null;
        return "Mapped nails="+nails+" joint creases="+creases+" hairs="+hairs+" anatomical strokes="+anatomy+"; "+string.Join(" | ",report);
    }
}