Shader "BounceKing/TempleStone"
{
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
            struct Input { float4 position : POSITION; fixed4 tint : COLOR; };
            struct Output { float4 position : SV_POSITION; fixed3 tint : COLOR; };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.position);
                // Point3 stores 0x00RRGGBB in little-endian order.
                o.tint = v.tint.bgr;
                return o;
            }
            fixed4 frag(Output i) : SV_Target { return fixed4(i.tint, 1); }
            ENDCG
        }
    }
}
