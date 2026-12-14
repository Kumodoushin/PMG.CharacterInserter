using System.Diagnostics;
using System.IO;
using System.Text.Json;
using PMG.CharacterInserter.Models;

namespace PMG.CharacterInserter.Services;

internal sealed class SettingsService
{
	private static readonly JsonSerializerOptions SerializerOptions =
		new()
		{
			WriteIndented = true
		};

	private readonly string _filePath;

	public SettingsService()
	{
		_filePath = Path.Combine(
			Environment.GetFolderPath(
				Environment.SpecialFolder.LocalApplicationData),
			"PMG.CharacterInserter",
			"settings.json");
	}

	public ApplicationSettings Load()
	{
		if (!File.Exists(_filePath))
			return new ApplicationSettings();

		try
		{
			var json = File.ReadAllText(_filePath);

			var settings = JsonSerializer
				.Deserialize<ApplicationSettings>(json);

			settings ??= new ApplicationSettings();

			Normalize(settings);

			return settings;
		}
		catch (Exception exception) when (
			exception is JsonException or
			IOException or
			UnauthorizedAccessException)
		{
			Debug.WriteLine(exception);

			return new ApplicationSettings();
		}
	}

	public bool Save(ApplicationSettings settings)
	{
		var temporaryPath = _filePath + ".tmp";

		try
		{
			Directory.CreateDirectory(
				Path.GetDirectoryName(_filePath)!);

			var json = JsonSerializer.Serialize(
				settings,
				SerializerOptions);

			File.WriteAllText(temporaryPath, json);

			File.Move(
				temporaryPath,
				_filePath,
				overwrite: true);

			return true;
		}
		catch (Exception exception) when (
			exception is IOException or
			UnauthorizedAccessException or
			JsonException)
		{
			Debug.WriteLine(exception);

			return false;
		}
	}

	private static void Normalize(ApplicationSettings settings)
	{
		settings.IdleOpacity = Math.Clamp(
			settings.IdleOpacity, 0.1, 1.0);

		settings.ActiveOpacity = Math.Clamp(
			settings.ActiveOpacity,
			settings.IdleOpacity,
			1.0);

		settings.AnimationDurationMs = Math.Clamp(
			settings.AnimationDurationMs, 0, 2000);

		if (settings.WidgetLeft is double left &&
			!double.IsFinite(left))
		{
			settings.WidgetLeft = null;
		}

		if (settings.WidgetTop is double top &&
			!double.IsFinite(top))
		{
			settings.WidgetTop = null;
		}
	}
}