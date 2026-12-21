// Sways and retracts the AnemoneSway mesh using data baked into its vertex colours in Blender:
//   R = bend weight (0 at tentacle base / whole stalk, 1 at tip)
//   G = per-tentacle random phase
//   B = radial position on the oral disc (outer tentacles flex more)
// UV.y runs base -> tip on tentacles and bottom -> top on the stalk; it drives the colour gradient.
// Lighting matches Custom/Wavey Shader (used by the kelp) so the two read consistently.
Shader "Custom/Anemone Sway"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Texture", 2D) = "white" {}
        _BaseColor ("Base Colour", Color) = (0.75, 0.08, 0.15, 1)
        _TipColor ("Tip Colour", Color) = (1.0, 0.55, 0.22, 1)
        _TipGlow ("Tip Glow", Range(0, 2)) = 0.4
        _Brightness ("Lighting Brightness", Float) = 3.0

        [Header(Sway)]
        _CurrentDir ("Current Direction (world XZ)", Vector) = (1, 0, 0.3, 0)
        _SwayAmount ("Sway Amount", Float) = 0.25
        _SwaySpeed ("Sway Speed", Float) = 1.0
        _Wobble ("Per-Tentacle Wobble", Float) = 0.08

        [Header(Retract)]
        _RetractCenter ("Retract Centre (object space)", Vector) = (0, 1.3, 0, 0)
        _RetractSquash ("Retracted Size", Range(0, 1)) = 0.3
        _Retract ("Retract (set by AnemoneTouch)", Range(0, 1)) = 0
    }
    SubShader
    {
        // Sway is computed in object space, so batching (which pre-transforms vertices) must stay off.
        // GPU instancing still works.
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }

        Pass
        {
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "UnityLightingCommon.cginc"

            sampler2D _MainTex;
            fixed4 _BaseColor;
            fixed4 _TipColor;
            half _TipGlow;
            half _Brightness;
            float4 _CurrentDir;
            float _SwayAmount;
            float _SwaySpeed;
            float _Wobble;
            float4 _RetractCenter;
            float _RetractSquash;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _Retract)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                fixed4 diff : COLOR0;
                float4 vertex : SV_POSITION;
                UNITY_FOG_COORDS(1)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);

                float3 p = v.vertex.xyz;
                float bend = v.color.r;
                float phase = v.color.g * 6.28318;
                // Bend from the base: weight grows with the square of distance along the tentacle.
                float w = bend * bend * (0.6 + 0.6 * v.color.b);

                // Offset each anemone by its world position so neighbours don't move in lockstep.
                float3 origin = unity_ObjectToWorld._m03_m13_m23;
                float objPhase = dot(origin.xz, float2(0.37, 0.23));
                float t = _Time.y * _SwaySpeed;

                // Current direction is given in world space; convert so rotated anemones agree.
                float3 curW = float3(_CurrentDir.x, 0, _CurrentDir.z);
                float3 cur = mul((float3x3)unity_WorldToObject, curW);
                cur.y = 0;
                cur *= rsqrt(max(dot(cur, cur), 1e-6));

                float surge = _SwayAmount * (0.6 + 0.4 * sin(1.1 * t + phase * 0.3 + objPhase));
                float3 off;
                off.x = w * (cur.x * surge + _Wobble * sin(2.3 * t + phase + objPhase));
                off.z = w * (cur.z * surge + _Wobble * cos(1.9 * t + phase * 1.7 + objPhase));
                off.y = -0.5 * (off.x * off.x + off.z * off.z);   // dip slightly so tentacles keep their length
                p += off;

                // Retract: pull tentacles toward the oral disc. Bases (bend = 0) and the stalk stay put.
                float k = saturate(UNITY_ACCESS_INSTANCED_PROP(Props, _Retract)) * bend;
                p = lerp(p, _RetractCenter.xyz + (p - _RetractCenter.xyz) * _RetractSquash, k);

                o.vertex = UnityObjectToClipPos(float4(p, 1));
                o.uv = v.uv;

                half3 worldNormal = UnityObjectToWorldNormal(v.normal);
                half nl = max(0, dot(worldNormal, _WorldSpaceLightPos0.xyz));
                o.diff = nl * _LightColor0;
                o.diff.rgb += ShadeSH9(half4(worldNormal, 1));
                o.diff.rgb *= _Brightness;

                UNITY_TRANSFER_FOG(o, o.vertex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 tint = lerp(_BaseColor, _TipColor, i.uv.y);
                fixed4 col = tex2D(_MainTex, i.uv) * tint;
                col.rgb *= i.diff.rgb;
                col.rgb += _TipColor.rgb * _TipGlow * i.uv.y * i.uv.y;

                UNITY_APPLY_FOG(i.fogCoord, col);
                UNITY_OPAQUE_ALPHA(col.a);
                return col;
            }
            ENDCG
        }
    }
}
