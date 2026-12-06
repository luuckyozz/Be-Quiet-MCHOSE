// Avisos MCHOSE: bip de mic e aviso de bateria para o MCHOSE V9 Pro, tocados pelo PC.
//
// - Mic: o fone muta por dentro e manda silencio quase perfeito (pico ~1e-5) pelo microfone USB;
//   ligado, o ruido de fundo fica em ~2e-3. O programa escuta o microfone e toca um bip quando
//   o estado muda. O bip sai pelo PC, entao a musica nao corta.
// - Bateria: o receptor manda sozinho, no canal HID 0x55 (page 0xFF90), a mensagem
//   "65 <bateria %> <estado>". O programa so escuta, nunca envia nada ao fone.
//
// Compilar: compilar.cmd (usa o csc do .NET Framework 4 que vem com o Windows).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

static class Programa
{
    [STAThread]
    static void Main()
    {
        bool novo;
        using (var m = new Mutex(true, "AvisosMCHOSE_unico", out novo))
        {
            if (!novo) return;
            Application.EnableVisualStyles();
            Application.Run(new Bandeja());
        }
    }
}

static class Log
{
    static readonly object trava = new object();
    static readonly string arq;
    static Log()
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AvisosMCHOSE");
        Directory.CreateDirectory(dir);
        arq = Path.Combine(dir, "log.txt");
    }
    public static void Escrever(string msg)
    {
        lock (trava)
        {
            try
            {
                var fi = new FileInfo(arq);
                if (fi.Exists && fi.Length > 512 * 1024) fi.Delete();
                File.AppendAllText(arq, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + msg + Environment.NewLine);
            }
            catch { }
        }
    }
    public static string Caminho { get { return arq; } }
}

// ---------------------------------------------------------------------------------------------
// Configuracao em HKCU\Software\AvisosMCHOSE
// ---------------------------------------------------------------------------------------------
static class Config
{
    const string Chave = @"Software\AvisosMCHOSE";
    const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string NomeRun = "AvisosMCHOSE";

    public static bool Ler(string nome, bool padrao)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Chave))
        {
            object v = k == null ? null : k.GetValue(nome);
            return v == null ? padrao : Convert.ToInt32(v) != 0;
        }
    }
    public static void Gravar(string nome, bool valor)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Chave)) k.SetValue(nome, valor ? 1 : 0, RegistryValueKind.DWord);
    }
    public static int LerInt(string nome, int padrao)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Chave))
        {
            object v = k == null ? null : k.GetValue(nome);
            return v == null ? padrao : Convert.ToInt32(v);
        }
    }
    public static void GravarInt(string nome, int valor)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(Chave)) k.SetValue(nome, valor, RegistryValueKind.DWord);
    }
    public static bool IniciaComWindows
    {
        get { using (var k = Registry.CurrentUser.OpenSubKey(Run)) return k != null && k.GetValue(NomeRun) != null; }
        set
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Run))
            {
                if (value) k.SetValue(NomeRun, "\"" + Application.ExecutablePath + "\"");
                else k.DeleteValue(NomeRun, false);
            }
        }
    }
}

