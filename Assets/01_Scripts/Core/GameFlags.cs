using System;

/// <summary>
/// 진행 상태의 단일 진입점. 문 열림, 퍼즐 해결, 능력 획득 같은 모든 진행 정보를 여기에 기록한다.
/// ID 규칙은 {분류}_{대상}_{상태}다. 예: door_cave_gate_open, puzzle_map2-3_solved.
/// 실제 데이터는 <see cref="GameSession.Flags"/>에 있고 세이브 포인트에서만 디스크에 저장된다.
/// </summary>
public static class GameFlags
{
	public static event Action<string> OnChanged
	{
		add { GameSession.Flags.OnChanged += value; }
		remove { GameSession.Flags.OnChanged -= value; }
	}

	public static bool Has(string id) => GameSession.Flags.Has(id);

	public static bool Set(string id) => GameSession.Flags.Set(id);

	public static bool Clear(string id) => GameSession.Flags.Clear(id);

	public static int GetInt(string id) => GameSession.Flags.GetInt(id);

	public static void SetInt(string id, int value) => GameSession.Flags.SetInt(id, value);
}
