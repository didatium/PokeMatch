
using System;
using System.IO;
using System.Text.Json;
using PokeMatch.WPF.Models;

namespace PokeMatch.WPF.Services
{
    public class SettingsService
    {
        private readonly string _settingsPath;

        public SettingsService(string? settingsPath = null)
        {
            if (!string.IsNullOrWhiteSpace(settingsPath))
            {
                _settingsPath = settingsPath;
                return;
            }

            string folderPath = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "PokeMatch"
            );

            _settingsPath = Path.Combine(folderPath, "settings.json");
        }

        public SettingsData Load()
        {
            try
            {
                if (!File.Exists(_settingsPath))
                    return new SettingsData();

                string json = File.ReadAllText(_settingsPath);

                return JsonSerializer.Deserialize<SettingsData>(json)
                       ?? new SettingsData();
            }
            catch
            {
                return new SettingsData();
            }
        }

        public void Save(SettingsData settings)
        {
            try
            {
                string? folderPath = Path.GetDirectoryName(_settingsPath);

                if (folderPath != null)
                    Directory.CreateDirectory(folderPath);

                string json = JsonSerializer.Serialize(
                    settings,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true
                    }
                );

                File.WriteAllText(_settingsPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Failed to save settings: {ex.Message}"
                );
            }
        }
    }
}