// ---------------------------------------------------------------------------------------------
// winmm: captura (waveIn) e reproducao (waveOut) em PCM 16 bits mono
// ---------------------------------------------------------------------------------------------
static class WinMM
{
    [StructLayout(LayoutKind.Sequential)]
    public struct WAVEFORMATEX
    {
        public ushort wFormatTag, nChannels;
        public uint nSamplesPerSec, nAvgBytesPerSec;
        public ushort nBlockAlign, wBitsPerSample, cbSize;
        public static WAVEFORMATEX Pcm16Mono(int taxa)
        {
            var f = new WAVEFORMATEX();
            f.wFormatTag = 1; f.nChannels = 1; f.nSamplesPerSec = (uint)taxa;
            f.wBitsPerSample = 16; f.nBlockAlign = 2; f.nAvgBytesPerSec = (uint)taxa * 2; f.cbSize = 0;
            return f;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WAVEHDR
    {
        public IntPtr lpData;
        public uint dwBufferLength, dwBytesRecorded;
        public IntPtr dwUser;
        public uint dwFlags, dwLoops;
        public IntPtr lpNext, reserved;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WAVEINCAPS
    {
        public ushort wMid, wPid; public uint vDriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
        public uint dwFormats; public ushort wChannels, wReserved1;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WAVEOUTCAPS
    {
        public ushort wMid, wPid; public uint vDriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
        public uint dwFormats; public ushort wChannels, wReserved1; public uint dwSupport;
    }

    public const uint WAVE_MAPPER = 0xFFFFFFFF;
    public const uint CALLBACK_EVENT = 0x00050000;
    public const uint WHDR_DONE = 0x1;

    [DllImport("winmm.dll")] public static extern uint waveInGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "waveInGetDevCapsW")]
    public static extern int waveInGetDevCaps(UIntPtr id, ref WAVEINCAPS caps, uint tam);
    [DllImport("winmm.dll")] public static extern int waveInOpen(out IntPtr h, uint id, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, uint flags);
    [DllImport("winmm.dll")] public static extern int waveInPrepareHeader(IntPtr h, IntPtr hdr, uint tam);
    [DllImport("winmm.dll")] public static extern int waveInUnprepareHeader(IntPtr h, IntPtr hdr, uint tam);
    [DllImport("winmm.dll")] public static extern int waveInAddBuffer(IntPtr h, IntPtr hdr, uint tam);
    [DllImport("winmm.dll")] public static extern int waveInStart(IntPtr h);
    [DllImport("winmm.dll")] public static extern int waveInReset(IntPtr h);
    [DllImport("winmm.dll")] public static extern int waveInClose(IntPtr h);

    [DllImport("winmm.dll")] public static extern uint waveOutGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "waveOutGetDevCapsW")]
    public static extern int waveOutGetDevCaps(UIntPtr id, ref WAVEOUTCAPS caps, uint tam);
    [DllImport("winmm.dll")] public static extern int waveOutOpen(out IntPtr h, uint id, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, uint flags);
    [DllImport("winmm.dll")] public static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, uint tam);
    [DllImport("winmm.dll")] public static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, uint tam);
    [DllImport("winmm.dll")] public static extern int waveOutWrite(IntPtr h, IntPtr hdr, uint tam);
    [DllImport("winmm.dll")] public static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")] public static extern int waveOutClose(IntPtr h);

    public static readonly int TamHdr = Marshal.SizeOf(typeof(WAVEHDR));
    public static readonly int OffFlags = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwFlags");
    public static readonly int OffGravados = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwBytesRecorded");

    // procura o dispositivo do MCHOSE pelo nome; null se nao achar
    public static uint? AcharEntrada(string trecho)
    {
        uint n = waveInGetNumDevs();
        for (uint i = 0; i < n; i++)
        {
            var c = new WAVEINCAPS();
            if (waveInGetDevCaps(new UIntPtr(i), ref c, (uint)Marshal.SizeOf(c)) == 0 &&
                c.szPname != null && c.szPname.IndexOf(trecho, StringComparison.OrdinalIgnoreCase) >= 0)
                return i;
        }
        return null;
    }
    public static uint? AcharSaida(string trecho)
    {
        uint n = waveOutGetNumDevs();
        for (uint i = 0; i < n; i++)
        {
            var c = new WAVEOUTCAPS();
            if (waveOutGetDevCaps(new UIntPtr(i), ref c, (uint)Marshal.SizeOf(c)) == 0 &&
                c.szPname != null && c.szPname.IndexOf(trecho, StringComparison.OrdinalIgnoreCase) >= 0)
                return i;
        }
        return null;
    }
}

// ---------------------------------------------------------------------------------------------
// Sons gerados na hora
// ---------------------------------------------------------------------------------------------
static class Som
{
    const int Taxa = 48000;
    static readonly object trava = new object();

