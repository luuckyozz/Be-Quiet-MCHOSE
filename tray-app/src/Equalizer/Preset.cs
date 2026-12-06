namespace BeQuiet.Tray.Equalizer
{
    internal enum PresetGroup
    {
        User,
        Music,
        Games,
    }

    internal sealed class Preset
    {
        public Preset(string name, PresetGroup group, params int[] bands)
        {
            Name = name;
            Group = group;
            Bands = bands;
        }

        public string Name { get; private set; }

        public PresetGroup Group { get; private set; }

        /// <summary>Gain of each band in dB, from 20 Hz to 20 kHz.</summary>
        public int[] Bands { get; private set; }

        public bool IsBuiltIn { get { return Group != PresetGroup.User; } }
    }
}
