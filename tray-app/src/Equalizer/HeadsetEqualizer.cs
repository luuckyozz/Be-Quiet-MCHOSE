using System;
using BeQuiet.Tray.Equalizer.Interop;
using BeQuiet.Tray.Infrastructure;

namespace BeQuiet.Tray.Equalizer
{
    /// <summary>High-level access to the headset EQ. Changes apply live.</summary>
    internal static class HeadsetEqualizer
    {
        private static IPropertyStore _store;

        public static bool IsEnabled()
        {
            return WithStore(store => (CMediaApo.Read(store, CMediaApo.EnabledProperty) ?? 0) != 0);
        }

        public static int[] ReadBands()
        {
            return WithStore(store =>
            {
                var bands = new int[CMediaApo.BandCount];
                for (int i = 0; i < bands.Length; i++) bands[i] = CMediaApo.Read(store, BandProperty(i)) ?? 0;
                return bands;
            });
        }

        public static void SetBand(int band, int gainDb)
        {
            WithStore(store =>
            {
                CMediaApo.Write(store, BandProperty(band), gainDb);
                store.Commit();
                return true;
            });
        }

        public static void SetBands(int[] gainsDb)
        {
            WithStore(store =>
            {
                for (int i = 0; i < gainsDb.Length; i++) CMediaApo.Write(store, BandProperty(i), gainsDb[i]);
                store.Commit();
                return true;
            });
        }

        public static void SetEnabled(bool enabled)
        {
            WithStore(store =>
            {
                CMediaApo.Write(store, CMediaApo.EnabledProperty, enabled ? 1 : 0);
                store.Commit();
                return true;
            });
        }

        /// <summary>Drops the cached store so the next call reopens the device.</summary>
        public static void Reset()
        {
            _store = null;
        }

        private static uint BandProperty(int band)
        {
            return (uint)(band + 1);
        }

        private static IPropertyStore Store()
        {
            if (_store == null)
            {
                _store = CMediaApo.OpenUserStore(true);
                if (_store == null) throw new InvalidOperationException("Fone MCHOSE não conectado.");
            }
            return _store;
        }

        // The headset may have reconnected since the store was opened: on failure, reopen and retry once.
        private static T WithStore<T>(Func<IPropertyStore, T> action)
        {
            try
            {
                return action(Store());
            }
            catch (Exception e)
            {
                Log.Write("eq: " + e.Message + ", reopening the device");
                _store = null;
                return action(Store());
            }
        }
    }
}