    // nota suave tipo marimba: ataque rapido, decaimento exponencial e um brilho curto no inicio
    static void Nota(double[] mix, double inicio, double freq, double vol)
    {
        int ini = (int)(inicio * Taxa), n = (int)(0.32 * Taxa), ataque = Taxa * 4 / 1000;
        for (int i = 0; i < n && ini + i < mix.Length; i++)
        {
            double t = i / (double)Taxa;
            double env = (i < ataque ? i / (double)ataque : 1.0) * Math.Exp(-t / 0.075);
            double brilho = Math.Exp(-t / 0.018);
            double v = Math.Sin(2 * Math.PI * freq * t)
                     + 0.30 * brilho * Math.Sin(2 * Math.PI * freq * 2 * t)
                     + 0.08 * brilho * Math.Sin(2 * Math.PI * freq * 4 * t);
            mix[ini + i] += v * env * vol;
        }
    }

    static short[] Melodia(double espaco, double vol, params double[] freqs)
    {
        var mix = new double[(int)((espaco * (freqs.Length - 1) + 0.34) * Taxa)];
        for (int k = 0; k < freqs.Length; k++) Nota(mix, k * espaco, freqs[k], vol);
        var pcm = new short[mix.Length];
        for (int i = 0; i < mix.Length; i++)
        {
            double fim = Math.Min(1.0, (mix.Length - 1 - i) / (Taxa * 0.01));   // 10 ms de fade no final
            pcm[i] = (short)Math.Max(-32767, Math.Min(32767, mix[i] * fim * 32767));
        }
        return pcm;
    }

    // notas: sol5 = 784, re5 = 587, la5 = 880, mi5 = 659, do5 = 523, la4 = 440
    public static readonly short[] Mutou = Melodia(0.075, 0.10, 784, 587);
    public static readonly short[] Desmutou = Melodia(0.075, 0.10, 587, 880);
    public static readonly short[] BateriaFraca = Melodia(0.12, 0.11, 659, 523, 440);

    // toca no fone do MCHOSE (se achar a saida dele), senao na saida padrao; nao bloqueia
    public static void Tocar(short[] pcm)
    {
        ThreadPool.QueueUserWorkItem(delegate { TocarAgora(pcm); });
    }

    static void TocarAgora(short[] pcm)
    {
        lock (trava)
        {
            uint? achado = WinMM.AcharSaida("MCHOSE");
            uint disp = achado.HasValue ? achado.Value : WinMM.WAVE_MAPPER;
            var fmt = WinMM.WAVEFORMATEX.Pcm16Mono(Taxa);
            IntPtr h;
            if (WinMM.waveOutOpen(out h, disp, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0) return;
            int bytes = pcm.Length * 2;
            IntPtr dados = Marshal.AllocHGlobal(bytes), hdr = Marshal.AllocHGlobal(WinMM.TamHdr);
            try
            {
                Marshal.Copy(pcm, 0, dados, pcm.Length);
                var w = new WinMM.WAVEHDR();
                w.lpData = dados; w.dwBufferLength = (uint)bytes;
                Marshal.StructureToPtr(w, hdr, false);
                WinMM.waveOutPrepareHeader(h, hdr, (uint)WinMM.TamHdr);
                WinMM.waveOutWrite(h, hdr, (uint)WinMM.TamHdr);
                var limite = DateTime.UtcNow.AddSeconds(3);
                while ((Marshal.ReadInt32(hdr, WinMM.OffFlags) & WinMM.WHDR_DONE) == 0 && DateTime.UtcNow < limite)
                    Thread.Sleep(10);
                WinMM.waveOutReset(h);
                WinMM.waveOutUnprepareHeader(h, hdr, (uint)WinMM.TamHdr);
            }
            finally
            {
                WinMM.waveOutClose(h);
                Marshal.FreeHGlobal(hdr); Marshal.FreeHGlobal(dados);
            }
        }
    }
}

// ---------------------------------------------------------------------------------------------
// Detector de mute: escuta o microfone do MCHOSE em blocos de 50 ms
// ---------------------------------------------------------------------------------------------
class DetectorMic
{
    const int Taxa = 16000, AmostrasBloco = Taxa / 20, NBuffers = 4;
    // em 16 bits, mutado da 0 (o pico de ~1e-5 fica abaixo de 1 degrau) e ligado da ~60;
    // 3 degraus (~1e-4, -80 dB) fica no meio com folga
    const int Limiar = 3;
    const int Confirmar = 3;   // blocos seguidos para aceitar a troca (~150 ms)

