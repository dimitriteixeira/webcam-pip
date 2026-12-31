using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace WebcamPip
{
    /// <summary>A webcam flutuante: sem moldura, sempre no topo, arrastável e fora do Alt+Tab.</summary>
    internal sealed class PipWindow : Window
    {
        private const int Pad = 44;           // espaço transparente em volta, para a sombra e o brilho do neon
        private const int EdgeGap = 24;       // distância entre o PiP e a borda da tela

        public event Action MenuRequested;
        public event Action<int> ResizeRequested;
        public event Action PulledOut;        // arrastou para fora da faixa encaixada
        public event Action Moved;

        private readonly Settings settings;
        private readonly Rectangle shadow = new Rectangle();
        private readonly Rectangle video = new Rectangle();
        private readonly Rectangle halo = new Rectangle();      // brilho largo, atrás da imagem
        private readonly Rectangle glow = new Rectangle();      // brilho curto, que também invade a imagem
        private readonly Rectangle border = new Rectangle();
        private readonly Rectangle core = new Rectangle();      // miolo claro do tubo de neon
        private readonly RotateTransform turn = new RotateTransform(0, 0.5, 0.5);
        private readonly TextBlock message = new TextBlock();
        private readonly ImageBrush brush = new ImageBrush();
        private readonly IntPtr hwnd;
        private WriteableBitmap bitmap;

        /// <summary>Lugar e forma do PiP em um instante: retângulo em pixels; margem e raio em unidades do WPF.</summary>
        private struct Pose { public double X, Y, W, H, Margin, Radius, Scale; }
        private static readonly KeySpline Ease = new KeySpline(0.45, 0.02, 0.12, 1);   // sai macio e pousa devagar
        private readonly Stopwatch clock = new Stopwatch();
        private Pose from, goal, now;
        private double duration, elapsed;     // em milissegundos
        private bool moving, stepping;
        private bool dragging, moved;
        private Native.POINT dragCursor;
        private Native.RECT dragRect;

        public PipWindow(Settings settings)
        {
            this.settings = settings;
            Title = "Webcam PiP";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = Height = settings.Size + 2 * Pad;

            foreach (var r in new[] { shadow, halo, glow, border, core }) r.IsHitTestVisible = false;
            brush.Stretch = Stretch.UniformToFill;
            video.Cursor = Cursors.SizeAll;
            RenderOptions.SetBitmapScalingMode(video, BitmapScalingMode.HighQuality);

            message.Foreground = Brushes.White;
            message.FontFamily = new FontFamily("Segoe UI");
            message.TextWrapping = TextWrapping.Wrap;
            message.TextAlignment = TextAlignment.Center;
            message.VerticalAlignment = VerticalAlignment.Center;
            message.IsHitTestVisible = false;

            var root = new Grid();
            foreach (var r in new[] { shadow, halo, video, glow, border, core }) root.Children.Add(r);
            root.Children.Add(message);
            Content = root;

            video.MouseLeftButtonDown += BeginDrag;
            video.MouseMove += Drag;
            video.MouseLeftButtonUp += delegate { video.ReleaseMouseCapture(); };
            video.LostMouseCapture += delegate { EndDrag(); };
            video.MouseRightButtonUp += delegate { if (MenuRequested != null) MenuRequested(); };
            video.MouseWheel += delegate(object s, MouseWheelEventArgs e) { if (ResizeRequested != null) ResizeRequested(e.Delta > 0 ? 20 : -20); };

            hwnd = new WindowInteropHelper(this).EnsureHandle();
            Native.SetWindowLong(hwnd, Native.GWL_EXSTYLE,
                Native.GetWindowLong(hwnd, Native.GWL_EXSTYLE) | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);

            ApplyMirror();
            ShowMessage("");
            ApplyStyle();
        }

        public IntPtr Handle { get { return hwnd; } }
        public bool Dragging { get { return dragging; } }

        public void ShowFrame(byte[] pixels, int w, int h)
        {
            if (bitmap == null || bitmap.PixelWidth != w || bitmap.PixelHeight != h)
            {
                bitmap = new WriteableBitmap(w, h, 96, 96, PixelFormats.Bgr32, null);
                brush.ImageSource = bitmap;
            }
            bitmap.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
            if (video.Fill != brush) { video.Fill = brush; message.Text = ""; ApplyFilter(); }
        }

        public void ShowMessage(string text)
        {
            video.Fill = new SolidColorBrush(Color.FromRgb(0x1B, 0x1F, 0x2A));
            message.Text = text;
            ApplyFilter();
        }

        /// <summary>Filtro de cor, só sobre a imagem da webcam: borda, neon e avisos mantêm as cores.</summary>
        public void ApplyFilter()
        {
            video.Effect = video.Fill == brush ? Filter.Find(settings.Filter).Effect() : null;
        }

        public void ApplyMirror()
        {
            brush.RelativeTransform = settings.Mirror ? new ScaleTransform(-1, 1, 0.5, 0.5) : Transform.Identity;
        }

        /// <summary>Aplica borda, cores, brilho e sombra.</summary>
        public void ApplyStyle()
        {
            var palette = Palette.Find(settings.Color);
            foreach (var r in new[] { halo, glow }) r.BeginAnimation(OpacityProperty, null);   // volta ao brilho base
            bool line = settings.Border != BorderKind.Nenhuma, neon = settings.Border == BorderKind.Neon;
            double width = (double)settings.BorderWidth;

            border.Stroke = line ? palette.Brush(turn, 0) : null;
            border.StrokeThickness = width;
            core.Stroke = neon ? palette.Brush(turn, 0.75) : null;
            core.StrokeThickness = Math.Max(1.2, width * 0.35);
            Glow(halo, neon, palette, width + 8, 34, 0.9);
            Glow(glow, neon, palette, width + 3, 14, 0.8);

            bool colored = settings.Shadow == ShadowKind.Colorida;
            shadow.Visibility = settings.Shadow == ShadowKind.Nenhuma ? Visibility.Collapsed : Visibility.Visible;
            shadow.Fill = colored ? palette.Brush(turn, 0) : Brushes.Black;
            if (colored) shadow.Effect = new BlurEffect { Radius = 38, RenderingBias = RenderingBias.Performance };
            else
            {
                bool strong = settings.Shadow == ShadowKind.Forte;
                shadow.Effect = new DropShadowEffect
                {
                    BlurRadius = strong ? 34 : 20, ShadowDepth = strong ? 9 : 4, Direction = 270, Opacity = strong ? 0.85 : 0.5
                };
            }

            // Mistura de cores gira; cor única em neon pulsa. Parado, tudo fica em cache e não custa nada por quadro.
            bool spin = settings.Animate && palette.Mixed && (line || colored);
            bool pulse = settings.Animate && !palette.Mixed && neon;
            turn.BeginAnimation(RotateTransform.AngleProperty, spin ? Loop(0, 360, 7, false) : null);
            foreach (var r in new[] { halo, glow })
                r.BeginAnimation(OpacityProperty, pulse ? Loop(r.Opacity, r.Opacity * 0.45, 1.5, true) : null);
            foreach (var r in new[] { shadow, halo, glow }) r.CacheMode = spin && r != shadow || spin && colored ? null : new BitmapCache();
        }

        private void Glow(Rectangle r, bool on, Palette palette, double width, double blur, double opacity)
        {
            r.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            r.Stroke = on ? palette.Brush(turn, 0) : null;
            r.StrokeThickness = width;
            r.Opacity = opacity;
            r.Effect = on ? new BlurEffect { Radius = blur, RenderingBias = RenderingBias.Performance } : null;
        }

        private static DoubleAnimation Loop(double from, double to, double seconds, bool back)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds)) { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = back };
            if (back) a.EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut };
            Timeline.SetDesiredFrameRate(a, 30);   // acompanha a webcam; mais que isso só gastaria processamento
            return a;
        }

        /// <summary>Monitor onde o PiP está (ou estava, se encaixado).</summary>
        public Native.MONITORINFO Monitor()
        {
            return Native.MonitorAt(settings.HasCenter ? settings.CenterX : 0, settings.HasCenter ? settings.CenterY : 0);
        }

        private double ScaleOn(Native.MONITORINFO mi)
        {
            // Leva a janela ao monitor certo antes de medir, para usar o DPI dele.
            Native.RECT r;
            Native.GetWindowRect(hwnd, out r);
            int mx = r.Left + r.Width / 2, my = r.Top + r.Height / 2;
            if (mx < mi.rcMonitor.Left || mx >= mi.rcMonitor.Right || my < mi.rcMonitor.Top || my >= mi.rcMonitor.Bottom)
                Native.SetWindowPos(hwnd, IntPtr.Zero, mi.rcWork.Left, mi.rcWork.Top, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
            return Math.Max(96u, Native.GetDpiForWindow(hwnd)) / 96.0;
        }

        /// <summary>PiP solto: presets seguem o canto; posição livre mantém o centro.</summary>
        public void PlaceFloating(bool animate)
        {
            var mi = Monitor();
            int cx = settings.CenterX, cy = settings.CenterY;
            bool lost = cx < mi.rcMonitor.Left || cx >= mi.rcMonitor.Right || cy < mi.rcMonitor.Top || cy >= mi.rcMonitor.Bottom;
            if (settings.Position == PipPosition.Livre && (lost || !settings.HasCenter)) settings.Position = PipPosition.InferiorDireito;
            double scale = ScaleOn(mi);

            // Nunca maior que a área útil do monitor.
            double fit = Math.Min(mi.rcWork.Width, mi.rcWork.Height) / scale - 2 * EdgeGap;
            double size = Math.Max(Settings.MinSize, Math.Min(settings.Size, fit));
            int px = (int)Math.Round((size + 2 * Pad) * scale);
            int over = (int)Math.Round((Pad - EdgeGap) * scale);   // só a parte transparente passa da borda

            var w = mi.rcWork;
            int left = w.Left - over, top = w.Top - over, right = w.Right + over - px, bottom = w.Bottom + over - px;
            int x, y;
            switch (settings.Position)
            {
                case PipPosition.SuperiorEsquerdo: x = left; y = top; break;
                case PipPosition.SuperiorDireito: x = right; y = top; break;
                case PipPosition.InferiorEsquerdo: x = left; y = bottom; break;
                case PipPosition.InferiorDireito: x = right; y = bottom; break;
                case PipPosition.Centro: x = w.Left + (w.Width - px) / 2; y = w.Top + (w.Height - px) / 2; break;
                default: x = cx - px / 2; y = cy - px / 2; break;
            }

            double radius = settings.Shape == PipShape.Circular ? size / 2 : settings.Shape == PipShape.Arredondado ? size * 0.14 : 0;
            MoveTo(new Pose { X = x, Y = y, W = px, H = px, Margin = Pad, Radius = radius, Scale = scale }, animate);
            if (settings.Position != PipPosition.Livre) RememberCenter(x + px / 2, y + px / 2);
        }

        /// <summary>PiP encaixado: ocupa a faixa reservada. Quadrado vai até as bordas; os outros ganham cantos e respiro.</summary>
        public void PlaceDocked(Native.RECT r, bool animate)
        {
            double scale = ScaleOn(Monitor()), width = r.Width / scale;
            bool flush = settings.Shape == PipShape.Quadrado;
            bool glowing = settings.Border == BorderKind.Neon || settings.Shadow == ShadowKind.Colorida;
            MoveTo(new Pose
            {
                X = r.Left, Y = r.Top, W = r.Width, H = r.Height, Scale = scale,
                Margin = flush ? 0 : glowing ? 24 : 14, Radius = flush ? 0 : width * 0.07
            }, animate);
        }

        // ---------- deslizamento ----------

        private void MoveTo(Pose target, bool animate)
        {
            // Avisos do Windows (área útil, barra de tarefas) chegam no meio do caminho: não reinicia nem pula.
            if (moving && target.Equals(goal)) return;
            if (!IsVisible || !animate && !moving) { StopMoving(); Apply(target); return; }

            Native.RECT r;
            Native.GetWindowRect(hwnd, out r);           // parte de onde está mesmo, inclusive no meio de outro movimento
            from = now;
            from.X = r.Left; from.Y = r.Top; from.W = r.Width; from.H = r.Height;
            goal = target;
            if (from.Equals(goal)) { StopMoving(); Apply(goal); return; }

            // Trajetos longos demoram um pouco mais, para a velocidade parecer a mesma.
            double dx = goal.X + goal.W / 2 - from.X - from.W / 2, dy = goal.Y + goal.H / 2 - from.Y - from.H / 2;
            duration = Math.Min(750, 400 + 0.25 * Math.Sqrt(dx * dx + dy * dy) / goal.Scale);
            elapsed = 0;
            clock.Restart();
            if (moving) return;
            moving = true;
            RenderOptions.SetBitmapScalingMode(video, BitmapScalingMode.LowQuality);   // mais leve; em movimento não se nota
            CompositionTarget.Rendering += Step;
        }

        private void Step(object sender, EventArgs e)
        {
            // Redimensionar redesenha na hora e chama Step de novo, dentro deste; o passo interno é ignorado.
            if (stepping) return;
            stepping = true;
            try { Advance(); }
            finally { stepping = false; }
        }

        private void Advance()
        {
            // Se o Windows engasgar (reorganizando janelas), a animação espera em vez de pular um pedaço.
            elapsed += Math.Min(34, clock.Elapsed.TotalMilliseconds);
            clock.Restart();
            double t = elapsed / duration;
            if (t >= 1) { StopMoving(); Apply(goal); return; }
            double k = Ease.GetSplineProgress(t);
            Apply(new Pose
            {
                X = Mix(from.X, goal.X, k), Y = Mix(from.Y, goal.Y, k), W = Mix(from.W, goal.W, k), H = Mix(from.H, goal.H, k),
                Margin = Mix(from.Margin, goal.Margin, k), Radius = Mix(from.Radius, goal.Radius, k), Scale = goal.Scale
            });
        }

        private static double Mix(double a, double b, double k) { return a + (b - a) * k; }

        private void StopMoving()
        {
            if (!moving) return;
            moving = false;
            CompositionTarget.Rendering -= Step;
            RenderOptions.SetBitmapScalingMode(video, BitmapScalingMode.HighQuality);
        }

        private void Apply(Pose p)
        {
            now = p;
            Shape(p.Margin, p.Radius, p.W / p.Scale - 2 * p.Margin);
            // Arredonda as bordas, e não a largura, para o lado oposto não tremer.
            int x = (int)Math.Round(p.X), y = (int)Math.Round(p.Y);
            Native.SetWindowPos(hwnd, IntPtr.Zero, x, y, (int)Math.Round(p.X + p.W) - x, (int)Math.Round(p.Y + p.H) - y,
                Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        }

        private void Shape(double margin, double radius, double size)
        {
            foreach (var r in new[] { shadow, halo, video, glow, border, core })
            {
                r.Margin = new Thickness(margin);
                r.RadiusX = r.RadiusY = radius;
            }
            // Recuos: a sombra não pode vazar pela borda, e o miolo do neon fica no meio do traço.
            shadow.Margin = video.Margin = new Thickness(margin + (settings.Border == BorderKind.Nenhuma ? 0 : 1));
            double inset = settings.Border == BorderKind.Neon ? ((double)settings.BorderWidth - core.StrokeThickness) / 2 : 0;
            core.Margin = new Thickness(margin + inset);
            core.RadiusX = core.RadiusY = Math.Max(0, radius - inset);
            message.FontSize = Math.Max(11, Math.Min(22, size / 20));
            message.Margin = new Thickness(margin + size * 0.14);
        }

        private void RememberCenter(int x, int y)
        {
            settings.CenterX = x;
            settings.CenterY = y;
            settings.HasCenter = true;
        }

        // O arraste é manual porque a janela não recebe foco: o programa que está sendo gravado continua ativo.
        private void BeginDrag(object sender, MouseButtonEventArgs e)
        {
            Native.GetCursorPos(out dragCursor);
            Native.GetWindowRect(hwnd, out dragRect);
            moved = false;
            dragging = video.CaptureMouse();
        }

        private void Drag(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            Native.POINT p;
            Native.GetCursorPos(out p);
            int dx = p.X - dragCursor.X, dy = p.Y - dragCursor.Y;
            bool docked = settings.Dock != DockSide.Solto;
            int slack = docked ? 40 : 4;           // encaixado, exige um puxão de verdade para soltar
            if (!moved && Math.Abs(dx) < slack && Math.Abs(dy) < slack) return;
            if (moving)                            // pegou a webcam no ar: ela passa a seguir o mouse dali
            {
                StopMoving();
                dragCursor = p;
                Native.GetWindowRect(hwnd, out dragRect);
                dx = dy = 0;
            }
            moved = true;
            if (docked)
            {
                settings.CenterX = p.X; settings.CenterY = p.Y; settings.HasCenter = true;
                settings.Position = PipPosition.Livre;
                if (PulledOut != null) PulledOut();
                dragCursor = p;
                Native.GetWindowRect(hwnd, out dragRect);
                return;
            }
            Native.SetWindowPos(hwnd, IntPtr.Zero, dragRect.Left + dx, dragRect.Top + dy, 0, 0,
                Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
        }

        private void EndDrag()
        {
            if (!dragging) return;
            dragging = false;
            if (!moved) return;
            settings.Position = PipPosition.Livre;
            Native.RECT r;
            Native.GetWindowRect(hwnd, out r);
            RememberCenter(r.Left + r.Width / 2, r.Top + r.Height / 2);
            if (Moved != null) Moved();        // salva e corrige o tamanho se mudou para um monitor com outra escala
        }
    }
}
