// Visual compartilhado: fonte Nunito Sans embutida, logo, icone da bandeja e botao arredondado.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Fontes
{
    static PrivateFontCollection colecao;
    static FontFamily normal, pesada;
    static readonly List<IntPtr> memoria = new List<IntPtr>();

    [DllImport("gdi32.dll")] static extern IntPtr AddFontMemResourceEx(IntPtr dados, uint tam, IntPtr res, ref uint n);

    // carrega as TTF embutidas no .exe; registra tambem no GDI para Label/Button desenharem com elas
    static void Carregar()
    {
        if (colecao != null) return;
        colecao = new PrivateFontCollection();
        var asm = typeof(Fontes).Assembly;
        foreach (string nome in new[] { "NunitoSans-Regular.ttf", "NunitoSans-Bold.ttf", "NunitoSans-Black.ttf" })
        {
            using (Stream s = asm.GetManifestResourceStream(nome))
            {
                if (s == null) continue;
                var bytes = new byte[s.Length];
                s.Read(bytes, 0, bytes.Length);
                IntPtr p = Marshal.AllocCoTaskMem(bytes.Length);
                Marshal.Copy(bytes, 0, p, bytes.Length);
                memoria.Add(p);
                colecao.AddMemoryFont(p, bytes.Length);
                uint n = 0; AddFontMemResourceEx(p, (uint)bytes.Length, IntPtr.Zero, ref n);
            }
        }
        foreach (var f in colecao.Families)
        {
            if (f.Name.IndexOf("Black", StringComparison.OrdinalIgnoreCase) >= 0) pesada = f;
            else if (f.Name.IndexOf("Nunito", StringComparison.OrdinalIgnoreCase) >= 0) normal = f;
        }
    }

    public static Font Normal(float tam, FontStyle estilo)
    {
        Carregar();
        if (normal != null) return new Font(normal, tam, estilo, GraphicsUnit.Point);
        return new Font("Segoe UI", tam, estilo, GraphicsUnit.Point);
    }

    public static Font Pesada(float tam)
    {
        Carregar();
        if (pesada != null) return new Font(pesada, tam, FontStyle.Regular, GraphicsUnit.Point);
        return Normal(tam, FontStyle.Bold);
    }

    public static Font PesadaPx(float px)
    {
        Carregar();
        FontFamily f = pesada ?? normal;
        if (f != null) return new Font(f, px, pesada != null ? FontStyle.Regular : FontStyle.Bold, GraphicsUnit.Pixel);
        return new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel);
    }
}

static class Logo
{
    // fone de ouvido branco sobre quadrado arredondado indigo
    public static void Desenhar(Graphics g, float s)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var r = new RectangleF(0, 0, s, s);
        using (var p = Tema.Arredondado(r, s * 0.26f))
        using (var b = new LinearGradientBrush(r, Color.FromArgb(0x3a, 0x39, 0xff), Color.FromArgb(0x1d, 0x1c, 0xb8), 45f))
            g.FillPath(b, p);

        float w = s * 0.085f;
        using (var pen = new Pen(Color.White, w) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            g.DrawArc(pen, s * 0.24f, s * 0.22f, s * 0.52f, s * 0.52f, 180, 180);
        using (var b = new SolidBrush(Color.White))
        {
            using (var c = Tema.Arredondado(new RectangleF(s * 0.19f, s * 0.47f, s * 0.17f, s * 0.29f), s * 0.07f)) g.FillPath(b, c);
            using (var c = Tema.Arredondado(new RectangleF(s * 0.64f, s * 0.47f, s * 0.17f, s * 0.29f), s * 0.07f)) g.FillPath(b, c);
        }
    }

    public static Bitmap Imagem(int s)
    {
        var bmp = new Bitmap(s, s);
        using (var g = Graphics.FromImage(bmp)) { g.Clear(Color.Transparent); Desenhar(g, s); }
        return bmp;
    }
}

