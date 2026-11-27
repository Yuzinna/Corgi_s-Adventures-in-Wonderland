using UnityEngine;

/// <summary>
/// "여기를 E로 조사할 수 있다"는 표시. 오브젝트의 트리거 콜라이더 안쪽 이곳저곳에서 작은 별 도트가 반짝였다 사라진다.
/// 처음 하는 사람도 어떤 물건이 조사 문구를 띄우는지 알 수 있게 하려는 것이다.
///
/// - ExamineObject와 NpcDialogue가 시작할 때 AttachTo로 스스로 붙인다(각자의 showSparkle). 그래서 이미 놓인 방도 따로 고칠 필요가 없다.
///   위치나 개수를 손보고 싶은 오브젝트에는 이 컴포넌트를 직접 붙이면 된다(이미 붙어 있으면 새로 만들지 않는다).
///   다른 상호작용 대상(문, 구멍 등)에도 같은 방식으로 AttachTo를 부르거나 이 컴포넌트를 붙이면 된다.
/// - 그림은 Assets/Resources/Effects/InteractSparkle/interact_sparkle_0~3(7x7 도트, 생성기 Tools/sprite_gen/make_interact_sparkle.py).
///   머티리얼 Assets/Resources/Effects/SparkleUnlit(조명을 받지 않음, 어두운 동굴에서도 보인다)은 메뉴 Corgi/Setup Interact Sparkle이 만든다.
///   머티리얼이 없으면 기본 스프라이트 머티리얼로 그린다(어두운 방에서는 흐려진다).
/// - 시간은 Time.time이라 일시정지와 대화창이 열린 동안에는 멈춘다.
/// - 반짝이는 것들은 자식 오브젝트로 만들어지고 방을 나가면 함께 사라진다(씬에 저장되지 않는다).
/// </summary>
[DisallowMultipleComponent]
public class InteractSparkle : MonoBehaviour
{
	private const string SpriteFolder = "Effects/InteractSparkle";
	private const string MaterialPath = "Effects/SparkleUnlit";
	private const float PixelsPerUnit = 16f;

	// 별이 자라났다 줄어드는 프레임 순서. 큰 별은 끝까지, 작은 별은 프레임 2까지만 간다.
	private static readonly int[] BigSequence = { 0, 1, 2, 3, 2, 1, 0 };
	private static readonly int[] SmallSequence = { 0, 1, 2, 1, 0 };

	private static Sprite[] s_frames;
	private static Material s_material;
	private static bool s_resourcesLoaded;

	[Tooltip("동시에 돌아가는 반짝임 개수. 하나는 큰 별, 나머지는 작은 별이다.")]
	[Range(1, 6)]
	[SerializeField] private int sparkleCount = 3;

	[Tooltip("반짝임이 나타나는 범위. 트리거 콜라이더 크기에 대한 비율이다(1 = 콜라이더 전체).")]
	[Range(0.2f, 1f)]
	[SerializeField] private float areaFraction = 0.7f;

	[Tooltip("콜라이더가 아주 커도 중심에서 이 거리(칸)보다 멀리는 나타나지 않는다.")]
	[SerializeField] private float maxHalfExtent = 1.25f;

	[Tooltip("한 반짝임이 다시 나타나기까지 걸리는 평균 시간(초).")]
	[SerializeField] private float cycleSeconds = 2.4f;

	[Tooltip("별 모양이 바뀌는 간격(초). 한 번 반짝이는 데 큰 별은 이 값의 7배, 작은 별은 5배가 걸린다.")]
	[SerializeField] private float frameSeconds = 0.075f;

	[Tooltip("그리는 순서. 코기(15, 16)보다 낮고 대부분의 소품과 타일보다 높게 둔다.")]
	[SerializeField] private int sortingOrder = 10;

	private sealed class Sparkle
	{
		public Transform transform;
		public SpriteRenderer renderer;
		public int[] sequence;
		public float startedAt = float.NegativeInfinity;
		public float nextAt;
	}

	private Sparkle[] _sparkles;
	private Vector3 _areaCenter;
	private Vector2 _areaHalfSize;

	/// <summary>target에 반짝임을 붙인다(이미 붙어 있으면 그대로). 상호작용 컴포넌트가 Awake에서 부른다.</summary>
	public static void AttachTo(GameObject target)
	{
		if (target != null && target.GetComponent<InteractSparkle>() == null)
		{
			target.AddComponent<InteractSparkle>();
		}
	}

	private void Start()
	{
		if (!EnsureResources())
		{
			enabled = false;
			return;
		}

		ComputeArea();
		BuildSparkles();
	}

