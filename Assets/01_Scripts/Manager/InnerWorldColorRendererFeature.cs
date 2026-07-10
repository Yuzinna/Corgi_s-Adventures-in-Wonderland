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