static class IconeBandeja
{
    // quadrado arredondado com a bateria; cor de fundo pelo estado, ponto no canto = mic
    public static Bitmap Desenhar(int s, int bateria, bool foneLigado, bool? mutado)
    {
        var bmp = new Bitmap(s, s);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color fundo = !foneLigado ? Color.FromArgb(0x4a, 0x4a, 0x52)
                        : bateria >= 0 && bateria <= 10 ? Color.FromArgb(0xe5, 0x3e, 0x3e)
                        : bateria >= 0 && bateria <= 20 ? Color.FromArgb(0xe8, 0x8a, 0x1a)
                        : Tema.Indigo;
            var r = new RectangleF(0.5f, 0.5f, s - 1, s - 1);
            using (var p = Tema.Arredondado(r, s * 0.28f))
            using (var b = new SolidBrush(fundo)) g.FillPath(b, p);

            if (!foneLigado || bateria < 0)
            {
                // fone desligado ou sem leitura: desenha o fone pequeno no lugar do numero
                var st = g.Save();
                g.TranslateTransform(s * 0.1f, s * 0.1f);
                float k = s * 0.8f, w = Math.Max(1.5f, k * 0.1f);
                using (var pen = new Pen(Color.White, w) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawArc(pen, k * 0.2f, k * 0.18f, k * 0.6f, k * 0.6f, 180, 180);
                using (var b = new SolidBrush(Color.White))
                {
                    g.FillRectangle(b, k * 0.14f, k * 0.48f, k * 0.2f, k * 0.32f);
                    g.FillRectangle(b, k * 0.66f, k * 0.48f, k * 0.2f, k * 0.32f);
                }
                g.Restore(st);
            }
            else
            {
                // numero como forma vetorial, centrado pela caixa real dos digitos e engrossado com contorno
                string txt = bateria >= 100 ? "99" : bateria.ToString();
                using (var f = Fontes.PesadaPx(100))
                using (var caminho = new GraphicsPath())
                {
                    caminho.AddString(txt, f.FontFamily, (int)f.Style, 100, new PointF(0, 0), StringFormat.GenericTypographic);
                    var cx = caminho.GetBounds();
                    float alvoL = s * (txt.Length >= 2 ? 0.70f : 0.42f), alvoA = s * 0.56f;
                    float k = Math.Min(alvoL / cx.Width, alvoA / cx.Height);
                    using (var m = new Matrix())
                    {
                        m.Translate(s / 2f, s / 2f);
                        m.Scale(k, k);
                        m.Translate(-(cx.Left + cx.Width / 2), -(cx.Top + cx.Height / 2));
                        caminho.Transform(m);
                    }
                    using (var b = new SolidBrush(Color.White)) g.FillPath(b, caminho);
                    using (var pen = new Pen(Color.White, Math.Max(0.6f, s * 0.035f)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, caminho);
                }
            }

            if (foneLigado && mutado.HasValue)
            {
                float d = Math.Max(5, s * 0.36f);
                var c = new RectangleF(s - d, s - d, d - 0.5f, d - 0.5f);
                using (var b = new SolidBrush(Color.FromArgb(0x0f, 0x0f, 0x0f))) g.FillEllipse(b, c);
                c.Inflate(-Math.Max(1, d * 0.18f), -Math.Max(1, d * 0.18f));
                using (var b = new SolidBrush(mutado.Value ? Color.FromArgb(0xff, 0x4d, 0x4d) : Color.FromArgb(0x3d, 0xdc, 0x84))) g.FillEllipse(b, c);
            }
        }
        return bmp;
    }
}

// botao arredondado desenhado por inteiro (continua sendo um Button: DialogResult, Click etc.)
class BotaoBonito : Button
{
    public bool Primario, Seta;
    bool sobre, apertado;
    public BotaoBonito()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand; ForeColor = Tema.Texto;
    }
    protected override void OnMouseEnter(EventArgs e) { sobre = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { sobre = false; apertado = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { apertado = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { apertado = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Parent != null ? Parent.BackColor : Tema.Fundo);
        Color c = Primario ? Tema.Indigo : Tema.Superficie2;
        if (!Enabled) c = Color.FromArgb(0x1d, 0x1d, 0x21);
        else if (apertado) c = Primario ? Color.FromArgb(0x1f, 0x1e, 0xc8) : Color.FromArgb(0x1d, 0x1d, 0x21);
        else if (sobre) c = Primario ? Color.FromArgb(0x3d, 0x3c, 0xff) : Color.FromArgb(0x2e, 0x2e, 0x34);
        using (var p = Tema.Arredondado(new RectangleF(0, 0, Width - 1, Height - 1), Math.Min(12, Height / 2f)))
        using (var b = new SolidBrush(c)) g.FillPath(b, p);
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                    (TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);
        var area = new Rectangle(14, 0, Width - 28 - (Seta ? 18 : 0), Height);
        TextRenderer.DrawText(g, Text, Font, area, Enabled ? ForeColor : Tema.TextoFraco, flags);
        if (Seta)
        {
            float x = Width - 26, y = Height / 2f - 2;
            using (var pen = new Pen(Tema.TextoFraco, 2) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(x, y), new PointF(x + 5, y + 5), new PointF(x + 10, y) });
        }
    }
}
