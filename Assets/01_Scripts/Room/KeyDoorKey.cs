using System.Collections;
using UnityEngine;

/// <summary>
/// 열쇠 문(<see cref="KeyDoor"/>)의 열쇠. 챕터의 여러 방에 흩어 놓는다. 닿으면 얻고(영구), 문이 있는 곳을 잠깐 보여 준다
/// (같은 방이면 카메라가 문으로 옮겨 가고, 다른 방이면 그 방에 잠깐 다녀온다. <see cref="KeyDoorVision"/>).
///
/// 쓰는 법: Door에 문의 정의 에셋을, Key Number에 이 열쇠가 맡을 번호(1~열쇠 수)를 넣는다. 같은 문의 열쇠끼리 번호가 겹치면 안 된다
/// (Tools/Corgi/Validate All Rooms가 겹침과 빠진 번호를 알려 준다).
/// 얻은 기록은 번호로 남으므로(item_{문 ID}_key{번호}_collected) 씬 이름이나 위치를 바꿔도 풀리지 않는다.
///
/// 다른 방에 다녀오면 이 방은 다시 불러와진다(상자, 스위치는 처음 상태). 코기는 열쇠를 얻은 자리(또는 Return Point)에서 이어 간다.
/// 공중에 띄운 열쇠라면 Return Point를 바닥 위에 두어 돌아온 코기가 구덩이로 떨어지지 않게 한다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class KeyDoorKey : MonoBehaviour
{
	[Header("열쇠")]
	[Tooltip("이 열쇠로 여는 문의 정의 에셋.")]
	[SerializeField] private KeyDoorDefinition door;

	[Tooltip("이 열쇠의 번호(1~문의 열쇠 수). 같은 문의 열쇠끼리 겹치지 않게 한다.")]
	[SerializeField, Min(1)] private int keyNumber = 1;

	[Header("연출")]
	[Tooltip("얻으면 문을 보여 준다(다른 방이면 그 방에 잠깐 다녀온다). 끄면 알림만 뜬다.")]
	[SerializeField] private bool showDoor = true;

	[Tooltip("문을 보고 돌아왔을 때 코기가 설 자리. 비우면 열쇠를 얻은 자리. 공중이나 천장에 있는 열쇠는 바닥 위에 둔다.")]
	[SerializeField] private Transform returnPoint;

	[Tooltip("둥실 떠오르는 그림.")]
	[SerializeField] private Transform visual;

	[SerializeField] private float bobHeight = 0.12f;
	[SerializeField] private float bobSpeed = 2.5f;

	[SerializeField] private AudioClip pickupSfx;
	[SerializeField, Range(0f, 1f)] private float pickupVolume = 1f;

	private Vector3 _visualOrigin;
	private bool _taken;

	public KeyDoorDefinition Door => door;
	public int KeyNumber => keyNumber;

	private void Reset()
	{
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.isTrigger = true;
		}
	}

	private void Awake()
	{
		if (visual != null)
		{
			_visualOrigin = visual.localPosition;
		}
	}

	private void Start()
	{
		if (door == null || !door.HasValidId)
		{
			Debug.LogError($"[KeyDoorKey] '{name}'의 문 정의가 없거나 Id가 규칙에 맞지 않습니다. 얻을 수 없습니다.", this);
			return;
		}

		if (keyNumber > door.KeyCount)
		{
			Debug.LogError($"[KeyDoorKey] '{name}'의 번호 {keyNumber}가 문 '{door.name}'의 열쇠 수({door.KeyCount})보다 큽니다. 얻어도 문 열기에 세지 않습니다.", this);
		}

		// 이미 얻은 열쇠는 처음부터 숨긴다.
		if (door.IsKeyCollected(keyNumber))
		{
			gameObject.SetActive(false);
		}
	}

	private void Update()
	{
		if (visual != null && !_taken)
		{
			visual.localPosition = _visualOrigin + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
		}
	}

	private void OnTriggerEnter2D(Collider2D other)
	{
		if (_taken || !other.CompareTag("Player") || door == null || !door.HasValidId || KeyDoorVision.IsPlaying)
		{
			return;
		}

		PlayerLogic player = other.GetComponentInParent<PlayerLogic>();
		if (player == null || door.IsKeyCollected(keyNumber))
		{
			return;
		}

		_taken = true;
		if (pickupSfx != null && SfxManager.Instance != null)
		{
			SfxManager.Instance.PlaySfx(pickupSfx, pickupVolume);
		}

		Vector3 returnPosition = returnPoint != null ? returnPoint.position : player.transform.position;
		KeyDoorVision.Begin(door, keyNumber, player, returnPosition, showDoor);
		StartCoroutine(FlyAway());
	}

	// 코기 머리 위로 떠올랐다가 사라진다.
	private IEnumerator FlyAway()
	{
		Collider2D col = GetComponent<Collider2D>();
		if (col != null)
		{
			col.enabled = false;
		}

		if (visual != null)
		{
			Vector3 from = visual.localPosition;
			SpriteRenderer[] renderers = visual.GetComponentsInChildren<SpriteRenderer>();
			const float duration = 0.8f;
			float elapsed = 0f;
			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = Mathf.Clamp01(elapsed / duration);
				visual.localPosition = from + Vector3.up * (1f - (1f - t) * (1f - t)) * 1.2f;
				foreach (SpriteRenderer renderer in renderers)
				{
					Color c = renderer.color;
					c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
					renderer.color = c;
				}

				yield return null;
			}
		}

		gameObject.SetActive(false);
	}

#if UNITY_EDITOR
	private void OnDrawGizmos()
	{
		if (returnPoint != null)
		{
			Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.9f);
			Gizmos.DrawLine(transform.position, returnPoint.position);
			Gizmos.DrawWireSphere(returnPoint.position, 0.3f);
		}
	}
#endif
}
