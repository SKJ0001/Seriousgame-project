float3 Sheet(float2 iuv)
{
    float time = _OilFixed > .5 ? _OilTime : _Time.y + _OilTime;
    float f = floor(fmod(time * _FPS, _Frames));
    float col = fmod(f, _Cols), row = floor(f / _Cols);
    float2 cell = frac(iuv + _Scroll.xy * time);
    // 시트는 왼쪽 위부터 채워져 있음 (UV의 v=1이 위)
    float2 uv = float2((col + cell.x) / _Cols, 1 - (row + 1 - cell.y) / _Rows);
    return SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, ddx(iuv) * _MipSharp / _Cols, ddy(iuv) * _MipSharp / _Rows).rgb;   // _MipSharp: 멀리서 여러 색이 섞여 회색이 되는 걸 줄임
}

float3 SurfaceFilm(float2 uv, float2 worldXZ)
{
    float3 oil = Sheet(uv);
    float blue = smoothstep(.04, .24, oil.b - max(oil.r,oil.g));
    float nearRaft = 1 - smoothstep(6, 19, length(worldXZ));
    float3 film = Sheet(worldXZ * .081 + float2(.37,.63));
    return lerp(oil, film, .83 * blue * nearRaft);
}
