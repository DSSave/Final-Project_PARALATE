// Infrared: วาดเป้าหมายทับฉากอีกรอบ (InfraredRenderer เรียกด้วย DrawRenderer ทีละ Pass)
//   Pass 0 Occluded : ZTest Greater = เฉพาะส่วนที่ถูกกำแพงบัง → สีทึบ + ขอบสว่าง
//   Pass 1 Visible  : ZTest LEqual  = ส่วนที่มองเห็นตรงๆ → ขอบเรืองแสงแบบบวกแสง
// อยู่ใน Resources เพื่อให้ถูกรวมเข้า Build (โหลดด้วย Resources.Load)
Shader "Paralate/Infrared XRay"
{
    Properties
    {
        _OccludedColor ("Through Walls", Color) = (1, 0.32, 0.12, 0.85)
        _VisibleColor ("In Sight Rim", Color) = (1, 0.55, 0.2, 0.7)
        _Fill ("Through Walls Fill", Range(0, 1)) = 0.35
        _RimPower ("Rim Power", Range(0.5, 8)) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+100" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _OccludedColor;
            half4 _VisibleColor;
            half _Fill;
            half _RimPower;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float3 viewDirWS : TEXCOORD1;
        };

        Varyings vert(Attributes input)
        {
            Varyings output;
            VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
            output.positionCS = position.positionCS;
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.viewDirWS = GetWorldSpaceViewDir(position.positionWS);
            return output;
        }

        // ขอบ = ผิวที่หันเฉียงกับกล้อง (ค่าเข้าใกล้ 1 ที่ขอบโมเดล)
        half Rim(Varyings input)
        {
            half facing = saturate(abs(dot(normalize(input.normalWS), normalize(input.viewDirWS))));
            return pow(1.0h - facing, _RimPower);
        }
        ENDHLSL

        Pass
        {
            Name "Occluded"
            ZTest Greater
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 frag(Varyings input) : SV_Target
            {
                half4 color = _OccludedColor;
                color.a *= saturate(_Fill + Rim(input));
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Visible"
            ZTest LEqual
            ZWrite Off
            Cull Back
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            half4 frag(Varyings input) : SV_Target
            {
                return half4(_VisibleColor.rgb, _VisibleColor.a * Rim(input));
            }
            ENDHLSL
        }
    }
}
