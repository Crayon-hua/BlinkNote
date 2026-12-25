using System.Drawing;

namespace BlinkNote
{
    internal sealed class ThemePalette
    {
        public Color WindowBg { get; private set; }
        public Color HeaderBg { get; private set; }
        public Color FooterBg { get; private set; }
        public Color EditorBg { get; private set; }
        public Color TextPrimary { get; private set; }
        public Color TextMuted { get; private set; }
        public Color TabActiveBg { get; private set; }
        public Color TabHoverBg { get; private set; }
        public Color ButtonHoverBg { get; private set; }
        public Color Accent { get; private set; }
        public Color Border { get; private set; }
        public Color SavedDot { get; private set; }
        public Color SavingDot { get; private set; }
        public int DwmBorderColorRef { get; private set; }

        public static readonly ThemePalette Dark = new ThemePalette
        {
            WindowBg = Color.FromArgb(28, 30, 34),
            HeaderBg = Color.FromArgb(24, 26, 30),
            FooterBg = Color.FromArgb(24, 26, 30),
            EditorBg = Color.FromArgb(28, 30, 34),
            TextPrimary = Color.FromArgb(232, 235, 240),
            TextMuted = Color.FromArgb(138, 145, 158),
            TabActiveBg = Color.FromArgb(42, 46, 54),
            TabHoverBg = Color.FromArgb(35, 38, 45),
            ButtonHoverBg = Color.FromArgb(46, 50, 58),
            Accent = Color.FromArgb(94, 156, 255),
            Border = Color.FromArgb(50, 54, 62),
            SavedDot = Color.FromArgb(74, 194, 128),
            SavingDot = Color.FromArgb(240, 185, 75),
            DwmBorderColorRef = 0x003E3632 // COLORREF 0x00BBGGRR for (50, 54, 62)
        };

        public static readonly ThemePalette Light = new ThemePalette
        {
            WindowBg = Color.FromArgb(252, 252, 253),
            HeaderBg = Color.FromArgb(243, 244, 247),
            FooterBg = Color.FromArgb(243, 244, 247),
            EditorBg = Color.FromArgb(252, 252, 253),
            TextPrimary = Color.FromArgb(30, 34, 42),
            TextMuted = Color.FromArgb(118, 126, 140),
            TabActiveBg = Color.FromArgb(255, 255, 255),
            TabHoverBg = Color.FromArgb(234, 236, 241),
            ButtonHoverBg = Color.FromArgb(228, 231, 237),
            Accent = Color.FromArgb(45, 114, 235),
            Border = Color.FromArgb(218, 222, 230),
            SavedDot = Color.FromArgb(40, 168, 98),
            SavingDot = Color.FromArgb(225, 155, 35),
            DwmBorderColorRef = 0x00E6DEDA // COLORREF 0x00BBGGRR for (218, 222, 230)
        };

        public static ThemePalette ForMode(bool isDark)
        {
            return isDark ? Dark : Light;
        }
    }
}
