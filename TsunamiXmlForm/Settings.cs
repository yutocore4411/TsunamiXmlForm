using System.Drawing;

namespace TsunamiXmlForm
{
    internal class Settings
    {
        public class Renderer
        {
            public static readonly Color BackColor = Color.FromArgb(66, 66, 66);
            public static readonly Color White = Color.White;
            public static readonly Color Purple = Color.FromArgb(200, 0, 255);
            public static readonly Color Red = Color.FromArgb(255, 40, 0);
            public static readonly Color Yellow = Color.FromArgb(250, 245, 0);
            public static readonly int SaveWidth = 1920;
            public static readonly int SaveHeight = 1080;
            public static readonly int LineNum = 7;
            public static readonly int Margin = 96;
            public static readonly int InitialX = 60;
            public static readonly int InitialY = 64;
            public static readonly string FontName = "Yu Gothic UI";
            public static readonly int TitleFontSize = 72;
            public static readonly int HeadFontSize = 36;
            public static readonly int BodyFontSize = 48;
            public static readonly string PlaceholderText = "現在、津波警報・注意報は\n発表されていません";
        }
    }
}
