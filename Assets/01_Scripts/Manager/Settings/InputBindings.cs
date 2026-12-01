using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 키 설정(progress.md 3-85장). 바꾼 키는 InputAction의 덮어쓰기(binding override)로 두고 설정 파일(<see cref="GameSettings"/>)에 JSON으로 저장한다.
/// <see cref="InputManager"/>가 Awake에서 <see cref="Load"/>로 불러온다. 메인 메뉴의 설정 창이 <see cref="Slots"/>의 줄마다 키를 바꾼다.
/// 화면에 키를 적는 코드(HUD의 능력 줄, 안내 문구)는 글자를 직접 쓰지 말고 <see cref="KeyLabel(string,string)"/>이나 <see cref="FormatKeys"/>로 지금 키를 읽는다.
/// </summary>
public static class InputBindings
{
	public const string PlayerMap = "Player";

	/// <summary>설정 창의 한 줄: 보이는 이름, 액션, 1D 축의 한쪽(Move의 negative/positive), 바꿀 수 없는지.</summary>
	public readonly struct Slot
	{
		public readonly string Label;
		public readonly string ActionName;
		public readonly string CompositePart;
		public readonly bool Fixed;

		public Slot(string label, string actionName, string compositePart = null, bool isFixed = false)
		{
			Label = label;
			ActionName = actionName;
			CompositePart = compositePart;
			Fixed = isFixed;
		}
	}

	/// <summary>설정 창에 나오는 순서. 일시정지(Esc)는 언제나 메뉴로 빠져나올 수 있게 바꾸지 않는다(키를 바꾸는 중에도 Esc는 취소다).</summary>
	public static readonly Slot[] Slots =
	{
		new Slot("왼쪽으로 가기", "Move", "negative"),
		new Slot("오른쪽으로 가기", "Move", "positive"),
		new Slot("점프", "Jump"),
		new Slot("살펴보기, 말 걸기", "Interact"),
		new Slot("발판 아래로 내려가기", "Drop"),
		new Slot("뒤집혔을 때 내려가기", "DropInverted"),
		new Slot("상자 당기기 (누르고 있기)", "Pull"),
		new Slot("색 번짐", "ColorBloom"),
		new Slot("방 다시 시작", "Restart"),
		new Slot("일시정지", "Pause", null, true),
	};

