using System.IO;
using System.Text.Json;

namespace FreeRam2
{
    public class Settings
    {
        public const int DefaultThreshold = 85;
        public const int DefaultRecovery = 70;
        public const int DefaultCooldown = 5;

        public int Threshold { get; set; } = DefaultThreshold;
        public int Recovery { get; set; } = DefaultRecovery;
        public int CooldownMinutes { get; set; } = DefaultCooldown;
        public bool AutoClean { get; set; } = true;
        public string Preset { get; set; } = "Balanced";
        public bool HasShownTrayHint { get; set; }

        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private static string FilePath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FreeRam", "settings.json");

        public static Settings Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                    return new Settings();

                var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath));
                if (s == null)
                    return new Settings();

                s.Validate();
                return s;
            }
            catch
            {
                return new Settings();
            }
        }

        public void Save()
        {
            try
            {
                string path = FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOptions));
            }
            catch
            {
                // Ignore IO errors.
            }
        }

        private void Validate()
        {
            if (Threshold < 50 || Threshold > 99)
                Threshold = DefaultThreshold;

            if (Recovery < 30 || Recovery > 95)
                Recovery = DefaultRecovery;

            if (Recovery >= Threshold)
                Recovery = DefaultRecovery < Threshold ? DefaultRecovery : Threshold - 1;

            if (CooldownMinutes < 1 || CooldownMinutes > 60)
                CooldownMinutes = DefaultCooldown;

            if (string.IsNullOrWhiteSpace(Preset))
                Preset = "Balanced";
        }
    }
}
