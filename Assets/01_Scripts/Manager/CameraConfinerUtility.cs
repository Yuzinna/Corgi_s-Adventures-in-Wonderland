using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// 시네머신 카메라의 줌(Orthographic Size)을 방 경계(Confiner2D) 안에 맞추는 공용 계산.
/// 플레이어 생성 직후의 줌인과 죽은 뒤 재시작 줌이 같은 코드를 각자 복사해 쓰던 것을 모았다.
/// </summary>
public static class CameraConfinerUtility
{
	private const float BoundaryPadding = 0.02f;

	/// <summary>요청한 줌 크기가 경계 안에 들어가도록 줄인다. 경계가 없거나 요청 값이 0 이하면 요청 값 그대로.</summary>
	public static float ClampOrthographicSize(float requestedSize, CinemachineConfiner2D confiner)
	{
		if (confiner == null || confiner.BoundingShape2D == null || requestedSize <= 0f)
		{
			return requestedSize;
		}

		Bounds bounds = confiner.BoundingShape2D.bounds;
		float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
		float maxFromHeight = Mathf.Max(0.5f, bounds.extents.y - BoundaryPadding);
		float maxFromWidth = Mathf.Max(0.5f, (bounds.extents.x - BoundaryPadding) / aspect);
		return Mathf.Min(requestedSize, maxFromHeight, maxFromWidth);
	}

	/// <summary>
	/// 줌 크기를 바꾸고 Confiner2D의 렌즈 캐시를 갱신한다. Confiner2D는 렌즈가 바뀌어도 캐시를 스스로 다시 만들지 않아서,
	/// 줌을 단계별로 바꾸는 동안에는 매 단계마다 이 갱신이 필요하다(아니면 옛 줌 기준으로 계속 가둔다).
	/// </summary>
	public static void SetOrthographicSize(CinemachineCamera virtualCam, CinemachineConfiner2D confiner, float orthographicSize)
	{
		if (virtualCam == null)
		{
			return;
		}

		if (!Mathf.Approximately(virtualCam.Lens.OrthographicSize, orthographicSize))
		{
			virtualCam.Lens.OrthographicSize = orthographicSize;
		}

		confiner?.InvalidateLensCache();
	}
}
