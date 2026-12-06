using System;
using System.Runtime.InteropServices;
using BeQuiet.Tray.Equalizer.Interop;

namespace BeQuiet.Tray.Equalizer
{
    /// <summary>
    /// Reads and writes the 10-band EQ of the C-Media audio effect (CmApoIce) on the headset's
    /// playback endpoint. The values are effect properties of the "MCHOSE V9 PRO" output:
    /// <c>{bd341ffb-9fd1-4ed4-8159-7999d546ea8a},0</c> is the on/off switch and pids 1..10 are the
    /// band gains in dB (signed DWORD). The registry keys are protected, so writes go through the
    /// audio service with IAudioSystemEffectsPropertyStore, the same path the official app takes,
    /// which also notifies the effect immediately.
    /// </summary>
    internal static class CMediaApo
    {
        public const int BandCount = 10;
        public const uint EnabledProperty = 0;

        private const string HeadsetName = "MCHOSE";
        private static readonly Guid EqPropertyGroup = new Guid("bd341ffb-9fd1-4ed4-8159-7999d546ea8a");
        // Activation context the C-Media effect expects; without it Activate returns E_INVALIDARG.
        private static readonly Guid ActivationContext = new Guid("4c6c316b-c24f-421c-a266-690540cabd11");

        /// <summary>Opens the per-user effect property store, or returns null if the headset is not connected.</summary>
        public static IPropertyStore OpenUserStore(bool writable)
        {
            IMMDevice device = FindHeadsetOutput();
            if (device == null) return null;

            Guid iid = typeof(IAudioSystemEffectsPropertyStore).GUID;
            object instance;
            // activation parameter: a PROPVARIANT of type VT_CLSID pointing at the context GUID
            IntPtr variant = Marshal.AllocCoTaskMem(24), guid = Marshal.AllocCoTaskMem(16);
            try
            {
                for (int i = 0; i < 24; i++) Marshal.WriteByte(variant, i, 0);
                Marshal.Copy(ActivationContext.ToByteArray(), 0, guid, 16);
                Marshal.WriteInt16(variant, 0, (short)CoreAudio.VT_CLSID);
                Marshal.WriteIntPtr(variant, 8, guid);
                device.Activate(ref iid, CoreAudio.CLSCTX_ALL, variant, out instance);
            }
            finally
            {
                Marshal.FreeCoTaskMem(guid);
                Marshal.FreeCoTaskMem(variant);
            }

            var effects = (IAudioSystemEffectsPropertyStore)instance;
            IPropertyStore store;
            effects.OpenUserPropertyStore(writable ? CoreAudio.STGM_READWRITE : CoreAudio.STGM_READ, out store);
            return store;
        }

        /// <summary>Returns null when the value does not exist in this store.</summary>
        public static int? Read(IPropertyStore store, uint propertyId)
        {
            var key = new PROPERTYKEY(EqPropertyGroup, propertyId);
            PROPVARIANT value;
            store.GetValue(ref key, out value);
            int? result = null;
            if (value.vt == CoreAudio.VT_UI4 || value.vt == CoreAudio.VT_I4) result = value.i;
            CoreAudio.PropVariantClear(ref value);
            return result;
        }

        public static void Write(IPropertyStore store, uint propertyId, int value)
        {
            var key = new PROPERTYKEY(EqPropertyGroup, propertyId);
            var variant = new PROPVARIANT();
            variant.vt = CoreAudio.VT_UI4;
            variant.i = value;
            store.SetValue(ref key, ref variant);
        }

        // active playback endpoint whose name contains "MCHOSE"
        private static IMMDevice FindHeadsetOutput()
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            IMMDeviceCollection devices;
            enumerator.EnumAudioEndpoints(CoreAudio.eRender, CoreAudio.DEVICE_STATE_ACTIVE, out devices);
            uint count;
            devices.GetCount(out count);
            for (uint i = 0; i < count; i++)
            {
                IMMDevice device;
                devices.Item(i, out device);
                IPropertyStore properties;
                device.OpenPropertyStore((int)CoreAudio.STGM_READ, out properties);
                PROPERTYKEY key = CoreAudio.PKEY_Device_FriendlyName;
                PROPVARIANT value;
                properties.GetValue(ref key, out value);
                string name = value.vt == CoreAudio.VT_LPWSTR ? Marshal.PtrToStringUni(value.ptr) : null;
                CoreAudio.PropVariantClear(ref value);
                if (name != null && name.IndexOf(HeadsetName, StringComparison.OrdinalIgnoreCase) >= 0) return device;
            }
            return null;
        }
    }
}
