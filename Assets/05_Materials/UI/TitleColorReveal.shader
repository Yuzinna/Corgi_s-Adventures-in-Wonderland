// 메인 메뉴(Menu_Title) 배경 그림용 UI 셰이더(progress.md 3-85장). 화면 전체를 _TitleGrey만큼 회색으로 칠하고(게임의 InnerWorldColorRestore와 같은 공식),
// _TitleReveal0~4 원 안은 원래 색으로 둔다. 원은 세이브에서 되찾은 지역(초원, 동굴, 분홍 산맥)과 코기 둘레다. 값은 TitleBackdrop이 전역으로 넘긴다.
// 원의 가장자리는 게임의 번짐 테두리처럼 몇 단계로 끊고, 그림의 한 칸(_TitlePixel, 화면 픽셀) 단위로 맞춰 도트가 반쯤 칠해지지 않게 한다.
Shader "Corgi/UI/TitleColorReveal"
{
	Properties
	{
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Color) = (1, 1, 1, 1)

		_StencilComp ("Stencil Comparison", Float) = 8
		_Stencil ("Stencil ID", Float) = 0
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilReadMask ("Stencil Read Mask", Float) = 255
		_ColorMask ("Color Mask", Float) = 15
	}

	SubShader
	{
		Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }

		Stencil
		{
			Ref [_Stencil]
			Comp [_StencilComp]
			Pass [_StencilOp]
			ReadMask [_StencilReadMask]
			WriteMask [_StencilWriteMask]
		}

		Cull Off
		Lighting Off
		ZWrite Off
		ZTest [unity_GUIZTestMode]
		Blend SrcAlpha OneMinusSrcAlpha
		ColorMask [_ColorMask]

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
				float4 screenPos : TEXCOORD1;
			};

			sampler2D _MainTex;
			float4 _MainTex_ST;
			fixed4 _Color;

			// TitleBackdrop이 Shader.SetGlobal*로 넘긴다. 원은 (화면 x, 화면 y, 반지름, 가장자리 폭), 단위는 화면 픽셀.
			float _TitleGrey;
			float _TitlePixel;
			float _TitleEdgeSteps;
			float4 _TitleReveal0;
			float4 _TitleReveal1;
			float4 _TitleReveal2;
			float4 _TitleReveal3;
			float4 _TitleReveal4;

			v2f vert (appdata v)
			{
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color * _Color;
				o.screenPos = ComputeScreenPos(o.pos);
				return o;
			}

			float Circle(float2 p, float4 c)
			{
				if (c.z <= 0.0)
				{
					return 0.0;
				}

				float soft = max(c.w, 0.0001);
				return 1.0 - smoothstep(c.z - soft, c.z, distance(p, c.xy));
			}

			fixed4 frag (v2f i) : SV_Target
			{
				fixed4 color = tex2D(_MainTex, i.uv) * i.color;

				float2 p = i.screenPos.xy / max(i.screenPos.w, 0.0001) * _ScreenParams.xy;
				float pixel = max(_TitlePixel, 1.0);
				p = (floor(p / pixel) + 0.5) * pixel;

				float reveal = Circle(p, _TitleReveal0);
				reveal = max(reveal, Circle(p, _TitleReveal1));
				reveal = max(reveal, Circle(p, _TitleReveal2));
				reveal = max(reveal, Circle(p, _TitleReveal3));
				reveal = max(reveal, Circle(p, _TitleReveal4));

				float steps = floor(_TitleEdgeSteps + 0.5);
				reveal = steps >= 1.0 ? floor(reveal * steps + 0.5) / steps : reveal;

				half grey = dot(color.rgb, half3(0.299h, 0.587h, 0.114h));
				half3 greyColor = lerp(color.rgb, grey.xxx, saturate(_TitleGrey));
				color.rgb = lerp(greyColor, color.rgb, saturate(reveal));
				return color;
			}
			ENDCG
		}
	}
}
