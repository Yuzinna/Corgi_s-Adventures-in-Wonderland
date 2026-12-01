using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 방을 나갔다 와도 상태를 기억하는 장치(레버, 엘리베이터, 래치 수정, 래치 빛 받이, 회전 거울, 플래그 없는 봉화)가 구현한다.
/// 상자 위치, 위험물, 무너지는 바닥, 발판 스위치, Hold 수정과 받이(닿는 동안만 켜지는 것)는 기억하지 않는다(사용자 결정, progress.md 3-65, 3-86장).
/// </summary>
public interface IRememberedDevice
{
	/// <summary>지금 상태가 처음 상태(씬에 놓인 값)와 다른지. 문으로 방을 나가거나 세이브 포인트에서 저장할 때 읽는다.</summary>
	bool IsChangedFromStart { get; }

	/// <summary>
	/// 방을 불러올 때 기억을 알려 준다(켜진 오브젝트는 Awake 뒤, Start 전). changed면 처음 상태와 다른 쪽으로 놓는다.
	/// 꺼져 있어 아직 Awake 전인 장치는 값을 받아 두었다가 Awake에서 반영한다.
	/// </summary>
	void RestoreRemembered(bool changed);
}

/// <summary>
/// 탐험형 방(RoomInfo가 있는 씬)의 장치 상태 기억. 모든 방에 자동으로 적용된다(설정 없음).
/// - 문으로 나갈 때(<see cref="SceneTransitionManager.LoadRoom"/>)와 세이브 포인트에서 저장할 때 그 방 장치의 상태를 기록한다.
/// - 방을 불러올 때(문, 죽음, R, 이어하기) 기록대로 되돌린다. 죽거나 R을 누르면 마지막으로 기록한 상태(보통 들어올 때의 상태)로 돌아간다.
/// - 기록은 GameFlags의 "room:..." 플래그(<see cref="RoomDeviceStates"/>)라서 세이브 포인트에서 디스크에 함께 저장되고, 새 게임에서 지워진다.
/// - 키는 씬 이름 + 오브젝트 이름 경로라서 **장치나 부모의 이름을 바꾸거나 옮기면 그 장치의 기억이 풀린다**(처음 상태로 시작).
/// 다른 방에 영향을 주는 것(지름길 문, 다른 방의 쇠창살)은 여전히 레버의 On Flag Id 같은 진행 플래그로 남긴다.
/// </summary>
public static class RoomDeviceMemory
{
	private struct Entry
	{
		public MonoBehaviour Device;
		public string Key;
	}

	private static readonly List<Entry> Entries = new List<Entry>();
	private static readonly List<IRememberedDevice> Buffer = new List<IRememberedDevice>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Initialize()
	{
		Entries.Clear();
		SceneManager.sceneLoaded -= OnSceneLoaded;
		SceneManager.sceneLoaded += OnSceneLoaded;
	}

	/// <summary>지금 불러와 있는 모든 방의 장치 상태를 기록한다(문으로 나가기 직전).</summary>
	public static void CaptureAll()
	{
		Prune();
		foreach (Entry entry in Entries)
		{
			RoomDeviceStates.Record(entry.Key, ((IRememberedDevice)entry.Device).IsChangedFromStart);
		}
	}

	/// <summary>한 방의 장치 상태를 기록한다(세이브 포인트에서 저장하기 직전).</summary>
	public static void Capture(Scene scene)
	{
		Prune();
		foreach (Entry entry in Entries)
		{
			if (entry.Device.gameObject.scene == scene)
			{
				RoomDeviceStates.Record(entry.Key, ((IRememberedDevice)entry.Device).IsChangedFromStart);
			}
		}
	}

	// sceneLoaded는 켜진 오브젝트의 Awake, OnEnable 뒤, Start 전에 온다. 장치는 Start에서 대상에 신호를 보내므로 여기서 되돌리면 대상도 따라온다.
	private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		if (!Application.isPlaying)
		{
			return;
		}

		Prune();
		GameObject[] roots = scene.GetRootGameObjects();
		if (!HasRoomInfo(roots))
		{
			return;
		}

		foreach (GameObject root in roots)
		{
			root.GetComponentsInChildren(true, Buffer);
			foreach (IRememberedDevice device in Buffer)
			{
				MonoBehaviour behaviour = device as MonoBehaviour;
				if (behaviour == null)
				{
					continue;
				}

				string key = RoomDeviceStates.Key(scene.name, PathOf(behaviour.transform, roots), behaviour.GetType().Name);
				Entries.Add(new Entry { Device = behaviour, Key = key });
				device.RestoreRemembered(RoomDeviceStates.IsChanged(key));
			}
		}

		Buffer.Clear();
	}

	private static bool HasRoomInfo(GameObject[] roots)
	{
		foreach (GameObject root in roots)
		{
			if (root.GetComponentInChildren<RoomInfo>(true) != null)
			{
				return true;
			}
		}

		return false;
	}

	// 사라진 방의 장치를 목록에서 뺀다.
	private static void Prune()
	{
		Entries.RemoveAll(entry => entry.Device == null);
	}

	/// <summary>씬 루트부터의 이름 경로. 같은 부모 아래 같은 이름이 앞에 있으면 "이름[n]"으로 구분한다.</summary>
	private static string PathOf(Transform target, GameObject[] roots)
	{
		List<string> parts = new List<string>();
		for (Transform t = target; t != null; t = t.parent)
		{
			int before = 0;
			if (t.parent != null)
			{
				for (int i = 0; i < t.GetSiblingIndex(); i++)
				{
					if (t.parent.GetChild(i).name == t.name)
					{
						before++;
					}
				}
			}
			else
			{
				foreach (GameObject root in roots)
				{
					if (root.transform == t)
					{
						break;
					}

					if (root.name == t.name)
					{
						before++;
					}
				}
			}

			parts.Add(before > 0 ? $"{t.name}[{before}]" : t.name);
		}

		StringBuilder builder = new StringBuilder();
		for (int i = parts.Count - 1; i >= 0; i--)
		{
			builder.Append(parts[i]);
			if (i > 0)
			{
				builder.Append('/');
			}
		}

		return builder.ToString();
	}
}
