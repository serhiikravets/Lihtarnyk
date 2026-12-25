// Темрява з м'якими плямами світла. Множить колір того, що вже намальовано.
Shader "Lihtarnyk/Night"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Ambient ("Нічне світло", Color) = (0.47, 0.51, 0.70, 1)
        _Warm ("Світло лампи", Color) = (1.12, 1.02, 0.84, 1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        Blend DstColor Zero
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Ambient, _Warm, _Lights[16];
            int _LightCount;
            struct v2f { float4 pos : SV_POSITION; float2 world : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xy;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float dark = 1;
                for (int k = 0; k < _LightCount; k++)
                {
                    float d = saturate(distance(i.world, _Lights[k].xy) / max(_Lights[k].z, 0.001));
                    dark *= 1 - _Lights[k].w * (1 - smoothstep(0.25, 1, d));
                }
                return fixed4(saturate(lerp(_Warm.rgb, _Ambient.rgb, dark)), 1);
            }
            ENDCG
        }
    }
}
