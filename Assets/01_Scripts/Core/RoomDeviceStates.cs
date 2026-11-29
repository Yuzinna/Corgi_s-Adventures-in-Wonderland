/// <summary>
/// 탐험형 방 장치(레버, 엘리베이터, 래치 수정)의 "처음 상태에서 바뀌었다"는 기억. 문으로 방을 나갈 때 기록하고 방에 들어올 때 읽는다.
/// 기록은 GameFlags에 키 "room:{씬}/{오브젝트 경로}#{장치 종류}"의 플래그로 남기므로 세이브 포인트에서 진행 플래그와 함께 저장된다.
/// 처음 상태로 돌아간 장치는 플래그를 지워서 저장 파일에 쌓이지 않는다. 장치 쪽 연결은 RoomDeviceMemory(기본 어셈블리)가 한다.
/// </summary>
public static class RoomDeviceStates
{
	public const string Prefix = "room:";

	/// <summary>기억 키. objectPath는 씬 루트부터 오브젝트까지의 이름 경로(같은 이름 형제는 [n]으로 구분)다.</summary>
	public static string Key(string sceneName, string objectPath, string deviceType)
	{
		return $"{Prefix}{sceneName}/{objectPath}#{deviceType}";
	}

	/// <summary>이 장치가 처음 상태에서 바뀐 채로 기억돼 있는지.</summary>
	public static bool IsChanged(string key)
	{
		return GameFlags.Has(key);
	}

	/// <summary>장치의 지금 상태를 기억한다. 처음 상태와 같으면 기억을 지운다.</summary>
	public static void Record(string key, bool changed)
	{
		if (changed)
		{
			GameFlags.Set(key);
		}
		else
		{
			GameFlags.Clear(key);
		}
	}

	/// <summary>키가 방 장치의 기억인지(플래그 목록에서 진행 플래그와 구분할 때).</summary>
	public static bool IsDeviceKey(string id)
	{
		return !string.IsNullOrEmpty(id) && id.StartsWith(Prefix, System.StringComparison.Ordinal);
	}
}
