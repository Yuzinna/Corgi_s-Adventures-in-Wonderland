using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// 방 경계 안전장치. 플레이어가 카메라 경계(CinemachineConfiner2D의 Bounding Shape)에서 margin보다 더 멀리 벗어난 채
/// graceSeconds 넘게 머물면 죽은 것으로 처리해 그 방의 입구에서 부활시킨다.
/// 능력(거꾸로 발바닥)이나 버그로 맵 밖의 아무것도 없는 곳으로 나가 갇히거나 진행이 꼬이는 것을 막는다.
/// RoomInfo가 있으면 자동으로 붙는다(Guard Room Bounds). 카메라 경계가 없는 방에서는 아무 일도 하지 않는다.
/// 경계 밖에 숨겨진 방을 두려면 카메라 경계 안에 넣거나 margin을 키운다.
/// </summary>
public class RoomBoundsGuard : MonoBehaviour
{
	[Tooltip("카메라 경계에서 이만큼(칸) 벗어나는 것까지는 허용한다.")]
	[SerializeField] private float margin = 3f;

	[Tooltip("허용 범위 밖에 이 시간(초) 넘게 있으면 부활시킨다. 순간적으로 스치는 것은 봐준다.")]
	[SerializeField] private float graceSeconds = 2f;

	private Transform _player;
	private PlayerDeath _death;
	private Collider2D _bounds;
	private float _outside;
	private float _nextSearch;

	private void Update()
	{
		if (!Resolve())
		{
			return;
		}

		if (_death.IsDead)
		{
			_outside = 0f;
			return;
		}

		Bounds area = _bounds.bounds;
		area.Expand(margin * 2f);
		if (area.Contains(new Vector3(_player.position.x, _player.position.y, area.center.z)))
		{
			_outside = 0f;
			return;
		}

		_outside += Time.deltaTime;
		if (_outside >= graceSeconds)
		{
			_outside = 0f;
			_death.Die();
		}
	}

	/// <summary>플레이어와 카메라 경계를 찾는다. 늦게 생겨도 잡도록 몇 초마다 다시 찾는다.</summary>
	private bool Resolve()
	{
		if (_player != null && _death != null && _bounds != null)
		{
			return true;
		}

		if (Time.unscaledTime < _nextSearch)
		{
			return false;
		}

		_nextSearch = Time.unscaledTime + 1f;

		if (_player == null || _death == null)
		{
			GameObject player = GameObject.FindWithTag("Player");
			_player = player != null ? player.transform : null;
			_death = player != null ? player.GetComponent<PlayerDeath>() : null;
		}

		if (_bounds == null)
		{
			CinemachineConfiner2D confiner = FindFirstObjectByType<CinemachineConfiner2D>();
			_bounds = confiner != null ? confiner.BoundingShape2D : null;
		}

		return _player != null && _death != null && _bounds != null;
	}
}
