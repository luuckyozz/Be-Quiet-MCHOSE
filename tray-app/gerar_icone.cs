// Gera icone.ico (o icone do .exe) a partir do desenho do Logo, em varios tamanhos.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

static class GerarIcone
{
    static int Main(string[] a)
    {
        int[] tamanhos = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        var pngs = new byte[tamanhos.Length][];
        for (int i = 0; i < tamanhos.Length; i++)
            using (var bmp = Logo.Imagem(tamanhos[i]))
            using (var ms = new MemoryStream()) { bmp.Save(ms, ImageFormat.Png); pngs[i] = ms.ToArray(); }

        using (var f = new BinaryWriter(File.Create(a.Length > 0 ? a[0] : "icone.ico")))
        {
            f.Write((short)0); f.Write((short)1); f.Write((short)tamanhos.Length);
            int off = 6 + 16 * tamanhos.Length;
            for (int i = 0; i < tamanhos.Length; i++)
            {
                int s = tamanhos[i];
                f.Write((byte)(s >= 256 ? 0 : s)); f.Write((byte)(s >= 256 ? 0 : s));
                f.Write((byte)0); f.Write((byte)0);
                f.Write((short)1); f.Write((short)32);
                f.Write(pngs[i].Length); f.Write(off);
                off += pngs[i].Length;
            }
            foreach (var p in pngs) f.Write(p);
        }
        return 0;
    }
}
