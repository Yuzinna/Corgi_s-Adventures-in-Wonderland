using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인 메뉴의 배경 그림(progress.md 3-85장). 회색 세계를 바라보는 코기와, 세이브에서 되찾은 지역에 돌아온 색.
/// 배경 층(하늘, 먼 산, 언덕, 땅)은 셰이더 Corgi/UI/TitleColorReveal로 회색이 되고, 아래 원 안만 원래 색이다.
///   초원을 되찾았으면 언덕과 마을, 동굴은 동굴 산의 입구, 분홍 산맥은 분홍 산, 슬라임이 합류했으면 코기 둘레(게임 속 슬라임의 파란 원처럼).
///   세 곳을 모두 되찾고 허브에 색이 돌아왔으면(hub_color_restored) 큰 나무에서 색이 퍼져 화면 전체가 컬러가 된다.
/// 메뉴가 열리면 원이 하나씩 0에서 커진다(허브의 문 둘레 색, 3-84장과 같은 느낌). 주민(곰돌이, 손전등, 분홍 담요)은 그 지역을 되찾았으면 코기 옆에 앉아 있다.
/// 그림 한 칸은 캔버스 4단위다(1920 x 1080 캔버스에 640 x 270 그림). 원의 반지름은 그림 칸 단위다.
/// </summary>
public class TitleBackdrop : MonoBehaviour
{
	private const int CircleCount = 5;
	private const int Meadow = 0;
	private const int Cave = 1;
	private const int Pink = 2;
	private const int Corgi = 3;
	private const int Full = 4;

	private static readonly int GreyId = Shader.PropertyToID("_TitleGrey");
	private static readonly int PixelId = Shader.PropertyToID("_TitlePixel");
	private static readonly int EdgeStepsId = Shader.PropertyToID("_TitleEdgeSteps");
	private static readonly int[] RevealIds =
	{
		Shader.PropertyToID("_TitleReveal0"),
		Shader.PropertyToID("_TitleReveal1"),
		Shader.PropertyToID("_TitleReveal2"),
		Shader.PropertyToID("_TitleReveal3"),
		Shader.PropertyToID("_TitleReveal4"),
	};

	[Header("그림")]
	[Tooltip("640 x 270 그림 층들의 부모. 그림 한 칸 = 이 오브젝트 기준 4단위.")]
	[SerializeField] private RectTransform artRoot;

	[Tooltip("되찾지 않은 곳의 회색 정도(게임의 탐험형 방과 같은 0.9).")]
	[SerializeField, Range(0f, 1f)] private float grey = 0.9f;

	[Tooltip("원 가장자리의 부드러운 폭(그림 칸).")]
	[SerializeField, Min(0f)] private float edgeSoftness = 9f;

	[Tooltip("원 가장자리를 끊는 단계 수(게임의 번짐 테두리와 같은 3).")]
	[SerializeField, Min(0f)] private float edgeSteps = 3f;

	[Header("색이 돌아오는 자리(그림 층 안의 점)와 반지름(그림 칸)")]
	[SerializeField] private RectTransform meadowPoint;
	[SerializeField] private float meadowRadius = 96f;
	[SerializeField] private RectTransform cavePoint;
	[SerializeField] private float caveRadius = 72f;
	[SerializeField] private RectTransform pinkPoint;
	[SerializeField] private float pinkRadius = 112f;
	[SerializeField] private RectTransform corgiPoint;
	[SerializeField] private float corgiRadius = 26f;
	[Tooltip("세 곳을 모두 되찾았을 때 색이 퍼져 나오는 자리(큰 나무).")]
	[SerializeField] private RectTransform fullPoint;
	[SerializeField] private float fullRadius = 760f;

	[Header("등장인물")]
	[SerializeField] private GameObject slime;
	[SerializeField] private GameObject bear;
	[SerializeField] private GameObject flashlight;
	[SerializeField] private GameObject blanket;
	[Tooltip("숨 쉬듯 1칸씩 오르내리는 것(주민).")]
	[SerializeField] private RectTransform[] bobbers;

	[Header("움직임")]
	[SerializeField] private RawImage[] cloudLayers;
	[Tooltip("구름이 흐르는 빠르기(그림 폭에 대한 초당 비율).")]
	[SerializeField] private float[] cloudSpeeds = { 0.004f, 0.007f };
	[Tooltip("떠오르는 색 반짝임이 생기는 구역.")]
	[SerializeField] private RectTransform sparkleArea;
	[SerializeField] private Image[] sparkles;

