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
		_BloomRingWidth ("Color Bloom Ring Width", Float) = 0.03
		_BloomRingSteps ("Color Bloom Ring Steps", Range(0, 8)) = 4
		_BloomEdgeSteps ("Color Bloom Edge Steps", Range(0, 8)) = 3
		_BloomStrength ("Color Bloom Strength", Range(0, 1)) = 1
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
			float _BloomRingWidth;
			float _BloomRingSteps;
			float _BloomEdgeSteps;
			float _BloomStrength;

			// Colour glows (ColorGlow) that keep their original colour, like the slime spot: circles around fire and burning beacons,
			// capsules along light beams. Set as global shader values by WorldColorStateManager (not material properties, so nothing is
			// saved into the material). _ColorGlowLines: xy = viewport start, zw = viewport end (the same point for a circle).
			// _ColorGlowShapes: x = radius, y = edge softness (viewport heights). MAX_COLOR_GLOWS matches WorldColorStateManager.MaxColorGlows.
			// (New names rather than the old 8-long _ColorGlows: Unity keeps a global array at the length it was first set with.)
			#define MAX_COLOR_GLOWS 16
			float4 _ColorGlowLines[MAX_COLOR_GLOWS];
			float4 _ColorGlowShapes[MAX_COLOR_GLOWS];
			float _ColorGlowCount;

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
				// Cut the soft edge into a few flat steps to match the pixel art. This only changes what is drawn: the game logic
				// (GetBloomAmountAt) keeps using the smooth value. An odd step count keeps a step boundary exactly at 0.5,
				// the value where things wake up, so the drawn edge and the waking edge line up.
				float edgeSteps = floor(_BloomEdgeSteps + 0.5);
				bloomMask = edgeSteps >= 1.0 ? floor(bloomMask * edgeSteps + 0.5) / edgeSteps : bloomMask;
				// Strength dims the drawn colour (and the ring) while the bloom is about to run out, so it blinks.
				// Drawing only: the game logic keeps the full value until the bloom really turns off.
				float bloomStrength = saturate(_BloomStrength);
				restoreMask = max(restoreMask, bloomMask * bloomStrength);

				// Colour glows around fire and along light beams (distance to a segment; a circle is a segment of length 0).
				// Drawing only: they do not wake colour objects (not part of GetRestoreAmountAt).
				// The edge is cut into the same flat steps as the bloom edge.
				float glowMask = 0.0;
				int glowCount = (int)_ColorGlowCount;
				[loop] for (int g = 0; g < MAX_COLOR_GLOWS; g++)
				{
					if (g >= glowCount)
					{
						break;
					}

					float4 glowLine = _ColorGlowLines[g];
					float4 glowShape = _ColorGlowShapes[g];
					float2 fromStart = uv - glowLine.xy;
					float2 along = glowLine.zw - glowLine.xy;
					fromStart.x *= aspect;
					along.x *= aspect;
					float alongT = saturate(dot(fromStart, along) / max(dot(along, along), 1e-8));
					float glowDistance = length(fromStart - along * alongT);
					glowMask = max(glowMask, 1.0 - smoothstep(glowShape.x, glowShape.x + max(glowShape.y, 0.0001), glowDistance));
				}

				glowMask = edgeSteps >= 1.0 ? floor(glowMask * edgeSteps + 0.5) / edgeSteps : glowMask;
				restoreMask = max(restoreMask, glowMask);

				color.rgb = lerp(greyscaleColor, color.rgb, saturate(restoreMask));

				// Bright front of the bloom wave, so the grey -> colour change reads as a wave pushing outwards.
				// Sharp on the outside, a tail trailing towards Corgi on the inside, cut into a few flat steps to match the pixel art.
				// The width is its own property (not tied to the edge softness), so tuning the softness does not change the ring.
				float rimWidth = max(_BloomRingWidth, 0.0001);
				float rimTail = saturate((bloomDistance - (_BloomRadius - rimWidth)) / rimWidth);
				float rimFront = 1.0 - smoothstep(_BloomRadius, _BloomRadius + rimWidth * 0.3, bloomDistance);
				float rim = rimTail * rimTail * rimFront;
				float rimSteps = floor(_BloomRingSteps + 0.5);
				rim = rimSteps >= 1.0 ? floor(rim * rimSteps + 0.5) / rimSteps : rim;
				color.rgb += _BloomRingColor.rgb * (rim * saturate(_BloomRing) * bloomOn * bloomStrength);
				return color;
			}
			ENDHLSL
		}
	}
}
