using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대상(그림)이 위로 떠오르며 투명해지다 사라지고, 주위로 작은 별이 흩어진다. 대상을 정해 두면 끝날 때 대상을 끈다.
/// 잃어버린 주민이 마을로 돌아가는 장면처럼 "여기서 사라져 다른 곳으로 간다"를 보일 때 쓴다.
/// 시간은 Time.deltaTime이라 일시정지와 대화창이 열린 동안에는 멈춘다.
/// 별 그림은 조사 표시와 같은 Assets/Resources/Effects/InteractSparkle을 쓴다(없으면 별 없이 사라지기만 한다).
/// </summary>
[AddComponentMenu("Corgi/Story/Vanish Step")]
public class VanishStep : StoryStep
{
	private const string SparkleFolder = "Effects/InteractSparkle";
	private const string SparkleMaterialPath = "Effects/SparkleUnlit";

	[Tooltip("사라질 대상(보통 그림 오브젝트). 비우면 이 이벤트 오브젝트의 그림을 투명하게만 만들고 끄지는 않는다.")]
	[SerializeField] private Transform target;

	[Tooltip("사라지는 데 걸리는 시간(초).")]
	[SerializeField, Min(0.05f)] private float seconds = 0.9f;

	[Tooltip("사라지는 동안 위로 떠오르는 높이(칸).")]
	[SerializeField] private float riseHeight = 1.25f;

	[Tooltip("흩어지는 별 개수. 0이면 별이 없다.")]
	[SerializeField, Range(0, 12)] private int sparkleCount = 6;

	[Tooltip("별이 흩어지는 거리(칸).")]
	[SerializeField] private float sparkleDistance = 1.1f;

	private static Sprite[] s_sparkleFrames;
	private static Material s_sparkleMaterial;

	public override IEnumerator Run(StoryContext context)
	{
		Transform subject = target != null ? target : context.Event.transform;
		SpriteRenderer[] renderers = subject.GetComponentsInChildren<SpriteRenderer>();
		Color[] baseColors = new Color[renderers.Length];
		int topOrder = 0;
		for (int i = 0; i < renderers.Length; i++)
		{
			baseColors[i] = renderers[i].color;
			topOrder = Mathf.Max(topOrder, renderers[i].sortingOrder);
		}

		Vector3 startLocal = subject.localPosition;
		Vector3 origin = subject.position;
		List<SpriteRenderer> sparkles = SpawnSparkles(context.Event.transform, origin, topOrder + 1);

		float elapsed = 0f;
		while (elapsed < seconds)
		{
			elapsed += Time.deltaTime;
			float k = Mathf.Clamp01(elapsed / seconds);
			float rise = 1f - (1f - k) * (1f - k);
			float alpha = 1f - k * k;

			subject.localPosition = startLocal + Vector3.up * (riseHeight * rise);
			for (int i = 0; i < renderers.Length; i++)
			{
				if (renderers[i] != null)
				{
					Color c = baseColors[i];
					c.a *= alpha;
					renderers[i].color = c;
				}
			}

			UpdateSparkles(sparkles, origin, rise, k);
			yield return null;
		}

		for (int i = 0; i < sparkles.Count; i++)
		{
			if (sparkles[i] != null)
			{
				Destroy(sparkles[i].gameObject);
			}
		}

		if (target != null)
		{
			target.gameObject.SetActive(false);
		}
	}

	// 별은 이벤트 오브젝트의 자식으로 만든다(도중에 방을 나가도 함께 정리된다).
	private List<SpriteRenderer> SpawnSparkles(Transform parent, Vector3 origin, int sortingOrder)
	{
		List<SpriteRenderer> list = new List<SpriteRenderer>(sparkleCount);
		if (sparkleCount <= 0 || !LoadSparkleResources())
		{
			return list;
		}

		for (int i = 0; i < sparkleCount; i++)
		{
			GameObject go = new GameObject("VanishSparkle");
			go.transform.SetParent(parent, false);
			go.transform.position = origin;
			SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
			renderer.sprite = s_sparkleFrames[s_sparkleFrames.Length - 1];
			renderer.sortingOrder = sortingOrder;
			if (s_sparkleMaterial != null)
			{
				renderer.sharedMaterial = s_sparkleMaterial;
			}

			list.Add(renderer);
		}

		return list;
	}

	private void UpdateSparkles(List<SpriteRenderer> sparkles, Vector3 origin, float spread, float k)
	{
		int count = sparkles.Count;
		for (int i = 0; i < count; i++)
		{
			SpriteRenderer renderer = sparkles[i];
			if (renderer == null)
			{
				continue;
			}

			float angle = (i + 0.5f) / count * Mathf.PI * 2f;
			Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.6f, 0f) * (sparkleDistance * spread);
			renderer.transform.position = origin + offset;

			// 큰 별에서 작은 별로 줄어들며 사라진다.
			int frame = Mathf.Clamp(Mathf.RoundToInt((1f - k) * (s_sparkleFrames.Length - 1)), 0, s_sparkleFrames.Length - 1);
			renderer.sprite = s_sparkleFrames[frame];
			Color c = renderer.color;
			c.a = 1f - k;
			renderer.color = c;
		}
	}

	private static bool LoadSparkleResources()
	{
		if (s_sparkleFrames == null)
		{
			Sprite[] loaded = Resources.LoadAll<Sprite>(SparkleFolder);
			System.Array.Sort(loaded, (a, b) => string.CompareOrdinal(a.name, b.name));
			s_sparkleFrames = loaded;
			s_sparkleMaterial = Resources.Load<Material>(SparkleMaterialPath);
		}

		return s_sparkleFrames.Length > 0;
	}
}
