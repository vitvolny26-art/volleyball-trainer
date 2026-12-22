Shader "VolleyballTrainer/CourtOcean"
{
 Properties { _Shallow("Shallow", Color)=(.16,.52,.52,1) _Deep("Deep",Color)=(.03,.22,.33,1) }
 SubShader
 {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass
  {
   Tags {"LightMode"="UniversalForward"} Cull Back ZWrite On
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Shallow; float4 _Deep;
   CBUFFER_END
   struct Attributes {float4 positionOS:POSITION;};
   struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;};
   Varyings vert(Attributes v){Varyings o;o.positionWS=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);return o;}
   half4 frag(Varyings i):SV_Target
   {
    float x=i.positionWS.x,z=i.positionWS.z,t=_Time.y;
    float shore=16.95+0.60*sin(z*.13)+.35*sin(z*.41)+.15*sin(z*.88);
    float d=max(0,x-shore);
    float phase=d*3.1+sin(z*.42)*1.5+sin(z*1.18+t*.4)*.58+sin(x*.6-z*.22)*.9-t*1.15;
    float micro=sin(x*7.7+z*2.2+t*1.7)*sin(z*5.2-x*3.2+t*.9);
    float wave=sin(phase);
    float fade=1-smoothstep(30,110,distance(_WorldSpaceCameraPos,i.positionWS)); float3 n=normalize(float3((-.024*cos(phase)-.012*micro)*fade,1,.018*sin(z*2.1+t*.3)*fade));
    float3 v=normalize(_WorldSpaceCameraPos-i.positionWS);
    float f=pow(1-saturate(dot(n,v)),4.3);
    float3 c=lerp(_Shallow.rgb,_Deep.rgb,smoothstep(0,46,d));
    c*=.985+(.020*wave+.017*micro)*fade;
    c=lerp(c,float3(.40,.55,.69),f*.71);
    float foam=smoothstep(.90,.99,wave)*(1-smoothstep(.1,2.4,d))*(.30+.7*saturate(sin(z*1.1+d*.7)));
    float sandEdge=1-smoothstep(.03,.25,abs(x-shore-.2));
    c=lerp(c,float3(.84,.9,.85),saturate(foam*.38+sandEdge*.27));
    float haze=smoothstep(60,210,distance(_WorldSpaceCameraPos,i.positionWS));
    c=lerp(c,float3(.54,.65,.76),haze*.7);
    return half4(c,1);
   }
   ENDHLSL
  }
 }
}


