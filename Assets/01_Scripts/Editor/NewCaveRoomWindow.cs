using UnityEditor;
using UnityEngine;

/// <summary>
/// 메뉴 Tools/Corgi/Cave/New Cave Room... 의 입력 창. 이름, 크기, 좌우 문 대상을 받아 빈 동굴 방 하나를 만든다.
/// 실제 생성은 <see cref="CaveRoomScaffold.BuildBlankRoom"/>이 한다.
/// </summary>
public class NewCaveRoomWindow : EditorWindow
{
	private string _sceneName = "Cave_C04";
	private int _width = 40;
	private int _height = 14;
	private string _leftTarget = "";
	private string _rightTarget = "";

	public static void Open()
	{
		NewCaveRoomWindow window = GetWindow<NewCaveRoomWindow>(true, "New Cave Room");
		window.minSize = new Vector2(360f, 220f);
		window.Show();
	}

	private void OnGUI()
	{
		EditorGUILayout.HelpBox(
			"World/02_Cave 아래에 평지 하나와 시작 위치, 요청한 문만 있는 빈 동굴 방을 만듭니다.\n"
			+ "씬 이름은 프로젝트 전체에서 겹치면 안 됩니다(예: Cave_C04).\n"
			+ "문의 대상 씬이 비어 있으면 그 문은 만들지 않습니다. 대상 방에는 from_{이 방} 입구가 있어야 합니다.",
			MessageType.Info);

		_sceneName = EditorGUILayout.TextField("씬 이름", _sceneName);
		_width = EditorGUILayout.IntField("폭(칸, 최소 24)", _width);
		_height = EditorGUILayout.IntField("높이(칸, 최소 14)", _height);
		_leftTarget = EditorGUILayout.TextField("왼쪽 문 대상 씬", _leftTarget);
		_rightTarget = EditorGUILayout.TextField("오른쪽 문 대상 씬", _rightTarget);

		EditorGUILayout.Space();
		using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_sceneName)))
		{
			if (GUILayout.Button("만들기"))
			{
				if (CaveRoomScaffold.BuildBlankRoom(_sceneName.Trim(), _width, _height, _leftTarget.Trim(), _rightTarget.Trim()))
				{
					AssetDatabase.SaveAssets();
					AssetDatabase.Refresh();
					Close();
				}
			}
		}
	}
}
