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
        
        _FlashSpeed ("Hex Flash Speed", Float) = 0.6
        _FlashIntensity ("Hex Flash Intensity", Float) = 0.11
        
        _NoiseScale ("Dissolve Noise Scale", Float) = 1.3
        _NoiseEdgeColor ("Dissolve Edge Color", Color) = (0.15, 0.68, 1.0, 1.0)
        _NoiseEdgeWidth ("Dissolve Edge Width", Float) = 0.02
        _NoiseEdgeIntensity ("Dissolve Edge Intensity", Float) = 10.0
        _NoiseEdgeSmoothness ("Dissolve Edge Smoothness", Range(0, 1)) = 0.5
        
        _HexOpacity ("Hex Opacity", Range(0, 1)) = 0.13
        [Toggle] _ShowHex ("Show Hex Grid", Float) = 1.0
        
        _FlowScale ("Flow Noise Scale", Float) = 2.4
        _FlowSpeed ("Flow Noise Speed", Float) = 1.13
        _FlowIntensity ("Flow Noise Intensity", Float) = 4.0
        
        _HitRingSpeed ("Hit Ring Speed", Float) = 1.75
        _HitRingWidth ("Hit Ring Width", Float) = 0.12
        _HitMaxRadius ("Hit Max Radius", Float) = 0.85
        _HitDuration ("Hit Duration", Float) = 1.8
        _HitIntensity ("Hit Intensity", Float) = 4.1
        _HitImpactRadius ("Hit Impact Radius", Float) = 0.30
        _FadeStart ("Bottom Fade Start (Y)", Range(-1.8, 1.8)) = 0.0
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
            float _NoiseEdgeSmoothness;
            float _HexOpacity;
            float _ShowHex;
            float _FlowScale;
            float _FlowSpeed;
            float _FlowIntensity;

            // Hit 버퍼 배열
            float4 _HitPos[MAX_HITS];
            float _HitTime[MAX_HITS];
            
            float _HitRingSpeed;
            float _HitRingWidth;
            float _HitMaxRadius;
            float _HitDuration;
            float _HitIntensity;
            float _HitImpactRadius;
            float _FadeStart;

            // ── Simplex 3D Noise ───────────────────────────────────────────
            float3 mod289v3(float3 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
            float4 mod289v4(float4 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
            float4 permute(float4 x)  { return mod289v4(((x * 34.0) + 1.0) * x); }
            float4 taylorInvSqrt(float4 r) { return 1.79284291400159 - 0.85373472095314 * r; }

            float snoise(float3 v)
            {
                const float2 C = float2(1.0 / 6.0, 1.0 / 3.0);
                const float4 D = float4(0.0, 0.5, 1.0, 2.0);
                float3 i  = floor(v + dot(v, C.yyy));
                float3 x0 = v - i + dot(i, C.xxx);
                float3 g  = step(x0.yzx, x0.xyz);
                float3 l  = 1.0 - g;
                float3 i1 = min(g.xyz, l.zxy);
                float3 i2 = max(g.xyz, l.zxy);
                float3 x1 = x0 - i1 + C.xxx;
                float3 x2 = x0 - i2 + C.yyy;
                float3 x3 = x0 - D.yyy;
                i = mod289v3(i);
                float4 p = permute(permute(permute(
                    i.z + float4(0.0, i1.z, i2.z, 1.0))
                   +i.y + float4(0.0, i1.y, i2.y, 1.0))
                   +i.x + float4(0.0, i1.x, i2.x, 1.0));
                float n_ = 0.142857142857;
                float3 ns = n_ * D.wyz - D.xzx;
                float4 j   = p - 49.0 * floor(p * ns.z * ns.z);
                float4 x_  = floor(j * ns.z);
                float4 y_  = floor(j - 7.0 * x_);
                float4 x   = x_ * ns.x + ns.yyyy;
                float4 y   = y_ * ns.x + ns.yyyy;
                float4 h   = 1.0 - abs(x) - abs(y);
                float4 b0  = float4(x.xy, y.xy);
                float4 b1  = float4(x.zw, y.zw);
                float4 s0  = floor(b0) * 2.0 + 1.0;
                float4 s1  = floor(b1) * 2.0 + 1.0;
                float4 sh  = -step(h, float4(0.0,0.0,0.0,0.0));
                float4 a0  = b0.xzyw + s0.xzyw * sh.xxyy;
                float4 a1  = b1.xzyw + s1.xzyw * sh.zzww;
                float3 p0  = float3(a0.xy, h.x);
                float3 p1  = float3(a0.zw, h.y);
                float3 p2  = float3(a1.xy, h.z);
                float3 p3  = float3(a1.zw, h.w);
                float4 norm = taylorInvSqrt(float4(dot(p0, p0), dot(p1, p1), dot(p2, p2), dot(p3, p3)));
                p0 *= norm.x; p1 *= norm.y; p2 *= norm.z; p3 *= norm.w;
                float4 m = max(0.6 - float4(dot(x0, x0), dot(x1, x1), dot(x2, x2), dot(x3, x3)), 0.0);
                m = m * m;
                return 42.0 * dot(m * m, float4(dot(p0, x0), dot(p1, x1), dot(p2, x2), dot(p3, x3)));
            }

            // ── Life color (mix -> lerp 변경) ──────────────────────────────
            float3 lifeColor(float life)
            {
                return lerp(float3(1.0, 0.08, 0.04), _Color.rgb, life);
            }

            // ── Hex Grid Patterns ──────────────────────────────────────────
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
                float rnd   = frac(sin(dot(cellId, float2(127.1, 311.7))) * 43758.5453);
                float phase = rnd * 6.2831;
                float speed = 0.5 + rnd * 1.5;
                return smoothstep(0.6, 1.0, sin(_Time.y * _FlashSpeed * speed + phase)) * _FlashIntensity;
            }

            // ── Vertex Shader ──────────────────────────────────────────────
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

            // ── Fragment Shader ────────────────────────────────────────────
            fixed4 frag (v2f i) : SV_Target
            {
                float3 normalVec = normalize(i.normal);
                float3 viewVec = normalize(i.viewDir);

                // ── Reveal / dissolve ──────────────────────────────────────
                float noise = snoise(i.objPos * _NoiseScale) * 0.5 + 0.5;
                float revealMask = smoothstep(_Reveal - _NoiseEdgeWidth, _Reveal, noise);
                if (revealMask < 0.001) discard;

                // mix -> lerp 변경 완료
                float innerFade   = lerp(0.98, 0.15, _NoiseEdgeSmoothness);
                float edgeLow    = smoothstep(_Reveal - _NoiseEdgeWidth, _Reveal - _NoiseEdgeWidth * innerFade, noise);
                float edgeHigh   = smoothstep(_Reveal - _NoiseEdgeWidth * 0.15, _Reveal, noise);
                float revealEdge = edgeLow * (1.0 - edgeHigh);

                // ── Fresnel ────────────────────────────────────────────────
                float fresnel = pow(1.0 - max(0.0, dot(normalVec, viewVec)), _FresnelPower) * _FresnelStrength;

                // ── Flow noise ─────────────────────────────────────────────
                float t   = _Time.y * _FlowSpeed;
                float fn1 = snoise(i.objPos * _FlowScale + float3(t, t * 0.6, t * 0.4));
                float fn2 = snoise(i.objPos * _FlowScale * 2.1 + float3(-t * 0.5, t * 0.9, t * 0.3));
                float flowNoise = (fn1 * 0.6 + fn2 * 0.4) * 0.5 + 0.5;

                // ── Hex Projection ─────────────────────────────────────────
                float3 absN = abs(normalize(i.objPos));
                float dominance = max(absN.x, max(absN.y, absN.z));
                float hexFade   = smoothstep(0.65, 0.85, dominance);

                float2 faceUV;
                if (absN.x >= absN.y && absN.x >= absN.z) {
                    faceUV = i.objPos.yz;
                } else if (absN.y >= absN.z) {
                    faceUV = i.objPos.xz;
                } else {
                    faceUV = i.objPos.xy;
                }

                float hex   = hexPattern(faceUV) * hexFade;
                float2 cId   = hexCellId(faceUV);
                float flash = cellFlash(cId) * hexFade;

                // ── Hit ring buffer ────────────────────────────────────────
                float3 normPos = normalize(i.objPos);
                float ringContrib = 0.0;
                float hexHitBoost = 0.0;

                for (int idx = 0; idx < MAX_HITS; idx++) {
                    float ht = _HitTime[idx];
                    float elapsed = _Time.y - ht;

                    float isActive = step(0.0, ht) 
                                   * step(0.0, elapsed) 
                                   * step(elapsed, _HitDuration);

                    float dist = acos(clamp(dot(normPos, normalize(_HitPos[idx].xyz)), -1.0, 1.0));

                    float ringR = min(elapsed * _HitRingSpeed, _HitMaxRadius);
                    float noiseD = snoise(normPos * 5.0 + float3(elapsed * 2.0, elapsed * 2.0, elapsed * 2.0)) * 0.05;
                    float ring = smoothstep(_HitRingWidth, 0.0, abs(dist + noiseD - ringR));
                    
                    float fade = 1.0 - smoothstep(_HitDuration * 0.5, _HitDuration, elapsed);
                    float radialFade = 1.0 - smoothstep(_HitMaxRadius * 0.75, _HitMaxRadius, ringR);
                    
                    ringContrib += ring * fade * radialFade * isActive;

                    float zone = smoothstep(_HitImpactRadius, 0.0, dist);
                    float zoneFade = 1.0 - smoothstep(0.0, _HitDuration * 0.35, elapsed);
                    hexHitBoost += zone * zoneFade * isActive;
                }

                ringContrib = min(ringContrib, 2.0);
                hexHitBoost = min(hexHitBoost, 1.0);

                // ── Combine ────────────────────────────────────────────────
                float3 lColor = lifeColor(_Life);

                float effectiveHexOpacity = (_HexOpacity + hexHitBoost * _HitIntensity) * _ShowHex;
                float intensity = hex * effectiveHexOpacity * (0.3 + fresnel * 0.7) + fresnel * 0.4 + flash * _ShowHex;

                float3 shieldColor = lColor * intensity * 2.0;
                shieldColor += lColor * (flowNoise * fresnel * _FlowIntensity);
                shieldColor += lColor * ringContrib * _HitIntensity;

                // mix -> lerp 변경 완료
                float3 edgeColor = lerp(_NoiseEdgeColor.rgb, lColor, 1.0 - _Life);
                float3 edgeGlow  = edgeColor * revealEdge * _NoiseEdgeIntensity;

                float alpha = clamp(intensity * _Opacity * revealMask + revealEdge * _NoiseEdgeIntensity, 0.0, 1.0);

                // ── Bottom fade gradient ───────────────────────────────────
                float normY = i.objPos.y / 1.8;
                alpha *= smoothstep(-1.0, _FadeStart, normY);

                return fixed4(shieldColor + edgeGlow, alpha);
            }
            ENDCG
        }
    }
}