using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenuLogic : MonoBehaviour
{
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

	private bool _isPaused;

	private void Start()
	{
		UpdateStageDisplay();
		InitializeVolumeSliders();

		if (pauseMenuUI != null)
		{
			pauseMenuUI.SetActive(false);
		}
	}

	private void Update()
	{
		if (!Input.GetKeyDown(KeyCode.Escape)) return;
		if (DialogueBox.IsOpen) return;

		if (_isPaused)
		{
			ResumeGame();
		}
		else
		{
			PauseGame();
		}
	}

	public void PauseGame()
	{
		if (pauseMenuUI != null)
		{
			pauseMenuUI.SetActive(true);
		}

		Time.timeScale = 0f;
		_isPaused = true;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = true;
		}
	}

	public void ResumeGame()
	{
		if (pauseMenuUI != null)
		{
			pauseMenuUI.SetActive(false);
		}

		Time.timeScale = 1f;
		_isPaused = false;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}
	}

	public void GoToMainMenu()
	{
		Time.timeScale = 1f;

		if (GameManager.Instance != null)
		{
			GameManager.Instance.IsPaused = false;
		}

		if (SceneTransitionManager.Instance != null)
		{
			SceneTransitionManager.Instance.LoadMainMenu();
		}
		else
		{
			SceneManager.LoadScene("MainMenu");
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
		if (BgmManager.Instance != null)
		{
			BgmManager.Instance.SetMasterVolume(volume);
		}
	}

	private void SetSfx(float volume)
	{
		if (SfxManager.Instance != null)
		{
			SfxManager.Instance.SetMasterVolume(volume);
		}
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
