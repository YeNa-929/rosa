Shader "MGFx/TransparentRim_alpha" {
	Properties {
		_TintColor ("Tint Color", Vector) = (1,1,1,1)
		_RimColor ("Rim Color", Vector) = (0.5,0.5,0.5,0.5)
		_InnerColor ("Inner Color", Vector) = (0.5,0.5,0.5,0.5)
		_InnerColorPower ("Inner Color Power", Range(0, 1)) = 0.5
		_RimPower ("Rim Power", Range(0, 5)) = 2.5
		_AlphaPower ("Alpha Rim Power", Range(0, 8)) = 4
		_AllPower ("All Power", Range(0, 10)) = 1
	}
	SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float4 _RimColor,_InnerColor;
 float _InnerColorPower,_RimPower,_AlphaPower,_AllPower,_FxLife,_FxBirth;
 struct V {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 eye:TEXCOORD1;};
 V vert(appdata_base v){
  V o;
  o.pos=UnityObjectToClipPos(v.vertex);
  o.n=UnityObjectToWorldNormal(v.normal);
  o.eye=UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,v.vertex).xyz);
  return o;
 }
 float4 frag(V i):SV_Target{
  float edge=1-saturate(abs(dot(normalize(i.n),normalize(i.eye))));
  float rim=pow(edge,max(.1,_RimPower));
  float3 rgb=lerp(_InnerColor.rgb,_RimColor.rgb,rim);
  float alpha=lerp(_InnerColor.a*_InnerColorPower*.13,_RimColor.a*.34,pow(edge,max(.1,_AlphaPower)));
  float phase=saturate((_Time.y-_FxBirth)/max(_FxLife,.001));
  float fade=_FxLife>0?1-smoothstep(.06,.94,phase):1;
  rgb*=.85/max(1,max(rgb.r,max(rgb.g,rgb.b)));
  return float4(rgb,min(.30,alpha*clamp(_AllPower,0,1.4))*fade);
 }
 ENDCG
 }
}
}
