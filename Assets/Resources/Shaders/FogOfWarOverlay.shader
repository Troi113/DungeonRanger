// Fog of war overlay (original work, idea after Pixel Dungeon's FogOfWar).
// Drawn as one full-screen triangle after everything else. For each pixel it rebuilds the
// world position from the depth texture and samples the fog texture by world X/Z, so the
// fog darkens floors, walls and tall objects alike by the cell they stand in.
// The fog texture has one pixel per cell corner; bilinear filtering gives soft edges.
// The mask (one pixel per cell, point sampled) is hard black behind undiscovered hidden doors;
// it is shrunk by _FogGrid.w cells so walls on a masked cell's edge stay as they are.
Shader "DungeonRanger/FogOfWarOverlay"
{
    Properties
    {
        _FogTex ("Fog (one pixel per cell corner)", 2D) = "black" {}
        _FogMask ("Hidden door mask (one pixel per cell)", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Name "FogOverlay"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_FogTex);
            SAMPLER(sampler_FogTex);
            TEXTURE2D(_FogMask);
            SAMPLER(sampler_point_clamp);

            CBUFFER_START(UnityPerMaterial)
                float4 _FogTex_TexelSize;
                float4 _FogMask_TexelSize;
                // xy: world X/Z of corner pixel 0, z: 1 / cell size, w: mask inset in cells.
                float4 _FogGrid;
            CBUFFER_END

            struct Attributes { uint vertexID : SV_VertexID; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                #if UNITY_REVERSED_Z
                    float depth = SampleSceneDepth(uv);
                #else
                    float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(uv));
                #endif
                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float2 corner = (world.xz - _FogGrid.xy) * _FogGrid.z;
                // Corner pixel 0 sits on the lower-left corner of mask cell 0, so `corner` is also the cell position.
                float i = _FogGrid.w;
                float masked =
                    SAMPLE_TEXTURE2D(_FogMask, sampler_point_clamp, (corner + float2(-i, -i)) * _FogMask_TexelSize.xy).r *
                    SAMPLE_TEXTURE2D(_FogMask, sampler_point_clamp, (corner + float2( i, -i)) * _FogMask_TexelSize.xy).r *
                    SAMPLE_TEXTURE2D(_FogMask, sampler_point_clamp, (corner + float2(-i,  i)) * _FogMask_TexelSize.xy).r *
                    SAMPLE_TEXTURE2D(_FogMask, sampler_point_clamp, (corner + float2( i,  i)) * _FogMask_TexelSize.xy).r;
                if (masked > 0.5) return half4(0, 0, 0, 1);
                return SAMPLE_TEXTURE2D(_FogTex, sampler_FogTex, (corner + 0.5) * _FogTex_TexelSize.xy);
            }
            ENDHLSL
        }
    }
}
