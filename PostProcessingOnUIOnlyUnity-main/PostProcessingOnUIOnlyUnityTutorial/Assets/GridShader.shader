Shader "Custom/URP_LitGridShader_Lit"
{
    Properties
    {
        _LineColor ("Main Grid Line Color", Color) = (1,1,1,1)
        _SpaceColor ("Space Color", Color) = (0,0,0,1)
        _Subgrid1Color ("Subgrid 1 Line Color", Color) = (0.5,0.5,0.5,1)
        _Subgrid2Color ("Subgrid 2 Line Color", Color) = (0.25,0.25,0.25,1)

        _GridOffset ("Grid Offset (X,Z)", Vector) = (0,0,0,0)

        _GridSpacing ("Main Grid Spacing", Float) = 1
        _LineWidth ("Main Grid Line Width", Float) = 0.02
        _Subgrid1Spacing ("Subgrid 1 Spacing", Float) = 0.25
        _Subgrid1LineWidth ("Subgrid 1 Line Width", Float) = 0.01
        _Subgrid2Spacing ("Subgrid 2 Spacing", Float) = 0.05
        _Subgrid2LineWidth ("Subgrid 2 Line Width", Float) = 0.005

        _Smoothness ("Smoothness", Range(0,1)) = 0.15
        _Metallic ("Metallic", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
            "Queue"="Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
            };

            float4 _GridOffset;
            float _GridSpacing, _LineWidth;
            float _Subgrid1Spacing, _Subgrid1LineWidth;
            float _Subgrid2Spacing, _Subgrid2LineWidth;

            float4 _LineColor, _SpaceColor, _Subgrid1Color, _Subgrid2Color;
            float _Smoothness, _Metallic;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionWS  = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                OUT.shadowCoord = TransformWorldToShadowCoord(OUT.positionWS);
                return OUT;
            }

            float LineMask(float2 pos, float spacing, float width)
            {
                float2 coord = pos / spacing;
                float2 grid = abs(frac(coord) - 0.5);
                float2 dd = max(fwidth(coord), 0.0005);
                float2 dist = grid / dd;
                float d = min(dist.x, dist.y);
                return 1.0 - smoothstep(width, width + 1.0, d);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 normalWS = normalize(IN.normalWS);

                // Grid logic
                float2 pos = IN.positionWS.xz + _GridOffset.xy;
                float mainLine = LineMask(pos, _GridSpacing, _LineWidth);
                float sub1Line = LineMask(pos, _Subgrid1Spacing, _Subgrid1LineWidth);
                float sub2Line = LineMask(pos, _Subgrid2Spacing, _Subgrid2LineWidth);

                float3 baseColor = _SpaceColor.rgb;
                baseColor = lerp(baseColor, _Subgrid2Color.rgb, sub2Line);
                baseColor = lerp(baseColor, _Subgrid1Color.rgb, sub1Line);
                baseColor = lerp(baseColor, _LineColor.rgb, mainLine);

                // Only on top-facing surfaces
                float up = saturate(dot(normalWS, float3(0,1,0)));
                baseColor = lerp(_SpaceColor.rgb, baseColor, up);

                // Build URP PBR structs for lighting
                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = baseColor;
                surfaceData.metallic = _Metallic;
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = float3(0,0,1);
                surfaceData.occlusion = 1;
                surfaceData.emission = 0;
                surfaceData.alpha = 1;

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                inputData.shadowCoord = IN.shadowCoord;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.fogCoord = 0;
                inputData.vertexLighting = 1; // enable vertex lighting

                return UniversalFragmentPBR(inputData, surfaceData);
            }
            ENDHLSL
        }
    }
}
