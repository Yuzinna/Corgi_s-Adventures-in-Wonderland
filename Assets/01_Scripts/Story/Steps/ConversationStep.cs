using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 여러 사람이 차례로 말하는 대화(DialogueStep 여러 개를 하나로). 차례마다 이름표와 대사가 바뀌고 E로 넘긴다.
/// 카메라 비추기를 켜면 대화 동안 카메라가 말하는 사람들(차례의 who를 모두 합친 그림 범위)을 비추고, 대화가 끝나면 코기에게 돌아온다
/// (<see cref="CameraFocusShot.BeginHold"/>. 화면 크기는 그대로). 대화창은 말하는 사람(who, 비우면 첫 사람)을 가리지 않는 쪽(위/아래)에 뜬다.
/// 허브 전체에 색이 돌아온 뒤 마을 사람들과의 마지막 인사에 쓴다(progress.md 3-84장).
/// </summary>
[AddComponentMenu("Corgi/Story/Conversation Step")]
public class ConversationStep : StoryStep
{
	/// <summary>다른 카메라 연출이 끝나기를 기다리는 가장 긴 시간(초). 넘으면 카메라 없이 대화만 한다.</summary>
	private const float CameraRetrySeconds = 3f;

	[Serializable]
	public class Turn
	{
		[Tooltip("이름표에 보일 이름. 비우면 이름표 없이 나온다(설명 문장).")]
		public string speaker;

		[Tooltip("말하는 사람(오브젝트). 카메라가 비출 범위와 대화창 위치를 정한다. 비워도 된다.")]
		public Transform who;

		[Tooltip("E로 한 줄씩 넘기는 대사.")]
		[TextArea(1, 3)]
		public string[] lines;
	}

	[Tooltip("켜면 대화 동안 카메라가 말하는 사람들을 비추고, 끝나면 돌아온다.")]
	[SerializeField] private bool focusCamera = true;

	[Tooltip("차례대로 나오는 대사.")]
	[SerializeField] private Turn[] turns;

	public override IEnumerator Run(StoryContext context)
	{
		if (turns == null || turns.Length == 0)
		{
			yield break;
		}

		CameraFocusShot shot = null;
		if (focusCamera && CameraFocusShot.TryGetRendererBounds(Speakers(), out Bounds bounds))
		{
			CameraFocusShot.Settings settings = CameraFocusShot.Settings.Default;
			settings.MoveSeconds = 1f;
			settings.ReturnSeconds = 1f;
			settings.MinOrthographicSize = Camera.main != null ? Camera.main.orthographicSize : settings.MinOrthographicSize;

			// 앞 연출의 카메라가 아직 돌아오는 중이면(지역 색 연출 바로 뒤의 대화 등) 잠깐 기다렸다가 다시 시도한다.
			bool arrived = false;
			float waited = 0f;
			while (true)
			{
				shot = CameraFocusShot.BeginHold(this, bounds, context.Player, () => arrived = true, settings);
				if (shot != null || waited >= CameraRetrySeconds)
				{
					break;
				}

				waited += Time.unscaledDeltaTime;
				yield return null;
			}

			while (shot != null && !arrived)
			{
				yield return null;
			}
		}

		Transform fallback = FirstSpeaker();
		for (int i = 0; i < turns.Length; i++)
		{
			Turn turn = turns[i];
			if (turn == null)
			{
				continue;
			}

			bool closed = false;
			DialogueBox.Show(turn.lines, () => closed = true, context.Player,
				string.IsNullOrWhiteSpace(turn.speaker) ? null : turn.speaker,
				turn.who != null ? turn.who : fallback);

			// 열리지 못했으면(대사가 비었거나 이미 다른 대화 중) 다음 차례로 간다.
			while (!closed && DialogueBox.IsOpen)
			{
				yield return null;
			}
		}

		if (shot != null)
		{
			shot.Release();
			while (shot != null)
			{
				yield return null;
			}
		}
	}

	private IEnumerable<Transform> Speakers()
	{
		for (int i = 0; i < turns.Length; i++)
		{
			if (turns[i] != null && turns[i].who != null)
			{
				yield return turns[i].who;
			}
		}
	}

	private Transform FirstSpeaker()
	{
		foreach (Transform who in Speakers())
		{
			return who;
		}

		return null;
	}
}
