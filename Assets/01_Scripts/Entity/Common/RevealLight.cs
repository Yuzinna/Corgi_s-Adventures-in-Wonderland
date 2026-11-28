using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 횃불, 광석처럼 주변을 밝히는 빛을 "원래 색까지만 밝히는 빛"으로 맞춘다. 이 오브젝트와 자식의 Light2D(전역 조명 제외)에 적용한다.
///
/// - 겹침을 AlphaBlend로 바꾼다. 빛이 방 밝기(전역 조명, 먼저 그린 빛)에 더해지지 않고 이 빛의 색으로 옮겨 가므로,
///   빛이 여러 개 겹치거나 밝은 방에 있어도 색 x 세기를 넘지 않는다.
/// - 색 x 세기의 가장 큰 채널이 1을 넘으면 1이 되게 세기를 낮춘다. 흰색 x 1이면 빛의 중심에서 사물이 원래 색으로 보인다.
///
/// 프리팹 값은 이미 이렇게 맞춰 두었고, 이 컴포넌트는 씬에서 인스턴스의 색이나 세기를 덮어쓴 경우(기존 맵 등)를 막는 안전장치다.
/// 플레이 중에만 맞춘다(에디터에서 값을 바꾸면 씬에 덮어쓰기가 생기기 때문). 세기를 1보다 낮추는 것은 그대로 둔다(더 어두운 빛).
/// </summary>
[DisallowMultipleComponent]
public sealed class RevealLight : MonoBehaviour
{
	private void Awake()
	{
		foreach (var light in GetComponentsInChildren<Light2D>(true))
			Apply(light);
	}

	/// <summary>빛 하나를 원래 색까지만 밝히도록 맞춘다. 전역 조명은 건드리지 않는다.</summary>
	public static void Apply(Light2D light)
	{
		if (light == null || light.lightType == Light2D.LightType.Global)
			return;

		light.overlapOperation = Light2D.OverlapOperation.AlphaBlend;

		// URP는 색의 알파까지 세기에 곱한다(RendererLighting: intensity * color.a * color).
		Color c = light.color;
		float peak = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) * c.a * light.intensity;
		if (peak > 1f)
			light.intensity /= peak;
	}
}
