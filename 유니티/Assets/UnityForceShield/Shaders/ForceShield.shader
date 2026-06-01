Shader "Custom/SciFiShield"
{
    Properties
    {
        _Color ("Shield Base Color", Color) = (0.15, 0.68, 1.0, 1.0)
        _Life ("Life (1=Full, 0=Empty)", Range(0, 1)) = 1.0
        _HexScale ("Hex Scale", Float) = 3.0
        _EdgeWidth ("Hex Edge Width", Range(0, 0.5)) = 0.06
        _FresnelPower ("Fresnel Power", Float) = 1.8
        _FresnelStrength ("Fresnel Strength", Float) = 1.75
        _Opacity ("Base Opacity", Range(0, 1)) = 0.76
        _Reveal ("Reveal / Dissolve", Range(0, 1)) = 1.0
        
        _FlashSpeed ("Hex Flash Speed", Float) = 5.0
        _FlashIntensity ("Hex Flash Intensity", Float) = 0.3
        
        _NoiseScale ("Dissolve Noise Scale", Float) = 5.0
        _NoiseEdgeColor ("Dissolve Edge Color", Color) = (0.15, 0.68, 1.0, 1.0)
        _NoiseEdgeWidth ("Dissolve Edge Width", Float) = 0.05
        _NoiseEdgeIntensity ("Dissolve Edge Intensity", Float) = 5.0
        
        _HexOpacity ("Hex Opacity", Range(0, 1)) = 0.13
        [Toggle] _ShowHex ("Show Hex Grid", Float) = 1.0
        
        _FlowScale ("Flow Noise Scale", Float) = 4.0
        _FlowSpeed ("Flow Noise Speed", Float) = 2.0
        _FlowIntensity ("Flow Noise Intensity", Float) = 2.0
        
        _HitRingSpeed ("Hit Ring Speed", Float) = 1.75
        _HitRingWidth ("Hit Ring Width", Float) = 0.12
        _HitMaxRadius ("Hit Max Radius", Float) = 0.85
        _HitDuration ("Hit Duration", Float) = 1.8
        _HitIntensity ("Hit Intensity", Float) = 4.1
        _HitImpactRadius ("Hit Impact Radius", Float) = 0.30
        _FadeStart ("Bottom Fade Start (Y)", Range(-1.8, 1.8)) = -1.0
    }
    
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            Blend One One // Additive Blending
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            #define MAX_HITS 6

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
                float3 objPos : TEXCOORD3;
            };

            float4 _Color;
            float _Life;
            float _HexScale;
            float _EdgeWidth;
            float _FresnelPower;
            float _FresnelStrength;
            float _Opacity;
            float _Reveal;
            float _FlashSpeed;
            float _FlashIntensity;
            float _NoiseScale;
            float4 _NoiseEdgeColor;
            float _NoiseEdgeWidth;
            float _NoiseEdgeIntensity;
            float _HexOpacity;
            float _ShowHex;
            float _FlowScale;
            float _FlowSpeed;
            float _FlowIntensity;

            float4 _HitPos[MAX_HITS];
            float _HitTime[MAX_HITS];
            
            float _HitRingSpeed;
            float _HitRingWidth;
            float _HitMaxRadius;
            float _HitDuration;
            float _HitIntensity;
            float _HitImpactRadius;
            float _FadeStart;

            // ── 경량화 해시 및 노이즈 함수 ──
            float CalculateShieldHash(float3 p)
            {
                return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453123);
            }

            float GetLightweightNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                return lerp(
                    lerp(lerp(CalculateShieldHash(i + float3(0,0,0)), CalculateShieldHash(i + float3(1,0,0)), f.x),
                         lerp(CalculateShieldHash(i + float3(0,1,0)), CalculateShieldHash(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(CalculateShieldHash(i + float3(0,0,1)), CalculateShieldHash(i + float3(1,0,1)), f.x),
                         lerp(CalculateShieldHash(i + float3(0,1,1)), CalculateShieldHash(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            float3 lifeColor(float life)
            {
                return lerp(float3(1.0, 0.08, 0.04), _Color.rgb, life);
            }

            // ── 육각 격자 패턴 함수 ──
            float hexPattern(float2 p)
            {
                p *= _HexScale;
                const float2 s = float2(1.0, 1.7320508);
                float4 hC = floor(float4(p, p - float2(0.5, 1.0)) / s.xyxy) + 0.5;
                float4 h  = float4(p - hC.xy * s, p - (hC.zw + 0.5) * s);
                float2 cell = (dot(h.xy, h.xy) < dot(h.zw, h.zw)) ? h.xy : h.zw;
                cell = abs(cell);
                float d = max(dot(cell, s * 0.5), cell.x);
                return smoothstep(0.5 - _EdgeWidth, 0.5, d);
            }

            float2 hexCellId(float2 p)
            {
                p *= _HexScale;
                const float2 s = float2(1.0, 1.7320508);
                float4 hC = floor(float4(p, p - float2(0.5, 1.0)) / s.xyxy) + 0.5;
                float4 h  = float4(p - hC.xy * s, p - (hC.zw + 0.5) * s);
                return (dot(h.xy, h.xy) < dot(h.zw, h.zw)) ? hC.xy : hC.zw + 0.5;
            }

            float cellFlash(float2 cellId)
            {
                float rnd = frac(sin(dot(cellId, float2(12.9898, 78.233))) * 43758.5453);
                float phase = rnd * 6.2831;
                float wave = sin(_Time.y * _FlashSpeed * (1.5 + rnd * 2.0) + phase);
                return smoothstep(0.2, 1.0, wave) * _FlashIntensity;
            }

            // ── 정점(Vertex) 셰이더 ──
            v2f vert (appdata v)
            {
                v2f o;
                o.objPos = v.vertex.xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.viewDir = normalize(_WorldSpaceCameraPos - worldPos);
                return o;
            }

            // ── 프래그먼트(Fragment) 셰이더 ──
            fixed4 frag (v2f i) : SV_Target
            {
                float3 normalVec = normalize(i.normal);
                float3 viewVec = normalize(i.viewDir);

                // 1. 디졸브 효과
                float noise = GetLightweightNoise(i.objPos * _NoiseScale);
                float revealMask = smoothstep(1.0 - _Reveal, 1.0 - _Reveal + _NoiseEdgeWidth, noise);
                if (revealMask < 0.001) discard;

                float revealEdge = smoothstep(0.0, _NoiseEdgeWidth, revealMask) * (1.0 - smoothstep(_NoiseEdgeWidth, _NoiseEdgeWidth * 2.0, revealMask));

                // 2. 프레넬 테두리 발광
                float fresnel = pow(1.0 - max(0.0, dot(normalVec, viewVec)), _FresnelPower) * _FresnelStrength;

                // 3. 에너지 흐름 효과
                float t = _Time.y * _FlowSpeed;
                float flowNoise = GetLightweightNoise(i.objPos * _FlowScale + float3(t, t * 0.5, 0.0));

                // 4. 육각 그리드 투영 및 경계면 교정 (수정됨)
                float3 absN = abs(normalize(i.objPos));
                
                // [핵심] 어느 면이 가장 지배적인지 계산 (큐브 투영의 경계면 찾기)
                float dominance = max(absN.x, max(absN.y, absN.z));
                
                // [보정] 경계면 45도 영역으로 갈수록 격자를 투명하게 페이드 아웃 (뒤죽박죽 겹침 현상 해결)
                // 이 페이드 아웃은 오직 평상시 격자(`hexOpacity`)에만 적용됩니다.
                float edgeFadeOut = smoothstep(0.65, 0.85, dominance); 
                
                float2 faceUV;
                if (absN.x >= absN.y && absN.x >= absN.z) {
                    faceUV = i.objPos.yz; // ±X face
                } else if (absN.y >= absN.z) {
                    faceUV = i.objPos.xz; // ±Y face
                } else {
                    faceUV = i.objPos.xy; // ±Z face
                }

                // 평상시 격자 선 (`hex`)과 무작위 깜빡임(`flash`)에 경계면 페이드 적용
                float hexPatternMask = hexPattern(faceUV);
                float hex   = hexPatternMask * edgeFadeOut; 
                float2 cId = hexCellId(faceUV);
                float flash = cellFlash(cId) * edgeFadeOut;

                // 5. 다중 피격 처리 루프
                float3 normPos = normalize(i.objPos);
                float ringContrib = 0.0;
                float hexHitBoost = 0.0;

                for (int idx = 0; idx < MAX_HITS; idx++) {
                    float ht = _HitTime[idx];
                    float elapsed = _Time.y - ht;

                    if (ht < 0.0 || elapsed < 0.0 || elapsed > _HitDuration) continue;

                    float dist = acos(clamp(dot(normPos, normalize(_HitPos[idx].xyz)), -1.0, 1.0));
                    float ringR = min(elapsed * _HitRingSpeed, _HitMaxRadius);
                    
                    float waveNoise = sin(dist * 20.0 - elapsed * 10.0) * 0.02;
                    float ring = smoothstep(_HitRingWidth, 0.0, abs(dist + waveNoise - ringR));
                    
                    float fade = 1.0 - smoothstep(_HitDuration * 0.5, _HitDuration, elapsed);
                    float radialFade = 1.0 - smoothstep(_HitMaxRadius * 0.75, _HitMaxRadius, ringR);
                    
                    ringContrib += ring * fade * radialFade;

                    float zone = smoothstep(_HitImpactRadius, 0.0, dist);
                    float zoneFade = 1.0 - smoothstep(0.0, _HitDuration * 0.35, elapsed);
                    // 피격 영역 하이라이트 구역에도 페이드 적용
                    hexHitBoost += zone * zoneFade * edgeFadeOut; 
                }

                ringContrib = min(ringContrib, 2.0);
                hexHitBoost = min(hexHitBoost, 1.0);

                // 6. 컬러 조합
                float3 lColor = lifeColor(_Life);

                // 평상시 육각형 불투명도는 페이드 아웃된 hex 기반으로 계산
                float effectiveHexOpacity = (_HexOpacity + hexHitBoost * _HitIntensity) * _ShowHex;
                float intensity = hex * effectiveHexOpacity * (0.3 + fresnel * 0.7) + fresnel * 0.4 + flash * _ShowHex;

                float3 shieldColor = lColor * intensity * 2.0;
                shieldColor += lColor * (flowNoise * fresnel * _FlowIntensity);
                shieldColor += lColor * ringContrib * _HitIntensity;

                float3 edgeColor = lerp(_NoiseEdgeColor.rgb, lColor, 1.0 - _Life);
                float3 edgeGlow = edgeColor * revealEdge * _NoiseEdgeIntensity;

                float alpha = clamp(intensity * _Opacity + revealEdge * _NoiseEdgeIntensity, 0.0, 1.0);

                // 하단 페이드 그라데이션
                float normY = i.objPos.y / 1.8;
                alpha *= smoothstep(-1.0, _FadeStart, normY);

                return fixed4(shieldColor + edgeGlow, alpha * revealMask);
            }
            ENDCG
        }
    }
}