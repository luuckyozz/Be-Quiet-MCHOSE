// Janela do equalizador: 10 bandas, presets do app oficial + presets do usuario, aplica ao vivo.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Tema
{
    public static readonly Color Fundo = Color.FromArgb(0x0f, 0x0f, 0x0f);
    public static readonly Color Superficie = Color.FromArgb(0x1a, 0x1a, 0x1d);
    public static readonly Color Superficie2 = Color.FromArgb(0x23, 0x23, 0x27);
    public static readonly Color Linha = Color.FromArgb(0x2e, 0x2e, 0x34);
    public static readonly Color Indigo = Color.FromArgb(0x27, 0x26, 0xee);
    public static readonly Color Acento = Color.FromArgb(0x81, 0x80, 0xff);
    public static readonly Color Texto = Color.FromArgb(0xf2, 0xf2, 0xf5);
    public static readonly Color TextoFraco = Color.FromArgb(0x8a, 0x8a, 0x96);

    public static Font Fonte(float tam, FontStyle estilo) { return Fontes.Normal(tam, estilo); }

    public static GraphicsPath Arredondado(RectangleF r, float raio)
    {
        var p = new GraphicsPath();
        float d = raio * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int tam);
    public static void BarraEscura(IntPtr h) { int um = 1; DwmSetWindowAttribute(h, 20, ref um, 4); }

    public static Button Botao(string texto, bool primario)
    {
        var b = new BotaoBonito();
        b.Primario = primario;
        b.Text = texto;
        b.Font = Fonte(9.5f, FontStyle.Bold);
        var t = TextRenderer.MeasureText(texto, b.Font);
        b.Size = new Size(t.Width + 34, 36);
        return b;
    }
}

class CoresEscuras : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground { get { return Tema.Superficie2; } }
    public override Color ImageMarginGradientBegin { get { return Tema.Superficie2; } }
    public override Color ImageMarginGradientMiddle { get { return Tema.Superficie2; } }
    public override Color ImageMarginGradientEnd { get { return Tema.Superficie2; } }
    public override Color MenuBorder { get { return Tema.Linha; } }
    public override Color MenuItemBorder { get { return Tema.Indigo; } }
    public override Color MenuItemSelected { get { return Tema.Indigo; } }
    public override Color MenuItemSelectedGradientBegin { get { return Tema.Indigo; } }
    public override Color MenuItemSelectedGradientEnd { get { return Tema.Indigo; } }
    public override Color MenuItemPressedGradientBegin { get { return Tema.Indigo; } }
    public override Color MenuItemPressedGradientEnd { get { return Tema.Indigo; } }
    public override Color SeparatorDark { get { return Tema.Linha; } }
    public override Color SeparatorLight { get { return Tema.Linha; } }
    public override Color CheckBackground { get { return Tema.Indigo; } }
    public override Color CheckSelectedBackground { get { return Tema.Indigo; } }
}

class RenderEscuro : ToolStripProfessionalRenderer
{
    public RenderEscuro() : base(new CoresEscuras()) { RoundedEdges = false; }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        e.TextColor = e.Item.Enabled ? Tema.Texto : Tema.TextoFraco;
        base.OnRenderItemText(e);
    }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Tema.TextoFraco; base.OnRenderArrow(e); }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = e.ImageRectangle;
        using (var b = new SolidBrush(Tema.Acento)) g.FillEllipse(b, r.X + r.Width / 2 - 4, r.Y + r.Height / 2 - 4, 8, 8);
    }
}

// ---------------------------------------------------------------------------------------------
// Presets
// ---------------------------------------------------------------------------------------------
class Preset
{
    public string Nome; public int[] Valores; public bool DoSistema;
    public string Grupo;
    public Preset(string n, bool sis, params int[] v) { Nome = n; DoSistema = sis; Valores = v; Grupo = "Música"; }
    public Preset Jogo() { Grupo = "Jogos"; return this; }
}

