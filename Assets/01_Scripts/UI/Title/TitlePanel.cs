using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴 위에 뜨는 창의 공통 부분(설정, 확인, 일시정지 메뉴의 창, progress.md 3-85장). 짧게 나타나고 사라지며, 열려 있는 동안 키보드 고르기가 창 안에 머문다.
/// 닫으면 연 쪽에 알려 준다(연 쪽이 원래 고르던 칸을 다시 고른다). Esc(UI 취소)는 <see cref="TitleMenu"/>가 맨 위 창의 <see cref="OnCancel"/>로 보낸다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class TitlePanel : MonoBehaviour
{
	[Tooltip("창이 열리면 처음 고를 칸.")]
	[SerializeField] protected Selectable firstSelected;

	[SerializeField, Min(0f)] private float fadeSeconds = 0.12f;

	private CanvasGroup _group;
	private Action _onClosed;
	private Coroutine _fade;
	private GameObject _lastSelected;

	public bool IsOpen { get; private set; }

	protected virtual void Awake()
	{
		_group = GetComponent<CanvasGroup>();
	}

	public void Open(Action onClosed)
	{
		_onClosed = onClosed;
		IsOpen = true;
		gameObject.SetActive(true);
		transform.SetAsLastSibling();
		OnOpened();
		StartFade(1f);
		Select(firstSelected != null ? firstSelected.gameObject : null);
	}

	public void Close()
	{
		if (!IsOpen)
		{
			return;
		}

		IsOpen = false;
		OnClosing();
		StartFade(0f);
		Action callback = _onClosed;
		_onClosed = null;
		callback?.Invoke();
	}

	/// <summary>Esc. 기본은 닫기. 창마다 바꾼다(키를 바꾸는 중에는 무시 등).</summary>
	public virtual void OnCancel()
	{
		Close();
	}

	protected virtual void OnOpened()
	{
	}

	protected virtual void OnClosing()
	{
	}

	/// <summary>창 안에서 고른 칸이 사라졌을 때(마우스로 빈 곳을 눌렀을 때 등) 다시 고를 칸.</summary>
	public GameObject SelectionFallback()
	{
		if (_lastSelected != null && _lastSelected.activeInHierarchy)
		{
			Selectable selectable = _lastSelected.GetComponent<Selectable>();
			if (selectable == null || selectable.IsInteractable())
			{
				return _lastSelected;
			}
		}

		return firstSelected != null ? firstSelected.gameObject : null;
	}

	protected virtual void Update()
	{
		if (!IsOpen || EventSystem.current == null)
		{
			return;
		}

		GameObject current = EventSystem.current.currentSelectedGameObject;
		if (current != null && current.transform.IsChildOf(transform))
		{
			_lastSelected = current;
		}
	}

	protected static void Select(GameObject target)
	{
		if (EventSystem.current == null)
		{
			return;
		}

		EventSystem.current.SetSelectedGameObject(null);
		if (target != null)
		{
			EventSystem.current.SetSelectedGameObject(target);
		}
	}

	private void StartFade(float target)
	{
		if (_fade != null)
		{
			StopCoroutine(_fade);
		}

		if (!gameObject.activeInHierarchy)
		{
			return;
		}

		_fade = StartCoroutine(Fade(target));
	}

	private IEnumerator Fade(float target)
	{
		_group.interactable = target > 0f;
		_group.blocksRaycasts = target > 0f;

		float start = _group.alpha;
		float elapsed = 0f;
		while (elapsed < fadeSeconds)
		{
			elapsed += Time.unscaledDeltaTime;
			_group.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / fadeSeconds));
			yield return null;
		}

		_group.alpha = target;
		_fade = null;
		if (target <= 0f)
		{
			gameObject.SetActive(false);
		}
	}
}
