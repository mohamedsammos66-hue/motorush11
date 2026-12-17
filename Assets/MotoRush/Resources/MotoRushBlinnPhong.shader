// =============================================================================
// MotoRushBlinnPhong.shader  (Built-in Render Pipeline)
// Hand-written Blinn-Phong lighting used for the motorcycle paint.
//
//   color = ambient + lightColor * ( Kd * max(0, N.L) + Ks * max(0, N.H)^n ) * shadow
//
//   N = surface normal, L = direction to light, V = direction to camera,
//   H = normalize(L + V) (half vector), n = shininess.
// Lighting is computed per pixel (Phong shading: the normal is interpolated,
// not the color as in Gouraud shading).
// =============================================================================
Shader "MotoRush/BlinnPhong"
{
    Properties
    {
        _Color ("Diffuse Color (Kd)", Color) = (0.8, 0.1, 0.1, 1)
        _SpecColor ("Specular Color (Ks)", Color) = (1, 1, 1, 1)
        _Shininess ("Shininess (n)", Range(2, 256)) = 64
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        // ---------- Main directional light (sun) + ambient + shadows ----------
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            fixed4 _Color;
            float _Shininess;
            // _SpecColor and _LightColor0 are declared in Lighting.cginc

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);               // Model -> View -> Projection
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 H = normalize(L + V);

                float diffuse = max(0, dot(N, L));
                float specular = diffuse > 0 ? pow(max(0, dot(N, H)), _Shininess) : 0;
                float shadow = SHADOW_ATTENUATION(i);

                float3 ambient = ShadeSH9(float4(N, 1)) * _Color.rgb;
                float3 color = ambient + _LightColor0.rgb * (_Color.rgb * diffuse + _SpecColor.rgb * specular) * shadow;
                return fixed4(color, 1);
            }
            ENDCG
        }

        // ---------- Extra lights (headlights, lamp posts), added on top ----------
        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            fixed4 _Color;
            float _Shininess;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 N = normalize(i.worldNormal);
                // w = 0 for directional lights, 1 for point/spot lights
                float3 L = _WorldSpaceLightPos0.w == 0 ? normalize(_WorldSpaceLightPos0.xyz)
                                                       : normalize(_WorldSpaceLightPos0.xyz - i.worldPos);
                float3 V = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 H = normalize(L + V);
                UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);

                float diffuse = max(0, dot(N, L));
                float specular = diffuse > 0 ? pow(max(0, dot(N, H)), _Shininess) : 0;
                float3 color = _LightColor0.rgb * (_Color.rgb * diffuse + _SpecColor.rgb * specular) * atten;
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
    // Fallback gives the shadow-caster pass.
    Fallback "Diffuse"
}