static class Presets
{
    // presets que vem no app oficial (eq.json), com os nomes traduzidos
    public static readonly Preset[] Sistema = {
        new Preset("Plano", true, 0,0,0,0,0,0,0,0,0,0),
        new Preset("Graves", true, 11,7,3,0,0,-6,-10,-10,-2,-2),
        new Preset("Agudos", true, -10,-11,-12,-6,2,8,13,13,11,14),
        new Preset("Vocal", true, -13,-8,0,6,14,4,-4,-7,-8,-10),
        new Preset("Rock", true, 6,3,-8,-12,-4,3,8,10,10,7),
        new Preset("Rock suave", true, 5,5,2,-2,-8,-12,-4,0,7,9),
        new Preset("Heavy metal", true, 12,7,-3,4,13,8,3,-3,8,12),
        new Preset("Dance", true, 5,2,0,-10,-5,0,6,12,11,10),
        new Preset("Rap", true, -13,-9,-4,2,8,12,2,-11,-2,8),
        new Preset("Jazz", true, -8,6,0,8,-8,10,-2,13,8,1),
        new Preset("Clássica", true, 0,7,-1,-7,-12,-8,0,10,4,-5),
        new Preset("Ao vivo", true, -6,0,4,8,9,9,5,3,2,1),
        new Preset("Valorant 1", true, -6,-5,0,-6,0,0,6,-3,2,0).Jogo(),
        new Preset("Valorant 2", true, -2,1,4,6,-2,1,3,2,-3,1).Jogo(),
        new Preset("Valorant 3", true, -10,-5,10,-2,3,2,0,2,3,0).Jogo(),
        new Preset("CS 1", true, 10,-5,10,-2,3,2,2,5,3,2).Jogo(),
        new Preset("CS 2", true, 4,5,0,-2,-2,2,2,0,3,3).Jogo(),
        new Preset("Apex 1", true, 6,-4,2,-2,-2,2,2,2,-1,0).Jogo(),
        new Preset("Apex 2", true, 3,2,0,0,-2,-1,-1,0,-1,-2).Jogo(),
        new Preset("PUBG 1", true, 5,3,10,-2,3,2,-3,2,3,0).Jogo(),
        new Preset("PUBG 2", true, 10,-5,10,-2,3,2,2,5,3,2).Jogo(),
        new Preset("PUBG 3", true, -2,-1,0,1,2,1,0,-1,-2,-2).Jogo(),
        new Preset("CrossFire", true, 5,-1,3,2,-1,-1,1,0,0,1).Jogo(),
        new Preset("Delta Force", true, -3,-3,11,4,8,4,4,5,5,0).Jogo(),
    };

    static string Arquivo
    {
        get
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AvisosMCHOSE");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "presets.txt");
        }
    }

    // formato: uma linha por preset, "nome|v1,v2,...,v10"
    public static List<Preset> CarregarUsuario()
    {
        var lista = new List<Preset>();
        if (!File.Exists(Arquivo))
        {
            // primeiro uso: traz o preset que estava no app oficial
            lista.Add(new Preset("meu default", false, 4, 5, -2, -1, 0, 3, 3, 6, 8, 4));
            SalvarUsuario(lista);
            return lista;
        }
        foreach (string l in File.ReadAllLines(Arquivo))
        {
            string[] p = l.Split('|');
            if (p.Length != 2) continue;
            string[] v = p[1].Split(',');
            if (v.Length != EqCMedia.Bandas) continue;
            int[] vals = new int[v.Length];
            bool ok = true;
            for (int i = 0; i < v.Length; i++) if (!int.TryParse(v[i], out vals[i])) ok = false;
            if (ok) lista.Add(new Preset(p[0], false, vals));
        }
        return lista;
    }

    public static void SalvarUsuario(List<Preset> lista)
    {
        File.WriteAllLines(Arquivo, lista.Select(p => p.Nome.Replace("|", "/") + "|" + string.Join(",", p.Valores)).ToArray());
    }
}

// ---------------------------------------------------------------------------------------------
// Acesso ao EQ do driver
// ---------------------------------------------------------------------------------------------
static class Eq
{
    static readonly Guid ContextoCMedia = new Guid("4c6c316b-c24f-421c-a266-690540cabd11");
    static EqCMedia.IPropertyStore loja;

    static EqCMedia.IPropertyStore Loja()
    {
        if (loja == null)
        {
            EqCMedia.Contexto = ContextoCMedia;
            string nome;
            loja = EqCMedia.Abrir(EqCMedia.Loja.Usuario, true, out nome);
            if (loja == null) throw new InvalidOperationException("Fone MCHOSE não conectado.");
        }
        return loja;
    }

