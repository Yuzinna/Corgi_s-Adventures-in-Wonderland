using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 일시정지 화면(PauseCanvas 프리팹). 일시정지(GameManager.IsPaused)를 따라 보이고 숨는다.
/// 탐험형 방(RoomInfo가 있는 씬)에서는 예전 화면(스테이지 번호, 음량 막대) 대신 <see cref="worldMenu"/>(찾은 주민 수, 이어하기 / 설정 / 메인 메뉴로, progress.md 3-94장)를 쓴다.
/// 옛 맵(Last/ 등)은 예전 화면 그대로다.
/// </summary>
public class PauseMenuLogic : MonoBehaviour
{
	[Header("탐험형 방")]
	[Tooltip("탐험형 방(RoomInfo가 있는 씬)에서 예전 화면 대신 쓰는 일시정지 메뉴. 비워 두면 언제나 예전 화면이다.")]
	public WorldPauseMenu worldMenu;

	[Header("UI 화면 연결")]
	[Tooltip("일시정지 화면 전체를 담고 있는 부모 패널을 넣으세요.")]
	public GameObject pauseMenuUI;

	[Header("스테이지 표시")]
	[Tooltip("예전 방식으로 스테이지 이름을 띄우던 TMP 텍스트입니다. 숫자 이미지 방식을 사용하면 자동으로 숨겨집니다.")]
	public TextMeshProUGUI stageText;
	[Tooltip("현재 챕터 숫자를 표시할 Image입니다.")]
	public Image chapterImg;
	[Tooltip("현재 스테이지 숫자 또는 첫 번째 자리 숫자를 표시할 Image입니다.")]
	public Image stageImg;
	[Tooltip("스테이지가 두 자리일 때 두 번째 자리 숫자를 표시할 Image입니다. 평소에는 자동으로 꺼집니다.")]
	public Image stageImg2;
	[Tooltip("Num_1부터 Num_10까지 순서대로 넣으세요. 배열의 0번이 Num_1입니다.")]
	public Sprite[] numberSprites;
	[Tooltip("Num_0 스프라이트를 넣으세요. 10을 1과 0 두 장으로 표시할 때 사용합니다.")]
	public Sprite zeroSprite;

	[Header("사운드 설정")]
	public Slider BgmSlider;
	public Slider SfxSlider;

	// 일시정지 상태의 주인은 GameManager다(Esc는 PlayerInput의 Pause 액션이 GameManager.TogglePause로 보낸다).
	// 이 메뉴는 그 상태를 보여 주기만 한다. 화면 전환, 재시작이 일시정지를 풀어도 메뉴가 따라서 닫힌다.
	private static bool IsPaused => GameManager.Instance != null && GameManager.Instance.IsPaused;

	// 음량을 바꿨으면 메뉴가 닫힐 때(또는 씬을 떠날 때) 설정 파일에 한 번 쓴다(progress.md 3-85장).
	private bool _settingsDirty;

	// 이 방에서 탐험형 일시정지 메뉴를 쓰는지(Start에서 정한다).
	private bool _useWorldMenu;

	private void Start()
	{
		_useWorldMenu = worldMenu != null && RoomInfo.Current != null;
		if (_useWorldMenu)
		{
			if (pauseMenuUI != null)
			{
				pauseMenuUI.SetActive(false);
			}

			worldMenu.HideImmediate();
			return;
		}

		if (worldMenu != null)
		{
			worldMenu.HideImmediate();
		}

		UpdateStageDisplay();
		InitializeVolumeSliders();

		ShowMenu(false);
	}

	private void Update()
	{
		ShowMenu(IsPaused);
	}

	private void ShowMenu(bool visible)
	{
		if (_useWorldMenu)
		{
			worldMenu.SetVisible(visible);
			return;
		}

		if (pauseMenuUI != null && pauseMenuUI.activeSelf != visible)
		{
			pauseMenuUI.SetActive(visible);
		}

		if (!visible)
		{
			SaveSettingsIfChanged();
		}
	}

	private void OnDestroy()
	{
		SaveSettingsIfChanged();
	}

	private void SaveSettingsIfChanged()
	{
		if (_settingsDirty)
		{
			_settingsDirty = false;
			GameSettings.Save();
		}
	}

