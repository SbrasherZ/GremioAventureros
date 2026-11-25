// A material slot that draws nothing and casts no shadow: the head's slots of the Boss's own body, seen from inside it
// (FirstPersonBody). An empty slot would draw in the error colour instead.
Shader "Gremio/EmptySlot"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Name "Empty"
            ZWrite Off
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Attributes { float4 position : POSITION; };
            struct Varyings { float4 position : SV_POSITION; };
            Varyings vert(Attributes input) { Varyings output; output.position = float4(2, 2, 2, 1); return output; } // outside the view: clipped
            half4 frag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
