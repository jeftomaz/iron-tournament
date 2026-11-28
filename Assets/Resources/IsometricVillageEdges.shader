Shader "IronTournament/IsometricVillageEdges"
{
    Properties { [PerRendererData] _MainTex ("Scenario", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Shade
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _CameraGround;
            float4 _GridBounds;

            fixed4 Shade(v2f_img i) : SV_Target
            {
                float2 world = _CameraGround.xy + (i.uv - .5) * _CameraGround.z;
                float2 axes = world * float2(_CameraGround.w, _GridBounds.z);
                float2 cell = float2(axes.y + axes.x, axes.y - axes.x) * .5;
                float2 excess = max(-cell - .5, cell - _GridBounds.xy + .5);
                float village = max(excess.x, excess.y);
                float trail = -(cell.x + cell.y) * .5;
                float approach = max(abs(cell.x - cell.y) * .56 - 2.1, max(-trail, trail - 7.55));
                float edge = min(village, approach);
                float uneven = sin(cell.x * .66 + cell.y * .97) * .42;
                edge += uneven * smoothstep(0, 1.8, edge);
                float blur = smoothstep(.12, 3.8, edge);
                fixed3 scene = tex2D(_MainTex, i.uv).rgb;
                if (blur > .01)
                {
                    float2 step = 19 * blur / _CameraGround.z;
                    fixed3 samples = scene * 4;
                    samples += tex2D(_MainTex, i.uv + float2(step.x, 0)).rgb * 2;
                    samples += tex2D(_MainTex, i.uv - float2(step.x, 0)).rgb * 2;
                    samples += tex2D(_MainTex, i.uv + float2(0, step.y)).rgb * 2;
                    samples += tex2D(_MainTex, i.uv - float2(0, step.y)).rgb * 2;
                    samples += tex2D(_MainTex, i.uv + step).rgb;
                    samples += tex2D(_MainTex, i.uv - step).rgb;
                    samples += tex2D(_MainTex, i.uv + float2(step.x, -step.y)).rgb;
                    samples += tex2D(_MainTex, i.uv + float2(-step.x, step.y)).rgb;
                    scene = lerp(scene, samples * .0625, blur);
                }
                float darkness = smoothstep(.26, 4.6, edge);
                float3 shadow = float3(.0314, .0392, .0667);
                #ifndef UNITY_COLORSPACE_GAMMA
                shadow = float3(GammaToLinearSpaceExact(shadow.r),
                    GammaToLinearSpaceExact(shadow.g), GammaToLinearSpaceExact(shadow.b));
                #endif
                return fixed4(lerp(scene, shadow, darkness), 1);
            }
            ENDCG
        }
    }
}
