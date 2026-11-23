using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 경로형 전기벽. ㄱ자, ㅁ자처럼 꺾이는 전기벽을 한 오브젝트로 만든다.
///
/// points(이 오브젝트 기준 좌표)에 꼭짓점을 적으면, 이웃한 점 사이마다 ElectricBarrier(직선 전기벽) 하나가 놓인다.
/// 꼭짓점에는 두 벽의 기둥이 겹쳐 하나의 기둥처럼 보인다. 규칙은 직선 전기벽과 같다.
/// - 구간마다 따로 상자에 막힌다. 상자는 그 구간에서 상자보다 뒤쪽 빔만 끊고, 다른 구간은 그대로 켜져 있다(직선 벽 여러 개를 이은 것과 같다).
/// - PowerSwitch로 켜고 끈다(IPowerable). 전체가 함께 켜지고 꺼진다.
///
/// closed를 켜면 마지막 점이 첫 점과 이어진다(ㅁ자). 한 구간의 길이는 2칸 이상이어야 한다(기둥 두 개와 빔이 들어갈 최소 길이).
/// 수평/수직 구간을 권장한다. 씬에서 점을 끌어 옮길 수 있다(0.5칸 단위로 붙는다).
/// 구간 벽은 실행 중과 에디터 미리보기에서 자동으로 만들어지는 자식(PathSegments)이며 씬에는 저장되지 않는다.
/// 프리팹은 메뉴 Corgi/Setup Electric Barrier로 만든다.
/// </summary>
[ExecuteAlways]
public class ElectricBarrierPath : MonoBehaviour, IPowerable
{
	private const string VisualsName = "PathSegments";
	private const float MinSegment = 2f;

	[Tooltip("구간마다 놓을 직선 전기벽 프리팹(ElectricBarrier). 프리팹 설정 도구가 채운다.")]
	[SerializeField] private ElectricBarrier segmentPrefab;

	[Tooltip("전기벽이 지나는 꼭짓점(이 오브젝트 기준 좌표, 유닛). 기본은 ㄱ자. 점을 더하거나 끌어 옮겨 모양을 바꾼다.")]
	[SerializeField] private List<Vector2> points = new List<Vector2>
	{
		new Vector2(0f, 0f),
		new Vector2(4f, 0f),
		new Vector2(4f, -3f),
	};

	[Tooltip("마지막 점을 첫 점과 이어 ㅁ자 고리로 만든다. 점이 3개 이상일 때만 적용된다.")]
	[SerializeField] private bool closed;

	[Tooltip("시작할 때 켜져 있는지. PowerSwitch가 연결돼 있으면 스위치의 시작 상태가 덮어쓴다.")]
	[SerializeField] private bool startPowered = true;

	private readonly List<ElectricBarrier> _segments = new List<ElectricBarrier>();
	private bool _powered = true;
	private bool _powerReceived;

	public bool IsPowered => _powered;
	public int SegmentCount => _segments.Count;

	private void Awake()
	{
		if (!Application.isPlaying)
		{
			return;
		}

		if (!_powerReceived)
		{
			_powered = startPowered;
		}

		Rebuild();
	}

	private void OnEnable()
	{
#if UNITY_EDITOR
		if (!Application.isPlaying)
		{
			UnityEditor.EditorApplication.delayCall += RefreshInEditor;
		}
#endif
	}

	private void Start()
	{
		if (Application.isPlaying)
		{
			ApplyPower();
		}
	}

	public void SetPowered(bool powered)
	{
		_powered = powered;
		_powerReceived = true;
		ApplyPower();
	}

	private void ApplyPower()
	{
		for (int i = 0; i < _segments.Count; i++)
		{
			if (_segments[i] != null)
			{
				_segments[i].SetPowered(_powered);
			}
		}
	}

	/// <summary>점 목록에서 겹치는 점을 빼고, 닫힌 경로면 첫 점을 끝에 한 번 더 붙인 꼭짓점 배열을 만든다.</summary>
	private List<Vector2> BuildVertices()
	{
		List<Vector2> list = new List<Vector2>();
		if (points != null)
		{
			for (int i = 0; i < points.Count; i++)
			{
				if (list.Count == 0 || (points[i] - list[list.Count - 1]).sqrMagnitude > 0.0001f)
				{
					list.Add(points[i]);
				}
			}
		}

		if (closed && list.Count >= 3)
		{
			if ((list[0] - list[list.Count - 1]).sqrMagnitude <= 0.0001f)
			{
				list.RemoveAt(list.Count - 1);
			}

			list.Add(list[0]);
		}

		return list;
	}

	private void Rebuild()
	{
		Clear();
		if (segmentPrefab == null)
		{
			return;
		}

		List<Vector2> vertices = BuildVertices();
		if (vertices.Count < 2)
		{
			return;
		}

		GameObject root = new GameObject(VisualsName);
		Flag(root);
		root.transform.SetParent(transform, false);

		for (int i = 0; i < vertices.Count - 1; i++)
		{
			Vector2 a = vertices[i];
			Vector2 b = vertices[i + 1];
			Vector2 delta = b - a;

			ElectricBarrier segment = Instantiate(segmentPrefab, root.transform);
			segment.name = "Segment" + i;
			Flag(segment.gameObject);
			segment.transform.localPosition = a;
			segment.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
			segment.transform.localScale = Vector3.one;
			segment.SetLength(delta.magnitude);
			_segments.Add(segment);
		}

		if (Application.isPlaying)
		{
			ApplyPower();
		}
	}

	private void Clear()
	{
		_segments.Clear();
		for (int i = transform.childCount - 1; i >= 0; i--)
		{
			Transform child = transform.GetChild(i);
			if (child.name != VisualsName)
			{
				continue;
			}

			child.gameObject.SetActive(false);
			if (Application.isPlaying)
			{
				Destroy(child.gameObject);
			}
			else
			{
				DestroyImmediate(child.gameObject);
			}
		}
	}

	/// <summary>에디터 미리보기용 오브젝트는 씬/프리팹에 저장하지 않고 계층 창에서도 숨긴다.</summary>
	private static void Flag(GameObject go)
	{
		if (!Application.isPlaying)
		{
			go.hideFlags = HideFlags.DontSave | HideFlags.HideInHierarchy;
		}
	}

#if UNITY_EDITOR
	private void RefreshInEditor()
	{
		if (this != null && !Application.isPlaying && isActiveAndEnabled)
		{
			Rebuild();
		}
	}
#endif

	private void OnValidate()
	{
		List<Vector2> vertices = BuildVertices();
		for (int i = 0; i < vertices.Count - 1; i++)
		{
			if (Vector2.Distance(vertices[i], vertices[i + 1]) < MinSegment - 0.001f)
			{
				Debug.LogWarning($"[ElectricBarrierPath] '{name}'의 {i}번째 구간이 {MinSegment}칸보다 짧습니다. 기둥과 빔이 꼭짓점에 맞지 않습니다.", this);
				break;
			}
		}

#if UNITY_EDITOR
		if (!Application.isPlaying)
		{
			UnityEditor.EditorApplication.delayCall += RefreshInEditor;
		}
#endif
	}

	private void OnDrawGizmos()
	{
		List<Vector2> vertices = BuildVertices();
		Gizmos.color = new Color(0.4f, 0.95f, 1f, 0.8f);
		for (int i = 0; i < vertices.Count; i++)
		{
			Vector3 world = transform.TransformPoint(vertices[i]);
			if (i > 0)
			{
				Gizmos.DrawLine(transform.TransformPoint(vertices[i - 1]), world);
			}

			Gizmos.DrawWireSphere(world, 0.25f);
		}
	}
}
