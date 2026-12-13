Shader "BounceKing/TempleStone"
{
    Properties { _MainTex ("Relics", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            ZWrite On
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Input { float4 position : POSITION; fixed4 tint : COLOR; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; fixed3 tint : COLOR; float2 uv : TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.position);
                // Point3 stores 0x00RRGGBB in little-endian order.
                o.tint = v.tint.bgr;
                o.uv = float2(v.uv.x,1-v.uv.y);
                return o;
            }
            fixed4 frag(Output i) : SV_Target { return fixed4(i.tint * tex2D(_MainTex,i.uv).rgb, 1); }
            ENDCG
        }
    }
}
