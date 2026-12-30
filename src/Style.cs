using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace WebcamPip
{
    internal enum BorderKind { Nenhuma, Lisa, Neon }
    internal enum BorderWidth { Fina = 3, Media = 6, Grossa = 10 }
    internal enum ShadowKind { Nenhuma, Suave, Forte, Colorida }

    /// <summary>Cor única ou mistura de cores usada na borda, no neon e na sombra colorida.</summary>
    internal sealed class Palette
    {
        public readonly string Id, Name;
        public readonly Color[] Colors;
        public bool Mixed { get { return Colors.Length > 1; } }

        private Palette(string id, string name, params uint[] rgb)
        {
            Id = id; Name = name;
            Colors = rgb.Select(c => Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c)).ToArray();
        }

        public static readonly Palette[] All =
        {
            new Palette("branco", "Branco", 0xFFFFFF),
            new Palette("azul", "Azul", 0x2F8CFF),
            new Palette("ciano", "Ciano", 0x19E3FF),
            new Palette("verde", "Verde", 0x2BFF88),
            new Palette("amarelo", "Amarelo", 0xFFD60A),
            new Palette("laranja", "Laranja", 0xFF8A1F),
            new Palette("vermelho", "Vermelho", 0xFF3B4E),
            new Palette("rosa", "Rosa", 0xFF3EA5),
            new Palette("roxo", "Roxo", 0x9B5CFF),
            new Palette("cyberpunk", "Cyberpunk", 0xFF2BD6, 0x7A5CFF, 0x19E3FF),
            new Palette("pordosol", "Pôr do sol", 0xFFD60A, 0xFF6A3D, 0xFF2E7E),
            new Palette("oceano", "Oceano", 0x19E3FF, 0x2F8CFF, 0x4B2BFF),
            new Palette("aurora", "Aurora", 0x2BFF88, 0x19E3FF, 0x9B5CFF),
            new Palette("fogo", "Fogo", 0xFFE14D, 0xFF7A00, 0xFF1E1E),
            new Palette("arcoiris", "Arco-íris", 0xFF3B4E, 0xFF8A1F, 0xFFD60A, 0x2BFF88, 0x19E3FF, 0x2F8CFF, 0x9B5CFF)
        };

        public static Palette Find(string id) { return All.FirstOrDefault(p => p.Id == id) ?? All[0]; }

        /// <summary>Pincel da paleta; "whiten" clareia as cores (miolo do tubo de neon).</summary>
        public Brush Brush(Transform turn, double whiten)
        {
            var cs = Colors.Select(c => Lighten(c, whiten)).ToArray();
            if (cs.Length == 1) return new SolidColorBrush(cs[0]);
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1), RelativeTransform = turn };
            for (int i = 0; i < cs.Length; i++) g.GradientStops.Add(new GradientStop(cs[i], 0.08 + 0.84 * i / (cs.Length - 1)));
            return g;
        }

        private static Color Lighten(Color c, double t)
        {
            return Color.FromRgb((byte)(c.R + (255 - c.R) * t), (byte)(c.G + (255 - c.G) * t), (byte)(c.B + (255 - c.B) * t));
        }
    }
}
