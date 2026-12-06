// Regenerates assets\AvisosMchose.ico from the Logo drawing code. Only needed when the logo changes;
// run tools\make-icon.cmd.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using BeQuiet.Tray.UI;

namespace BeQuiet.Tray.Tools
{
    internal static class IconGenerator
    {
        private static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };

        private static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("usage: IconGenerator <output.ico>");
                return 1;
            }

            // ICO with PNG-compressed images (supported since Windows Vista)
            var images = new byte[Sizes.Length][];
            for (int i = 0; i < Sizes.Length; i++)
                using (Bitmap bitmap = Logo.CreateBitmap(Sizes[i]))
                using (var png = new MemoryStream())
                {
                    bitmap.Save(png, ImageFormat.Png);
                    images[i] = png.ToArray();
                }

            using (var writer = new BinaryWriter(File.Create(args[0])))
            {
                writer.Write((short)0);
                writer.Write((short)1);
                writer.Write((short)Sizes.Length);
                int offset = 6 + 16 * Sizes.Length;
                for (int i = 0; i < Sizes.Length; i++)
                {
                    writer.Write((byte)(Sizes[i] >= 256 ? 0 : Sizes[i]));
                    writer.Write((byte)(Sizes[i] >= 256 ? 0 : Sizes[i]));
                    writer.Write((byte)0);
                    writer.Write((byte)0);
                    writer.Write((short)1);
                    writer.Write((short)32);
                    writer.Write(images[i].Length);
                    writer.Write(offset);
                    offset += images[i].Length;
                }
                foreach (byte[] image in images) writer.Write(image);
            }
            Console.WriteLine("wrote " + args[0]);
            return 0;
        }
    }
}