	[Header("연출")]
	[SerializeField, Min(0f)] private float revealDelay = 0.7f;
	[SerializeField, Min(0.1f)] private float revealSeconds = 1.4f;
	[SerializeField, Min(0f)] private float revealStagger = 0.45f;
	[SerializeField, Min(0.1f)] private float fullRevealSeconds = 2.6f;

	private readonly float[] _targetRadius = new float[CircleCount];
	private readonly float[] _radius = new float[CircleCount];
	private RectTransform[] _points;
	private float _currentGrey;
	private Vector2[] _bobBase;
	private SparkleState[] _sparkleStates;
	private Coroutine _reveal;

	private struct SparkleState
	{
		public float Age;
		public float Life;
		public Vector2 Start;
		public float Sway;
		public float Rise;
	}

	private void Awake()
	{
		_points = new[] { meadowPoint, cavePoint, pinkPoint, corgiPoint, fullPoint };
		_currentGrey = grey;

		if (bobbers != null)
		{
			_bobBase = new Vector2[bobbers.Length];
			for (int i = 0; i < bobbers.Length; i++)
			{
				_bobBase[i] = bobbers[i] != null ? bobbers[i].anchoredPosition : Vector2.zero;
			}
		}

		if (sparkles != null)
		{
			_sparkleStates = new SparkleState[sparkles.Length];
			for (int i = 0; i < sparkles.Length; i++)
			{
				RespawnSparkle(i, Random.value);
			}
		}

		Push();
	}

	private void OnDestroy()
	{
		// 다른 씬에는 이 값들을 쓰는 셰이더가 없지만, 메뉴로 다시 올 때 앞의 원이 잠깐 보이지 않게 비운다.
		Shader.SetGlobalFloat(GreyId, 0f);
		for (int i = 0; i < CircleCount; i++)
		{
			Shader.SetGlobalVector(RevealIds[i], Vector4.zero);
		}
	}

	/// <summary>세이브 요약대로 원과 주민을 정하고 원이 커지는 연출을 시작한다. 세이브가 없으면 null.</summary>
	public void Apply(SaveSummary summary)
	{
		bool slimeJoined = summary != null && summary.SlimeJoined;
		bool meadow = summary != null && summary.MeadowRestored;
		bool cave = summary != null && summary.CaveRestored;
		bool pink = summary != null && summary.PinkMountainRestored;
		bool all = summary != null && summary.HubColorRestored;

		SetActive(slime, slimeJoined);
		SetActive(bear, meadow);
		SetActive(flashlight, cave);
		SetActive(blanket, pink);

		_targetRadius[Meadow] = meadow ? meadowRadius : 0f;
		_targetRadius[Cave] = cave ? caveRadius : 0f;
		_targetRadius[Pink] = pink ? pinkRadius : 0f;
		_targetRadius[Corgi] = slimeJoined ? corgiRadius : 0f;
		_targetRadius[Full] = all ? fullRadius : 0f;

		for (int i = 0; i < CircleCount; i++)
		{
			_radius[i] = 0f;
		}

		_currentGrey = grey;

		if (_reveal != null)
		{
			StopCoroutine(_reveal);
		}

		_reveal = StartCoroutine(Reveal(all));
	}

	private IEnumerator Reveal(bool all)
	{
		yield return WaitUnscaled(revealDelay);

		int[] order = { Corgi, Meadow, Cave, Pink };
		float delay = 0f;
		float longest = 0f;
		foreach (int index in order)
		{
			if (_targetRadius[index] <= 0f)
			{
				continue;
			}

			StartCoroutine(Grow(index, delay, revealSeconds));
			longest = delay + revealSeconds;
			delay += revealStagger;
		}

		if (!all)
		{
			yield break;
		}

		yield return WaitUnscaled(longest + 0.3f);
		yield return Grow(Full, 0f, fullRevealSeconds);

		// 화면이 다 덮였으니 회색을 끄고(가장자리가 남지 않게) 원은 그대로 둔다.
		_currentGrey = 0f;
		_reveal = null;
	}

	private IEnumerator Grow(int index, float delay, float seconds)
	{
		yield return WaitUnscaled(delay);

		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.unscaledDeltaTime;
			float t = Mathf.Clamp01(elapsed / seconds);
			float eased = 1f - (1f - t) * (1f - t) * (1f - t);
			_radius[index] = _targetRadius[index] * eased;
			yield return null;
		}

