using System.Collections.Generic;
using UnityEngine;

public class MainMenuCorgiFlyerSystem : MonoBehaviour
{
	[System.Serializable]
	private class LauncherPoint
	{
		[Tooltip("Spawn position in viewport space. 0~1 is inside the screen; values like -0.1 or 1.1 spawn outside the screen.")]
		public Vector2 viewportPosition = new Vector2(-0.1f, 0.5f);

		[Tooltip("Launch angle. 0 = right, 90 = up, 180 = left.")]
		public float angle = 0f;

		[Tooltip("Random angle variation applied each time this launcher fires.")]
		public float angleSpread = 8f;
	}

	[Header("Corgi Sprite Variants")]
	[Tooltip("Each sprite is treated as a single flying corgi variant. This is not an animation frame list.")]
	[SerializeField] private Sprite[] corgiSprites;

	[Header("Launcher Settings")]
	[SerializeField] private LauncherPoint[] launchers;
	[SerializeField] private float spawnIntervalMin = 0.75f;
	[SerializeField] private float spawnIntervalMax = 1.8f;

	[Header("Movement Settings")]
	[SerializeField] private float speedMin = 2.4f;
	[SerializeField] private float speedMax = 5.2f;
	[SerializeField] private float scaleMin = 0.75f;
	[SerializeField] private float scaleMax = 1.25f;
	[SerializeField] private float angularSpeedMin = -80f;
	[SerializeField] private float angularSpeedMax = 80f;
	[SerializeField] private float lifeTime = 8f;

	[Header("Color Variation")]
	[Range(0f, 1f)]
	[SerializeField] private float grayscaleChance = 0.55f;
	[SerializeField] private Color coloredTint = Color.white;
	[SerializeField] private Color grayscaleTint = new Color(0.42f, 0.42f, 0.42f, 0.92f);

	[Header("Rendering")]
	[SerializeField] private string sortingLayerName = "Default";
	[SerializeField] private int sortingOrder = 50;

	private readonly List<FlyingCorgi> activeCorgis = new List<FlyingCorgi>();
	private Camera targetCamera;
	private float nextSpawnTime;

	private void Awake()
	{
		targetCamera = Camera.main;

		if (launchers == null || launchers.Length == 0)
		{
			launchers = CreateDefaultLaunchers();
		}
	}

	private void OnEnable()
	{
		ScheduleNextSpawn(0.1f, 0.4f);
	}

	private void Update()
	{
		if (targetCamera == null)
		{
			targetCamera = Camera.main;
		}

		if (targetCamera != null && Time.unscaledTime >= nextSpawnTime)
		{
			SpawnCorgi();
			ScheduleNextSpawn(spawnIntervalMin, spawnIntervalMax);
		}

		float deltaTime = Time.unscaledDeltaTime;
		for (int i = activeCorgis.Count - 1; i >= 0; i--)
		{
			if (activeCorgis[i] == null || !activeCorgis[i].Tick(deltaTime))
			{
				if (activeCorgis[i] != null)
				{
					Destroy(activeCorgis[i].GameObject);
				}

				activeCorgis.RemoveAt(i);
			}
		}
	}

	private void SpawnCorgi()
	{
		if (targetCamera == null || corgiSprites == null || corgiSprites.Length == 0 || launchers == null || launchers.Length == 0)
		{
			return;
		}

		LauncherPoint launcher = launchers[Random.Range(0, launchers.Length)];
		float zDistance = Mathf.Abs(targetCamera.transform.position.z);
		Vector3 spawnPosition = targetCamera.ViewportToWorldPoint(new Vector3(launcher.viewportPosition.x, launcher.viewportPosition.y, zDistance));
		spawnPosition.z = 0f;

		float angle = launcher.angle + Random.Range(-launcher.angleSpread, launcher.angleSpread);
		Vector2 direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)).normalized;
		float speed = Random.Range(speedMin, speedMax);

		GameObject corgiObject = new GameObject("MenuFlyingCorgi");
		corgiObject.transform.SetParent(transform);
		corgiObject.transform.position = spawnPosition;
		corgiObject.transform.rotation = Quaternion.Euler(0f, 0f, angle);

		float scale = Random.Range(scaleMin, scaleMax);
		corgiObject.transform.localScale = new Vector3(scale, scale, 1f);

		SpriteRenderer spriteRenderer = corgiObject.AddComponent<SpriteRenderer>();
		spriteRenderer.sprite = corgiSprites[Random.Range(0, corgiSprites.Length)];
		spriteRenderer.sortingLayerName = sortingLayerName;
		spriteRenderer.sortingOrder = sortingOrder;
		spriteRenderer.color = Random.value < grayscaleChance ? grayscaleTint : coloredTint;
		spriteRenderer.flipX = direction.x < 0f;

		activeCorgis.Add(new FlyingCorgi(corgiObject, direction * speed, Random.Range(angularSpeedMin, angularSpeedMax), lifeTime));
	}

	private void ScheduleNextSpawn(float min, float max)
	{
		nextSpawnTime = Time.unscaledTime + Random.Range(min, Mathf.Max(min, max));
	}

	private LauncherPoint[] CreateDefaultLaunchers()
	{
		return new[]
		{
			new LauncherPoint { viewportPosition = new Vector2(-0.12f, 0.22f), angle = 15f, angleSpread = 10f },
			new LauncherPoint { viewportPosition = new Vector2(-0.12f, 0.62f), angle = -8f, angleSpread = 8f },
			new LauncherPoint { viewportPosition = new Vector2(1.12f, 0.35f), angle = 172f, angleSpread = 10f },
			new LauncherPoint { viewportPosition = new Vector2(1.12f, 0.78f), angle = 193f, angleSpread = 8f },
			new LauncherPoint { viewportPosition = new Vector2(0.18f, -0.12f), angle = 62f, angleSpread = 12f },
			new LauncherPoint { viewportPosition = new Vector2(0.78f, 1.12f), angle = 238f, angleSpread = 12f },
		};
	}

	private class FlyingCorgi
	{
		private readonly GameObject gameObject;
		private readonly Vector3 velocity;
		private readonly float angularSpeed;
		private readonly float lifeTime;
		private float age;

		public GameObject GameObject => gameObject;

		public FlyingCorgi(GameObject gameObject, Vector3 velocity, float angularSpeed, float lifeTime)
		{
			this.gameObject = gameObject;
			this.velocity = velocity;
			this.angularSpeed = angularSpeed;
			this.lifeTime = lifeTime;
		}

		public bool Tick(float deltaTime)
		{
			age += deltaTime;
			if (age >= lifeTime)
			{
				return false;
			}

			gameObject.transform.position += velocity * deltaTime;
			gameObject.transform.Rotate(0f, 0f, angularSpeed * deltaTime);
			return true;
		}
	}
}
