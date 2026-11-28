using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// 카메라가 보여 줄 범위를 직접 정하는 대상(엘리베이터는 바닥판 쪽). 없으면 대상의 그림(SpriteRenderer) 범위를 쓴다.
/// </summary>
public interface ICameraFocusTarget
{
	Bounds CameraFocusBounds { get; }
}

/// <summary>
/// 잠깐 카메라를 다른 곳으로 옮겨 클로즈업해 보여 주고 돌아오는 연출(레버를 당겼을 때 작동한 장치를 보여 주기 등).
///
/// 방식: 우선순위가 높은 Cinemachine 카메라를 잠깐 하나 더 띄워 Brain이 블렌드로 옮겨 가게 하고, 끄면 원래 카메라(계속 코기를 따라가고
/// 있다)로 블렌드해 돌아온다. 원래 카메라는 건드리지 않으므로 돌아올 때 화면이 튀지 않는다. 방 경계(Confiner2D)는 원래 카메라의 것을 그대로 쓴다.
///  1) 옮겨 가는 동안(moveSeconds) 코기는 움직일 수 없고 E도 먹힌다(LockMovement, AddForcedInteractable).
///  2) 도착하면 onArrived를 부르고(레버는 이때 대상에 신호를 보낸다) 주위로 별이 흩어진다. holdSeconds 동안 보여 준다.
///  3) 돌아온다(returnSeconds). 끝나면 잠금을 풀고 이 오브젝트를 지운다.
/// 연출이 겹치지 않게 CameraFocusSequenceLock을 쓴다(구멍, 클리어 도어 연출과 같은 잠금). 도중에 방을 떠나 이 오브젝트가 지워져도
/// OnDestroy가 잠금, 블렌드 설정을 되돌리고, 아직 부르지 않았으면 onArrived도 부른다(신호가 사라지지 않게).
/// 시간은 게임 시간이라 일시정지 중에는 멈춘다. Time.timeScale은 건드리지 않는다.
/// </summary>
[DisallowMultipleComponent]
public sealed class CameraFocusShot : MonoBehaviour, IInteractable
{
	private const string SparkleFolder = "Effects/InteractSparkle";
	private const string SparkleMaterialPath = "Effects/SparkleUnlit";
	private const int SparkleCount = 10;
	private const float SparkleSeconds = 0.8f;
	private const int SparkleSortingOrder = 30;

	[Serializable]
	public struct Settings
	{
		public float MoveSeconds;
		public float HoldSeconds;
		public float ReturnSeconds;

		/// <summary>가장 가까이 다가갔을 때의 화면 높이의 절반(칸). 대상이 작아도 이보다 더 다가가지 않는다.</summary>
		public float MinOrthographicSize;

		/// <summary>대상 범위 바깥으로 남길 여백(칸).</summary>
		public float Padding;

		public static Settings Default => new Settings
		{
			MoveSeconds = 0.6f,
			HoldSeconds = 1.2f,
			ReturnSeconds = 0.5f,
			MinOrthographicSize = 3f,
			Padding = 1.5f,
		};
	}

	private static Sprite[] s_sparkleFrames;
	private static Material s_sparkleMaterial;

	private object _owner;
	private Bounds _focus;
	private PlayerLogic _player;
	private Action _onArrived;
	private Settings _settings;
	private CinemachineBrain _brain;
	private CinemachineCamera _camera;
	private CinemachineBlendDefinition _savedBlend;
	private bool _blendSaved;
	private bool _arrived;
	private bool _cleaned;

