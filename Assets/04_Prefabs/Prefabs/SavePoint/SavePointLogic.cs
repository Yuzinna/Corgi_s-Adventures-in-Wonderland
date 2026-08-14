using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider2D))]
public class SavePointLogic : MonoBehaviour, IInteractable
{
	[Header("Save Complete Sign")]
	[SerializeField] private GameObject signCanvas;
	[SerializeField, Min(0.01f)] private float showDuration = 1.2f;
	[SerializeField, Min(0.01f)] private float fadeInDuration = 0.2f;
	[SerializeField, Min(0.01f)] private float fadeOutDuration = 0.25f;
	[SerializeField, Range(0.1f, 1f)] private float startScaleRatio = 0.75f;

	private Collider2D _trigger;
	private CanvasGroup _canvasGroup;
	private Vector3 _visibleScale;
	private Coroutine _signRoutine;
	public Transform SpawnPoint => transform;

	private void Awake()
	{
		_trigger = GetComponent<Collider2D>();
		if (_trigger != null)
		{
			_trigger.isTrigger = true;
		}

		if (signCanvas == null)
		{
			Transform signTransform = transform.Find("SignCanvas");
			signCanvas = signTransform != null ? signTransform.gameObject : null;
		}

		if (signCanvas != null)
		{
			_visibleScale = signCanvas.transform.localScale;
			_canvasGroup = signCanvas.GetComponentInChildren<CanvasGroup>(true);
			signCanvas.SetActive(false);
		}
	}

	public void Interact(PlayerLogic player)
	{
		if (player == null || !IsPlayerInside(player))
		{
			return;
		}

		if (!SavePointProgress.TryActivate(
			SceneManager.GetActiveScene().name,
			transform.position,
			out string middleSceneName))
		{
			return;
		}

		Debug.Log($"[SavePoint] 저장 완료: {middleSceneName} / {transform.position}");
		ShowSavedSign();
	}

	private bool IsPlayerInside(PlayerLogic player)
	{
		if (_trigger == null)
		{
			return false;
		}

		Collider2D playerCollider = player.GetComponent<Collider2D>();
		return playerCollider != null && _trigger.bounds.Intersects(playerCollider.bounds);
	}

	private void ShowSavedSign()
	{
		if (signCanvas == null)
		{
			return;
		}

		if (_signRoutine != null)
		{
			StopCoroutine(_signRoutine);
		}

		_signRoutine = StartCoroutine(ShowSavedSignRoutine());
	}

	private IEnumerator ShowSavedSignRoutine()
	{
		signCanvas.SetActive(true);
		SetSignVisual(0f, _visibleScale * startScaleRatio);
		yield return LerpSign(0f, 1f, _visibleScale * startScaleRatio, _visibleScale, fadeInDuration);
		yield return new WaitForSecondsRealtime(showDuration);
		yield return LerpSign(1f, 0f, _visibleScale, _visibleScale * startScaleRatio, fadeOutDuration);

		signCanvas.SetActive(false);
		SetSignVisual(1f, _visibleScale);
		_signRoutine = null;
	}

	private IEnumerator LerpSign(float fromAlpha, float toAlpha, Vector3 fromScale, Vector3 toScale, float duration)
	{
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
			SetSignVisual(Mathf.Lerp(fromAlpha, toAlpha, t), Vector3.Lerp(fromScale, toScale, t));
			yield return null;
		}

		SetSignVisual(toAlpha, toScale);
	}

	private void SetSignVisual(float alpha, Vector3 scale)
	{
		if (_canvasGroup != null)
		{
			_canvasGroup.alpha = alpha;
		}

		if (signCanvas != null)
		{
			signCanvas.transform.localScale = scale;
		}
	}
}
