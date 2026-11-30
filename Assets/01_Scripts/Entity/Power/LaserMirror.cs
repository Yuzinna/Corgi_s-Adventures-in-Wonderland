using UnityEngine;

/// <summary>
/// 빛줄기(<see cref="Laser"/>)를 직각으로 꺾는 양면 거울. 탐험형 방(RoomInfo가 있는 방)에서만 쓴다.
/// 이 오브젝트나 자식의 콜라이더에 빛줄기가 닿으면, 오브젝트 가운데를 지나는 대각선에서 꺾인다(빛줄기가 대각선까지 들어간다).
/// - '/'(<see cref="IsSlash"/>): 오른쪽으로 오던 빛은 위로, 위로 오던 빛은 오른쪽으로, 왼쪽은 아래로, 아래는 왼쪽으로.
/// - '\': 오른쪽은 아래로, 아래는 오른쪽으로, 왼쪽은 위로, 위는 왼쪽으로.
/// 양면이라 어느 쪽에서 와도 꺾인다. 빛줄기가 대각선과 <see cref="halfSize"/> 밖에서 만나면(거울 가장자리) 단단한 것처럼 멈춘다.
///
/// 쓰는 곳: 회전 거울(<see cref="RotatingMirror"/>, E·불꽃·전원으로 돈다)과 거울 상자(Puzzle/LightBeam/MirrorCube_*, 밀어서 자리를 정한다).
/// Last/ 맵의 옛 거울은 이 컴포넌트가 아니라 "Mirror" 태그와 <see cref="MirrorLogic"/>을 쓴다.
/// </summary>
public class LaserMirror : MonoBehaviour
{
	[Tooltip("켜면 '/' 모양(오른쪽으로 오던 빛이 위로 꺾임), 끄면 '\\' 모양(아래로 꺾임).")]
	[SerializeField] private bool slash = true;

	[Tooltip("대각선의 반 길이(칸). 빛줄기가 이 안에서 대각선과 만나야 꺾이고, 밖이면 멈춘다.")]
	[SerializeField, Range(0.1f, 0.5f)] private float halfSize = 0.45f;

	/// <summary>'/' 모양인지('\'이면 false). 회전 거울이 바꾼다.</summary>
	public bool IsSlash
	{
		get => slash;
		set => slash = value;
	}

	/// <summary>대각선이 지나는 가운데(오브젝트 위치).</summary>
	public Vector2 Center => transform.position;

	/// <summary>
	/// origin에서 direction으로 가는 빛줄기가 대각선에서 꺾이는 점과 꺾인 방향을 구한다. 방향은 가로·세로로 맞춘다.
	/// 대각선을 거울 안에서 만나지 못하면(가장자리) false.
	/// </summary>
	public bool TryReflect(Vector2 origin, Vector2 direction, out Vector2 point, out Vector2 reflected)
	{
		bool horizontal = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y);
		Vector2 dir = horizontal ? new Vector2(Mathf.Sign(direction.x), 0f) : new Vector2(0f, Mathf.Sign(direction.y));
		Vector2 center = Center;
		float sign = slash ? 1f : -1f;

		// '/'는 (x - cx) = (y - cy), '\'는 (x - cx) = -(y - cy).
		float offset = horizontal ? origin.y - center.y : origin.x - center.x;
		point = horizontal
			? new Vector2(center.x + sign * offset, origin.y)
			: new Vector2(origin.x, center.y + sign * offset);
		reflected = slash ? new Vector2(dir.y, dir.x) : new Vector2(-dir.y, -dir.x);
		return Mathf.Abs(offset) <= halfSize && Vector2.Dot(point - origin, dir) > 0f;
	}

	private void OnDrawGizmos()
	{
		Gizmos.color = new Color(0.85f, 0.95f, 1f, 0.9f);
		Vector3 c = transform.position;
		Vector3 d = slash ? new Vector3(halfSize, halfSize, 0f) : new Vector3(halfSize, -halfSize, 0f);
		Gizmos.DrawLine(c - d, c + d);
	}
}