    static T Tentar<T>(Func<T> f)
    {
        try { return f(); }
        catch { loja = null; return f(); }   // o fone pode ter reconectado: abre de novo uma vez
    }

    public static bool Ligado() { return Tentar(() => (EqCMedia.Ler(Loja(), 0) ?? 0) != 0); }

    public static int[] Ler()
    {
        return Tentar(() =>
        {
            var v = new int[EqCMedia.Bandas];
            for (int i = 0; i < v.Length; i++) v[i] = EqCMedia.Ler(Loja(), (uint)(i + 1)) ?? 0;
            return v;
        });
    }

    public static void GravarBanda(int banda, int valor)
    {
        Tentar(() => { var l = Loja(); EqCMedia.Gravar(l, (uint)(banda + 1), valor); l.Commit(); return 0; });
    }

    public static void GravarTudo(int[] v)
    {
        Tentar(() => { var l = Loja(); for (int i = 0; i < v.Length; i++) EqCMedia.Gravar(l, (uint)(i + 1), v[i]); l.Commit(); return 0; });
    }

    public static void Ligar(bool on)
    {
        Tentar(() => { var l = Loja(); EqCMedia.Gravar(l, 0, on ? 1 : 0); l.Commit(); return 0; });
    }

    public static void Esquecer() { loja = null; }
}

// ---------------------------------------------------------------------------------------------
// Controles desenhados
// ---------------------------------------------------------------------------------------------
class Chave : Control
{
    bool ligado;
    public event EventHandler Mudou;
    public bool Ligado { get { return ligado; } set { ligado = value; Invalidate(); } }
    public Chave()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        Size = new Size(46, 26); Cursor = Cursors.Hand; BackColor = Color.Transparent;
    }
    public void Avisar() { if (Mudou != null) Mudou(this, EventArgs.Empty); }
    protected override void OnClick(EventArgs e) { Ligado = !ligado; Avisar(); base.OnClick(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
        using (var p = Tema.Arredondado(r, r.Height / 2))
        using (var b = new SolidBrush(ligado ? Tema.Indigo : Tema.Superficie2)) g.FillPath(b, p);
        float d = Height - 6, x = ligado ? Width - d - 3 : 3;
        using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x, 3, d, d);
    }
}

class PainelEq : Control
{
    public const int Min = -20, Max = 20;
    static readonly string[] Freqs = { "20", "60", "100", "250", "500", "1k", "2k", "4k", "8k", "20k" };
    public int[] Valores = new int[EqCMedia.Bandas];
    bool ativo = true;
    public bool Ativo { get { return ativo; } set { ativo = value; Invalidate(); } }
    public event Action<int, int> Mudou;   // banda, valor (durante o arraste)
    public event Action Soltou;            // fim do arraste
    int arrastando = -1, sobre = -1;