    public event Action<bool> MudouEstado;    // true = mutado
    public event Action<bool> MudouConexao;   // true = microfone do MCHOSE aberto
    public bool? Mutado { get; private set; }

    public void Iniciar()
    {
        var t = new Thread(Laco); t.IsBackground = true; t.Name = "mic"; t.Start();
    }

    void Laco()
    {
        while (true)
        {
            try
            {
                uint? disp = WinMM.AcharEntrada("MCHOSE");
                if (disp.HasValue) Capturar(disp.Value);
            }
            catch (Exception e) { Log.Escrever("mic: erro " + e.Message); }
            if (MudouConexao != null) MudouConexao(false);
            Thread.Sleep(3000);
        }
    }

    void Capturar(uint disp)
    {
        var fmt = WinMM.WAVEFORMATEX.Pcm16Mono(Taxa);
        var evento = new AutoResetEvent(false);
        IntPtr h;
        int r = WinMM.waveInOpen(out h, disp, ref fmt, evento.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, WinMM.CALLBACK_EVENT);
        if (r != 0) { Log.Escrever("mic: waveInOpen falhou " + r); evento.Dispose(); return; }

        int bytes = AmostrasBloco * 2;
        var hdrs = new IntPtr[NBuffers];
        var dados = new IntPtr[NBuffers];
        var amostras = new short[AmostrasBloco];
        try
        {
            for (int i = 0; i < NBuffers; i++)
            {
                dados[i] = Marshal.AllocHGlobal(bytes);
                hdrs[i] = Marshal.AllocHGlobal(WinMM.TamHdr);
                var w = new WinMM.WAVEHDR();
                w.lpData = dados[i]; w.dwBufferLength = (uint)bytes;
                Marshal.StructureToPtr(w, hdrs[i], false);
                WinMM.waveInPrepareHeader(h, hdrs[i], (uint)WinMM.TamHdr);
                WinMM.waveInAddBuffer(h, hdrs[i], (uint)WinMM.TamHdr);
            }
            WinMM.waveInStart(h);
            Log.Escrever("mic: ouvindo dispositivo " + disp);
            if (MudouConexao != null) MudouConexao(true);

            Mutado = null;
            int seguidosMudo = 0, seguidosSom = 0, prox = 0;
            DateTime ultimoBloco = DateTime.UtcNow;
            while (true)
            {
                evento.WaitOne(500);
                bool chegou = false;
                while ((Marshal.ReadInt32(hdrs[prox], WinMM.OffFlags) & WinMM.WHDR_DONE) != 0)
                {
                    chegou = true;
                    int n = Marshal.ReadInt32(hdrs[prox], WinMM.OffGravados) / 2;
                    if (n > amostras.Length) n = amostras.Length;
                    Marshal.Copy(dados[prox], amostras, 0, n);
                    int pico = 0;
                    for (int i = 0; i < n; i++) { int a = Math.Abs((int)amostras[i]); if (a > pico) pico = a; }

                    if (n > 0)
                    {
                        if (pico <= Limiar) { seguidosMudo++; seguidosSom = 0; } else { seguidosSom++; seguidosMudo = 0; }
                        bool? novo = Mutado;
                        if (seguidosMudo >= Confirmar) novo = true;
                        if (seguidosSom >= Confirmar) novo = false;
                        if (novo != Mutado)
                        {
                            bool primeiro = !Mutado.HasValue;
                            Mutado = novo;
                            Log.Escrever("mic: " + (novo.Value ? "MUTADO" : "LIGADO") + " (pico " + pico + ")" + (primeiro ? " [estado inicial]" : ""));
                            if (!primeiro && MudouEstado != null) MudouEstado(novo.Value);
                            else if (primeiro && MudouEstado != null) MudouEstadoSilencioso(novo.Value);
                        }
                    }

                    int f = Marshal.ReadInt32(hdrs[prox], WinMM.OffFlags);
                    Marshal.WriteInt32(hdrs[prox], WinMM.OffFlags, f & ~(int)WinMM.WHDR_DONE);
                    WinMM.waveInAddBuffer(h, hdrs[prox], (uint)WinMM.TamHdr);
                    prox = (prox + 1) % NBuffers;
                }
                if (chegou) ultimoBloco = DateTime.UtcNow;
                else if ((DateTime.UtcNow - ultimoBloco).TotalSeconds > 2)
                {
                    Log.Escrever("mic: parou de chegar audio, reabrindo");
                    return;
                }
            }
        }
        finally
        {
            WinMM.waveInReset(h);
            for (int i = 0; i < NBuffers; i++)
            {
                if (hdrs[i] != IntPtr.Zero) { WinMM.waveInUnprepareHeader(h, hdrs[i], (uint)WinMM.TamHdr); Marshal.FreeHGlobal(hdrs[i]); }
                if (dados[i] != IntPtr.Zero) Marshal.FreeHGlobal(dados[i]);
            }
            WinMM.waveInClose(h);
            evento.Dispose();
            Mutado = null;
        }
    }

