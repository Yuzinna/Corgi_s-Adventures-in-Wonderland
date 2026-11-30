using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 열쇠 문. 챕터의 여러 방에 흩어진 열쇠(<see cref="KeyDoorKey"/>)를 모두 모아야 열린다. 어느 열쇠가 이 문의 것인지는
/// 둘이 같은 정의 에셋(<see cref="KeyDoorDefinition"/>)을 가리키는 것으로 정한다. 한 챕터에 열쇠 문이 여럿이어도 된다(문마다 정의 하나).
///
/// - 아치 둘레에 열쇠 구멍이 열쇠 수만큼 놓이고, 얻은 열쇠 번호의 구멍에는 열쇠가 꽂혀 빛난다.
/// - 열쇠를 다 모으면 열린 문 그림이 되고, E로 들어가면 RoomExit의 Target Scene으로 간다(보상 방, 지름길 등).
/// - 닫힌 문을 조사하면 "열쇠 구멍이 N개 있다. 지금 M개에 열쇠가 꽂혀 있다."가 뜬다(문구는 정의의 Style에 따라, KeyDoorDefinition.LockedLine).
/// - 봉화 문(프리팹 Doors/KeyDoor/BeaconDoor, 정의의 Style = Beacon)은 구멍 대신 불꽃 표시이고, 불이 붙은 표시 둘레는 원래 색으로 보인다(filledSlotGlowRadius).
/// - 열쇠를 얻으면 KeyDoorVision이 이 문을 보여 준다(다른 방이면 이 방에 잠깐 다녀온다). 그동안 새 열쇠의 구멍과 열림은 연출 전 모습으로
///   잡아 두었다가 <see cref="PlayInsert"/>에서 채운다.
///
/// 구조(메뉴 Corgi/Setup Key Door가 프리팹을 만든다): 루트가 문 아래 가운데(바닥 윗면에 놓는다), RoomExit(문, E) + 트리거,
/// Locked/Open 그림, 열쇠 구멍을 담을 Slots, 이 방으로 돌아올 때의 도착 지점 Entrance.
/// 열림 조건은 정의의 열림 플래그(door_{Id}_open)이고 플레이 중에 RoomExit에 넣는다(인스펙터의 Required Flag Id는 비워 둔다).
/// </summary>
[RequireComponent(typeof(RoomExit))]
[DisallowMultipleComponent]
public class KeyDoor : MonoBehaviour, ICameraFocusTarget
{
	[Header("문")]
	[Tooltip("이 문의 정의(열쇠 수, 이름, ID). 열쇠들도 같은 에셋을 가리킨다. Project 창의 Create/Corgi/Key Door로 만든다.")]
	[SerializeField] private KeyDoorDefinition definition;

	[Header("그림")]
	[SerializeField] private GameObject lockedVisual;
	[SerializeField] private GameObject openVisual;

	[Tooltip("열쇠 구멍을 담을 자식. 플레이할 때 열쇠 수만큼 구멍을 만든다.")]
	[SerializeField] private Transform slotRoot;

	[SerializeField] private Sprite slotEmptySprite;
	[SerializeField] private Sprite slotFilledSprite;

	[Tooltip("열쇠가 꽂힌 구멍의 머티리얼. 조명을 받지 않는 것이면 어두운 방에서도 빛나 보인다. 비우면 빈 구멍과 같다.")]
	[SerializeField] private Material slotFilledMaterial;

	[Tooltip("열쇠 구멍이 둘러설 아치의 중심(루트 기준).")]
	[SerializeField] private Vector2 slotArcCenter = new Vector2(0f, 2f);

	[Tooltip("아치 중심에서 열쇠 구멍까지의 거리(칸). 구멍이 많으면 겹치지 않게 저절로 늘어난다.")]
	[SerializeField, Min(0.5f)] private float slotArcRadius = 1.75f;

