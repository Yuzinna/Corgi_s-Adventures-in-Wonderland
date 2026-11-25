using System;
using UnityEngine;

/// <summary>플래그 ID를 담은 필드가 그 플래그를 어떻게 쓰는지.</summary>
public enum FlagRole
{
	/// <summary>켜져 있어야 한다(조건). 문, 봉인, 대사 묶음의 requires 같은 것.</summary>
	Requires,

	/// <summary>켜져 있으면 안 된다(금지 조건).</summary>
	Forbids,

	/// <summary>이 필드의 플래그를 켠다(보상, 진행 기록).</summary>
	Sets,
}

/// <summary>
/// 플래그 ID(<see cref="GameFlags"/>)를 담는 string 또는 string[] 필드에 붙이는 표식이다.
/// 에디터에서 두 가지를 해 준다.
///  1) 인스펙터에 FlagIds, AbilityIds 상수 목록(드롭다운)을 보여 주고, 목록에 없는 값에는 경고를 띄운다(오타 방지).
///  2) 메뉴 Tools/Corgi/Flags/Report가 이 표식을 따라 "누가 켜고 누가 읽는지" 표를 만든다.
/// 값과 직렬화 이름은 바뀌지 않으므로 기존 씬과 프리팹에 붙여도 안전하다.
/// </summary>
[AttributeUsage(AttributeTargets.Field, AllowMultiple = false)]
public sealed class FlagIdAttribute : PropertyAttribute
{
	public FlagRole Role { get; }

	public FlagIdAttribute(FlagRole role = FlagRole.Requires)
	{
		Role = role;
	}
}