    public PainelEq()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Cursor = Cursors.Hand;
    }

    Rectangle Area { get { return new Rectangle(24, 40, Width - 24 - 52, Height - 40 - 40); } }
    float XBanda(int i) { var a = Area; return a.Left + a.Width * (i + 0.5f) / Valores.Length; }
    float YValor(float v) { var a = Area; return a.Top + a.Height * (Max - v) / (float)(Max - Min); }
    int ValorY(int y) { var a = Area; double v = Max - (y - a.Top) * (Max - Min) / (double)a.Height; return Math.Max(Min, Math.Min(Max, (int)Math.Round(v))); }
    int BandaX(int x) { var a = Area; int i = (int)((x - a.Left) * Valores.Length / (float)a.Width); return Math.Max(0, Math.Min(Valores.Length - 1, i)); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Tema.Fundo);
        using (var p = Tema.Arredondado(new RectangleF(0, 0, Width - 1, Height - 1), 22))
        using (var b = new SolidBrush(Tema.Superficie)) g.FillPath(b, p);

        var a = Area;
        Color acento = ativo ? Tema.Acento : Tema.TextoFraco;
        using (var fPeq = Tema.Fonte(8f, FontStyle.Regular))
        using (var fVal = Tema.Fonte(9f, FontStyle.Bold))
        using (var fraco = new SolidBrush(Tema.TextoFraco))
        {
            // grade e escala em dB
            for (int db = Min; db <= Max; db += 10)
            {
                float y = YValor(db);
                using (var pen = new Pen(db == 0 ? Color.FromArgb(0x3a, 0x3a, 0x42) : Tema.Linha, 1)) g.DrawLine(pen, a.Left, y, a.Right, y);
                g.DrawString((db > 0 ? "+" : "") + db + " dB", fPeq, fraco, a.Right + 8, y - 7);
            }

            var pontos = new PointF[Valores.Length];
            for (int i = 0; i < Valores.Length; i++)
            {
                float x = XBanda(i), y = YValor(Valores[i]), y0 = YValor(0);
                pontos[i] = new PointF(x, y);
                using (var pen = new Pen(Tema.Superficie2, 6) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(pen, x, a.Top, x, a.Bottom);
                if (Valores[i] != 0)
                    using (var pen = new Pen(Color.FromArgb(ativo ? 200 : 120, acento), 6) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawLine(pen, x, y0, x, y);

                string txt = (Valores[i] > 0 ? "+" : "") + Valores[i];
                var tam = g.MeasureString(txt, fVal);
                using (var b = new SolidBrush(i == arrastando || i == sobre ? Tema.Texto : Tema.TextoFraco))
                    g.DrawString(txt, fVal, b, x - tam.Width / 2, 12);
                var tf = g.MeasureString(Freqs[i], fPeq);
                g.DrawString(Freqs[i], fPeq, fraco, x - tf.Width / 2, a.Bottom + 14);
            }

            // curva passando pelos pontos
            using (var pen = new Pen(Color.FromArgb(ativo ? 150 : 70, acento), 2)) g.DrawCurve(pen, pontos, 0.5f);

            for (int i = 0; i < pontos.Length; i++)
            {
                float r = i == arrastando ? 9 : (i == sobre ? 8 : 7);
                if (ativo && (i == arrastando || i == sobre))
                    using (var b = new SolidBrush(Color.FromArgb(60, Tema.Indigo))) g.FillEllipse(b, pontos[i].X - r - 6, pontos[i].Y - r - 6, (r + 6) * 2, (r + 6) * 2);
                using (var b = new SolidBrush(ativo ? Color.White : Tema.TextoFraco)) g.FillEllipse(b, pontos[i].X - r, pontos[i].Y - r, r * 2, r * 2);
                using (var pen = new Pen(ativo ? Tema.Indigo : Tema.Superficie2, 3)) g.DrawEllipse(pen, pontos[i].X - r, pontos[i].Y - r, r * 2, r * 2);
            }
        }
    }

    void Definir(int banda, int v)
    {
        if (Valores[banda] == v) return;
        Valores[banda] = v; Invalidate();
        if (Mudou != null) Mudou(banda, v);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        arrastando = BandaX(e.X); Capture = true;
        Definir(arrastando, ValorY(e.Y));
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (arrastando >= 0) Definir(arrastando, ValorY(e.Y));
        else { int s = BandaX(e.X); if (s != sobre) { sobre = s; Invalidate(); } }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (arrastando < 0) return;
        arrastando = -1; Capture = false; Invalidate();
        if (Soltou != null) Soltou();
    }
    protected override void OnMouseLeave(EventArgs e) { sobre = -1; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        int b = BandaX(e.X);
        Definir(b, Math.Max(Min, Math.Min(Max, Valores[b] + Math.Sign(e.Delta))));
        if (Soltou != null) Soltou();
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        Definir(BandaX(e.X), 0);
        if (Soltou != null) Soltou();
    }
}

// ---------------------------------------------------------------------------------------------
// Janela
// ---------------------------------------------------------------------------------------------
class EqJanela : Form
{
    readonly PainelEq painel = new PainelEq();
    readonly Chave chave = new Chave();
    readonly Button btPreset = Tema.Botao("", false);
    readonly ContextMenuStrip menuPresets = new ContextMenuStrip();
    Preset atual;
    readonly Label status = new Label();
    readonly Button btSalvar = Tema.Botao("Salvar como preset", true);
    readonly Button btExcluir = Tema.Botao("Excluir preset", false);
    readonly Button btZerar = Tema.Botao("Zerar", false);
    List<Preset> doUsuario;
    const string Personalizado = "Personalizado";

