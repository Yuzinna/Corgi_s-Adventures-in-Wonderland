// 화면 장막(ScreenCurtain)이 찍어 둔 화면을 흐리게 그리는 UI 셰이더. 밉맵이 있는 그림을 _Blur 단계(밉맵 번호)로 읽으면 화면이 고르게 흐려지고,
// 단계의 네모난 결이 보이지 않게 그 단계의 칸만큼 비켜 다섯 번 읽어 섞는다. Resources/Effects에 두어 빌드에 들어간다(Resources.Load).
Shader "Corgi/UI/ScreenBlurFade"
{
	Properties
	{
		[PerRendererData] _MainTex ("Screen", 2D) = "white" {}
		_Color ("Tint", Color) = (1, 1, 1, 1)
		_Blur ("Blur (mip level)", Range(0, 8)) = 0
	}

	SubShader
	{
		Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" }
		Cull Off
		Lighting Off
		ZWrite Off
		ZTest [unity_GUIZTestMode]
		Blend SrcAlpha OneMinusSrcAlpha

		Pass
		{
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.0
			#include "UnityCG.cginc"

			struct appdata
			{
				float4 vertex : POSITION;
				float4 color : COLOR;
				float2 uv : TEXCOORD0;
			};

			struct v2f
			{
				float4 pos : SV_POSITION;
				fixed4 color : COLOR;
				float2 uv : TEXCOORD0;
			};

			sampler2D _MainTex;
			float4 _MainTex_TexelSize;
			fixed4 _Color;
			float _Blur;

			v2f vert (appdata v)
			{
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv;
				o.color = v.color * _Color;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target
			{
				float lod = max(0.0, _Blur);
				float2 offset = _MainTex_TexelSize.xy * exp2(lod) * 0.75;
				fixed4 c = tex2Dlod(_MainTex, float4(i.uv, 0, lod)) * 0.4;
				c += tex2Dlod(_MainTex, float4(i.uv + float2( offset.x,  offset.y), 0, lod)) * 0.15;
				c += tex2Dlod(_MainTex, float4(i.uv + float2(-offset.x,  offset.y), 0, lod)) * 0.15;
				c += tex2Dlod(_MainTex, float4(i.uv + float2( offset.x, -offset.y), 0, lod)) * 0.15;
				c += tex2Dlod(_MainTex, float4(i.uv + float2(-offset.x, -offset.y), 0, lod)) * 0.15;
				c.a = 1;
				return c * i.color;
			}
			ENDCG
		}
	}
}
