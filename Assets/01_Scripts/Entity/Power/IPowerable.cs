/// <summary>
/// 전원을 받는 장치(전기벽 등). PowerSwitch가 켜짐/꺼짐 신호를 보낸다.
/// </summary>
public interface IPowerable
{
	void SetPowered(bool powered);
}