    // estado inicial: so atualiza o icone, sem bip
    public event Action<bool> EstadoInicial;
    void MudouEstadoSilencioso(bool m) { if (EstadoInicial != null) EstadoInicial(m); }
}

// ---------------------------------------------------------------------------------------------
// Bateria: escuta o canal HID 0x55 (page 0xFF90) do receptor
// ---------------------------------------------------------------------------------------------
class LeitorBateria
{
    const string IdReceptor = "vid_291d&pid_385d";
    const ushort PaginaStatus = 0xFF90;

    public event Action<int, int> Bateria;   // (porcentagem, byte de estado)

    [StructLayout(LayoutKind.Sequential)]
    struct SP_DEVICE_INTERFACE_DATA { public uint cbSize; public Guid InterfaceClassGuid; public uint Flags; public IntPtr Reserved; }

    [StructLayout(LayoutKind.Sequential)]
    struct HIDP_CAPS
    {
        public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
        public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices,
                      NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices,
                      NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
    }

    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr pp);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr pp);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr pp, out HIDP_CAPS caps);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr enumerador, IntPtr hwnd, uint flags);
    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr devInfo, ref Guid g, uint idx, ref SP_DEVICE_INTERFACE_DATA d);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA d, IntPtr detalhe, uint tam, out uint req, IntPtr devInfo);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string nome, uint acesso, uint compart, IntPtr seg, uint criacao, uint flags, IntPtr modelo);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadFile(SafeFileHandle h, byte[] buf, uint n, out uint lidos, IntPtr ov);

    const uint GENERIC_READ = 0x80000000, FILE_SHARE_RW = 3, OPEN_EXISTING = 3;
    const uint DIGCF_PRESENT = 0x2, DIGCF_DEVICEINTERFACE = 0x10;

    public void Iniciar()
    {
        var t = new Thread(Laco); t.IsBackground = true; t.Name = "hid"; t.Start();
    }

    void Laco()
    {
        while (true)
        {
            try
            {
                int tam;
                SafeFileHandle h = Abrir(out tam);
                if (h != null) using (h) Ler(h, tam);
            }
            catch (Exception e) { Log.Escrever("hid: erro " + e.Message); }
            Thread.Sleep(3000);
        }
    }

    static IEnumerable<string> Caminhos()
    {
        Guid g; HidD_GetHidGuid(out g);
        IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        var lista = new List<string>();
        try
        {
            var d = new SP_DEVICE_INTERFACE_DATA(); d.cbSize = (uint)Marshal.SizeOf(d);
            for (uint i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d); i++)
            {
                uint req;
                SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out req, IntPtr.Zero);
                IntPtr det = Marshal.AllocHGlobal((int)req);
                try
                {
                    Marshal.WriteInt32(det, IntPtr.Size == 8 ? 8 : 6);
                    if (SetupDiGetDeviceInterfaceDetail(set, ref d, det, req, out req, IntPtr.Zero))
                        lista.Add(Marshal.PtrToStringUni(new IntPtr(det.ToInt64() + 4)));
                }
                finally { Marshal.FreeHGlobal(det); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return lista;
    }

    static SafeFileHandle Abrir(out int tamRelatorio)
    {
        tamRelatorio = 0;
        foreach (string c in Caminhos())
        {
            if (c.ToLowerInvariant().IndexOf(IdReceptor) < 0) continue;
            SafeFileHandle h = CreateFile(c, GENERIC_READ, FILE_SHARE_RW, IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);
            if (h.IsInvalid) continue;
            IntPtr pp;
            if (HidD_GetPreparsedData(h, out pp))
            {
                HIDP_CAPS caps;
                HidP_GetCaps(pp, out caps);
                HidD_FreePreparsedData(pp);
                if (caps.UsagePage == PaginaStatus && caps.InputReportByteLength > 0)
                {
                    tamRelatorio = caps.InputReportByteLength;
                    Log.Escrever("hid: escutando canal de status do receptor");
                    return h;
                }
            }
            h.Dispose();
        }
        return null;
    }

    void Ler(SafeFileHandle h, int tam)
    {
        var buf = new byte[tam];
        while (true)
        {
            uint lidos;
            if (!ReadFile(h, buf, (uint)tam, out lidos, IntPtr.Zero))
            {
                Log.Escrever("hid: leitura parou (erro " + Marshal.GetLastWin32Error() + "), reconectando");
                return;
            }
            if (lidos < 4 || buf[0] != 0x55) continue;
            // registra toda mensagem do canal, para mapear o que mais o fone manda
            Log.Escrever("hid: 55 " + BitConverter.ToString(buf, 1, Math.Min(8, (int)lidos - 1)).Replace("-", " "));
            if (buf[1] == 0x65 && buf[2] <= 100 && Bateria != null) Bateria(buf[2], buf[3]);
        }
    }
}

