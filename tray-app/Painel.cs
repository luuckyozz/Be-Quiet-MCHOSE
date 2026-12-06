// Painel que abre ao clicar no icone da bandeja (no estilo dos paineis do Windows 11).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class ResumoFone : Control
{
    public int Bateria = -1;
    public bool FoneLigado = true, MicConectado, BateriaAntiga;
    public bool? Mutado;

    public ResumoFone()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    static Color CorBateria(int b)
    {
        return b <= 10 ? Color.FromArgb(0xff, 0x4d, 0x4d) : b <= 20 ? Color.FromArgb(0xf5, 0xa0, 0x2a) : Color.FromArgb(0x3d, 0xdc, 0x84);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.Clear(Parent != null ? Parent.BackColor : Tema.Superficie);
        float esc = DeviceDpi / 96f, w = Width, h = Height;
        Color cinza = Color.FromArgb(0x55, 0x55, 0x60);

        using (var p = Tema.Arredondado(new RectangleF(0, 0, w - 1, h - 1), 14 * esc))
        using (var b = new SolidBrush(Tema.Superficie2)) g.FillPath(b, p);
        float meio = w * 0.5f;
        using (var pen = new Pen(Tema.Linha, 1)) g.DrawLine(pen, meio, 12 * esc, meio, h - 12 * esc);

        using (var fRot = Fontes.Normal(7f, FontStyle.Bold))
        using (var fraco = new SolidBrush(Tema.TextoFraco))
        {
            g.DrawString("BATERIA", fRot, fraco, 13 * esc, 11 * esc);
            g.DrawString("MICROFONE", fRot, fraco, meio + 13 * esc, 11 * esc);
        }

        // bateria: numero + barrinha
        bool temLeitura = FoneLigado && Bateria >= 0;
        string valor = !FoneLigado ? "Desligado" : Bateria < 0 ? "..." : Bateria + "%";
        using (var f = temLeitura ? Fontes.Pesada(17f) : Fontes.Pesada(12f))
        using (var b = new SolidBrush(temLeitura && !BateriaAntiga ? Tema.Texto : Tema.TextoFraco))
            g.DrawString(valor, f, b, 10 * esc, (temLeitura ? 25 : 30) * esc);
        float bx = 13 * esc, by = h - 15 * esc, bw = meio - 26 * esc, bh = 5 * esc;
        using (var b = new SolidBrush(Color.FromArgb(0x33, 0x33, 0x3a)))
        using (var p = Tema.Arredondado(new RectangleF(bx, by, bw, bh), bh / 2)) g.FillPath(b, p);
        if (temLeitura)
            using (var b = new SolidBrush(CorBateria(Bateria)))
            using (var p = Tema.Arredondado(new RectangleF(bx, by, Math.Max(bh, bw * Math.Min(1, Bateria / 100f)), bh), bh / 2)) g.FillPath(b, p);

        // microfone: ponto + estado
        Color ponto; string txt;
        if (!FoneLigado) { ponto = cinza; txt = "—"; }
        else if (!MicConectado) { ponto = cinza; txt = "Sem sinal"; }
        else if (!Mutado.HasValue) { ponto = cinza; txt = "..."; }
        else if (Mutado.Value) { ponto = Color.FromArgb(0xff, 0x4d, 0x4d); txt = "Mutado"; }
        else { ponto = Color.FromArgb(0x3d, 0xdc, 0x84); txt = "Ligado"; }
        using (var f = Fontes.Pesada(12.5f))
        {
            var t = g.MeasureString(txt, f);
            float d = 9 * esc, x = meio + 14 * esc, cy = 30 * esc + t.Height / 2;
            using (var b = new SolidBrush(Color.FromArgb(50, ponto))) g.FillEllipse(b, x - d * 0.5f, cy - d, d * 2, d * 2);
            using (var b = new SolidBrush(ponto)) g.FillEllipse(b, x, cy - d / 2, d, d);
            using (var b = new SolidBrush(Tema.Texto)) g.DrawString(txt, f, b, x + d + 6 * esc, cy - t.Height / 2);
        }
    }
}

class LinhaChave : Control
{
    public readonly Chave Chave = new Chave();
    readonly string texto;
    public LinhaChave(string texto)
    {
        this.texto = texto;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        Controls.Add(Chave);
        Cursor = Cursors.Hand;
        Click += delegate { Chave.Ligado = !Chave.Ligado; Chave.Avisar(); };
    }
    protected override void OnLayout(LayoutEventArgs e)
    {
        Chave.Size = new Size((int)(36 * DeviceDpi / 96f), (int)(20 * DeviceDpi / 96f));
        Chave.Location = new Point(Width - Chave.Width - 2, (Height - Chave.Height) / 2);
        base.OnLayout(e);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent != null ? Parent.BackColor : Tema.Superficie);
        using (var f = Fontes.Normal(9.5f, FontStyle.Regular))
            TextRenderer.DrawText(e.Graphics, texto, f, new Rectangle(2, 0, Width - Chave.Width - 10, Height), Tema.Texto,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }
}