	/// <summary>
	/// 연출을 시작한다. 카메라(Brain, Cinemachine 카메라)가 없거나 다른 연출이 돌고 있으면 시작하지 않고 false를 돌려준다
	/// (그때는 onArrived를 부르지 않으므로 부르는 쪽이 바로 처리한다).
	/// </summary>
	public static bool Begin(object owner, Bounds focus, PlayerLogic player, Action onArrived, Settings settings)
	{
		if (owner == null)
		{
			return false;
		}

		Camera mainCamera = Camera.main;
		CinemachineBrain brain = mainCamera != null ? mainCamera.GetComponent<CinemachineBrain>() : null;
		CinemachineCamera main = brain != null ? brain.ActiveVirtualCamera as CinemachineCamera : null;
		if (main == null)
		{
			main = FindFirstObjectByType<CinemachineCamera>();
		}

		if (brain == null || main == null || !CameraFocusSequenceLock.TryAcquire(owner))
		{
			return false;
		}

		GameObject go = new GameObject("CameraFocusShot");
		go.SetActive(false);
		CameraFocusShot shot = go.AddComponent<CameraFocusShot>();
		shot.Setup(owner, focus, player, onArrived, settings, brain, main, mainCamera.aspect);
		go.SetActive(true);
		shot.StartCoroutine(shot.Run());
		return true;
	}

	/// <summary>대상들의 보여 줄 범위를 합친다. 켜져 있는 대상이 하나도 없으면 false.</summary>
	public static bool TryGetFocusBounds(IEnumerable<MonoBehaviour> targets, out Bounds bounds)
	{
		bounds = default;
		bool any = false;
		if (targets == null)
		{
			return false;
		}

		foreach (MonoBehaviour target in targets)
		{
			if (target == null || !target.isActiveAndEnabled)
			{
				continue;
			}

			Bounds b = BoundsOf(target);
			if (any)
			{
				bounds.Encapsulate(b);
			}
			else
			{
				bounds = b;
				any = true;
			}
		}

		return any;
	}

	private static Bounds BoundsOf(MonoBehaviour target)
	{
		if (target is ICameraFocusTarget custom)
		{
			return custom.CameraFocusBounds;
		}

		bool any = false;
		Bounds bounds = new Bounds(target.transform.position, Vector3.one);
		foreach (SpriteRenderer renderer in target.GetComponentsInChildren<SpriteRenderer>())
		{
			if (!renderer.enabled || renderer.sprite == null)
			{
				continue;
			}

			if (any)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			else
			{
				bounds = renderer.bounds;
				any = true;
			}
		}

		return bounds;
	}

	// ------------------------------------------------------------------ 연출

	private void Setup(object owner, Bounds focus, PlayerLogic player, Action onArrived, Settings settings,
		CinemachineBrain brain, CinemachineCamera main, float aspect)
	{
		_owner = owner;
		_focus = focus;
		_player = player;
		_onArrived = onArrived;
		_settings = settings;
		_brain = brain;

		// 원래 카메라보다 우선순위가 높은 카메라를 대상 가운데에 둔다. 렌즈는 원래 카메라를 따르고 크기만 대상에 맞춰 줄인다.
		CinemachineConfiner2D mainConfiner = main.GetComponent<CinemachineConfiner2D>();
		float fit = Mathf.Max(focus.extents.y + settings.Padding, (focus.extents.x + settings.Padding) / Mathf.Max(0.1f, aspect));
		float size = Mathf.Clamp(fit, settings.MinOrthographicSize, Mathf.Max(settings.MinOrthographicSize, main.Lens.OrthographicSize));
		if (mainConfiner != null && mainConfiner.enabled)
		{
			size = CameraConfinerUtility.ClampOrthographicSize(size, mainConfiner);
		}

		transform.position = new Vector3(focus.center.x, focus.center.y, main.transform.position.z);
		_camera = gameObject.AddComponent<CinemachineCamera>();
		LensSettings lens = main.Lens;
		lens.OrthographicSize = size;
		_camera.Lens = lens;
		_camera.Priority = main.Priority.Value + 100;

		if (mainConfiner != null && mainConfiner.enabled && mainConfiner.BoundingShape2D != null)
		{
			CinemachineConfiner2D confiner = gameObject.AddComponent<CinemachineConfiner2D>();
			confiner.BoundingShape2D = mainConfiner.BoundingShape2D;
			confiner.InvalidateBoundingShapeCache();
			confiner.InvalidateLensCache();
		}

		_savedBlend = brain.DefaultBlend;
		_blendSaved = true;
		brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, Mathf.Max(0.01f, settings.MoveSeconds));

