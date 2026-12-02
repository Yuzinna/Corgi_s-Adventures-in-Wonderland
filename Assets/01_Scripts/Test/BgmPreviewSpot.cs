using UnityEngine;

/// <summary>
/// 시험 방(World/_Test/Test_Sounds, progress.md 3-97장)의 배경음 스피커. E를 누르면 지금 배경음을 이 곡으로 바꿔 들려준다(BgmManager.PlayTemporaryBgm, 1초 크로스페이드).
/// 다른 방으로 가거나 방을 다시 불러오면 원래 곡으로 돌아온다. 실제 방에는 놓지 않는다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BgmPreviewSpot : MonoBehaviour, IInteractable
{
	[SerializeField] private AudioClip clip;

	[Range(0f, 1f)]
	[SerializeField] private float volume = 0.8f;

	private void Awake()
	{
		InteractSparkle.AttachTo(gameObject);
	}

	public void Interact(PlayerLogic player)
	{
		if (clip != null && BgmManager.Instance != null)
		{
			BgmManager.Instance.PlayTemporaryBgm(clip, volume, 1f);
		}
	}
}
