// 오른눈(기계 눈) — 글자를 물체 표면에 '붙여서' 그림 (한글)
//  - 아는 물체: 그 단어를 표면에 반복해 채움 (건물건물건물…). 물체 기준 좌표라 물체가 움직여도 글자가 붙어 있음
//  - 모르는 물체(지금 눈의 단어표에서 비어 있음): ? # % ※ ◇ … 기호가 뒤섞임 + 강조색
//  - 바다: sea 단어(기름)를 바다 면에 띄엄띄엄. 멀어질수록 작아지고 흐려짐
//          글자 방향은 카메라가 보는 쪽(8방향 = 4면 + 대각선 4개 중 가까운 쪽)에 맞춰 세움 → 어느 방향에서도 바로 읽힘
//          왼쪽 실제 바다(OilFlipbook)와 같은 물결로 출렁이고(같은 식·같은 시간), 글자도 유막과 같은 빠르기로 천천히 흘러감
//  - 하늘: 비움(카메라 배경 = 종이색)
//  - 물 아래 비침(윗눈): 바다 면 아래 얕은 곳(기본 2.5m)은 종이 바다 너머로 흐릿하게 보임. 깊을수록·비스듬히 볼수록 옅어짐
//          → 떠오르는 물건이 수면에 가까워질수록 또렷해짐. 바다 재질은 깊이를 안 쓰고(_ZWrite 0) 먼저 그림(renderQueue 1900)
//          전역 _TxSeaOn(1 = 켬, 아랫눈·살펴보기 = 0), _TxSeaY(수면 높이), _TxSeeDepth(보이는 깊이 m)
//  - 아랫눈 수면(얇은 막): 전역 _TxSeaVeil(0 = 끔, 0~1 = 진하기). 켜면 바다는 종이로 덮지 않고 옅은 막 + 옅은 바다 글자만 그려서
//          그 아래 잠긴 도시·떠오르는 물건이 수면 너머로 보임. 이때 바다 재질은 물체 다음에 그려야 함(renderQueue 3000, RightEyeWords가 바꿔 줌)
//          물 아래 물체는 깊을수록 바탕색으로 가라앉음(6m에서 55%) → 떠오르는 물건이 수면에 가까워질수록 밝아짐
//  - 떠오르는 물건(윗눈): 물체 중심이 수면 아래면 그 깊이만큼 작게 그림(깊을수록 _TxRiseScale배까지) → 떠오르며 점점 커짐
//          전역 _TxRiseScale(가장 작을 때 크기, 0 또는 1 = 끔). 물체 중심이 물 위인 것(떠 있는 물건·건물)은 그대로
//          _NoRise = 1인 재질(헤엄치는 그림자 고래)은 떠오르는 물건이 아니므로 줄이지 않음
//  - 모르는 물체 강조: 전역 _TxUnknownFill(0~1 = 표면을 강조색으로 칠함, 기호는 진하게), _TxUnknownLine(모르는 물체 테두리 굵기, 화면 높이 비율. 0 = 없음)
//  - 테두리(상호작용 하이라이트): 물체 재질의 _Highlight = 1이면 모르는 물체가 아니어도 테두리를 그림(굵기 = 전역 _TxLineWidth)
//          테두리 색 = 전역 _TxLine (윗눈 #192EB2 파랑 / 아랫눈 #FFB561 연주황, RightEyeWords가 눈에 맞춰 넣음). 맨눈(왼쪽 반) 흰 테두리는 HighlightLine.shader
//  - 물속 시점(12/13 밤, 결말 F·G): 전역 _UwOn(1 = 카메라가 물속). Underwater.cs가 카메라 깊이에 맞춰 넣음
//          켜지면 물 아래 비침 규칙(깊으면 숨김·작게)은 끄고, 거리만큼 '바탕색 × _UwDark'(깊을수록 어두움)로 덮음(_UwDensity)
//          바다는 물속일 때만 뒷면도 그림(바다 재질 _Cull = 0, RightEyeWords.SetUnder가 바꿈): 물속에서 올려다보면 바탕색보다 밝은 천장(_UwLight) + 바다 글자. 바로 위일수록 밝음
// 단어 번호(_WordId): 1 = 바다, 2 = 모르는 것, 3~ = 아는 단어
// 전역(스크립트에서 설정): _TxAtlas(16x16 글자판), _TxWords(단어표 R8 32x64: 줄 = 단어 번호(64개까지), 가로 32칸 = 글자판 번호, 31번째 = 길이),
//   _TxPaper/_TxInk/_TxAccent, _TxPoolStart/_TxPoolCount(뜻 모를 글자 범위)
Shader "RainbowV3/TextSurface"
{
    Properties
    {
        _WordId ("Word Id", Float) = 2
        [HideInInspector] _MainTex ("Surface film", 2D) = "white" {}
        [HideInInspector] _Cols ("Columns", Float) = 4
        [HideInInspector] _Rows ("Rows", Float) = 4
        [HideInInspector] _Frames ("Frames", Float) = 16
        [HideInInspector] _FPS ("Playback speed", Float) = 4
        [HideInInspector] _MipSharp ("Film sharpness", Float) = .3
        [HideInInspector] _Scroll ("Film drift", Vector) = (0,0,0,0)
        _GlyphSize ("Glyph size (m)", Float) = 0.12
        _Seed ("Seed", Float) = 0
        _NoSnap ("No axis snap (1 = pure object space, for objects you rotate by hand)", Float) = 0
        _PlayerFocus ("Separate survivor from deck", Float) = 0
        _Highlight ("Highlight border (1 = on, set by game)", Float) = 0
        _HideBelowOil ("Submerged salvage hidden in upper eye", Float) = 0
        _Silhouette ("Lower eye silhouette visibility", Float) = -1
        _NoRise ("Not a rising item (1 = keep full size under water, e.g. swimming creature)", Float) = 0
        [Header(Sea only. Word Id 1. Keep equal to M_OilFlipbook)]
        _WaveAmp ("Wave Height", Float) = 0.07
        _WaveLen ("Wave Length", Float) = 5
        _SeaDrift ("Word drift (m per sec, xz)", Vector) = (0.19, 0.1, 0, 0)
        [HideInInspector] _WhaleVisibility ("Passing whale opacity", Float) = -1
        [Header(Sea material only. 0 and queue 1900 so things under water can show through)]
        _ZWrite ("ZWrite", Float) = 1
        [Header(Sea material only. 0 also draws the underside for the underwater view)]
        _Cull ("Cull (2 = Back, 0 = Off)", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float _WhaleVisibility, _WordId, _GlyphSize, _Seed, _NoSnap, _NoRise, _Highlight, _PlayerFocus, _WaveAmp, _WaveLen, _ZWrite, _Silhouette, _HideBelowOil; float _Cols, _Rows, _Frames, _FPS, _MipSharp; float4 _MainTex_ST, _Scroll, _SeaDrift; CBUFFER_END
            float _OilTime, _OilFixed;   // 바다 시간: OilFlipbook과 같은 전역값을 씀 → 왼쪽·오른쪽 물결이 같은 순간에 같은 모양
            TEXTURE2D(_TxAtlas); SAMPLER(sampler_TxAtlas);
            TEXTURE2D(_TxWords); SAMPLER(sampler_point_clamp);
            float4 _TxPaper, _TxInk, _TxAccent, _TxLine; float _TxPoolStart, _TxPoolCount, _TxLineWidth;
            float _TxSeaOn, _TxSeaY, _TxSeeDepth, _TxUnknownFill, _TxUnknownLine, _TxRiseScale, _TxSeaVeil;
            float _UwOn, _UwDark, _UwDensity, _UwLight;   // 물속 시점(Underwater.cs)
            float WordGlyph(float id, float i) { return round(SAMPLE_TEXTURE2D_LOD(_TxWords, sampler_point_clamp, float2((i + 0.5) / 32, (id + 0.5) / 64), 0).r * 255); }
            float _EyeAscent;
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            #include "../Sea/SurfaceFilm.hlsl"
            bool IsSea() { return abs(_WordId - 1) < 0.5; }
            bool IsUnknown() { return !IsSea() && WordGlyph(_WordId, 31) < 0.5; }
            // 물체 중심이 수면 아래 = 떠오르는(가라앉은) 물건. 그 깊이
            float CenterDepth() { return _TxSeaY - TransformObjectToWorld(float3(0, 0, 0)).y; }
            bool Rising() { return _UwOn < 0.5 && _TxSeaOn > 0.5 && !IsSea() && _NoRise < 0.5 && _TxRiseScale > 0 && _TxRiseScale < 1 && CenterDepth() > 0; }
            // 물 아래 비침: 수면 아래면 보이는 정도(0~1)를 돌려줌. 깊을수록 옅어지고, 비스듬히 볼수록 조금 더 옅어짐(물속을 지나는 길이)
            float2 WavePhases(float2 xz, float t, float k)
            {
                return float2(dot(xz, float2(.8,.6)) * k + t * .9,
                              dot(xz, float2(-.5,.86)) * k * 1.7 + t * 1.3);
            }
            float UnderWater(float3 w)
            {
                if (_UwOn > 0.5) return 1;   // 물속에서는 거리 안개가 대신함
                float depth = _TxSeaY - w.y;
                if (_TxSeaOn < .5 || IsSea()) return 1;
                if (_HideBelowOil > .5)
                {
                    float t = _OilFixed > .5 ? _OilTime : _Time.y + _OilTime;
                    float2 waves = sin(WavePhases(w.xz, t, 6.2831 / _WaveLen));
                    return w.y >= _TxSeaY + _WaveAmp * dot(waves, float2(1,.6)) ? 1 : 0;
                }
                if (depth <= 0) return 1;
                float3 v = normalize(w - _WorldSpaceCameraPos);
                float path = depth * lerp(1, 1 / max(abs(v.y), 0.2), 0.35);   // 플레이어 눈높이가 낮아 대부분 비스듬히 보므로 기울기 영향은 약하게
                float D = max(_TxSeeDepth, 0.01) * (Rising() ? 1.6 : 1);   // 떠오르는 물건은 작아진 만큼 더 깊이서부터 보이게
                // 기름막 밑에는 얕은 구조물과 큰 동물의 그늘만 약하게 남는다.
                if (_WhaleVisibility >= 0) return .78 * saturate(1 - path / 6.0);
                float limit = _NoRise > .5 ? 2.2 : .65;
                return .14 * pow(saturate(1 - path / min(D, limit)), 1.6);
            }
            // 물속 색: 종이색 물체가 종이 바다에 묻히지 않게, 잠긴 만큼 잉크 쪽으로 어둡게(물 그림자) 물들임
            float3 UnderTint(float3 col, float3 w)
            {
                if (_UwOn > 0.5) return col;
                float depth = _TxSeaY - w.y;
                // 아랫눈(얇은 수면): 깊을수록 바탕색 쪽으로 가라앉음(6m에서 55%) → 떠오르는 물건은 수면에 가까워질수록 밝아짐
                if (_TxSeaVeil > 0 && !IsSea() && depth > 0) return lerp(col, _TxPaper.rgb, 0.55 * saturate(depth / 6));
                if (_TxSeaOn < 0.5 || IsSea() || depth <= 0) return col;
                return lerp(col, lerp(_TxPaper.rgb, _TxInk.rgb, 0.6), 0.7 * saturate(depth / 0.2));
            }
            // 물속 안개: 멀수록 바탕색을 어둡게 한 물빛으로 덮음
            float3 UwFog(float3 c, float3 w)
            {
                if (_UwOn < 0.5) return c;
                float f = 1 - exp2(-length(w - _WorldSpaceCameraPos) * _UwDensity);
                return lerp(c, _TxPaper.rgb * _UwDark, saturate(f));
            }
            // 떠오르는 물건: 물체 중심 깊이에 따라 중심 쪽으로 줄여 그림 (멀리 아래에서 떠오르는 느낌). 세계 좌표를 돌려줌
            float3 RiseShrink(float3 w)
            {
                if (!Rising()) return w;
                float3 o = TransformObjectToWorld(float3(0, 0, 0));
                // 깊은 동안은 작게 머물다가 수면 가까이에서 빠르게 커짐
                float s = lerp(_TxRiseScale, 1, pow(1 - saturate(CenterDepth() / max(_TxSeeDepth, 0.01)), 2));
                return o + (w - o) * s;
            }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 clip : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float3 w : TEXCOORD2; float2 oilUV : TEXCOORD3; };
            // 한 줄에서 절댓값이 가장 큰 칸만 남김(부호 유지) → 가장 가까운 축
            float3 Snap(float3 v)
            {
                float3 a = abs(v);
                if (a.x >= a.y && a.x >= a.z) return float3(sign(v.x), 0, 0);
                if (a.y >= a.z) return float3(0, sign(v.y), 0);
                return float3(0, 0, sign(v.z));
            }
            V vert(A i)
            {
                V o; float3 w = RiseShrink(TransformObjectToWorld(i.pos.xyz));
                bool sea = abs(_WordId - 1) < 0.5;
                float3 seaN = float3(0, 1, 0), seaP = w;
                if (sea)
                {
                    // OilFlipbook.shader vert와 똑같은 물결(높이) + 그 기울기로 면 방향을 구해 출렁임이 밝기로도 보이게
                    float t = _OilFixed > 0.5 ? _OilTime : _Time.y + _OilTime, k = 6.2831 / _WaveLen;
                    float2 phases = WavePhases(w.xz, t, k);
                    float a1 = phases.x, a2 = phases.y;
                    float2 dh = _WaveAmp * (cos(a1) * k * float2(0.8, 0.6) + 0.6 * cos(a2) * k * 1.7 * float2(-0.5, 0.86));
                    seaP = float3(w.x + _SeaDrift.x * t, w.y, w.z + _SeaDrift.y * t);   // 글자 자리는 유막처럼 천천히 흘러감
                    w.y += _WaveAmp * (sin(a1) + 0.6 * sin(a2));
                    seaN = normalize(float3(-dh.x, 1, -dh.y));
                }
                o.oilUV = TRANSFORM_TEX(i.uv, _MainTex); o.w = w; o.clip = TransformWorldToHClip(w);
                // 물체: 물체 기준 좌표(크기만 반영) → 물체가 움직이거나 돌아도 글자가 붙어 있음 / 바다: 세계 좌표
                float3 sc = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                // 물체 축을 세계 축에 가장 가까운 방향으로 맞춰 읽히게 함(90도 단위). 조금 기울거나 흔들려도 같은 축이라 글자가 붙어 감
                float3x3 R = float3x3(UNITY_MATRIX_M._m00_m01_m02 / sc, UNITY_MATRIX_M._m10_m11_m12 / sc, UNITY_MATRIX_M._m20_m21_m22 / sc);
                float3x3 P = float3x3(Snap(R[0]), Snap(R[1]), Snap(R[2]));
                if (_NoSnap > 0.5) P = float3x3(1, 0, 0, 0, 1, 0, 0, 0, 1);   // 손에 들고 돌려 보는 물건: 글자가 물체에 완전히 붙어 같이 돎
                o.p = sea ? seaP : mul(P, i.pos.xyz * sc);
                o.n = sea ? seaN : mul(P, i.n);
                return o;
            }
            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                if (_Silhouette >= 0)
                {
                    if (_TxSeaVeil <= 0 || _Silhouette < .005) discard;
                    return half4(lerp(_TxPaper.rgb, _TxInk.rgb, .16), _Silhouette);
                }
                bool below = _WorldSpaceCameraPos.y < i.w.y;   // 바다: 물속에서 올려다봄
                if (IsSea() && !front && !below) discard;
                float see = UnderWater(i.w);
                float whaleOpacity = _WhaleVisibility >= 0 ? _WhaleVisibility : 1;
                if (see * whaleOpacity < 0.012) discard;
                if (see < 1 && !IsSea())
                    return half4(lerp(_TxPaper.rgb, _TxInk.rgb, .48) * .72, see * whaleOpacity);
                // 면 방향에 따라 글자를 놓을 평면을 고름 (위·옆 세 방향). 바깥에서 볼 때 왼→오른쪽으로 읽히게
                float3 n = normalize(i.n), an = abs(n);
                float2 uv;
                if (abs(_WordId - 1) < 0.5)
                {
                    // 바다: 카메라가 보는 방향(8방향 중 가까운 쪽, 45° 단위)에 맞춰 글자를 세움 → 대각선 시야에서도 줄이 화면과 나란히 읽힘
                    float2 seaFlow = 0;
                    float2 f = -UNITY_MATRIX_V[2].xz;   // 카메라 앞쪽(수평)
                    if (below) f -= UNITY_MATRIX_V[1].xz;   // 물속에서 올려다볼 때: 앞쪽이 거의 위라 카메라 위쪽으로 방향을 잡음(바로 위를 봐도 흔들리지 않게)
                    float fa = round(atan2(f.y, f.x) / 0.785398) * 0.785398;
                    f = float2(cos(fa), sin(fa));
                    if (_EyeAscent > .5)
                    {
                        f = float2(0, -1);
                        seaFlow = .045 * sin(i.w.zx * 1.3 + _Time.y) + _Time.y * float2(.13, -.08);
                    }
                    uv = float2(dot(i.p.xz, float2(f.y, -f.x)), dot(i.p.xz, f)) + seaFlow;
                }
                else if (an.y >= an.x && an.y >= an.z) uv = float2(i.p.x, i.p.z * sign(n.y));
                else if (an.x >= an.z)            uv = float2(i.p.z * sign(n.x), i.p.y);
                else                              uv = float2(-i.p.x * sign(n.z), i.p.y);
                // 모르는 것 = 지금 끼운 눈의 단어표에서 이 물체 줄이 비어 있음 (눈을 바꾸면 아는 것이 될 수 있음)
                bool sea = abs(_WordId - 1) < 0.5, unknown = !sea && WordGlyph(_WordId, 31) < 0.5;

                float2 g = uv / _GlyphSize;
                float2 cell = floor(g); float2 local = frac(g);
                float idx = 0;
                float L = WordGlyph(sea ? 1 : _WordId, 31);
                if (sea)
                {
                    // 바다: 단어 + 빈칸 4. 줄마다 어긋나고, 단어 몇 개는 비움(띄엄띄엄)
                    float span = (L > 0 ? L : 2) + lerp(4, 7, _EyeAscent);
                    float x = cell.x + fmod(abs(cell.y), 2) * floor(span / 2);
                    float k = x - span * floor(x / span), wi = floor(x / span);
                    bool show = hash(float2(wi, cell.y) + 3.1) < lerp(.70, .42, _EyeAscent);
                    if (show && k < (L > 0 ? L : 2))
                        idx = L > 0 ? WordGlyph(1, k) : _TxPoolStart + floor(hash(cell) * _TxPoolCount);
                }
                else if (unknown)   // 기호가 뒤섞임: '?'가 자주(35%), 나머지는 # % ※ ◇ △ ∴ … 아무거나
                    idx = hash(cell + _Seed * 17.3) < 0.35 ? _TxPoolStart : _TxPoolStart + 1 + floor(hash(cell * 1.7 + _Seed * 5.1) * (_TxPoolCount - 1));
                else
                {
                    // 아는 물체: 단어를 빈틈없이 반복, 줄마다 반 단어 어긋나게
                    float x = cell.x + fmod(abs(cell.y), 2) * floor(L / 2);
                    idx = WordGlyph(_WordId, x - L * floor(x / L));   // 모르는 것(2번)은 '??' 반복
                }
                // 글자판에서 글자 읽기 (멀어서 작아지면 자연스럽게 흐려지도록 경사 샘플)
                float2 at = float2(fmod(idx, 16), floor(idx / 16));
                float2 auv = float2((at.x + 0.06 + local.x * 0.88) / 16, 1 - (at.y + 1 - (0.06 + local.y * 0.88)) / 16);
                float ink = idx > 0.5 ? SAMPLE_TEXTURE2D_GRAD(_TxAtlas, sampler_TxAtlas, auv, ddx(g) * 0.88 / 16, ddy(g) * 0.88 / 16).r : 0;

                float dist = length(i.w - _WorldSpaceCameraPos);
                float3 paper = _TxPaper.rgb;
                if (_PlayerFocus > .5 && _TxSeaVeil > 0) paper += float3(.028, .031, .041);
                if (sea)
                {
                    ink *= lerp(1, smoothstep(.40, 1.35, dist), _EyeAscent);
                    ink *= lerp(0.45, 0.0, saturate((dist - 10) / 60));   // 바다 글자는 옅게, 멀수록 사라짐
                    // 바다 면은 하늘보다 살짝 어둡게 + 물결 기울기에 따라 밝기가 오르내림(멀수록 약하게)
                    float swell = dot(n.xz, normalize(float2(0.3, -0.4))) * lerp(1.0, 0.3, saturate(dist / 40));
                    paper *= 0.97 * (1 + 1.3 * swell);
                    if (below)
                    {
                        // 물속에서 본 수면: 바탕색보다 밝은 천장. 바로 위(빛이 드는 둥근 창)일수록 더 밝음
                        float win = smoothstep(0.62, 0.8, normalize(i.w - _WorldSpaceCameraPos).y);
                        float3 ceil = paper * lerp(1.25, 1 + 8 * _UwLight, win);   // 바탕색을 밝게(색은 그대로): 남색 → 밝은 남색
                        return half4(UwFog(lerp(ceil, _TxInk.rgb, saturate(ink)), i.w), 1);
                    }
                    if (_TxSeaVeil > 0)
                    {
                        // 아랫눈: 수면 = 얇은 막. 막은 아주 옅게(물 아래가 살짝 가라앉아 보임), 바다 글자는 옅게 떠 있음
                        float gl = saturate(ink / 0.45);
                        half3 veil = lerp(paper, _TxInk.rgb, gl);
                        half opacity = saturate(_TxSeaVeil * (.5 + .5 * gl));
                        if (_EyeAscent > .5)
                        {
                            // Match the live eye RT blended over the real sea, even when the left eye is black.
                            half3 eye = lerp(_TxPaper.rgb, veil, opacity);
                            half eyeAlpha = opacity * opacity + (1 - opacity);
                            return half4(lerp(SurfaceFilm(i.oilUV, i.w.xz), eye, eyeAlpha), 1);
                        }
                        return half4(veil, opacity);
                    }
                }
                else
                {
                    // 물체는 면 방향에 따라 종이를 살짝 어둡게 해서 모양이 읽히게
                    float3 wn = n;   // 축을 세계에 맞춰 두었으므로 거의 세계 방향
                    paper *= 0.86 + 0.1 * saturate(dot(wn, normalize(float3(0.3, 0.8, -0.4))));
                    ink *= lerp(1.0, 0.75, saturate(dist / 80));
                }
                float3 inkCol = _TxInk.rgb;
                if (unknown)
                {
                    // 모르는 것: 기호는 강조색. 칠하기를 켜면 표면 전체가 강조색(면 방향 음영은 그대로), 기호는 같은 색을 진하게
                    float f = saturate(_TxUnknownFill);
                    paper = lerp(paper, _TxAccent.rgb * (paper / _TxPaper.rgb), 0.92 * f);
                    inkCol = lerp(_TxAccent.rgb, _TxAccent.rgb * 0.38, f);
                }
                return half4(UwFog(UnderTint(lerp(paper, inkCol, saturate(ink)), i.w), i.w), see * whaleOpacity);
            }
            ENDHLSL
        }
        // 테두리(모르는 물체 + 게임이 켠 물체): 뒷면만 화면에서 바깥쪽으로 일정한 굵기만큼 부풀려 그림(물체 중심에서 바깥 방향 → 각진 모델도 틈이 안 생김)
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vertLine
            #pragma fragment fragLine
            struct LA { float4 pos : POSITION; };
            struct LV { float4 clip : SV_POSITION; float3 w : TEXCOORD0; };
            LV vertLine(LA i)
            {
                LV o; o.w = RiseShrink(TransformObjectToWorld(i.pos.xyz));
                if (_WhaleVisibility >= 0 || _Silhouette >= 0) { o.clip = float4(0, 0, -2, 1); return o; }
                float width = _Highlight > 0.5 ? max(_TxLineWidth, _TxUnknownLine) : (IsUnknown() ? _TxUnknownLine : 0);
                if (width <= 0) { o.clip = float4(0, 0, -2, 1); return o; }   // 그리지 않음
                // 테두리 면을 물체 전체보다 뒤로 밀어 둠: 카메라에서 그 점을 지나는 선을 따라 밀므로 화면 위치는 그대로.
                // (얇은 판·오목한 물건에서 뒷면 테두리가 앞면을 덮어 분홍이 새던 문제 방지)
                float R = length(unity_RendererBounds_Max.xyz - unity_RendererBounds_Min.xyz) * 0.5;
                if (!(R > 1e-4)) R = 0.5;
                float3 V = o.w - _WorldSpaceCameraPos;
                o.clip = TransformWorldToHClip(_WorldSpaceCameraPos + V * (1 + 2.2 * R / max(length(V), 1e-3)));
                float4 c0 = TransformWorldToHClip(TransformObjectToWorld(float3(0, 0, 0)));
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 d = (o.clip.xy / o.clip.w - c0.xy / c0.w) * float2(aspect, 1);
                d = normalize(d + float2(1e-5, 0));
                o.clip.xy += d * float2(1 / aspect, 1) * width * 2 * o.clip.w;
                return o;
            }
            half4 fragLine(LV i) : SV_Target
            {
                float see = UnderWater(i.w);
                if (_WhaleVisibility >= 0 || see < 1) discard;
                return half4(UwFog(UnderTint(_TxLine.rgb, i.w), i.w), see);   // 눈마다 정해진 테두리 색(피그마 상호작용 하이라이트)
            }
            ENDHLSL
        }
    }
}
