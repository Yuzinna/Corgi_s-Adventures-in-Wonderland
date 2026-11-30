/// <summary>
/// 능력의 표시 정보(이름, 사용 안내) 표. 이름이나 안내를 능력 ID로 분기하는 코드(switch, if)를 여기로 모아,
/// 새 능력을 추가할 때 이 표에 한 줄만 더하면 되게 한다. 키 이름은 임시 조작키다(확정되면 여기만 고친다).
/// </summary>
public static class AbilityCatalog
{
	private readonly struct Entry
	{
		public readonly string Id;
		public readonly string DisplayName;
		public readonly string Hint;

		public Entry(string id, string displayName, string hint)
		{
			Id = id;
			DisplayName = displayName;
			Hint = hint;
		}
	}

	// 안내의 {액션 이름}은 보여 주는 쪽이 InputBindings.FormatKeys로 지금 키 이름으로 바꾼다(키 설정, progress.md 3-85장).
	private static readonly Entry[] Entries =
	{
		new Entry(AbilityIds.GravityFlip, "거꾸로 발바닥", "화살표 표시 위에 서서 {Interact}를 누르면 중력을 뒤집는다"),
		new Entry(AbilityIds.ColorBloom, "색 번짐", "[{ColorBloom}]로 색을 번지게 한다"),
	};

	/// <summary>능력의 표시 이름. 표에 없는 ID는 ID 그대로 돌려준다.</summary>
	public static string DisplayName(string abilityId)
	{
		return TryGet(abilityId, out Entry entry) ? entry.DisplayName : abilityId;
	}

	/// <summary>능력을 얻었을 때 보여 줄 사용 안내. 표에 없는 ID는 빈 문자열.</summary>
	public static string Hint(string abilityId)
	{
		return TryGet(abilityId, out Entry entry) ? entry.Hint : string.Empty;
	}

	private static bool TryGet(string abilityId, out Entry entry)
	{
		for (int i = 0; i < Entries.Length; i++)
		{
			if (Entries[i].Id == abilityId)
			{
				entry = Entries[i];
				return true;
			}
		}

		entry = default;
		return false;
	}
}
