using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

public class InnerWorldColorRendererFeature : ScriptableRendererFeature
{
	[System.Serializable]
	public class Settings
	{
		public Material material;
		public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingTransparents;

		[Tooltip("끄면 씬뷰(와 프리팹, 인스펙터 미리보기)는 회색화 없이 원래 색으로 보인다. 게임 뷰는 그대로다.")]
		public bool applyInSceneView = false;
	}

	[SerializeField] private Settings settings = new Settings();
	private InnerWorldColorPass _pass;

	public override void Create()
	{
		_pass = new InnerWorldColorPass();
		_pass.renderPassEvent = settings.renderPassEvent;
	}

	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
	{
		if (settings.material == null || _pass == null)
		{
			return;
		}

		// 맵을 편집할 때 회색 화면이 불편하므로 씬뷰와 미리보기 카메라에는 회색화를 걸지 않는다.
		CameraType cameraType = renderingData.cameraData.cameraType;
		if (!settings.applyInSceneView && (cameraType == CameraType.SceneView || cameraType == CameraType.Preview))
		{
			return;
		}

		_pass.Setup(settings.material);
		renderer.EnqueuePass(_pass);
	}

	private class InnerWorldColorPass : ScriptableRenderPass
	{
		private const string PassName = "Inner World Color";
		private Material _material;

		public void Setup(Material material)
		{
			_material = material;
			requiresIntermediateTexture = true;
		}

		public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
		{
			if (_material == null)
			{
				return;
			}

			UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
			if (resourceData.isActiveTargetBackBuffer)
			{
				return;
			}

			TextureHandle source = resourceData.activeColorTexture;
			TextureDesc destinationDesc = renderGraph.GetTextureDesc(source);
			destinationDesc.name = "_InnerWorldColorTexture";
			destinationDesc.clearBuffer = false;

			TextureHandle destination = renderGraph.CreateTexture(destinationDesc);
			RenderGraphUtils.BlitMaterialParameters parameters = new(source, destination, _material, 0);
			renderGraph.AddBlitPass(parameters, PassName);

			resourceData.cameraColor = destination;
		}
	}
}