	private static readonly Dictionary<string, string> ShortNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "Escape", "Esc" },
		{ "Left Shift", "왼쪽 Shift" },
		{ "Right Shift", "오른쪽 Shift" },
		{ "Left Control", "왼쪽 Ctrl" },
		{ "Right Control", "오른쪽 Ctrl" },
		{ "Left Ctrl", "왼쪽 Ctrl" },
		{ "Right Ctrl", "오른쪽 Ctrl" },
		{ "Left Alt", "왼쪽 Alt" },
		{ "Right Alt", "오른쪽 Alt" },
		{ "Left Arrow", "←" },
		{ "Right Arrow", "→" },
		{ "Up Arrow", "↑" },
		{ "Down Arrow", "↓" },
	};

	/// <summary>설정 파일의 키를 asset에 입힌다. 파일이 비었거나 읽지 못하면 기본 키다.</summary>
	public static void Load(InputActionAsset asset)
	{
		if (asset == null)
		{
			return;
		}

		asset.RemoveAllBindingOverrides();
		string json = GameSettings.Current.bindingOverrides;
		if (string.IsNullOrEmpty(json))
		{
			return;
		}

		try
		{
			asset.LoadBindingOverridesFromJson(json);
		}
		catch (Exception e)
		{
			Debug.LogWarning($"[InputBindings] Could not apply saved key bindings, using defaults: {e.Message}");
			asset.RemoveAllBindingOverrides();
		}
	}

	/// <summary>asset의 바꾼 키를 설정 파일에 쓴다.</summary>
	public static void Save(InputActionAsset asset)
	{
		if (asset == null)
		{
			return;
		}

		GameSettings.Current.bindingOverrides = asset.SaveBindingOverridesAsJson();
		GameSettings.Save();
	}

	/// <summary>지금 게임이 쓰는 액션 묶음(InputManager). 아직 없으면 null.</summary>
	public static InputActionAsset CurrentAsset
	{
		get
		{
			InputManager manager = InputManager.Instance;
			return manager != null && manager.Actions != null ? manager.Actions.asset : null;
		}
	}

	public static InputAction FindAction(InputActionAsset asset, string actionName)
	{
		return asset != null && !string.IsNullOrEmpty(actionName) ? asset.FindAction(PlayerMap + "/" + actionName) : null;
	}

	/// <summary>키보드 바인딩의 번호. compositePart를 주면 1D 축의 그 쪽(negative/positive)을 찾는다.</summary>
	public static bool TryGetBindingIndex(InputAction action, string compositePart, out int index)
	{
		index = -1;
		if (action == null)
		{
			return false;
		}

		for (int i = 0; i < action.bindings.Count; i++)
		{
			InputBinding binding = action.bindings[i];
			if (binding.isComposite)
			{
				continue;
			}

			if (!string.IsNullOrEmpty(compositePart))
			{
				if (binding.isPartOfComposite && string.Equals(binding.name, compositePart, StringComparison.OrdinalIgnoreCase))
				{
					index = i;
					return true;
				}

				continue;
			}

			if (!binding.isPartOfComposite && IsKeyboardPath(binding.path))
			{
				index = i;
				return true;
			}
		}

		return false;
	}

	/// <summary>지금 그 줄에 들어 있는 키의 경로(바꾼 키가 있으면 그것).</summary>
	public static string EffectivePath(InputAction action, int bindingIndex)
	{
		return action != null && bindingIndex >= 0 && bindingIndex < action.bindings.Count ? action.bindings[bindingIndex].effectivePath : null;
	}

	/// <summary>화면에 보일 키 이름("F", "Space", "←"). 키보드 배열(한글 자판 등)과 관계없이 키 자리의 영문 이름을 쓴다.</summary>
	public static string PathLabel(string path)
	{
		if (string.IsNullOrEmpty(path))
		{
			return "-";
		}

		string label = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
		if (string.IsNullOrEmpty(label))
		{
			return path;
		}

		return ShortNames.TryGetValue(label, out string shortName) ? shortName : label;
	}

	public static string KeyLabel(InputAction action, int bindingIndex)
	{
		return PathLabel(EffectivePath(action, bindingIndex));
	}

	/// <summary>지금 게임에서 그 액션에 들어 있는 키 이름. InputManager가 없으면 기본 키 이름.</summary>
	public static string KeyLabel(string actionName, string compositePart = null)
	{
		InputAction action = FindAction(CurrentAsset, actionName);
		if (action != null && TryGetBindingIndex(action, compositePart, out int index))
		{
			return KeyLabel(action, index);
		}

		return DefaultLabel(actionName, compositePart);
	}

	/// <summary>
	/// 글 속의 {액션 이름}을 지금 키 이름으로 바꾼다. 예: "{ColorBloom}로 색을 번지게 한다" → "Q로 색을 번지게 한다".
	/// {Move:negative}처럼 1D 축의 한쪽도 쓸 수 있다. 모르는 이름은 그대로 둔다.
	/// </summary>
	public static string FormatKeys(string text)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
		{
			return text;
		}

		System.Text.StringBuilder builder = new System.Text.StringBuilder(text.Length);
		int i = 0;
		while (i < text.Length)
		{
			int open = text.IndexOf('{', i);
			if (open < 0)
			{
				builder.Append(text, i, text.Length - i);
				break;
			}

			int close = text.IndexOf('}', open + 1);
			if (close < 0)
			{
				builder.Append(text, i, text.Length - i);
				break;
			}

			builder.Append(text, i, open - i);
			string token = text.Substring(open + 1, close - open - 1);
			string[] parts = token.Split(':');
			string actionName = parts[0];
			string part = parts.Length > 1 ? parts[1] : null;
			if (IsKnownAction(actionName))
			{
				builder.Append(KeyLabel(actionName, part));
			}
			else
			{
				builder.Append(text, open, close - open + 1);
			}

			i = close + 1;
		}

		return builder.ToString();
	}

	/// <summary>
	/// 키 하나를 새 경로로 바꾼다. 같은 키를 쓰던 다른 줄이 있으면 그 줄에 이 줄의 원래 키를 넣어 맞바꾼다.
	/// 맞바꾼 줄의 보이는 이름을 돌려준다(없으면 null).
	/// </summary>
	public static string ApplyWithSwap(InputActionAsset asset, InputAction action, int bindingIndex, string newPath)
	{
		string oldPath = EffectivePath(action, bindingIndex);
		if (string.IsNullOrEmpty(newPath) || string.Equals(oldPath, newPath, StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}

		string swappedLabel = null;
		foreach (Slot slot in Slots)
		{
			InputAction other = FindAction(asset, slot.ActionName);
			if (other == null || !TryGetBindingIndex(other, slot.CompositePart, out int otherIndex))
			{
				continue;
			}

			if (other == action && otherIndex == bindingIndex)
			{
				continue;
			}

			if (string.Equals(EffectivePath(other, otherIndex), newPath, StringComparison.OrdinalIgnoreCase))
			{
				other.ApplyBindingOverride(otherIndex, oldPath);
				swappedLabel = slot.Label;
				break;
			}
		}

		action.ApplyBindingOverride(bindingIndex, newPath);
		return swappedLabel;
	}

	/// <summary>이 경로가 바꿀 수 없는 줄(일시정지)의 키인지.</summary>
	public static bool IsReservedPath(InputActionAsset asset, string path)
	{
		foreach (Slot slot in Slots)
		{
			if (!slot.Fixed)
			{
				continue;
			}

			InputAction action = FindAction(asset, slot.ActionName);
			if (action != null && TryGetBindingIndex(action, slot.CompositePart, out int index) &&
				string.Equals(EffectivePath(action, index), path, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}

		return false;
	}

	private static bool IsKnownAction(string actionName)
	{
		foreach (Slot slot in Slots)
		{
			if (slot.ActionName == actionName)
			{
				return true;
			}
		}

		return false;
	}

	private static bool IsKeyboardPath(string path)
	{
		return !string.IsNullOrEmpty(path) && path.StartsWith("<Keyboard>", StringComparison.OrdinalIgnoreCase);
	}

	private static string DefaultLabel(string actionName, string compositePart)
	{
		switch (actionName)
		{
			case "Move": return compositePart == "negative" ? "A" : "D";
			case "Jump": return "Space";
			case "Interact": return "E";
			case "Drop": return "S";
			case "DropInverted": return "W";
			case "Pull": return "Shift";
			case "ColorBloom": return "Q";
			case "Restart": return "R";
			case "Pause": return "Esc";
			default: return actionName;
		}
	}
}
