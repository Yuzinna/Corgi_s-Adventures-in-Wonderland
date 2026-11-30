using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 왼쪽/오른쪽 키로 값을 바꾸는 버튼(설정 창의 전체 화면, 해상도, 탭). 누르면(클릭, Enter) 다음 값.
/// 왼쪽/오른쪽은 다른 칸으로 옮겨 가지 않고 <see cref="Cycled"/>로 알린다. 위/아래는 보통 버튼처럼 옮겨 간다.
/// </summary>
public class TitleCycleButton : Button
{
	/// <summary>-1(왼쪽) 또는 +1(오른쪽, 누름).</summary>
	public event Action<int> Cycled;

	public override void OnMove(AxisEventData eventData)
	{
		if (eventData.moveDir == MoveDirection.Left || eventData.moveDir == MoveDirection.Right)
		{
			if (IsInteractable())
			{
				TitleSounds.PlayMove();
				Cycled?.Invoke(eventData.moveDir == MoveDirection.Left ? -1 : 1);
			}

			eventData.Use();
			return;
		}

		base.OnMove(eventData);
	}

	public override void OnPointerClick(PointerEventData eventData)
	{
		base.OnPointerClick(eventData);
		if (eventData.button == PointerEventData.InputButton.Left && IsInteractable())
		{
			Cycled?.Invoke(1);
		}
	}

	public override void OnSubmit(BaseEventData eventData)
	{
		base.OnSubmit(eventData);
		if (IsInteractable())
		{
			Cycled?.Invoke(1);
		}
	}
}