    public EqJanela()
    {
        Text = "Equalizador · MCHOSE V9 Pro";
        BackColor = Tema.Fundo; ForeColor = Tema.Texto;
        Font = Tema.Fonte(9.5f, FontStyle.Regular);
        ClientSize = new Size(760, 470);
        MinimumSize = new Size(640, 420);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.FromHandle(Logo.Imagem(32).GetHicon());
        AutoScaleMode = AutoScaleMode.Dpi;

        var titulo = new Label { Text = "Equalizador", Font = Fontes.Pesada(19f), AutoSize = true, Location = new Point(22, 16), ForeColor = Tema.Texto };
        var sub = new Label { Text = "10 bandas do driver C-Media · aplica na hora", Font = Tema.Fonte(9f, FontStyle.Regular), AutoSize = true, Location = new Point(27, 56), ForeColor = Tema.TextoFraco };

        var lblChave = new Label { Text = "EQ ligado", AutoSize = true, ForeColor = Tema.Texto, Font = Tema.Fonte(9.5f, FontStyle.Bold) };
        lblChave.Anchor = chave.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        chave.Location = new Point(ClientSize.Width - 24 - chave.Width, 26);
        lblChave.Location = new Point(chave.Left - 80, 30);

        btPreset.Size = new Size(240, 36); btPreset.Location = new Point(24, 88);
        btPreset.TextAlign = ContentAlignment.MiddleLeft; btPreset.Font = Tema.Fonte(10f, FontStyle.Bold);
        ((BotaoBonito)btPreset).Seta = true;
        btPreset.Click += delegate { MontarMenu(); menuPresets.Show(btPreset, new Point(0, btPreset.Height + 4)); };
        menuPresets.Renderer = new RenderEscuro();
        menuPresets.Font = Tema.Fonte(10f, FontStyle.Regular);
        menuPresets.ShowImageMargin = false; menuPresets.ShowCheckMargin = true;

        btSalvar.Location = new Point(270, 88);
        btExcluir.Location = new Point(btSalvar.Right + 140, 88);
        btZerar.Location = new Point(btExcluir.Right + 110, 88);

        painel.Location = new Point(24, 138);
        painel.Size = new Size(ClientSize.Width - 48, ClientSize.Height - 138 - 44);
        painel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        status.AutoSize = true; status.ForeColor = Tema.TextoFraco; status.Font = Tema.Fonte(8.5f, FontStyle.Regular);
        status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        status.Location = new Point(26, ClientSize.Height - 30);
        status.Text = "Arraste os pontos · roda do mouse ajusta 1 dB · clique duplo zera a banda";

        Controls.AddRange(new Control[] { titulo, sub, lblChave, chave, btPreset, btSalvar, btExcluir, btZerar, painel, status });

        chave.Mudou += delegate { Aplicar(() => Eq.Ligar(chave.Ligado)); painel.Ativo = chave.Ligado; };
        painel.Mudou += (banda, v) => Aplicar(() => Eq.GravarBanda(banda, v));
        painel.Soltou += SelecionarPeloValor;
        btSalvar.Click += delegate { SalvarPreset(); };
        btExcluir.Click += delegate { ExcluirPreset(); };
        btZerar.Click += delegate { painel.Valores = new int[EqCMedia.Bandas]; painel.Invalidate(); Aplicar(() => Eq.GravarTudo(painel.Valores)); SelecionarPeloValor(); };

        Load += delegate { Tema.BarraEscura(Handle); Recarregar(); };
        Layout += delegate { ArrumarBotoes(); };
    }

    void ArrumarBotoes()
    {
        btSalvar.Left = btPreset.Right + 12;
        btExcluir.Left = btSalvar.Right + 8;
        btZerar.Left = btExcluir.Right + 8;
    }

    void Aplicar(Action a)
    {
        try { a(); }
        catch (Exception e) { status.Text = "Não foi possível aplicar: " + e.Message; status.ForeColor = Color.FromArgb(255, 110, 110); }
    }

    void Recarregar()
    {
        Eq.Esquecer();
        try
        {
            chave.Ligado = Eq.Ligado();
            painel.Valores = Eq.Ler();
        }
        catch (Exception e)
        {
            status.Text = "Fone não encontrado: " + e.Message;
            status.ForeColor = Color.FromArgb(255, 110, 110);
        }
        painel.Ativo = chave.Ligado;
        painel.Invalidate();
        doUsuario = Presets.CarregarUsuario();
        SelecionarPeloValor();
    }

