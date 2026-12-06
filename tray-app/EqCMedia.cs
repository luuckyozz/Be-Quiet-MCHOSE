// EQ de 10 bandas do efeito de audio da C-Media (CmApoIce) do MCHOSE V9 Pro.
// Os valores ficam nas propriedades de efeito da saida "MCHOSE V9 PRO":
//   {bd341ffb-9fd1-4ed4-8159-7999d546ea8a},0      = EQ ligado (1) / desligado (0)
//   {bd341ffb-9fd1-4ed4-8159-7999d546ea8a},1..10  = ganho de cada banda em dB (DWORD com sinal)
// O registro e protegido; a escrita passa pelo servico de audio via IAudioSystemEffectsPropertyStore,
// o mesmo caminho do app oficial (osConfLib.dll), que tambem avisa o efeito na hora.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

static class EqCMedia
{
    public static readonly Guid GrupoEq = new Guid("bd341ffb-9fd1-4ed4-8159-7999d546ea8a");
    public const int Bandas = 10;

    [StructLayout(LayoutKind.Sequential)]
    public struct PROPERTYKEY { public Guid fmtid; public uint pid; public PROPERTYKEY(Guid g, uint p) { fmtid = g; pid = p; } }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    public struct PROPVARIANT
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public IntPtr ptr;
        [FieldOffset(8)] public uint ui;
        [FieldOffset(8)] public int i;
    }
    const ushort VT_EMPTY = 0, VT_I4 = 3, VT_UI4 = 19, VT_LPWSTR = 31;

    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT pv);

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyStore
    {
        void GetCount(out uint n);
        void GetAt(uint i, out PROPERTYKEY k);
        void GetValue(ref PROPERTYKEY k, out PROPVARIANT v);
        void SetValue(ref PROPERTYKEY k, ref PROPVARIANT v);
        void Commit();
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        void Activate(ref Guid iid, int ctx, IntPtr par, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        void OpenPropertyStore(int stgm, out IPropertyStore ps);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        void GetState(out int st);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        void GetCount(out uint n);
        void Item(uint i, out IMMDevice d);
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(int fluxo, int estados, out IMMDeviceCollection c);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator { }

    [ComImport, Guid("302AE7F9-D7E0-43E4-971B-1F8293613D2A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSystemEffectsPropertyStore
    {
        void OpenDefaultPropertyStore(uint stgm, out IPropertyStore ps);
        void OpenUserPropertyStore(uint stgm, out IPropertyStore ps);
        void OpenVolatilePropertyStore(uint stgm, out IPropertyStore ps);
        void ResetUserPropertyStore();
        void ResetVolatilePropertyStore();
    }

    const int eRender = 0, DEVICE_STATE_ACTIVE = 1, CLSCTX_ALL = 23;
    public const uint STGM_READ = 0, STGM_READWRITE = 2;
    static readonly PROPERTYKEY PKEY_Device_FriendlyName = new PROPERTYKEY(new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), 14);

    // saida de audio ativa cujo nome contem "MCHOSE"; null se o fone nao estiver conectado
    static IMMDevice AcharSaida(out string nome)
    {
        nome = null;
        var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDeviceCollection col;
        en.EnumAudioEndpoints(eRender, DEVICE_STATE_ACTIVE, out col);
        uint n; col.GetCount(out n);
        for (uint i = 0; i < n; i++)
        {
            IMMDevice d; col.Item(i, out d);
            IPropertyStore ps; d.OpenPropertyStore((int)STGM_READ, out ps);
            var k = PKEY_Device_FriendlyName;
            PROPVARIANT v; ps.GetValue(ref k, out v);
            string s = v.vt == VT_LPWSTR ? Marshal.PtrToStringUni(v.ptr) : null;
            PropVariantClear(ref v);
            if (s != null && s.IndexOf("MCHOSE", StringComparison.OrdinalIgnoreCase) >= 0) { nome = s; return d; }
        }
        return null;
    }

    public enum Loja { Padrao, Usuario, Volatil }

    // contexto do efeito C-Media; Guid.Empty = sem parametro de ativacao
    public static Guid Contexto = Guid.Empty;

    public static IPropertyStore Abrir(Loja loja, bool escrever, out string nomeSaida)
    {
        IMMDevice d = AcharSaida(out nomeSaida);
        if (d == null) return null;
        Guid iid = typeof(IAudioSystemEffectsPropertyStore).GUID;
        object o;
        if (Contexto == Guid.Empty) d.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out o);
        else
        {
            // PROPVARIANT VT_CLSID apontando para o GUID do contexto
            IntPtr pv = Marshal.AllocCoTaskMem(24), pg = Marshal.AllocCoTaskMem(16);
            try
            {
                for (int i = 0; i < 24; i++) Marshal.WriteByte(pv, i, 0);
                Marshal.Copy(Contexto.ToByteArray(), 0, pg, 16);
                Marshal.WriteInt16(pv, 0, 72);
                Marshal.WriteIntPtr(pv, 8, pg);
                d.Activate(ref iid, CLSCTX_ALL, pv, out o);
            }
            finally { Marshal.FreeCoTaskMem(pg); Marshal.FreeCoTaskMem(pv); }
        }
        var fx = (IAudioSystemEffectsPropertyStore)o;
        IPropertyStore ps;
        uint modo = escrever ? STGM_READWRITE : STGM_READ;
        if (loja == Loja.Padrao) fx.OpenDefaultPropertyStore(modo, out ps);
        else if (loja == Loja.Usuario) fx.OpenUserPropertyStore(modo, out ps);
        else fx.OpenVolatilePropertyStore(modo, out ps);
        return ps;
    }

    // devolve null se o valor nao existir nessa loja
    public static int? Ler(IPropertyStore ps, uint pid)
    {
        var k = new PROPERTYKEY(GrupoEq, pid);
        PROPVARIANT v; ps.GetValue(ref k, out v);
        int? r = null;
        if (v.vt == VT_UI4 || v.vt == VT_I4) r = v.i;
        PropVariantClear(ref v);
        return r;
    }

    public static void Gravar(IPropertyStore ps, uint pid, int valor)
    {
        var k = new PROPERTYKEY(GrupoEq, pid);
        var v = new PROPVARIANT(); v.vt = VT_UI4; v.i = valor;
        ps.SetValue(ref k, ref v);
    }
}
