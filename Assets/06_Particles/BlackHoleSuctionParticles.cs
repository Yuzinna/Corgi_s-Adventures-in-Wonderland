using UnityEngine;

[DisallowMultipleComponent]
public class BlackHoleSuctionParticles : MonoBehaviour
{
	[Header("흡입 범위")]
	[SerializeField, Min(0.1f)] private float outerRadius = 0.85f;
	[SerializeField, Min(0f)] private float coreRadius = 0.04f;
	[SerializeField, Range(0.2f, 1f)] private float verticalScale = 0.72f;

	[Header("흡입 움직임")]
	[SerializeField, Min(0.1f)] private float particleLifetime = 1.15f;
	[SerializeField, Min(0f)] private float revolutions = 1.4f;
	[SerializeField, Min(1f)] private float emissionRate = 34f;
	[SerializeField, Range(8, 256)] private int maxParticles = 96;

	[Header("표현")]
	[SerializeField] private Material particleMaterial;
	[SerializeField] private Color outerColor = new(0.2f, 0.95f, 1f, 0.9f);
	[SerializeField] private Color innerColor = new(0.65f, 0.2f, 1f, 0.75f);
	[SerializeField, Min(0.005f)] private float particleSize = 0.075f;
	[SerializeField] private int sortingOrder = 2;

	private ParticleSystem _particleSystem;
	private ParticleSystem.Particle[] _particles;
	private SwitchLogic _switchLogic;
	private float _emissionAccumulator;
	private bool _wasPlaybackAllowed;

	private void Awake()
	{
		_switchLogic = GetComponentInParent<SwitchLogic>();
		EnsureParticleSystem();
		ConfigureParticleSystem();
	}

	private void OnEnable()
	{
		if (_particleSystem == null)
		{
			EnsureParticleSystem();
			ConfigureParticleSystem();
		}

		_wasPlaybackAllowed = false;
		UpdatePlaybackState();
	}

	private void OnDisable()
	{
		if (_particleSystem != null)
		{
			_particleSystem.Clear();
		}
		_emissionAccumulator = 0f;
	}

	private void Update()
	{
		if (_particleSystem == null)
		{
			return;
		}

		if (!UpdatePlaybackState())
		{
			return;
		}

		EmitParticles(Time.deltaTime);
		AnimateParticles();
	}

	private bool UpdatePlaybackState()
	{
		bool playbackAllowed = _switchLogic == null || !_switchLogic.IsOn;
		if (playbackAllowed == _wasPlaybackAllowed)
		{
			return playbackAllowed;
		}

		_wasPlaybackAllowed = playbackAllowed;
		_emissionAccumulator = 0f;

		if (playbackAllowed)
		{
			_particleSystem.Play();
		}
		else
		{
			// ON은 구멍이 막힌 상태이므로 남아 있는 흡입 입자와 잔상도 제거합니다.
			_particleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		}

		return playbackAllowed;
	}

	private void EnsureParticleSystem()
	{
		_particleSystem = GetComponent<ParticleSystem>();
		if (_particleSystem == null)
		{
			_particleSystem = gameObject.AddComponent<ParticleSystem>();
		}
	}

	private void ConfigureParticleSystem()
	{
		var main = _particleSystem.main;
		main.loop = false;
		main.playOnAwake = true;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.scalingMode = ParticleSystemScalingMode.Hierarchy;
		main.startSpeed = 0f;
		main.startLifetime = particleLifetime;
		main.startSize = particleSize;
		main.gravityModifier = 0f;
		main.maxParticles = maxParticles;

		var emission = _particleSystem.emission;
		emission.enabled = false;

		var shape = _particleSystem.shape;
		shape.enabled = false;

		var sizeOverLifetime = _particleSystem.sizeOverLifetime;
		sizeOverLifetime.enabled = true;
		sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
			1f,
			new AnimationCurve(
				new Keyframe(0f, 0.75f),
				new Keyframe(0.15f, 1f),
				new Keyframe(0.75f, 0.65f),
				new Keyframe(1f, 0.08f)));

		var trails = _particleSystem.trails;
		trails.enabled = true;
		trails.ratio = 0.72f;
		trails.lifetime = 0.22f;
		trails.dieWithParticles = true;
		trails.worldSpace = false;