	[Tooltip("이웃한 열쇠 구멍 사이의 거리(칸).")]
	[SerializeField, Min(0.3f)] private float slotSpacing = 0.9f;

	[SerializeField] private int slotSortingOrder = 1;

	[Tooltip("채워진 구멍(불꽃 표시) 둘레를 회색 세계에서도 원래 색으로 보이게 하는 반경(칸, ColorGlow). 0이면 끈다. 봉화 문은 불이 원래의 색이라 켠다(progress.md 3-79장). 보이는 색만이다.")]
	[SerializeField, Min(0f)] private float filledSlotGlowRadius;

	[Header("연출")]
	[SerializeField] private AudioClip insertSfx;
	[SerializeField] private AudioClip openSfx;
	[SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
	[SerializeField] private float shakeDuration = 0.25f;
	[SerializeField] private float shakeAmount = 0.08f;

	[Tooltip("열쇠가 꽂히는 동안 문 둘레만 원래 색으로 돌아오는 원의 반경(칸). 회색 세계에서 금색 열쇠 구멍이 보이게 한다. 0이면 끈다. 보이는 색만이고 퍼즐 판정에는 영향이 없다.")]
	[SerializeField, Min(0f)] private float colorGlowRadius = 2.8f;

	private const float InsertPopSeconds = 0.35f;
	private const float InsertAfterSeconds = 0.55f;
	private const float OpenShakeSeconds = 0.45f;
	private const float OpenAfterSeconds = 0.75f;
	private const float GlowInSeconds = 0.35f;
	private const float GlowOutSeconds = 0.4f;
	private const float GlowSoftness = 1.2f;
	private const string MissingDefinitionId = "unassigned";

	private static readonly List<KeyDoor> s_active = new List<KeyDoor>();

	private RoomExit _exit;
	private SpriteRenderer[] _slots = new SpriteRenderer[0];
	private Material _slotEmptyMaterial;
	private Vector3 _lockedBasePosition;
	private Vector3 _openBaseScale = Vector3.one;
	private bool _animating;
	private Coroutine _shake;
	private Transform _glowCenter;
	private bool _glowing;

	public KeyDoorDefinition Definition => definition;

	/// <summary>열쇠 하나를 꽂는 연출의 길이(문이 열리면 그만큼 더). KeyDoorVision이 카메라를 머물게 할 시간을 정할 때 쓴다.</summary>
	public static float InsertSeconds(bool opens)
	{
		return InsertPopSeconds + InsertAfterSeconds + (opens ? OpenShakeSeconds + OpenAfterSeconds : 0f) + GlowOutSeconds;
	}

	/// <summary>지금 불러온 방들에서 이 정의의 문을 찾는다. 없으면 null.</summary>
	public static KeyDoor Find(KeyDoorDefinition door)
	{
		if (door == null)
		{
			return null;
		}

		for (int i = 0; i < s_active.Count; i++)
		{
			if (s_active[i] != null && s_active[i].definition == door)
			{
				return s_active[i];
			}
		}

		return null;
	}

	private void Awake()
	{
		_exit = GetComponent<RoomExit>();
		if (lockedVisual != null) _lockedBasePosition = lockedVisual.transform.localPosition;
		if (openVisual != null) _openBaseScale = openVisual.transform.localScale;

		if (definition == null || !definition.HasValidId)
		{
			Debug.LogError(definition == null
				? $"[KeyDoor] '{name}'에 열쇠 문 정의(Definition)가 없습니다. 문이 열리지 않습니다."
				: $"[KeyDoor] 정의 '{definition.name}'의 Id '{definition.Id}'가 규칙(영어 소문자, 숫자, 밑줄)에 맞지 않습니다. 문이 열리지 않습니다.", this);
			_exit.SetRuntimeCondition(FlagIds.KeyDoorOpen(MissingDefinitionId), "굳게 닫혀 있다.");
			return;
		}

		// 열쇠는 다 모였는데 열림 플래그가 없으면(열쇠 수를 줄였거나 저장이 어긋남) 지금 맞춘다.
		if (!GameFlags.Has(definition.OpenFlag) && definition.CountCollected() >= definition.KeyCount)
		{
			GameFlags.Set(definition.OpenFlag);
		}

		_exit.SetRuntimeCondition(definition.OpenFlag, LockedLine());
		BuildSlots();
	}

	private void OnEnable()
	{
		s_active.Add(this);
		GameFlags.OnChanged += OnFlagChanged;
		if (_exit != null)
		{
			_exit.Blocked += OnBlocked;
		}

		Refresh();
	}

	private void OnDisable()
	{
		s_active.Remove(this);
		GameFlags.OnChanged -= OnFlagChanged;
		if (_exit != null)
		{
			_exit.Blocked -= OnBlocked;
		}

		_animating = false;
		_shake = null;
		ClearGlow();
		if (lockedVisual != null) lockedVisual.transform.localPosition = _lockedBasePosition;
		if (openVisual != null) openVisual.transform.localScale = _openBaseScale;
		for (int i = 0; i < _slots.Length; i++)
		{
			if (_slots[i] != null) _slots[i].transform.localScale = Vector3.one;
		}
	}

	private void OnFlagChanged(string id)
	{
		if (!_animating)
		{
			Refresh();
		}
	}

	/// <summary>플래그(와 연출로 잡아 둔 열쇠)에 맞게 구멍과 문 그림, 닫힌 문 문구를 맞춘다.</summary>
	public void Refresh()
	{
		if (definition == null || !definition.HasValidId)
		{
			ApplyOpen(false);
			return;
		}

		for (int i = 0; i < _slots.Length; i++)
		{
			int number = i + 1;
			ApplySlot(i, definition.IsKeyCollected(number) && !KeyDoorVision.IsHeld(definition, number));
		}

		ApplyOpen(definition.IsOpen && !KeyDoorVision.IsOpenHeld(definition));
		_exit.SetRuntimeCondition(definition.OpenFlag, LockedLine());
	}

	private string LockedLine()
	{
		return definition.LockedLine(definition.CountCollected());
	}

	/// <summary>
	/// number번 구멍에 열쇠가 꽂히는 연출(구멍이 부풀며 빛나고 소리). opens면 이어서 문이 흔들리다 열린다.
	/// 끝나면 KeyDoorVision이 잡아 둔 모습을 풀고 플래그대로 맞춘다.
	/// </summary>
	public IEnumerator PlayInsert(int number, bool opens)
	{
		_animating = true;
		int index = number - 1;
		SpriteRenderer slot = index >= 0 && index < _slots.Length ? _slots[index] : null;

		// 문 둘레만 색이 돌아온다(회색 세계에서도 금색 열쇠 구멍과 파란 문이 보이게). 끝나면 다시 회색으로.
		StartCoroutine(Glow(0f, colorGlowRadius, GlowInSeconds));
		PlaySfx(insertSfx);
		if (slot != null)
		{
			ApplySlot(index, true);
			float elapsed = 0f;
			while (elapsed < InsertPopSeconds)
			{
				elapsed += Time.deltaTime;
				float t = Mathf.Clamp01(elapsed / InsertPopSeconds);
				float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.6f;
				slot.transform.localScale = new Vector3(scale, scale, 1f);
				yield return null;
			}

			slot.transform.localScale = Vector3.one;
		}

		yield return new WaitForSeconds(InsertAfterSeconds);

		if (opens && lockedVisual != null)
		{
			float elapsed = 0f;
			while (elapsed < OpenShakeSeconds)
			{
				elapsed += Time.deltaTime;
				float grow = Mathf.Clamp01(elapsed / OpenShakeSeconds);
				lockedVisual.transform.localPosition = _lockedBasePosition + Vector3.right * (Mathf.Sin(elapsed * 60f) * shakeAmount * grow);
				yield return null;
			}

			lockedVisual.transform.localPosition = _lockedBasePosition;
			PlaySfx(openSfx);
			ApplyOpen(true);
			if (openVisual != null)
			{
				yield return Pulse(openVisual.transform, _openBaseScale);
			}

			yield return new WaitForSeconds(Mathf.Max(0f, OpenAfterSeconds - 0.3f));
		}

		yield return Glow(colorGlowRadius, 0f, GlowOutSeconds);
		_animating = false;
		KeyDoorVision.ReleaseHold(definition);
		Refresh();
	}

	// ------------------------------------------------------------------ 그림

	private void BuildSlots()
	{
		if (slotRoot == null)
		{
			slotRoot = transform;
		}

		int count = definition.KeyCount;
		_slots = new SpriteRenderer[count];
		List<Vector2> positions = SlotPositions(count);
		for (int i = 0; i < count; i++)
		{
			GameObject go = new GameObject($"Slot{i + 1}");
			go.transform.SetParent(slotRoot, false);
			go.transform.localPosition = positions[i];
			SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
			renderer.sprite = slotEmptySprite;
			renderer.sortingOrder = slotSortingOrder;
			if (_slotEmptyMaterial == null)
			{
				SpriteRenderer reference = lockedVisual != null ? lockedVisual.GetComponentInChildren<SpriteRenderer>() : null;
				_slotEmptyMaterial = reference != null ? reference.sharedMaterial : renderer.sharedMaterial;
			}

			renderer.sharedMaterial = _slotEmptyMaterial;
			_slots[i] = renderer;
		}
	}

	/// <summary>
	/// 열쇠 구멍 자리(slotRoot 기준). 아치 위쪽에 왼쪽(1번)부터 오른쪽으로 고르게 둘러선다.
	/// 구멍 사이가 slotSpacing보다 좁아지면 반원을 다 쓰고, 그래도 좁으면 반지름을 늘린다.
	/// </summary>
	public List<Vector2> SlotPositions(int count)
	{
		var positions = new List<Vector2>(count);
		if (count <= 1)
		{
			positions.Add(slotArcCenter + Vector2.up * slotArcRadius);
			return positions;
		}

		float radius = slotArcRadius;
		float step = slotSpacing / radius; // 라디안
		if (step * (count - 1) > Mathf.PI)
		{
			step = Mathf.PI / (count - 1);
			radius = Mathf.Max(radius, slotSpacing / step);
		}

		float span = step * (count - 1);
		float start = Mathf.PI * 0.5f + span * 0.5f;
		for (int i = 0; i < count; i++)
		{
			float angle = start - step * i;
			Vector2 p = slotArcCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
			positions.Add(new Vector2(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f));
		}

		return positions;
	}

	private void ApplySlot(int index, bool filled)
	{
		SpriteRenderer slot = _slots[index];
		if (slot == null)
		{
			return;
		}

		slot.sprite = filled && slotFilledSprite != null ? slotFilledSprite : slotEmptySprite;
		slot.sharedMaterial = filled && slotFilledMaterial != null ? slotFilledMaterial : _slotEmptyMaterial;

		if (filledSlotGlowRadius > 0f)
		{
			ColorGlow glow = slot.GetComponent<ColorGlow>();
			if (glow == null)
			{
				glow = slot.gameObject.AddComponent<ColorGlow>();
				glow.Configure(filledSlotGlowRadius, 0.3f, 0.05f);
			}

			glow.enabled = filled;
		}
	}

	private void ApplyOpen(bool open)
	{
		if (lockedVisual != null) lockedVisual.SetActive(!open);
		if (openVisual != null) openVisual.SetActive(open);
	}

	private void OnBlocked()
	{
		if (lockedVisual == null || !lockedVisual.activeInHierarchy || _animating)
		{
			return;
		}

		if (_shake != null)
		{
			StopCoroutine(_shake);
		}

		_shake = StartCoroutine(Shake());
	}

	private IEnumerator Shake()
	{
		float elapsed = 0f;
		while (elapsed < shakeDuration)
		{
			elapsed += Time.unscaledDeltaTime;
			float fade = 1f - Mathf.Clamp01(elapsed / shakeDuration);
			lockedVisual.transform.localPosition = _lockedBasePosition + Vector3.right * (Mathf.Sin(elapsed * 70f) * shakeAmount * fade);
			yield return null;
		}

		lockedVisual.transform.localPosition = _lockedBasePosition;
		_shake = null;
	}

	private static IEnumerator Pulse(Transform target, Vector3 baseScale)
	{
		const float duration = 0.3f;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.deltaTime;
			float scale = 1f + Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI) * 0.08f;
			target.localScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z);
			yield return null;
		}

		target.localScale = baseScale;
	}

	// 문 둘레의 색 원(WorldColorStateManager의 문 복원 원, 틈 막기 파동과 같은 슬롯)을 from에서 to로 바꾼다. 0이 되면 원을 지운다.
	private IEnumerator Glow(float from, float to, float seconds)
	{
		WorldColorStateManager colors = WorldColorStateManager.Instance;
		if (colors == null || colorGlowRadius <= 0f)
		{
			yield break;
		}

		if (_glowCenter == null)
		{
			_glowCenter = new GameObject("ColorGlowCenter").transform;
			_glowCenter.SetParent(transform, false);
			_glowCenter.localPosition = new Vector3(slotArcCenter.x, slotArcCenter.y, 0f);
		}

		_glowing = true;
		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.deltaTime;
			float t = Mathf.Clamp01(elapsed / seconds);
			float eased = 1f - (1f - t) * (1f - t);
			colors.SetDoorRestoreZone(_glowCenter, Mathf.Lerp(from, to, eased), GlowSoftness);
			yield return null;
		}

		if (to <= 0f)
		{
			ClearGlow();
		}
		else
		{
			colors.SetDoorRestoreZone(_glowCenter, to, GlowSoftness);
		}
	}

	private void ClearGlow()
	{
		if (!_glowing)
		{
			return;
		}

		_glowing = false;
		if (WorldColorStateManager.Instance != null)
		{
			WorldColorStateManager.Instance.SetDoorRestoreZone(null, 0f, 0.1f);
		}
	}

	private void PlaySfx(AudioClip clip)
	{
		if (clip != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(clip, sfxVolume);
		}
	}

	/// <summary>카메라가 보여 줄 범위: 문 그림과 열쇠 구멍 전체.</summary>
	public Bounds CameraFocusBounds
	{
		get
		{
			Bounds bounds = new Bounds(transform.position + Vector3.up * 1.5f, new Vector3(2f, 3f, 0f));
			foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>())
			{
				if (renderer.enabled && renderer.sprite != null)
				{
					bounds.Encapsulate(renderer.bounds);
				}
			}

			return bounds;
		}
	}

#if UNITY_EDITOR
	private void OnValidate()
	{
		if (Application.isPlaying || definition == null || UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)
			|| UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) != null)
		{
			return;
		}

		string sceneName = gameObject.scene.name;
		if (!string.IsNullOrEmpty(sceneName) && !string.IsNullOrEmpty(gameObject.scene.path))
		{
			definition.EditorSetDoorScene(sceneName);
		}
	}

	private void OnDrawGizmos()
	{
		if (Application.isPlaying)
		{
			return;
		}

		int count = definition != null ? definition.KeyCount : 3;
		Transform root = slotRoot != null ? slotRoot : transform;
		Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.9f);
		foreach (Vector2 p in SlotPositions(count))
		{
			Gizmos.DrawWireSphere(root.TransformPoint(p), 0.36f);
		}
	}
#endif
}
