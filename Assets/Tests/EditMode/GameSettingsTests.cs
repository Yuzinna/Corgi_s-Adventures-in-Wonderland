using System.IO;
using NUnit.Framework;

public class GameSettingsTests
{
	private string _tempDir;

	[SetUp]
	public void SetUp()
	{
		_tempDir = Path.Combine(Path.GetTempPath(), "corgi_settings_test_" + System.Guid.NewGuid().ToString("N"));
		SaveSystem.RootDirectory = _tempDir;
		GameSettings.Reload();
	}

	[TearDown]
	public void TearDown()
	{
		SaveSystem.RootDirectory = null;
		GameSettings.Reload();
		if (Directory.Exists(_tempDir))
		{
			Directory.Delete(_tempDir, true);
		}
	}

	[Test]
	public void NoFile_UsesDefaults()
	{
		GameSettingsData data = GameSettings.Current;
		Assert.AreEqual(1f, data.masterVolume);
		Assert.AreEqual(0.5f, data.bgmVolume);
		Assert.AreEqual(0.5f, data.sfxVolume);
		Assert.AreEqual(string.Empty, data.bindingOverrides);
		Assert.IsFalse(File.Exists(GameSettings.GetPath()));
	}

	[Test]
	public void Save_ThenReload_RoundTrips()
	{
		GameSettings.Current.masterVolume = 0.3f;
		GameSettings.Current.bgmVolume = 0.7f;
		GameSettings.Current.sfxVolume = 0.1f;
		GameSettings.Current.bindingOverrides = "{\"bindings\":[]}";
		Assert.IsTrue(GameSettings.Save());

		GameSettings.Reload();
		Assert.AreEqual(0.3f, GameSettings.Current.masterVolume, 1e-5f);
		Assert.AreEqual(0.7f, GameSettings.Current.bgmVolume, 1e-5f);
		Assert.AreEqual(0.1f, GameSettings.Current.sfxVolume, 1e-5f);
		Assert.AreEqual("{\"bindings\":[]}", GameSettings.Current.bindingOverrides);
	}

	[Test]
	public void Save_Twice_ReplacesFileWithoutLeftovers()
	{
		Assert.IsTrue(GameSettings.Save());
		GameSettings.Current.bgmVolume = 0.2f;
		Assert.IsTrue(GameSettings.Save());

		Assert.IsFalse(File.Exists(GameSettings.GetPath() + ".tmp"));
		GameSettings.Reload();
		Assert.AreEqual(0.2f, GameSettings.Current.bgmVolume, 1e-5f);
	}

	[Test]
	public void OutOfRangeValues_AreClamped()
	{
		Directory.CreateDirectory(_tempDir);
		File.WriteAllText(GameSettings.GetPath(), "{\"masterVolume\":3,\"bgmVolume\":-1,\"sfxVolume\":0.4}");

		GameSettingsData data = GameSettings.Current;
		Assert.AreEqual(1f, data.masterVolume);
		Assert.AreEqual(0f, data.bgmVolume);
		Assert.AreEqual(0.4f, data.sfxVolume, 1e-5f);
		Assert.AreEqual(string.Empty, data.bindingOverrides);
	}

	[Test]
	public void BrokenFile_FallsBackToDefaults()
	{
		Directory.CreateDirectory(_tempDir);
		File.WriteAllText(GameSettings.GetPath(), "{ not json");

		GameSettingsData data = GameSettings.Current; // 경고만 남기고 기본값으로 시작한다.

		Assert.AreEqual(1f, data.masterVolume);
		Assert.AreEqual(0.5f, data.bgmVolume);
	}

	[Test]
	public void MissingFields_KeepDefaults()
	{
		Directory.CreateDirectory(_tempDir);
		File.WriteAllText(GameSettings.GetPath(), "{\"version\":1,\"bgmVolume\":0.9}");

		Assert.AreEqual(0.9f, GameSettings.Current.bgmVolume, 1e-5f);
		Assert.AreEqual(1f, GameSettings.Current.masterVolume);
		Assert.AreEqual(0.5f, GameSettings.Current.sfxVolume);
	}
}