		_radius[index] = _targetRadius[index];
	}

	private static IEnumerator WaitUnscaled(float seconds)
	{
		float end = Time.unscaledTime + seconds;
		while (Time.unscaledTime < end)
		{
			yield return null;
		}
	}

	private void Update()
	{
		float time = Time.unscaledTime;

		if (cloudLayers != null)
		{
			for (int i = 0; i < cloudLayers.Length; i++)
			{
				RawImage layer = cloudLayers[i];
				if (layer == null)
				{
					continue;
				}

				float speed = cloudSpeeds != null && i < cloudSpeeds.Length ? cloudSpeeds[i] : 0.005f;
				Rect uv = layer.uvRect;
				uv.x = Mathf.Repeat(time * speed, 1f);
				layer.uvRect = uv;
			}
		}

		if (bobbers != null && _bobBase != null)
		{
			for (int i = 0; i < bobbers.Length; i++)
			{
				if (bobbers[i] == null)
				{
					continue;
				}

				// 1초에 한 번, 저마다 다른 박자로 1칸(4단위) 내려앉았다 올라온다.
				float phase = Mathf.Repeat(time * 0.8f + i * 0.37f, 1f);
				bobbers[i].anchoredPosition = _bobBase[i] + (phase < 0.5f ? Vector2.zero : Vector2.down * 4f);
			}
		}

		UpdateSparkles();
		Push();
	}

	private void UpdateSparkles()
	{
		if (sparkles == null || _sparkleStates == null || sparkleArea == null)
		{
			return;
		}

		float dt = Time.unscaledDeltaTime;
		for (int i = 0; i < sparkles.Length; i++)
		{
			Image sparkle = sparkles[i];
			if (sparkle == null)
			{
				continue;
			}

			SparkleState state = _sparkleStates[i];
			state.Age += dt;
			if (state.Age >= state.Life)
			{
				RespawnSparkle(i, 0f);
				continue;
			}

			float t = state.Age / state.Life;
			float x = state.Start.x + Mathf.Sin(state.Age * 1.7f + i) * state.Sway;
			float y = state.Start.y + state.Rise * t;
			sparkle.rectTransform.anchoredPosition = new Vector2(Mathf.Round(x / 4f) * 4f, Mathf.Round(y / 4f) * 4f);
			Color color = sparkle.color;
			color.a = Mathf.Sin(t * Mathf.PI);
			sparkle.color = color;
			_sparkleStates[i] = state;
		}
	}

	private void RespawnSparkle(int index, float startAge01)
	{
		if (sparkleArea == null || sparkles == null || sparkles[index] == null)
		{
			return;
		}

		Rect area = sparkleArea.rect;
		SparkleState state = new SparkleState
		{
			Life = Random.Range(3.5f, 6f),
			Start = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMin + area.height * 0.6f)),
			Sway = Random.Range(4f, 12f),
			Rise = Random.Range(60f, 140f),
		};
		state.Age = state.Life * startAge01;
		_sparkleStates[index] = state;
	}

	/// <summary>원과 회색 값을 셰이더 전역 값으로 넘긴다(화면 픽셀 단위).</summary>
	private void Push()
	{
		float artPixel = 4f * (artRoot != null ? Mathf.Abs(artRoot.lossyScale.x) : 1f);
		Shader.SetGlobalFloat(GreyId, _currentGrey);
		Shader.SetGlobalFloat(PixelId, artPixel);
		Shader.SetGlobalFloat(EdgeStepsId, edgeSteps);

		for (int i = 0; i < CircleCount; i++)
		{
			RectTransform point = _points != null ? _points[i] : null;
			if (point == null || _radius[i] <= 0.01f)
			{
				Shader.SetGlobalVector(RevealIds[i], Vector4.zero);
				continue;
			}

			// 오버레이 캔버스라 월드 좌표가 곧 화면 픽셀이다.
			Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, point.position);
			Shader.SetGlobalVector(RevealIds[i], new Vector4(screen.x, screen.y, _radius[i] * artPixel, edgeSoftness * artPixel));
		}
	}

	private static void SetActive(GameObject target, bool active)
	{
		if (target != null && target.activeSelf != active)
		{
			target.SetActive(active);
		}
	}
}