// ---------------------------------------------------------------------------------------------
// Icone na bandeja
// ---------------------------------------------------------------------------------------------
class Bandeja : ApplicationContext
{
    readonly NotifyIcon icone = new NotifyIcon();
    readonly Control ui = new Control();
    readonly DetectorMic mic = new DetectorMic();
    readonly LeitorBateria hid = new LeitorBateria();
    PainelBandeja painel;

    static readonly int[] Limites = { 20, 10, 5 };
    int bateria = -1, ultimoLimiteAvisado = int.MaxValue;
    bool? mutado;
    bool micConectado;
    // estado do fone pelo HID: 0x02 = conectado; desligado chega como "65 00 1A"
    bool foneLigado = true, proximaLeituraDuvidosa = true;
    bool bipLigado, avisoBateria, bateriaAntiga;
    DateTime semBipAte = DateTime.MinValue;
    IntPtr hIconeAtual = IntPtr.Zero;

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

    public Bandeja()
    {
        ui.CreateControl();
        bipLigado = Config.Ler("BipMic", true);
        bateria = Config.LerInt("UltimaBateria", -1);
        bateriaAntiga = bateria >= 0;
        avisoBateria = Config.Ler("AvisoBateria", true);

        painel = new PainelBandeja();
        painel.Bip.Chave.Ligado = bipLigado;
        painel.AvisoBateria.Chave.Ligado = avisoBateria;
        painel.Inicio.Chave.Ligado = Config.IniciaComWindows;
        painel.Bip.Chave.Mudou += delegate { bipLigado = painel.Bip.Chave.Ligado; Config.Gravar("BipMic", bipLigado); };
        painel.AvisoBateria.Chave.Mudou += delegate { avisoBateria = painel.AvisoBateria.Chave.Ligado; Config.Gravar("AvisoBateria", avisoBateria); };
        painel.Inicio.Chave.Mudou += delegate { Config.IniciaComWindows = painel.Inicio.Chave.Ligado; painel.Inicio.Chave.Ligado = Config.IniciaComWindows; };
        painel.Equalizador.Click += delegate { painel.Hide(); AbrirEq(); };
        var menuSons = new ContextMenuStrip { Renderer = new RenderEscuro(), ShowImageMargin = false, Font = Tema.Fonte(10f, FontStyle.Regular) };
        menuSons.Items.Add("Mutar", null, delegate { Som.Tocar(Som.Mutou); });
        menuSons.Items.Add("Desmutar", null, delegate { Som.Tocar(Som.Desmutou); });
        menuSons.Items.Add("Bateria fraca (com notificação)", null, delegate
        {
            Som.Tocar(Som.BateriaFraca);
            icone.ShowBalloonTip(5000, "Bateria fraca (teste)", "O fone está com " + (bateria > 0 ? bateria : 20) + "%.", ToolTipIcon.Warning);
        });
        // o menu abre por cima do painel; o painel nao pode sumir quando o menu pega o foco
        menuSons.Opening += delegate { painel.SegurarAberto = true; };
        menuSons.Closed += delegate { painel.SegurarAberto = false; painel.Activate(); };
        painel.TestarBip.Click += delegate { menuSons.Show(painel.TestarBip, new Point(0, -menuSons.PreferredSize.Height - 4)); };
        painel.AbrirLog.Click += delegate { try { System.Diagnostics.Process.Start(Log.Caminho); } catch { } };
        painel.Sair.Click += delegate { Sair(); };

        icone.MouseUp += (s, e) =>
        {
            if (e.Button != MouseButtons.Left && e.Button != MouseButtons.Right) return;
            if (painel.Visible) { painel.Hide(); return; }
            // o clique no icone tira o foco do painel antes de chegar aqui: nao reabrir logo em seguida
            if ((DateTime.UtcNow - painel.EscondidoEm).TotalMilliseconds < 300) return;
            painel.MostrarPertoDaBandeja();
        };
        icone.DoubleClick += delegate { painel.Hide(); AbrirEq(); };
        icone.Visible = true;
        Atualizar();

        mic.EstadoInicial += m => Na(() => { mutado = m; Atualizar(); });
        mic.MudouEstado += m => Na(() =>
        {
            mutado = m; Atualizar();
            // o mic do receptor troca de estado sozinho quando o fone liga ou desliga: sem bip nessas horas
            if (!foneLigado || DateTime.UtcNow < semBipAte) { Log.Escrever("mic: troca ignorada (fone ligando/desligando)"); return; }
            if (bipLigado) Som.Tocar(m ? Som.Mutou : Som.Desmutou);
        });
        mic.MudouConexao += c => Na(() => { micConectado = c; if (!c) mutado = null; Atualizar(); });
        hid.Bateria += (pct, estado) => Na(() => NovaBateria(pct, estado));

        Log.Escrever("iniciado");
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--eq") >= 0) ui.BeginInvoke((Action)AbrirEq);
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--painel") >= 0) ui.BeginInvoke((Action)(() => painel.MostrarPertoDaBandeja()));
        mic.Iniciar();
        hid.Iniciar();
    }

