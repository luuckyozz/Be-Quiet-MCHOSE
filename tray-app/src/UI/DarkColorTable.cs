using System.Drawing;
using System.Windows.Forms;

namespace BeQuiet.Tray.UI
{
    /// <summary>Menu colors for <see cref="DarkMenuRenderer"/>.</summary>
    internal class DarkColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.SurfaceRaised; } }
        public override Color ImageMarginGradientBegin { get { return Theme.SurfaceRaised; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.SurfaceRaised; } }
        public override Color ImageMarginGradientEnd { get { return Theme.SurfaceRaised; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.Indigo; } }
        public override Color MenuItemSelected { get { return Theme.Indigo; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.Indigo; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.Indigo; } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.Indigo; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.Indigo; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Border; } }
        public override Color CheckBackground { get { return Theme.Indigo; } }
        public override Color CheckSelectedBackground { get { return Theme.Indigo; } }
    }
}