class PainelBandeja : Form
{
    public readonly ResumoFone Resumo = new ResumoFone();
    public readonly LinhaChave Bip = new LinhaChave("Bip ao mutar e desmutar");
    public readonly LinhaChave AvisoBateria = new LinhaChave("Avisar bateria fraca");
    public readonly LinhaChave Inicio = new LinhaChave("Iniciar com o Windows");
    public readonly Button Equalizador = Tema.Botao("Abrir equalizador", true);
    public readonly Button TestarBip = Tema.Botao("Testar sons", false);
    public readonly Button AbrirLog = Tema.Botao("Log", false);
    public readonly Button Sair = Tema.Botao("Sair", false);
    readonly Label subtitulo = new Label();
    public DateTime EscondidoEm = DateTime.MinValue;
    public bool SegurarAberto;

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int tam);

    public PainelBandeja()
    {
        Text = "Painel MCHOSE"; FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
        BackColor = Tema.Superficie; ForeColor = Tema.Texto;
        AutoScaleDimensions = new SizeF(96f, 96f); AutoScaleMode = AutoScaleMode.Dpi;
        Font = Tema.Fonte(9.5f, FontStyle.Regular);
        const int L = 280, M = 14;   // largura util e margem

        var logo = new PictureBox { Image = Logo.Imagem(64), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(30, 30), Location = new Point(M, M), BackColor = Color.Transparent };
        var titulo = new Label { Text = "MCHOSE V9 Pro", Font = Fontes.Pesada(11f), AutoSize = true, Location = new Point(M + 38, 11), ForeColor = Tema.Texto };
        subtitulo.AutoSize = true; subtitulo.Location = new Point(M + 39, 33); subtitulo.ForeColor = Tema.TextoFraco; subtitulo.Font = Tema.Fonte(8.5f, FontStyle.Regular);

        Resumo.Location = new Point(M, 56); Resumo.Size = new Size(L, 70);
        Equalizador.Location = new Point(M, 136); Equalizador.Size = new Size(L, 36);
        Equalizador.Font = Tema.Fonte(10f, FontStyle.Bold);

        int y = 180;
        foreach (var l in new[] { Bip, AvisoBateria, Inicio })
        {
            l.Location = new Point(M + 2, y); l.Size = new Size(L - 2, 30);
            y += 31;
        }

        y += 8;
        foreach (var b in new[] { TestarBip, AbrirLog, Sair })
        {
            b.Font = Tema.Fonte(9f, FontStyle.Bold);
            b.Size = new Size(TextRenderer.MeasureText(b.Text, b.Font).Width + 36, 30);
        }
        TestarBip.Location = new Point(M, y);
        AbrirLog.Location = new Point(TestarBip.Right + 6, y);
        Sair.Location = new Point(M + L - Sair.Width, y);
        ClientSize = new Size(L + M * 2, y + 30 + M);

        Controls.AddRange(new Control[] { logo, titulo, subtitulo, Resumo, Equalizador, Bip, AvisoBateria, Inicio, TestarBip, AbrirLog, Sair });
        subtitulo.BringToFront();   // a caixa do titulo e mais alta que o texto e cobria o topo do subtitulo
        Deactivate += delegate { if (SegurarAberto) return; Hide(); EscondidoEm = DateTime.UtcNow; };
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Hide(); };
    }

    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; /* CS_DROPSHADOW */ return cp; }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int canto = 2; DwmSetWindowAttribute(Handle, 33, ref canto, 4);                 // cantos arredondados do Win 11
        int borda = Tema.Linha.R | (Tema.Linha.G << 8) | (Tema.Linha.B << 16);
        DwmSetWindowAttribute(Handle, 34, ref borda, 4);                                // cor da borda
        Tema.BarraEscura(Handle);
    }

    public void Status(string texto) { subtitulo.Text = texto; }

    public void MostrarPertoDaBandeja()
    {
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int x = Math.Min(Math.Max(area.Left + 12, Cursor.Position.X - Width / 2), area.Right - Width - 12);
        int y = Cursor.Position.Y > area.Bottom - 10 || Cursor.Position.Y >= area.Bottom - Height ? area.Bottom - Height - 12 : area.Top + 12;
        Location = new Point(x, y);
        Show();
        Activate();
    }
}