    EqJanela janelaEq;
    void AbrirEq()
    {
        if (janelaEq == null || janelaEq.IsDisposed)
        {
            janelaEq = new EqJanela();
            janelaEq.FormClosed += delegate { janelaEq = null; };
            janelaEq.Show();
        }
        else
        {
            if (janelaEq.WindowState == FormWindowState.Minimized) janelaEq.WindowState = FormWindowState.Normal;
            janelaEq.Activate();
        }
    }

    void Na(Action a) { try { ui.BeginInvoke(a); } catch { } }

    void NovaBateria(int pct, int estado)
    {
        if (estado == 0x1A || pct == 0)
        {
            if (foneLigado) Log.Escrever("fone: desligado");
            foneLigado = false; proximaLeituraDuvidosa = true; bateriaAntiga = true;
            Atualizar();
            return;
        }
        if (!foneLigado)
        {
            Log.Escrever("fone: ligado");
            foneLigado = true;
            semBipAte = DateTime.UtcNow.AddSeconds(6);
        }
        bateria = pct; bateriaAntiga = false;
        Config.GravarInt("UltimaBateria", pct);
        // a primeira leitura depois de conectar vem arredondada para cima (50 em vez de 40):
        // mostra, mas nao usa para avisar nem para rearmar os avisos
        if (proximaLeituraDuvidosa) { proximaLeituraDuvidosa = false; Atualizar(); return; }
        // avisa ao cruzar 20, 10 e 5 para baixo; rearma quando a bateria sobe 5 pontos acima do limite
        foreach (int lim in Limites)
        {
            if (pct <= lim && lim < ultimoLimiteAvisado)
            {
                ultimoLimiteAvisado = lim;
                if (avisoBateria)
                {
                    Som.Tocar(Som.BateriaFraca);
                    icone.ShowBalloonTip(5000, "Bateria fraca", "O fone está com " + pct + "%.", ToolTipIcon.Warning);
                }
            }
        }
        if (ultimoLimiteAvisado != int.MaxValue && pct >= ultimoLimiteAvisado + 5)
        {
            ultimoLimiteAvisado = int.MaxValue;
            foreach (int lim in Limites) if (pct <= lim) ultimoLimiteAvisado = lim;
        }
        Atualizar();
    }

