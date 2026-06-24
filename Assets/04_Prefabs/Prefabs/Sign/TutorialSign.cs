using UnityEngine;
using System.Collections;

public class TutorialSign : MonoBehaviour
{
	// 💡 GameObject 대신 Canvas Group 컴포넌트를 인스펙터에서 등록합니다.
	[SerializeField] private CanvasGroup tutorialCanvasGroup;
	[SerializeField] private float fadeSpeed = 3f; // 페이드 속도 (클수록 빠름)

	private int playerLayer;
	private Coroutine fadeCoroutine;

	private void Start()
	{
		playerLayer = LayerMask.NameToLayer("Player");

		// 게임 시작 시 처음에는 완전히 투명하게(0) 만들어 둡니다.
		if (tutorialCanvasGroup != null)
		{
			tutorialCanvasGroup.alpha = 0f;
		}
	}

	private void OnTriggerEnter2D(Collider2D collision)
	{
		if (collision.gameObject.layer == playerLayer)
		{
			// 💡 플레이어가 들어오면 알파값을 1(불투명)로 올리는 페이드 시작
			StartFade(1f);
		}
	}

	private void OnTriggerExit2D(Collider2D collision)
	{
		if (collision.gameObject.layer == playerLayer)
		{
			// 💡 플레이어가 나가면 알파값을 0(투명)으로 내리는 페이드 시작
			StartFade(0f);
		}
	}

	// 페이드 코루틴을 안전하게 관리하는 함수
	private void StartFade(float targetAlpha)
	{
		// 이미 페이드가 진행 중이었다면 멈춰서 연출이 꼬이지 않게 방지합니다.
		if (fadeCoroutine != null)
		{
			StopCoroutine(fadeCoroutine);
		}

		// 새로운 페이드 연출 시작
		fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha));
	}

	// 💡 실시간으로 알파값을 변하게 하는 핵심 로직 (코루틴)
	private IEnumerator FadeRoutine(float targetAlpha)
	{
		while (!Mathf.Approximately(tutorialCanvasGroup.alpha, targetAlpha))
		{
			// MoveTowards를 이용해 현재 알파값에서 목표 알파값까지 매 프레임 부드럽게 이동시킵니다.
			tutorialCanvasGroup.alpha = Mathf.MoveTowards(
				tutorialCanvasGroup.alpha,
				targetAlpha,
				fadeSpeed * Time.deltaTime
			);

			// 다음 프레임까지 대기
			yield return null;
		}

		// 확실하게 목표 수치로 고정
		tutorialCanvasGroup.alpha = targetAlpha;
	}
}