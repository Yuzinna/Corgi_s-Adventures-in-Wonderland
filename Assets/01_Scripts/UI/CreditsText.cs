using System.Text;
using UnityEngine;

/// <summary>
/// 크레딧 글 한 벌. 엔딩(<see cref="CreditsStep"/>)과 메인 메뉴의 "만든 사람들"이 같은 파일을 읽는다(progress.md 3-84, 3-85장).
/// 이름은 <c>Assets/Resources/Credits.txt</c>에서 고친다. "## "로 시작하는 줄은 큰 제목, "# "로 시작하는 줄은 작은 노란 제목, 빈 줄은 간격이다.
/// 글꼴(Galmuri)에 없는 글자(가운뎃점 등)는 다른 글꼴로 보이니 쓰지 않는다.
/// </summary>
public static class CreditsText
{
	public const string ResourcePath = "Credits";

	private const string Fallback = "## 이상한 나라의 코기\nCorgi's Adventures in Wonderland";

	/// <summary>Credits.txt의 글. 파일이 없으면 제목만.</summary>
	public static string Load()
	{
		TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
		return asset != null && !string.IsNullOrWhiteSpace(asset.text) ? asset.text : Fallback;
	}

	/// <summary>제목 표시("## ", "# ")를 TextMeshPro 서식으로 바꾼다.</summary>
	public static string Format(string raw)
	{
		StringBuilder builder = new StringBuilder();
		string[] lines = (raw ?? string.Empty).Replace("\r", string.Empty).Split('\n');
		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i];
			if (line.StartsWith("## "))
			{
				builder.Append("<size=160%>").Append(line.Substring(3)).Append("</size>");
			}
			else if (line.StartsWith("# "))
			{
				builder.Append("<color=#FFE38A><size=75%>").Append(line.Substring(2)).Append("</size></color>");
			}
			else
			{
				builder.Append(line);
			}

			if (i < lines.Length - 1)
			{
				builder.Append('\n');
			}
		}

		return builder.ToString();
	}
}