    void Atualizar()
    {
        string bat = !foneLigado ? "Fone desligado" : bateria < 0 ? "Bateria: aguardando" : "Bateria " + bateria + "%" + (bateriaAntiga ? " (última leitura)" : "");
        string m = !foneLigado ? "" : !micConectado ? "Mic não encontrado" :
                   !mutado.HasValue ? "Mic: verificando" : (mutado.Value ? "Mic mutado" : "Mic ligado");
        string dica = "MCHOSE V9 Pro\n" + bat + (m != "" ? "\n" + m : "");
        icone.Text = dica.Length > 63 ? dica.Substring(0, 63) : dica;

        painel.Resumo.Bateria = bateria; painel.Resumo.FoneLigado = foneLigado; painel.Resumo.BateriaAntiga = bateriaAntiga;
        painel.Resumo.MicConectado = micConectado; painel.Resumo.Mutado = mutado;
        painel.Resumo.Invalidate();
        painel.Status(!foneLigado ? "Fone desligado" : micConectado ? "Conectado pelo receptor 2.4G" : "Procurando o receptor...");

        int tam = SystemInformation.SmallIconSize.Width;
        using (var bmp = IconeBandeja.Desenhar(tam, bateria, foneLigado, micConectado ? mutado : null))
        {
            IntPtr novo = bmp.GetHicon();
            icone.Icon = Icon.FromHandle(novo);
            if (hIconeAtual != IntPtr.Zero) DestroyIcon(hIconeAtual);
            hIconeAtual = novo;
        }
    }

    void Sair()
    {
        Log.Escrever("encerrado");
        icone.Visible = false;
        icone.Dispose();
        ExitThread();
    }
}
