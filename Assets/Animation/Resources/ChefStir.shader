Shader "RogueChef/Stir"
{
    Properties
    {
        [PerRendererData] _MainTex ("Ladle", 2D) = "white" {}
        _Water ("Water line", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Water;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                // Keep the source square at native proportions. Continue the white fabric
                // below its edge along the outward angle of each sleeve.
                uv.y = uv.y * 1.45 - .45;
                if (uv.y < 0)
                {
                    uv.x += sign(uv.x - .5) * uv.y * .65;
                    clip(abs(uv.x - .5) - .21);
                    uv.y = abs(frac(-uv.y * 5 + .5) - .5) * .2;
                }
                if (uv.x > .348 && uv.x < .65)
                    clip(uv.y - _Water);
                return tex2D(_MainTex, uv);
            }
            ENDCG
        }
    }
}