		ParticleSystemRenderer particleRenderer = GetComponent<ParticleSystemRenderer>();
		if (particleMaterial != null)
		{
			particleRenderer.sharedMaterial = particleMaterial;
		}
		else
		{
			Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
			if (particleShader != null)
			{
				particleRenderer.sharedMaterial = new Material(particleShader);
			}
		}

		particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
		particleRenderer.alignment = ParticleSystemRenderSpace.View;
		particleRenderer.sortingOrder = sortingOrder;
		particleRenderer.minParticleSize = 0f;
		particleRenderer.maxParticleSize = 0.2f;
		if (particleRenderer.trailMaterial == null)
		{
			particleRenderer.trailMaterial = particleRenderer.sharedMaterial;
		}

		_particles = new ParticleSystem.Particle[Mathf.Max(8, maxParticles)];
	}

	private void EmitParticles(float deltaTime)
	{
		_emissionAccumulator += Mathf.Max(1f, emissionRate) * Mathf.Max(0f, deltaTime);
		int emitCount = Mathf.Min(Mathf.FloorToInt(_emissionAccumulator), 8);
		_emissionAccumulator -= emitCount;

		for (int i = 0; i < emitCount; i++)
		{
			uint seed = (uint)Random.Range(1, int.MaxValue);
			float lifetimeVariation = Mathf.Lerp(0.82f, 1.18f, Hash01(seed ^ 0x9e3779b9u));
			float lifetime = Mathf.Max(0.1f, particleLifetime * lifetimeVariation);
			float sizeVariation = Mathf.Lerp(0.7f, 1.25f, Hash01(seed ^ 0x85ebca6bu));

			ParticleSystem.EmitParams emitParams = new()
			{
				randomSeed = seed,
				position = EvaluatePosition(seed, 0f),
				startLifetime = lifetime,
				startSize = particleSize * sizeVariation,
				startColor = EvaluateColor(seed, 0f)
			};
			_particleSystem.Emit(emitParams, 1);
		}
	}

	private void AnimateParticles()
	{
		int count = _particleSystem.GetParticles(_particles);
		for (int i = 0; i < count; i++)
		{
			ParticleSystem.Particle particle = _particles[i];
			float progress = particle.startLifetime <= 0f
				? 1f
				: Mathf.Clamp01(1f - particle.remainingLifetime / particle.startLifetime);

			particle.position = EvaluatePosition(particle.randomSeed, progress);
			particle.startColor = EvaluateColor(particle.randomSeed, progress);
			particle.rotation = -EvaluateAngle(particle.randomSeed, progress) * Mathf.Rad2Deg;
			_particles[i] = particle;
		}

		_particleSystem.SetParticles(_particles, count);
	}

	private Vector3 EvaluatePosition(uint seed, float progress)
	{
		float easedProgress = progress * progress * (3f - 2f * progress);
		float radialVariation = Mathf.Lerp(0.82f, 1.08f, Hash01(seed ^ 0xc2b2ae35u));
		float radius = Mathf.Lerp(outerRadius * radialVariation, coreRadius, easedProgress);
		float angle = EvaluateAngle(seed, progress);

		return new Vector3(
			Mathf.Cos(angle) * radius,
			Mathf.Sin(angle) * radius * verticalScale,
			0f);
	}

	private float EvaluateAngle(uint seed, float progress)
	{
		float initialAngle = Hash01(seed) * Mathf.PI * 2f;
		float direction = Hash01(seed ^ 0x27d4eb2du) > 0.18f ? 1f : -1f;
		return initialAngle + direction * progress * revolutions * Mathf.PI * 2f;
	}

	private Color EvaluateColor(uint seed, float progress)
	{
		float colorMix = Mathf.Repeat(Hash01(seed ^ 0x165667b1u) + progress * 0.45f, 1f);
		Color color = Color.Lerp(outerColor, innerColor, colorMix);
		float fadeIn = Mathf.Clamp01(progress / 0.08f);
		float fadeOut = Mathf.Clamp01((1f - progress) / 0.2f);
		color.a *= fadeIn * fadeOut;
		return color;
	}

	private static float Hash01(uint value)
	{
		value ^= value >> 16;
		value *= 0x7feb352du;
		value ^= value >> 15;
		value *= 0x846ca68bu;
		value ^= value >> 16;
		return (value & 0x00ffffffu) / 16777215f;
	}
}