    // marca o preset igual aos valores atuais (ou "Personalizado")
    void SelecionarPeloValor()
    {
        atual = doUsuario.Concat(Presets.Sistema).FirstOrDefault(p => p.Valores.SequenceEqual(painel.Valores));
        btPreset.Text = atual != null ? atual.Nome : Personalizado;
        btExcluir.Enabled = atual != null && !atual.DoSistema;
        btPreset.Invalidate();
    }

    void MontarMenu()
    {
        menuPresets.Items.Clear();
        Action<string> cabecalho = t =>
        {
            var h = new ToolStripMenuItem(t.ToUpperInvariant()) { Enabled = false, Font = Tema.Fonte(7.5f, FontStyle.Bold) };
            menuPresets.Items.Add(h);
        };
        Func<Preset, ToolStripMenuItem> item = p =>
        {
            var it = new ToolStripMenuItem(p.Nome) { Checked = p == atual };
            it.Click += delegate { EscolherPreset(p); };
            return it;
        };
        cabecalho("Meus presets");
        if (doUsuario.Count == 0) menuPresets.Items.Add(new ToolStripMenuItem("(nenhum salvo)") { Enabled = false });
        foreach (var p in doUsuario) menuPresets.Items.Add(item(p));
        foreach (string grupo in new[] { "Música", "Jogos" })
        {
            menuPresets.Items.Add(new ToolStripSeparator());
            cabecalho(grupo);
            foreach (var p in Presets.Sistema.Where(x => x.Grupo == grupo)) menuPresets.Items.Add(item(p));
        }
    }

    void EscolherPreset(Preset p)
    {
        painel.Valores = (int[])p.Valores.Clone();
        painel.Invalidate();
        Aplicar(() => Eq.GravarTudo(painel.Valores));
        if (!chave.Ligado) { chave.Ligado = true; painel.Ativo = true; Aplicar(() => Eq.Ligar(true)); }
        SelecionarPeloValor();
    }

    void SalvarPreset()
    {
        string nome = PedirNome();
        if (string.IsNullOrWhiteSpace(nome)) return;
        nome = nome.Trim();
        doUsuario.RemoveAll(p => p.Nome.Equals(nome, StringComparison.OrdinalIgnoreCase));
        doUsuario.Insert(0, new Preset(nome, false, (int[])painel.Valores.Clone()));
        Presets.SalvarUsuario(doUsuario);
        SelecionarPeloValor();
    }

    void ExcluirPreset()
    {
        var p = atual;
        if (p == null || p.DoSistema) return;
        doUsuario.Remove(p);
        Presets.SalvarUsuario(doUsuario);
        SelecionarPeloValor();
    }

    string PedirNome()
    {
        using (var f = new Form())
        {
            f.Text = "Salvar preset"; f.BackColor = Tema.Fundo; f.ForeColor = Tema.Texto; f.Font = Font;
            f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = f.MinimizeBox = false; f.ShowIcon = false;
            f.StartPosition = FormStartPosition.CenterParent; f.ClientSize = new Size(360, 130); f.AutoScaleMode = AutoScaleMode.Dpi;
            var l = new Label { Text = "Nome do preset", AutoSize = true, Location = new Point(18, 16), Font = Tema.Fonte(9.5f, FontStyle.Bold) };
            var t = new TextBox { Location = new Point(20, 42), Width = 320, BackColor = Tema.Superficie2, ForeColor = Tema.Texto, BorderStyle = BorderStyle.FixedSingle, Font = Tema.Fonte(10.5f, FontStyle.Regular) };
            t.Text = atual != null && !atual.DoSistema ? atual.Nome : "";
            var ok = Tema.Botao("Salvar", true); ok.DialogResult = DialogResult.OK; ok.Location = new Point(250, 84);
            var cancel = Tema.Botao("Cancelar", false); cancel.DialogResult = DialogResult.Cancel; cancel.Location = new Point(150, 84);
            f.Controls.AddRange(new Control[] { l, t, ok, cancel });
            f.AcceptButton = ok; f.CancelButton = cancel;
            f.Load += delegate { Tema.BarraEscura(f.Handle); ok.Left = f.ClientSize.Width - ok.Width - 20; cancel.Left = ok.Left - cancel.Width - 8; };
            return f.ShowDialog(this) == DialogResult.OK ? t.Text : null;
        }
    }

}
