/// <summary>
/// 레이저(빛줄기, <see cref="Laser"/>)가 닿으면 반응하는 대상. 빔이 이 대상의 콜라이더(또는 그 자식 콜라이더)에 닿기 시작하면 SetLaserPower(true),
/// 빔이 떨어지거나 꺼지면 SetLaserPower(false)가 한 번씩 온다. 빔 여러 개가 같은 대상에 닿을 수 있으므로 켜짐/꺼짐을 짝으로 센다.
/// 구현: 옛 반중력 스위치(<see cref="SwitchLogic"/>, Last/ 맵), 빛 받이(<see cref="LaserReceiver"/>), 봉화(<see cref="Beacon"/>).
/// 레이저가 맞히려면 콜라이더가 레이저가 보는 레이어(Ground, Mirror, Interactable, Portal, Pushable)에 있어야 한다.
/// </summary>
public interface ILaserTarget
{
	/// <summary>빔이 닿기 시작했다(true) / 떨어졌다(false).</summary>
	void SetLaserPower(bool powerOn);
}
