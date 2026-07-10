using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class SlimeRiftLink : MonoBehaviour
{
	[Header("연결 대상")]
	[SerializeField] private SwitchLogic switchLogic;
	[SerializeField] private GameObject linkedSlimeNpc;
	[SerializeField] private bool autoFindSlimeNpc = true;
	[SerializeField] private bool restoreOriginalActiveState = true;

	[Header("All In 1 Sprite Shader 효과")]
	[SerializeField] private Material effectMaterialTemplate;
	[SerializeField] private SpriteRenderer switchRenderer;
	[SerializeField] private SpriteRenderer switchEffectOverlay;
	[SerializeField] private float switchAppearDuration = 0.22f;
	[SerializeField] private float switchVanishDuration = 0.22f;
	[SerializeField] private float npcVanishDuration = 0.22f;
	[SerializeField] private float npcAppearDuration = 0.24f;
	[SerializeField] private Color effectColor = new Color(0.55f, 0.95f, 1f, 1f);
	[SerializeField] private float effectGlow = 3.5f;

	private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
	private static readonly int FadeAmountId = Shader.PropertyToID("_FadeAmount");
	private static readonly int HitEffectBlendId = Shader.PropertyToID("_HitEffectBlend");
	private static readonly int HitEffectColorId = Shader.PropertyToID("_HitEffectColor");
	private static readonly int HitEffectGlowId = Shader.PropertyToID("_HitEffectGlow");

	private bool _lastFloatingState;
	private bool _hasState;
	private bool _originalNpcActive;
	private Coroutine _npcRoutine;
	private Coroutine _switchRoutine;
	private Material _switchOverlayMaterial;

	private void Awake()
	{
		if (switchLogic == null)
		{
			switchLogic = GetComponent<SwitchLogic>();
		}

		if (switchRenderer == null)
		{
			switchRenderer = GetComponent<SpriteRenderer>();
		}

		if (linkedSlimeNpc == null && autoFindSlimeNpc)
		{
			NPCGuideLogic npc = FindFirstObjectByType<NPCGuideLogic>();
			if (npc != null)
			{
				linkedSlimeNpc = npc.gameObject;
			}
		}

		if (linkedSlimeNpc != null)
		{
			_originalNpcActive = linkedSlimeNpc.activeSelf;
		}

		PrepareEffectRenderer(switchEffectOverlay);
	}

	private void OnEnable()
	{
		_lastFloatingState = GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled;
		_hasState = true;
		ApplyState(_lastFloatingState, true);
	}

	private void Update()
	{
		bool current = GravityManager.Instance != null && GravityManager.Instance.IsFloatingEnabled;
		if (!_hasState || current != _lastFloatingState)
		{
			_lastFloatingState = current;
			_hasState = true;
			ApplyState(current, false);
		}
	}

	private void OnDisable()
	{
		if (restoreOriginalActiveState && linkedSlimeNpc != null)
		{
			linkedSlimeNpc.SetActive(_originalNpcActive);
		}
	}

	private void OnDestroy()
	{
		if (_switchOverlayMaterial != null)
		{
			Destroy(_switchOverlayMaterial);
		}
	}

	private void ApplyState(bool isRiftBlocked, bool instant)
	{
		if (_npcRoutine != null)
		{
			StopCoroutine(_npcRoutine);
		}
		if (linkedSlimeNpc != null)
		{
			_npcRoutine = StartCoroutine(SetNpcActiveRoutine(!isRiftBlocked, instant));
		}

		if (_switchRoutine != null)
		{
			StopCoroutine(_switchRoutine);
		}
		if (switchEffectOverlay != null)
		{
			_switchRoutine = StartCoroutine(SetSwitchOverlayRoutine(isRiftBlocked, instant));
		}
	}

	private IEnumerator SetNpcActiveRoutine(bool active, bool instant)
	{
		SpriteRenderer[] renderers = linkedSlimeNpc.GetComponentsInChildren<SpriteRenderer>(true);

		if (active)
		{
			linkedSlimeNpc.SetActive(true);
			SetRenderersAlpha(renderers, instant ? 1f : 0f);
			yield return FadeRenderers(renderers, 0f, 1f, instant ? 0f : npcAppearDuration);
		}
		else
		{
			yield return FadeRenderers(renderers, 1f, 0f, instant ? 0f : npcVanishDuration);
			linkedSlimeNpc.SetActive(false);
			SetRenderersAlpha(renderers, 1f);
		}
	}

	private IEnumerator SetSwitchOverlayRoutine(bool visible, bool instant)
	{
		if (visible)
		{
			switchEffectOverlay.enabled = true;
			yield return FadeOverlay(0f, 1f, instant ? 0f : switchAppearDuration);
		}
		else
		{
			yield return FadeOverlay(1f, 0f, instant ? 0f : switchVanishDuration);
			switchEffectOverlay.enabled = false;
		}
	}

	private IEnumerator FadeOverlay(float from, float to, float duration)
	{
		if (switchEffectOverlay == null)
		{
			yield break;
		}

		if (duration <= 0f)
		{
			SetRendererEffectAlpha(switchEffectOverlay, to);
			yield break;
		}

		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);
			float eased = t * t * (3f - 2f * t);
			SetRendererEffectAlpha(switchEffectOverlay, Mathf.Lerp(from, to, eased));
			yield return null;
		}

		SetRendererEffectAlpha(switchEffectOverlay, to);
	}

	private IEnumerator FadeRenderers(SpriteRenderer[] renderers, float from, float to, float duration)
	{
		if (duration <= 0f)
		{
			SetRenderersAlpha(renderers, to);
			yield break;
		}

		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / duration);
			float eased = t * t * (3f - 2f * t);
			SetRenderersAlpha(renderers, Mathf.Lerp(from, to, eased));
			yield return null;
		}

		SetRenderersAlpha(renderers, to);
	}

	private void SetRenderersAlpha(SpriteRenderer[] renderers, float alpha)
	{
		foreach (SpriteRenderer renderer in renderers)
		{
			if (renderer == null) continue;
			Color color = renderer.color;
			color.a = alpha;
			renderer.color = color;
		}
	}

	private void PrepareEffectRenderer(SpriteRenderer renderer)
	{
		if (renderer == null)
		{
			return;
		}

		if (effectMaterialTemplate != null)
		{
			_switchOverlayMaterial = new Material(effectMaterialTemplate);
			renderer.material = _switchOverlayMaterial;
		}

		renderer.color = effectColor;
		SetRendererEffectAlpha(renderer, 0f);
		renderer.enabled = false;
	}

	private void SetRendererEffectAlpha(SpriteRenderer renderer, float alpha)
	{
		if (renderer == null)
		{
			return;
		}

		Color color = effectColor;
		color.a = alpha;
		renderer.color = color;

		Material material = renderer.material;
		if (material == null)
		{
			return;
		}

		if (material.HasProperty(AlphaId))
		{
			material.SetFloat(AlphaId, alpha);
		}
		if (material.HasProperty(FadeAmountId))
		{
			material.SetFloat(FadeAmountId, 1f - alpha);
		}
		if (material.HasProperty(HitEffectBlendId))
		{
			material.SetFloat(HitEffectBlendId, alpha);
		}
		if (material.HasProperty(HitEffectColorId))
		{
			material.SetColor(HitEffectColorId, effectColor);
		}
		if (material.HasProperty(HitEffectGlowId))
		{
			material.SetFloat(HitEffectGlowId, effectGlow);
		}
	}
}