	public void PauseGame()
	{
		SetPaused(true);
	}

	/// <summary>이어하기 버튼(PauseCanvas 프리팹의 OnClick)이 부른다.</summary>
	public void ResumeGame()
	{
		SetPaused(false);
	}

	private void SetPaused(bool paused)
	{
		if (GameManager.Instance != null)
		{
			GameManager.Instance.SetPaused(paused);
		}

		ShowMenu(IsPaused);
	}

	public void GoToMainMenu()
	{
		GameTime.ResetToNormal();

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadMainMenu();
		}
		else
		{
			SceneManager.LoadScene(SceneTransitionManager.MainMenuSceneFor(SceneManager.GetActiveScene().name));
		}
	}

	private void InitializeVolumeSliders()
	{
		if (BgmSlider != null && BgmManager.Instance != null)
		{
			BgmSlider.value = BgmManager.Instance._volume;
			BgmSlider.onValueChanged.AddListener(SetBgm);
		}

		if (SfxSlider != null && SfxManager.Instance != null)
		{
			SfxSlider.value = SfxManager.Instance._volume;
			SfxSlider.onValueChanged.AddListener(SetSfx);
		}
	}

	private void SetBgm(float volume)
	{
		GameAudioSettings.SetBgmVolume(volume);
		_settingsDirty = true;
	}

	private void SetSfx(float volume)
	{
		GameAudioSettings.SetSfxVolume(volume);
		_settingsDirty = true;
	}

	private void UpdateStageDisplay()
	{
		// 탐험형 방은 숫자 이미지 대신 방 이름을 텍스트로 보여 준다.
		RoomInfo room = RoomInfo.Current;
		if (room != null)
		{
			SetStageImagesVisible(false);
			if (stageText != null)
			{
				string roomName = room.DisplayName;
				stageText.text = roomName;
				SetStageTextVisible(!string.IsNullOrEmpty(roomName));
			}

			return;
		}

		string currentSceneName = SceneManager.GetActiveScene().name;
		Match match = Regex.Match(currentSceneName, @"^map(\d+)-(\d+)$", RegexOptions.IgnoreCase);

		if (!match.Success)
		{
			SetStageImagesVisible(false);
			SetStageTextVisible(false);
			return;
		}

		int chapterNumber = int.Parse(match.Groups[1].Value);
		int stageNumber = int.Parse(match.Groups[2].Value);

		SetStageImagesVisible(true);
		SetStageTextVisible(false);
		SetNumberImage(chapterImg, chapterNumber);
		SetStageNumberImages(stageNumber);
	}

	private void SetStageNumberImages(int stageNumber)
	{
		if (stageNumber == 10)
		{
			SetNumberImage(stageImg, 1);
			SetNumberImage(stageImg2, 0);
			SetImageObjectVisible(stageImg2, true);
			return;
		}

		SetNumberImage(stageImg, stageNumber);
		SetImageObjectVisible(stageImg2, false);
	}

	private void SetNumberImage(Image targetImage, int number)
	{
		if (targetImage == null) return;

		Sprite numberSprite = GetNumberSprite(number);
		targetImage.sprite = numberSprite;
		targetImage.enabled = numberSprite != null;
		targetImage.preserveAspect = true;
	}

	private Sprite GetNumberSprite(int number)
	{
		if (number == 0)
		{
			return zeroSprite;
		}

		int index = number - 1;
		if (numberSprites == null || index < 0 || index >= numberSprites.Length)
		{
			return null;
		}

		return numberSprites[index];
	}

	private void SetStageImagesVisible(bool visible)
	{
		SetImageObjectVisible(chapterImg, visible);
		SetImageObjectVisible(stageImg, visible);

		if (!visible)
		{
			SetImageObjectVisible(stageImg2, false);
		}
	}

	private void SetImageObjectVisible(Image image, bool visible)
	{
		if (image != null)
		{
			image.gameObject.SetActive(visible);
		}
	}

	private void SetStageTextVisible(bool visible)
	{
		if (stageText != null)
		{
			stageText.gameObject.SetActive(visible);
		}
	}
}
