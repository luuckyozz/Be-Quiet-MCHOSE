using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeQuiet.Tray.Infrastructure;

namespace BeQuiet.Tray.Equalizer
{
    internal static class PresetStore
    {
        // Our own curves. The V9 Pro is tuned very flat, so most of them add a little warmth or
        // presence instead of reshaping the sound; gains stay within about +-7 dB to avoid clipping.
        // Bands: 20, 60, 100, 250, 500 Hz, 1, 2, 4, 8, 20 kHz.
        public static readonly Preset[] BuiltIn =
        {
            new Preset("Plano", PresetGroup.Music, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0),
            new Preset("Equilibrado", PresetGroup.Music, 3, 3, 2, 0, -1, 0, 1, 2, 3, 2),
            new Preset("Graves fortes", PresetGroup.Music, 7, 6, 4, 1, 0, 0, 0, 0, 1, 1),
            new Preset("Graves suaves", PresetGroup.Music, 4, 3, 2, 0, 0, 0, 0, 0, 0, 0),
            new Preset("Brilho", PresetGroup.Music, 0, 0, 0, 0, 0, 1, 2, 4, 5, 4),
            new Preset("Vocal", PresetGroup.Music, -2, -2, -1, 0, 2, 3, 3, 2, 0, -1),
            new Preset("Acústico", PresetGroup.Music, 2, 2, 1, 0, 1, 1, 2, 2, 2, 1),
            new Preset("Eletrônica", PresetGroup.Music, 6, 5, 3, 0, -2, -1, 1, 3, 4, 3),
            new Preset("Rock", PresetGroup.Music, 4, 3, 1, -1, -2, 0, 2, 3, 3, 2),
            new Preset("Volume baixo", PresetGroup.Music, 5, 4, 2, 0, 0, 0, 0, 1, 2, 2),
            new Preset("Passos", PresetGroup.Games, -4, -3, -2, -1, 0, 2, 4, 5, 3, 0),
            new Preset("Tiro tático", PresetGroup.Games, -2, -1, 0, 0, 1, 2, 3, 4, 2, 0),
            new Preset("Imersão", PresetGroup.Games, 5, 4, 3, 1, 0, 0, 1, 2, 2, 1),
            new Preset("Conversa", PresetGroup.Games, -3, -2, -1, -2, 0, 2, 3, 2, 0, -1),
            new Preset("Filmes e séries", PresetGroup.Games, 4, 3, 2, 0, 0, 1, 2, 1, 1, 1),
        };

        // File format: one preset per line, "name|g1,g2,...,g10".
        public static List<Preset> LoadUserPresets()
        {
            string file = AppPaths.PresetsFile;
            var presets = new List<Preset>();
            if (!File.Exists(file)) return presets;

            foreach (string line in File.ReadAllLines(file))
            {
                Preset preset;
                if (TryParse(line, out preset)) presets.Add(preset);
                else if (line.Trim().Length > 0) Log.Write("presets: skipped invalid line \"" + line + "\"");
            }
            return presets;
        }

        public static void SaveUserPresets(IEnumerable<Preset> presets)
        {
            File.WriteAllLines(AppPaths.PresetsFile,
                presets.Select(p => p.Name.Replace("|", "/") + "|" + string.Join(",", p.Bands)).ToArray());
        }

        private static bool TryParse(string line, out Preset preset)
        {
            preset = null;
            string[] parts = line.Split('|');
            if (parts.Length != 2) return false;
            string[] values = parts[1].Split(',');
            if (values.Length != CMediaApo.BandCount) return false;

            var bands = new int[values.Length];
            for (int i = 0; i < values.Length; i++)
                if (!int.TryParse(values[i], out bands[i])) return false;

            preset = new Preset(parts[0], PresetGroup.User, bands);
            return true;
        }
    }
}
