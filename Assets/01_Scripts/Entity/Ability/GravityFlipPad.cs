using System.Collections.Generic;
using UnityEngine;

/// <summary>반전 표시가 어느 면에 붙어 있는지.</summary>
public enum GravityFlipPadSide
{
	/// <summary>바닥의 표시. 평소 중력으로 위에 서 있을 때 쓴다(천장으로 뒤집힌다).</summary>
	Floor,

	/// <summary>천장의 표시. 뒤집혀서 천장에 서 있을 때 쓴다(바닥으로 돌아온다).</summary>
	Ceiling,
}

/// <summary>
/// 반전 표시: 거꾸로 발바닥(중력 반전)은 이 표시 위에 서서 E를 눌러 쓴다(능력을 얻었어야 한다). 다른 곳에서는 쓸 수 없다.
/// E는 실행 중에 만드는 자식 상호작용 영역(<see cref="GravityFlipPadSwitch"/>, Interactable 레이어의 트리거)이 받는다.
/// 바닥 표시(<see cref="GravityFlipPadSide.Floor"/>, 파란 위쪽 화살표)는 평소 중력일 때, 천장 표시(<see cref="GravityFlipPadSide.Ceiling"/>,
/// 주황 아래쪽 화살표)는 뒤집혀 천장에 서 있을 때만 듣는다. 그래서 천장으로 올라가는 곳에는 내려올 천장 표시도 함께 놓는다.
///
/// **표시는 발판이 아니라 능력을 쓰는 구역이다**(progress.md 3-91장): 실행 중에 콜라이더를 꺼서 코기도 상자도 부딪히지 않고 지나간다.
/// 그래서 바닥이나 천장 타일 위(같은 칸)에 겹쳐 놓는다. 타일을 지우고 그 자리에 놓으면 구멍이 된다.
/// 루트가 칸 가운데라서 바닥 표시는 (x.5, 바닥 윗면 − 0.5), 천장 표시는 (x.5, 천장 아랫면 + 0.5)에 놓는다(조금 솟아 있어도 쓸 수 있다).
/// 코기가 땅에 서 있고(뒤집혔으면 천장), 몸 가운데가 표시 폭 안이고, 발(뒤집혔으면 머리 쪽)이 표시의 높이 안(위아래 <see cref="ZoneMargin"/> 여유)에
/// 있으면 "표시 안에 서 있다"로 본다. 쓸 수 있는 동안에는 그림이 깜빡인다. 판단은 <see cref="PlayerAbilities"/>가 <see cref="FindUnder"/>로 한다.
/// 표시가 없는 방(허브, 퍼즐 방, 기존 Last/ 맵)에서는 거꾸로 발바닥을 쓸 수 없다. 방 단위 허용 설정은 없다.
/// </summary>
[DisallowMultipleComponent]
public class GravityFlipPad : MonoBehaviour
{
	/// <summary>발이 표시의 높이 범위를 벗어나도 되는 거리(칸). 바닥 위에 선 코기는 접촉 여유만큼 떠 있다.</summary>
	private const float ZoneMargin = 0.2f;

	/// <summary>E 상호작용 영역의 높이(칸). 표시 면에서 코기가 서 있는 쪽으로 이만큼 덮는다.</summary>
	private const float InteractAreaHeight = 1.2f;

	private static readonly List<GravityFlipPad> s_active = new List<GravityFlipPad>();

	[Tooltip("Floor: 바닥 표시(평소 중력에서 씀). Ceiling: 천장 표시(뒤집혀 천장에 서 있을 때 씀).")]
	[SerializeField] private GravityFlipPadSide side = GravityFlipPadSide.Floor;

	[Tooltip("밟는 면과 폭을 정하는 콜라이더. 비워 두면 이 오브젝트의 BoxCollider2D를 쓴다.")]
	[SerializeField] private BoxCollider2D surface;

	[Tooltip("쓸 수 있을 때 깜빡일 그림. 비워 두면 이 오브젝트의 SpriteRenderer를 쓴다.")]
	[SerializeField] private SpriteRenderer spriteRenderer;

	[Tooltip("쓸 수 있을 때 깜빡이는 빠르기(초당 횟수)와 가장 어두울 때의 밝기.")]
	[SerializeField] private float readyBlinkRate = 3f;
	[SerializeField, Range(0.3f, 1f)] private float readyDimBrightness = 0.65f;

	private bool _ready;
	private Color _baseColor = Color.white;

	public GravityFlipPadSide Side => side;

	/// <summary>
	/// 코기(몸 콜라이더 범위 bodyBounds)가 서 있는 반전 표시. 뒤집혔으면(inverted) 천장 표시만, 아니면 바닥 표시만 본다. 없으면 null.
	/// </summary>
	public static GravityFlipPad FindUnder(Bounds bodyBounds, bool inverted)
	{
		for (int i = 0; i < s_active.Count; i++)
		{
			GravityFlipPad pad = s_active[i];
			if (pad != null && pad.Supports(bodyBounds, inverted))
			{
				return pad;
			}
		}

		return null;
	}

