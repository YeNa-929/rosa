Shader "Rosa/Arena/Fire" {
 Properties {
  _MainTex ("Particle Texture",2D)="white"{}
  _TintColor ("Tint", Color)=(1,1,1,.5)
 }
 SubShader {
  Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
  Pass {
   Blend SrcAlpha One
   ColorMask RGB
   ZWrite Off
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float4 _MainTex_ST;
   fixed4 _TintColor;
   struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR0; };
   v2f vert(appdata_full v){
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=TRANSFORM_TEX(v.texcoord,_MainTex);
    o.color=v.color*_TintColor;
    return o;
   }
   fixed4 frag(v2f i):SV_Target{
    fixed4 c=tex2D(_MainTex,i.uv)*i.color;
    c.a*=smoothstep(.005,.06,max(c.r,max(c.g,c.b)));
    return c;
   }
   ENDCG
  }
 }
}
