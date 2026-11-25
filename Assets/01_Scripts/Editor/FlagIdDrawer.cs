#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// [FlagId]가 붙은 string 필드를 "글자 입력 + 목록에서 고르기" 모양으로 그린다.
/// 목록은 FlagIds, AbilityIds의 const 값이다(<see cref="FlagIdCatalog"/>). 직접 쓴 값이 목록에 없으면 노란 경고가 뜬다.
/// 값이 그대로 저장되므로 목록 밖의 값도 쓸 수 있다(경고만 보인다).
/// </summary>
[CustomPropertyDrawer(typeof(FlagIdAttribute))]
public class FlagIdDrawer : PropertyDrawer
{
	private const float DropdownWidth = 22f;
	private static readonly Color UnknownColor = new Color(1f, 0.85f, 0.35f);

	public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
	{
		float height = EditorGUIUtility.singleLineHeight;
		if (IsUnknown(property))
		{
			height += HelpBoxHeight() + EditorGUIUtility.standardVerticalSpacing;
		}

		return height;
	}

	public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
	{
		if (property.propertyType != SerializedPropertyType.String)
		{
			EditorGUI.PropertyField(position, property, label);
			return;
		}

		EditorGUI.BeginProperty(position, label, property);

		Rect line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
		Rect content = EditorGUI.PrefixLabel(line, label);
		Rect text = new Rect(content.x, content.y, content.width - DropdownWidth - 2f, content.height);
		Rect dropdown = new Rect(content.xMax - DropdownWidth, content.y, DropdownWidth, content.height);

		bool unknown = IsUnknown(property);
		Color previous = GUI.backgroundColor;
		if (unknown)
		{
			GUI.backgroundColor = UnknownColor;
		}

		EditorGUI.BeginChangeCheck();
		string typed = EditorGUI.TextField(text, property.stringValue);
		if (EditorGUI.EndChangeCheck())
		{
			property.stringValue = typed;
		}

		GUI.backgroundColor = previous;

		if (EditorGUI.DropdownButton(dropdown, new GUIContent(string.Empty, "FlagIds, AbilityIds 목록에서 고른다"), FocusType.Passive))
		{
			ShowMenu(property);
		}

		if (unknown)
		{
			Rect help = new Rect(position.x, line.yMax + EditorGUIUtility.standardVerticalSpacing, position.width, HelpBoxHeight());
			EditorGUI.HelpBox(help, $"'{property.stringValue}'는 FlagIds/AbilityIds에 없다. 오타면 고치고, 새 플래그면 FlagIds에 const를 추가한다.", MessageType.Warning);
		}

		EditorGUI.EndProperty();
	}

	private static bool IsUnknown(SerializedProperty property)
	{
		if (property.propertyType != SerializedPropertyType.String)
		{
			return false;
		}

		string value = property.stringValue;
		return !string.IsNullOrWhiteSpace(value) && !FlagIdCatalog.IsKnown(value);
	}

	private static float HelpBoxHeight()
	{
		return EditorGUIUtility.singleLineHeight * 2f;
	}

	private static void ShowMenu(SerializedProperty property)
	{
		// 메뉴 콜백은 나중에 불리므로 속성의 사본과 그 SerializedObject를 붙잡아 둔다.
		SerializedObject owner = property.serializedObject;
		SerializedProperty target = property.Copy();
		string current = property.stringValue;

		GenericMenu menu = new GenericMenu();
		menu.AddItem(new GUIContent("(비우기)"), string.IsNullOrEmpty(current), () => Apply(owner, target, string.Empty));

		var entries = FlagIdCatalog.Entries;
		for (int i = 0; i < entries.Count; i++)
		{
			FlagIdCatalog.Entry entry = entries[i];
			string value = entry.Value;
			menu.AddItem(new GUIContent($"{entry.Group}/{value}"), value == current, () => Apply(owner, target, value));
		}

		menu.ShowAsContext();
	}

	private static void Apply(SerializedObject owner, SerializedProperty target, string value)
	{
		owner.Update();
		target.stringValue = value;
		owner.ApplyModifiedProperties();
	}
}
#endif
