Shader "BlueSpheres/SphericalCheckerboard"
{
    Properties
    {
        _ColorA ("White Tile Color", Color) = (0.96, 0.96, 0.98, 1)
        _ColorB ("Theme Tile Color", Color) = (0.95, 0.48, 0.10, 1)
        _HorizonColor ("Horizon Color", Color) = (0.05, 0.08, 0.22, 1)
        _SphereRadius ("Sphere Radius", Float) = 11.0
        _PlayerGridPos ("Player Grid Pos", Vector) = (0, 0, 0, 0)
        _HorizonFadeStart ("Horizon Fade Start", Float) = 1.05
        _HorizonFadeEnd ("Horizon Fade End", Float) = 1.48
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ColorA;
                half4 _ColorB;
                half4 _HorizonColor;
                float _SphereRadius;
                float4 _PlayerGridPos;
                float _HorizonFadeStart;
                float _HorizonFadeEnd;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 gridPos : TEXCOORD0;
                float polarAngle : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                float dx = IN.positionOS.x;
                float dz = IN.positionOS.z;
                float radius = max(_SphereRadius, 1.0);
                float d = sqrt(dx * dx + dz * dz);
                float theta = min(d / radius, 1.56);

                float sinT = sin(theta);
                float cosT = cos(theta);
                float horizScale = (d > 1e-4) ? (radius * sinT / d) : 1.0;

                float3 curvedOS = float3(
                    dx * horizScale,
                    radius * cosT - radius,
                    dz * horizScale);

                float3 sphereNormalOS = normalize(curvedOS - float3(0.0, -radius, 0.0));

                OUT.positionHCS = TransformObjectToHClip(curvedOS);
                OUT.gridPos = float2(dx, dz) + _PlayerGridPos.xy;
                OUT.polarAngle = theta;
                OUT.normalWS = TransformObjectToWorldNormal(sphereNormalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 shifted = IN.gridPos + 0.5;
                float2 cell = floor(shifted);
                float checker = step(0.25, frac((cell.x + cell.y) * 0.5));
                half3 tileColor = lerp(_ColorA.rgb, _ColorB.rgb, checker);

                // Subtle tile border accent for crisp spatial depth perception
                float2 cellFrac = frac(shifted);
                float edgeDist = min(min(cellFrac.x, 1.0 - cellFrac.x), min(cellFrac.y, 1.0 - cellFrac.y));
                float borderShade = lerp(0.88, 1.0, smoothstep(0.0, 0.045, edgeDist));
                tileColor *= borderShade;

                // Soft curved planet shading
                float3 lightDir = normalize(float3(0.25, 0.92, -0.30));
                float ndotl = saturate(dot(normalize(IN.normalWS), lightDir));
                float lighting = lerp(0.58, 1.05, ndotl);
                half3 litColor = tileColor * lighting;

                // Smooth horizon atmosphere blend
                float horizonFactor = saturate((IN.polarAngle - _HorizonFadeStart) / max(0.01, _HorizonFadeEnd - _HorizonFadeStart));
                horizonFactor = horizonFactor * horizonFactor;
                half3 finalColor = lerp(litColor, _HorizonColor.rgb, horizonFactor);

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
}