	/// <summary>그 자세(inverted)의 코기가 이 표시 구역 안에 서 있는지. 땅에 서 있는지는 부르는 쪽(PlayerAbilities)이 본다.</summary>
	public bool Supports(Bounds bodyBounds, bool inverted)
	{
		if (inverted != (side == GravityFlipPadSide.Ceiling))
		{
			return false;
		}

		Bounds pad = SurfaceBounds();
		float feetY = inverted ? bodyBounds.max.y : bodyBounds.min.y;
		if (feetY < pad.min.y - ZoneMargin || feetY > pad.max.y + ZoneMargin)
		{
			return false;
		}

		float x = bodyBounds.center.x;
		return x >= pad.min.x && x <= pad.max.x;
	}

	/// <summary>지금 이 표시에서 능력을 쓸 수 있는지 보여 준다(깜빡임). PlayerAbilities가 부른다.</summary>
	public void SetReady(bool ready)
	{
		if (_ready == ready)
		{
			return;
		}

		_ready = ready;
		if (!ready && spriteRenderer != null)
		{
			spriteRenderer.color = _baseColor;
		}
	}

	private void Reset()
	{
		surface = GetComponent<BoxCollider2D>();
		spriteRenderer = GetComponent<SpriteRenderer>();
	}

	private void Awake()
	{
		if (surface == null)
		{
			surface = GetComponent<BoxCollider2D>();
		}

		if (spriteRenderer == null)
		{
			spriteRenderer = GetComponent<SpriteRenderer>();
		}

		if (spriteRenderer != null)
		{
			_baseColor = spriteRenderer.color;
		}

		// 발판이 아니라 구역이다: 이 오브젝트의 단단한 콜라이더를 꺼서 아무것도 부딪히지 않게 한다(크기는 판정에 그대로 쓴다).
		foreach (Collider2D col in GetComponents<Collider2D>())
		{
			if (!col.isTrigger)
			{
				col.enabled = false;
			}
		}

		CreateInteractArea();
	}

	/// <summary>
	/// 표시 칸과 코기가 서는 쪽(바닥 표시는 위, 천장 표시는 아래)을 덮는 E 상호작용 영역을 만든다. 표시는 Ground 레이어라
	/// E 탐색(Interactable 레이어)에 잡히지 않아서 따로 둔다. 표시가 바닥보다 솟아 있어도 그 안에 선 코기가 닿도록 표시 칸도 덮는다.
	/// 실행 중에만 만들므로 프리팹과 씬에는 저장되지 않는다.
	/// </summary>
	private void CreateInteractArea()
	{
		Bounds pad = SurfaceBounds();
		float height = pad.size.y + InteractAreaHeight;
		float centerY = side == GravityFlipPadSide.Floor ? pad.min.y + height * 0.5f : pad.max.y - height * 0.5f;

		GameObject area = new GameObject("InteractArea");
		area.transform.SetParent(transform, true);
		area.transform.position = new Vector3(pad.center.x, centerY, transform.position.z);
		area.transform.localScale = new Vector3(
			1f / Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x)),
			1f / Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y)),
			1f);

		int layer = LayerMask.NameToLayer(InteractableDefaults.LayerName);
		if (layer >= 0)
		{
			area.layer = layer;
		}

		BoxCollider2D trigger = area.AddComponent<BoxCollider2D>();
		trigger.isTrigger = true;
		trigger.size = new Vector2(pad.size.x, height);

		area.AddComponent<GravityFlipPadSwitch>().Bind(this);
	}

	private void OnEnable()
	{
		if (!s_active.Contains(this))
		{
			s_active.Add(this);
		}
	}

	private void OnDisable()
	{
		s_active.Remove(this);
		SetReady(false);
	}

	private void Update()
	{
		if (!_ready || spriteRenderer == null)
		{
			return;
		}

		float wave = Mathf.Sin(Time.time * readyBlinkRate * 2f * Mathf.PI) * 0.5f + 0.5f;
		float brightness = Mathf.Lerp(readyDimBrightness, 1f, wave);
		spriteRenderer.color = new Color(_baseColor.r * brightness, _baseColor.g * brightness, _baseColor.b * brightness, _baseColor.a);
	}

	// 콜라이더의 크기와 오프셋으로 직접 계산한다(Awake 시점이나 꺼진 콜라이더의 bounds는 비어 있을 수 있다). 표시는 회전하지 않는다고 본다.
	private Bounds SurfaceBounds()
	{
		Vector3 scale = new Vector3(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y), 1f);
		if (surface != null)
		{
			Vector3 center = surface.transform.TransformPoint(surface.offset);
			Vector3 lossy = surface.transform.lossyScale;
			return new Bounds(center, new Vector3(surface.size.x * Mathf.Abs(lossy.x), surface.size.y * Mathf.Abs(lossy.y), 0f));
		}

		return new Bounds(transform.position, new Vector3(scale.x, scale.y, 0f));
	}

	private void OnDrawGizmosSelected()
	{
		Bounds pad = SurfaceBounds();
		float y = side == GravityFlipPadSide.Floor ? pad.max.y : pad.min.y;
		Gizmos.color = side == GravityFlipPadSide.Floor ? new Color(0.3f, 0.8f, 1f) : new Color(1f, 0.5f, 0.2f);
		Gizmos.DrawLine(new Vector3(pad.min.x, y, 0f), new Vector3(pad.max.x, y, 0f));
		Gizmos.DrawWireCube(pad.center, pad.size);
	}
}
