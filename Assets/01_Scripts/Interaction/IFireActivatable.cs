/// <summary>
/// 불꽃(SurfaceCrawler)이 닿으면 눌리는 장치가 구현하는 인터페이스.
/// 불꽃은 닿은 대상의 구체적인 종류(SwitchLogic, PowerSwitch 등)를 알 필요 없이 이 인터페이스만 본다.
/// 불꽃이 처음 닿는 순간 한 번 작동하고(토글), 벗어났다가 다시 닿으면 또 작동한다.
/// </summary>
public interface IFireActivatable
{
	/// <summary>불꽃으로 누를 수 있는 상태인지. false면 불꽃이 닿아도 아무 일도 일어나지 않는다(예: Floating 구멍).</summary>
	bool CanBeActivatedByFire { get; }

	/// <summary>불꽃이 닿았다. 플레이어가 E로 누른 것과 같은 효과를 낸다(플레이어 없이).</summary>
	void ActivateByFire();
}
