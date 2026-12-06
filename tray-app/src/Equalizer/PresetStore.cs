using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeQuiet.Tray.Infrastructure;

namespace BeQuiet.Tray.Equalizer
{
    internal static class PresetStore
    {
        /// <summary>The presets that ship with the official app (eq.json), with translated names.</summary>
        public static readonly Preset[] BuiltIn =
        {
            new Preset("Plano", PresetGroup.Music, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0),
            new Preset("Graves", PresetGroup.Music, 11, 7, 3, 0, 0, -6, -10, -10, -2, -2),
            new Preset("Agudos", PresetGroup.Music, -10, -11, -12, -6, 2, 8, 13, 13, 11, 14),
            new Preset("Vocal", PresetGroup.Music, -13, -8, 0, 6, 14, 4, -4, -7, -8, -10),
            new Preset("Rock", PresetGroup.Music, 6, 3, -8, -12, -4, 3, 8, 10, 10, 7),
            new Preset("Rock suave", PresetGroup.Music, 5, 5, 2, -2, -8, -12, -4, 0, 7, 9),
            new Preset("Heavy metal", PresetGroup.Music, 12, 7, -3, 4, 13, 8, 3, -3, 8, 12),
            new Preset("Dance", PresetGroup.Music, 5, 2, 0, -10, -5, 0, 6, 12, 11, 10),
            new Preset("Rap", PresetGroup.Music, -13, -9, -4, 2, 8, 12, 2, -11, -2, 8),
            new Preset("Jazz", PresetGroup.Music, -8, 6, 0, 8, -8, 10, -2, 13, 8, 1),
            new Preset("Clássica", PresetGroup.Music, 0, 7, -1, -7, -12, -8, 0, 10, 4, -5),
            new Preset("Ao vivo", PresetGroup.Music, -6, 0, 4, 8, 9, 9, 5, 3, 2, 1),
            new Preset("Valorant 1", PresetGroup.Games, -6, -5, 0, -6, 0, 0, 6, -3, 2, 0),
            new Preset("Valorant 2", PresetGroup.Games, -2, 1, 4, 6, -2, 1, 3, 2, -3, 1),
            new Preset("Valorant 3", PresetGroup.Games, -10, -5, 10, -2, 3, 2, 0, 2, 3, 0),
            new Preset("CS 1", PresetGroup.Games, 10, -5, 10, -2, 3, 2, 2, 5, 3, 2),
            new Preset("CS 2", PresetGroup.Games, 4, 5, 0, -2, -2, 2, 2, 0, 3, 3),
            new Preset("Apex 1", PresetGroup.Games, 6, -4, 2, -2, -2, 2, 2, 2, -1, 0),
            new Preset("Apex 2", PresetGroup.Games, 3, 2, 0, 0, -2, -1, -1, 0, -1, -2),
            new Preset("PUBG 1", PresetGroup.Games, 5, 3, 10, -2, 3, 2, -3, 2, 3, 0),
            new Preset("PUBG 2", PresetGroup.Games, 10, -5, 10, -2, 3, 2, 2, 5, 3, 2),
            new Preset("PUBG 3", PresetGroup.Games, -2, -1, 0, 1, 2, 1, 0, -1, -2, -2),
            new Preset("CrossFire", PresetGroup.Games, 5, -1, 3, 2, -1, -1, 1, 0, 0, 1),
            new Preset("Delta Force", PresetGroup.Games, -3, -3, 11, 4, 8, 4, 4, 5, 5, 0),
        };

        // File format: one preset per line, "name|g1,g2,...,g10".
        public static List<Preset> LoadUserPresets()
        {
            string file = AppPaths.PresetsFile;
            var presets = new List<Preset>();
            if (!File.Exists(file))
            {
                // first run: bring over the custom preset the official app had
                presets.Add(new Preset("meu default", PresetGroup.User, 4, 5, -2, -1, 0, 3, 3, 6, 8, 4));
                SaveUserPresets(presets);
                return presets;
            }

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