		if (_player != null)
		{
			_player.LockMovement(this);
			_player.AddForcedInteractable(this);
		}
	}

	private IEnumerator Run()
	{
		yield return new WaitForSeconds(_settings.MoveSeconds);

		Arrive();
		StartCoroutine(SparkleBurst(_focus));
		yield return new WaitForSeconds(_settings.HoldSeconds);

		if (_brain != null)
		{
			_brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, Mathf.Max(0.01f, _settings.ReturnSeconds));
		}

		if (_camera != null)
		{
			_camera.enabled = false;
		}

		yield return new WaitForSeconds(_settings.ReturnSeconds);
		Destroy(gameObject);
	}

	private void Arrive()
	{
		if (_arrived)
		{
			return;
		}

		_arrived = true;
		try
		{
			_onArrived?.Invoke();
		}
		catch (Exception exception)
		{
			Debug.LogException(exception, this);
		}
	}

	private void OnDestroy()
	{
		if (_cleaned)
		{
			return;
		}

		_cleaned = true;
		Arrive();

		if (_blendSaved && _brain != null)
		{
			_brain.DefaultBlend = _savedBlend;
		}

		if (_player != null)
		{
			_player.UnlockMovement(this);
			_player.RemoveForcedInteractable(this);
		}

		CameraFocusSequenceLock.Release(_owner);
	}

	/// <summary>연출 중에는 E를 이 오브젝트가 받아 아무 일도 하지 않는다(레버를 다시 당기거나 다른 대상과 상호작용하지 않게).</summary>
	public void Interact(PlayerLogic player)
	{
	}

	// ------------------------------------------------------------------ 강조(별)

	private IEnumerator SparkleBurst(Bounds focus)
	{
		if (!LoadSparkleResources())
		{
			yield break;
		}

		SpriteRenderer[] sparkles = new SpriteRenderer[SparkleCount];
		Vector3 center = focus.center;
		Vector2 radius = new Vector2(Mathf.Max(0.6f, focus.extents.x), Mathf.Max(0.6f, focus.extents.y));
		for (int i = 0; i < SparkleCount; i++)
		{
			GameObject go = new GameObject("FocusSparkle");
			go.transform.SetParent(transform, false);
			go.transform.position = center;
			SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
			renderer.sprite = s_sparkleFrames[s_sparkleFrames.Length - 1];
			renderer.sortingOrder = SparkleSortingOrder;
			if (s_sparkleMaterial != null)
			{
				renderer.sharedMaterial = s_sparkleMaterial;
			}

			sparkles[i] = renderer;
		}

		float elapsed = 0f;
		while (elapsed < SparkleSeconds)
		{
			elapsed += Time.deltaTime;
			float k = Mathf.Clamp01(elapsed / SparkleSeconds);
			float spread = 1f - (1f - k) * (1f - k);
			int frame = Mathf.Clamp(Mathf.RoundToInt((1f - k) * (s_sparkleFrames.Length - 1)), 0, s_sparkleFrames.Length - 1);
			for (int i = 0; i < SparkleCount; i++)
			{
				SpriteRenderer renderer = sparkles[i];
				if (renderer == null)
				{
					continue;
				}

				float angle = (i + 0.5f) / SparkleCount * Mathf.PI * 2f;
				Vector3 offset = new Vector3(Mathf.Cos(angle) * (radius.x + 0.6f), Mathf.Sin(angle) * (radius.y + 0.6f), 0f) * spread;
				renderer.transform.position = center + offset;
				renderer.sprite = s_sparkleFrames[frame];
				Color c = renderer.color;
				c.a = 1f - k * k;
				renderer.color = c;
			}

			yield return null;
		}

		for (int i = 0; i < SparkleCount; i++)
		{
			if (sparkles[i] != null)
			{
				Destroy(sparkles[i].gameObject);
			}
		}
	}

	private static bool LoadSparkleResources()
	{
		if (s_sparkleFrames == null)
		{
			Sprite[] loaded = Resources.LoadAll<Sprite>(SparkleFolder);
			Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
			s_sparkleFrames = loaded;
			s_sparkleMaterial = Resources.Load<Material>(SparkleMaterialPath);
		}

		return s_sparkleFrames.Length > 0;
	}
}