	private void Update()
	{
		if (_sparkles == null)
		{
			return;
		}

		float now = Time.time;
		for (int i = 0; i < _sparkles.Length; i++)
		{
			Tick(_sparkles[i], now);
		}
	}

	private void Tick(Sparkle sparkle, float now)
	{
		if (now >= sparkle.nextAt)
		{
			sparkle.startedAt = sparkle.nextAt;
			sparkle.nextAt = sparkle.startedAt + cycleSeconds * Random.Range(0.8f, 1.25f);
			sparkle.transform.position = PickPosition();
		}

		int frame = Mathf.FloorToInt((now - sparkle.startedAt) / Mathf.Max(0.01f, frameSeconds));
		if (frame < 0 || frame >= sparkle.sequence.Length)
		{
			sparkle.renderer.enabled = false;
			return;
		}

		sparkle.renderer.sprite = s_frames[sparkle.sequence[frame]];
		sparkle.renderer.enabled = true;
	}

	private static bool EnsureResources()
	{
		if (!s_resourcesLoaded)
		{
			s_resourcesLoaded = true;
			Sprite[] loaded = Resources.LoadAll<Sprite>(SpriteFolder);
			System.Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
			s_frames = loaded;
			s_material = Resources.Load<Material>(MaterialPath);
		}

		if (s_frames != null && s_frames.Length >= 4)
		{
			return true;
		}

		Debug.LogWarning($"[InteractSparkle] Resources/{SpriteFolder}에서 반짝임 그림 4장을 찾지 못했습니다. 메뉴 Corgi/Setup Interact Sparkle을 실행하세요.");
		return false;
	}

	/// <summary>같은 오브젝트의 콜라이더(없으면 오브젝트 위치 주변 1칸)에서 반짝임이 나타날 범위를 정한다.</summary>
	private void ComputeArea()
	{
		Collider2D col = GetComponent<Collider2D>();
		if (col != null && col.bounds.size.sqrMagnitude > 0f)
		{
			Bounds bounds = col.bounds;
			_areaCenter = bounds.center;
			_areaHalfSize = new Vector2(bounds.extents.x, bounds.extents.y);
		}
		else
		{
			_areaCenter = transform.position;
			_areaHalfSize = new Vector2(0.5f, 0.5f);
		}

		_areaHalfSize.x = Mathf.Min(_areaHalfSize.x * areaFraction, maxHalfExtent);
		_areaHalfSize.y = Mathf.Min(_areaHalfSize.y * areaFraction, maxHalfExtent);
	}

	private void BuildSparkles()
	{
		int count = Mathf.Max(1, sparkleCount);
		_sparkles = new Sparkle[count];

		// 오브젝트의 크기와 회전이 도트에 번지지 않도록 자식의 월드 크기는 1, 회전은 0으로 맞춘다.
		Vector3 lossy = transform.lossyScale;
		Vector3 counterScale = new Vector3(
			1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.x)),
			1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.y)),
			1f);

		float spacing = cycleSeconds / count;
		for (int i = 0; i < count; i++)
		{
			GameObject go = new GameObject($"InteractSparkle_{i}");
			go.transform.SetParent(transform, false);
			go.transform.localScale = counterScale;
			go.transform.rotation = Quaternion.identity;

			SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
			if (s_material != null)
			{
				renderer.sharedMaterial = s_material;
			}

			renderer.sortingOrder = sortingOrder;
			renderer.enabled = false;

			// 첫 반짝임이 곧바로 보이도록 시작 시각을 조금씩 어긋나게 둔다.
			_sparkles[i] = new Sparkle
			{
				transform = go.transform,
				renderer = renderer,
				sequence = i == 0 ? BigSequence : SmallSequence,
				nextAt = Time.time + 0.15f + spacing * i + Random.Range(0f, spacing * 0.3f),
			};
		}
	}

	private Vector3 PickPosition()
	{
		float x = _areaCenter.x + Random.Range(-_areaHalfSize.x, _areaHalfSize.x);
		float y = _areaCenter.y + Random.Range(-_areaHalfSize.y, _areaHalfSize.y);
		return new Vector3(SnapToPixel(x), SnapToPixel(y), transform.position.z);
	}

	/// <summary>7x7(홀수) 도트의 한가운데 픽셀이 격자에 맞도록 칸의 절반만큼 어긋난 자리에 붙인다.</summary>
	private static float SnapToPixel(float value)
	{
		return (Mathf.Round(value * PixelsPerUnit - 0.5f) + 0.5f) / PixelsPerUnit;
	}
}
