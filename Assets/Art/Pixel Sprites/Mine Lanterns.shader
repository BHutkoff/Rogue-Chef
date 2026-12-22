Shader "Rogue Chef/Mine Lanterns"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _Visibility ("Visible passage (approx. paces)", Range(10,40)) = 20
        _Glow ("Wall light", Range(0,2)) = 1
        _Flicker ("Flicker strength", Range(0,1)) = 0.55
        _Rate ("Flicker steps per second", Range(2,16)) = 8
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment MineFrag
            #pragma target 3.0
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            float _Visibility, _Glow, _Flicker, _Rate;

            // The near posts and painted lantern glass are mirror images.
            // Sample the light on a coarse grid to match the stone pixels.
            float3 Lantern(float2 p, float3 paint, float flame)
            {
                float2 d = (p - float2(0.164, 0.409)) * float2(1.777, 1);
                float r = length(d);
                float halo = saturate(1 - r / (0.315 + flame * 0.025));
                halo = floor(halo * halo * 18 + 0.5) / 18;
                float glass = step(abs(d.x), 0.033) * step(abs(d.y), 0.019)
                            * smoothstep(0.4, 0.85, paint.r);
                float light = _Glow * (1 + _Flicker * flame);
                // Reflect more light from bright rock facets than dark seams.
                float3 bounce = float3(1, 0.36, 0.065) * (0.06 + paint * 0.76);
                return light * (halo * bounce + glass * float3(0.28, 0.34, 0.16));
            }

            fixed4 MineFrag(v2f input) : SV_Target
            {
                float4 sprite = SampleSpriteTexture(input.texcoord);
                float2 grid = float2(240,135);
                float2 p = (floor(float2(input.texcoord.x, 1 - input.texcoord.y) * grid) + 0.5) / grid;
                float side = step(0.5, p.x);
                p.x = min(p.x, 1 - p.x);
                float t = floor(_Time.y * _Rate) / _Rate;
                float phase = t * (1 + side * 0.13) + side * 3.7;
                float flame = 0.48 * sin(phase * 4.2) + 0.32 * sin(phase * 11.3)
                            + 0.20 * sin(phase * 17.1);
                float3 lit = sprite.rgb + Lantern(p, sprite.rgb, flame);

                // Projected frame widths shrink with distance. Follow the walls,
                // lintels and floor separately so the fade hugs the passage.
                float2 delta = p - float2(0.5, 0.585);
                float across = abs(delta.x) + 0.12 * abs(delta.y);
                float along = max(-delta.y * 0.53, delta.y * 1.95);
                float frame = max(across, along);
                float visibility = smoothstep(0.085, 0.246, frame * (_Visibility / 20));
                visibility = floor(visibility * 24 + 0.5) / 24;
                float3 shadow = float3(0.004, 0.0025, 0.009);
                sprite.rgb = lerp(shadow, lit, visibility * visibility);
                sprite *= input.color;
                sprite.rgb *= sprite.a;
                return sprite;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
