using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;

namespace WebcamPip
{
    /// <summary>
    /// Filtro de cor. Tudo vira uma matriz (ganho por canal, saturação, contraste e tom das sombras e luzes)
    /// mais uma curva em S, que a placa de vídeo aplica de uma vez.
    /// </summary>
    internal sealed class Filter
    {
        public readonly string Id, Name;
        private readonly double[][] rows = new double[3][];
        private readonly double curve;

        private Filter(string id, string name, double[] gain = null, double saturation = 1, double contrast = 1,
            double light = 0, double curve = 0, double[] shadows = null, double[] highlights = null)
        {
            Id = id; Name = name; this.curve = curve;
            var luma = new[] { 0.299, 0.587, 0.114 };
            for (int i = 0; i < 3; i++)
            {
                double g = gain == null ? 1 : gain[i], dark = shadows == null ? 0 : shadows[i], bright = highlights == null ? 0 : highlights[i];
                rows[i] = new double[4];
                for (int j = 0; j < 3; j++)
                    rows[i][j] = contrast * g * ((i == j ? saturation : 0) + (1 - saturation) * luma[j]) + (bright - dark) * luma[j];
                rows[i][3] = 0.5 * (1 - contrast) + light + dark;
            }
        }

        public static readonly Filter[] All =
        {
            new Filter("natural", "Natural"),
            new Filter("frio", "Frio", gain: new[] { 0.86, 0.98, 1.16 }, saturation: 1.05),
            new Filter("quente", "Quente", gain: new[] { 1.10, 1.0, 0.84 }, saturation: 1.05),
            new Filter("vivido", "Vívido", saturation: 1.35, curve: 0.35),
            new Filter("suave", "Suave", saturation: 0.92, contrast: 0.86, light: 0.04),
            new Filter("cinema", "Cinema", saturation: 1.05, curve: 0.5, shadows: new[] { -0.03, 0.01, 0.05 }, highlights: new[] { 0.06, 0.01, -0.07 }),
            new Filter("retro", "Retrô", gain: new[] { 1.06, 1.0, 0.86 }, saturation: 0.7, contrast: 0.88, shadows: new[] { 0.05, 0.02, 0.03 }),
            new Filter("pb", "Preto e branco", saturation: 0, curve: 0.4)
        };

        public static Filter Find(string id) { return All.FirstOrDefault(f => f.Id == id) ?? All[0]; }

        /// <summary>Mesma conta da placa de vídeo, para a amostra de cor do menu.</summary>
        private Color Apply(Color c)
        {
            var o = rows.Select(r =>
            {
                double v = Math.Max(0, Math.Min(1, (r[0] * c.R + r[1] * c.G + r[2] * c.B) / 255 + r[3]));
                return (byte)Math.Round(255 * (v + (v * v * (3 - 2 * v) - v) * curve));
            }).ToArray();
            return Color.FromRgb(o[0], o[1], o[2]);
        }

        public Brush Sample()
        {
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            g.GradientStops.Add(new GradientStop(Apply(Color.FromRgb(0xF0, 0xB0, 0x8C)), 0.25));   // pele
            g.GradientStops.Add(new GradientStop(Apply(Color.FromRgb(0x4C, 0x86, 0xC8)), 0.8));    // fundo azul
            return g;
        }

        /// <summary>Efeito para a imagem; nulo quando não há nada a mudar.</summary>
        public Effect Effect()
        {
            if (this == All[0]) return null;
            return new FilterEffect
            {
                R = Row(0), G = Row(1), B = Row(2), Curve = new Point4D(curve, 0, 0, 0)
            };
        }

        private Point4D Row(int i) { return new Point4D(rows[i][0], rows[i][1], rows[i][2], rows[i][3]); }
    }

    internal sealed class FilterEffect : ShaderEffect
    {
        private static readonly PixelShader Shader = Load();
        public static readonly DependencyProperty InputProperty = RegisterPixelShaderSamplerProperty("Input", typeof(FilterEffect), 0);
        public static readonly DependencyProperty RProperty = Constant("R", 0);
        public static readonly DependencyProperty GProperty = Constant("G", 1);
        public static readonly DependencyProperty BProperty = Constant("B", 2);
        public static readonly DependencyProperty CurveProperty = Constant("Curve", 3);

        public Point4D R { get { return (Point4D)GetValue(RProperty); } set { SetValue(RProperty, value); } }
        public Point4D G { get { return (Point4D)GetValue(GProperty); } set { SetValue(GProperty, value); } }
        public Point4D B { get { return (Point4D)GetValue(BProperty); } set { SetValue(BProperty, value); } }
        public Point4D Curve { get { return (Point4D)GetValue(CurveProperty); } set { SetValue(CurveProperty, value); } }

        public FilterEffect()
        {
            PixelShader = Shader;
            foreach (var p in new[] { InputProperty, RProperty, GProperty, BProperty, CurveProperty }) UpdateShaderValue(p);
        }

        private static DependencyProperty Constant(string name, int register)
        {
            return DependencyProperty.Register(name, typeof(Point4D), typeof(FilterEffect),
                new UIPropertyMetadata(new Point4D(), PixelShaderConstantCallback(register)));
        }

        private static PixelShader Load()
        {
            var shader = new PixelShader();
            using (var s = typeof(FilterEffect).Assembly.GetManifestResourceStream("filtro.ps")) shader.SetStreamSource(s);
            shader.Freeze();
            return shader;
        }
    }
}
