// 오른눈(기계 눈) 준비용 정보 그리기 (알파는 최종 화면에서 1로 덮이므로 RGB만 씀)
//  _Out = 0 : 면 방향 (R, G)
//  _Out = 1 : 거리 (R) · 단어 번호 (G = _WordId / 31)
// 단어 번호: 0 = 하늘(비움), 1 = 바다, 2 = 모르는 것(뜻 모를 단어 + 강조색), 3~ = 아는 단어 (word_map.json)
Shader "Rainbow/ViewDepthNormal"
{
    Properties { _WordId ("Word Id", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float _WordId; CBUFFER_END
            float _Out;   // 스크립트에서 전역으로 설정
            struct A { float4 pos : POSITION; };
            struct V { float4 clip : SV_POSITION; float3 vpos : TEXCOORD0; };
            V vert(A i)
            {
                V o; float3 w = TransformObjectToWorld(i.pos.xyz);
                o.vpos = TransformWorldToView(w); o.clip = TransformWorldToHClip(w);
                return o;
            }
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(cross(ddy(i.vpos), ddx(i.vpos)));
                if (n.z < 0) n = -n;
                float depth01 = saturate(-i.vpos.z / _ProjectionParams.z);
                return _Out < 0.5 ? float4(n.xy * 0.5 + 0.5, 0, 1) : float4(depth01, _WordId / 31.0, 0, 1);
            }
            ENDHLSL
        }
    }
}
