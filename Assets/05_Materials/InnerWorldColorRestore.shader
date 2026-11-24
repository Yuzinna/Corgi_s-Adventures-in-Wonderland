Shader "Hidden/Corgi/InnerWorldColorRestore"
{
	Properties
	{
		_GreyscaleBlend ("Greyscale Blend", Range(0, 1)) = 0.2
		_RestoreCenter ("Restore Center", Vector) = (0, 0, 0, 0)
		_RestoreRadius ("Restore Radius", Float) = 0
		_RestoreSoftness ("Restore Softness", Float) = 1
		_GlobalColorRestore ("Global Color Restore", Range(0, 1)) = 0
		_SpotCenter ("Color Spot Center", Vector) = (0, 0, 0, 0)
		_SpotRadius ("Color Spot Radius", Float) = 0
		_SpotSoftness ("Color Spot Softness", Float) = 1
		_BloomCenter ("Color Bloom Center", Vector) = (0, 0, 0, 0)
		_BloomRadius ("Color Bloom Radius", Float) = 0
		_BloomSoftness ("Color Bloom Softness", Float) = 1
		_BloomRing ("Color Bloom Ring Strength", Range(0, 1)) = 0
		_BloomRingColor ("Color Bloom Ring Color", Color) = (1, 0.93, 0.7, 1)
	}

	SubShader
	{
		Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
		ZTest Always
		ZWrite Off
		Cull Off

		Pass
		{
			Name "InnerWorldColorRestore"

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

			float _GreyscaleBlend;
			float4 _RestoreCenter;
			float _RestoreRadius;
			float _RestoreSoftness;
			float _GlobalColorRestore;
			float4 _SpotCenter;
			float _SpotRadius;
			float _SpotSoftness;
			float4 _BloomCenter;
			float _BloomRadius;
			float _BloomSoftness;
			float _BloomRing;
			float4 _BloomRingColor;

			float4 Frag(Varyings input) : SV_Target0
			{
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

				float2 uv = input.texcoord.xy;
				half4 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, _BlitMipLevel);

				half grey = dot(color.rgb, half3(0.299h, 0.587h, 0.114h));
				half3 greyscaleColor = lerp(color.rgb, grey.xxx, saturate(_GreyscaleBlend));

				float aspect = _ScreenParams.x / max(_ScreenParams.y, 0.0001);
				float2 restoreDelta = uv - _RestoreCenter.xy;
				restoreDelta.x *= aspect;
				float distanceToCenter = length(restoreDelta);
				float softness = max(_RestoreSoftness, 0.0001);
				float restoreMask = 1.0 - smoothstep(_RestoreRadius, _RestoreRadius + softness, distanceToCenter);
				restoreMask = max(restoreMask, saturate(_GlobalColorRestore));

				// Small circle that keeps its original colour (companion slime). Radius 0 disables it.
				float2 spotDelta = uv - _SpotCenter.xy;
				spotDelta.x *= aspect;
				float spotSoftness = max(_SpotSoftness, 0.0001);
				float spotMask = 1.0 - smoothstep(_SpotRadius, _SpotRadius + spotSoftness, length(spotDelta));
				spotMask *= step(0.0001, _SpotRadius);
				restoreMask = max(restoreMask, spotMask);

				// Colour bloom (Corgi's ability): a circle around Corgi that restores colour. Radius 0 disables it.
				// The mask uses the same falloff as WorldColorStateManager.GetBloomAmountAt, so what is drawn in colour is what wakes up.
				float2 bloomDelta = uv - _BloomCenter.xy;
				bloomDelta.x *= aspect;
				float bloomDistance = length(bloomDelta);
				float bloomSoftness = max(_BloomSoftness, 0.0001);
				float bloomOn = step(0.0001, _BloomRadius);
				float bloomMask = (1.0 - smoothstep(_BloomRadius, _BloomRadius + bloomSoftness, bloomDistance)) * bloomOn;
				restoreMask = max(restoreMask, bloomMask);

				color.rgb = lerp(greyscaleColor, color.rgb, saturate(restoreMask));

				// Bright rim on the edge of the bloom while it spreads, so the grey -> colour change reads as a wave.
				float rimWidth = bloomSoftness * 0.75;
				float rim = smoothstep(_BloomRadius - rimWidth, _BloomRadius, bloomDistance)
					* (1.0 - smoothstep(_BloomRadius, _BloomRadius + rimWidth, bloomDistance));
				color.rgb += _BloomRingColor.rgb * (rim * saturate(_BloomRing) * bloomOn);
				return color;
			}
			ENDHLSL
		}
	}
}
