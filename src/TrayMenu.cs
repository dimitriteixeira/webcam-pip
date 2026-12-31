using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WebcamPip
{
    /// <summary>Menu único do programa, aberto pela bandeja ou com o botão direito no PiP.</summary>
    internal sealed class TrayMenu
    {
        private readonly App app;
        private readonly ContextMenu menu = new ContextMenu();
        private readonly List<Action> refreshers = new List<Action>();
        private MenuItem cameras;
        private readonly HwndSource owner = new HwndSource(new HwndSourceParameters("Webcam PiP Menu")
        {
            Width = 0, Height = 0, WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = Native.WS_EX_TOOLWINDOW
        });
        private List<CameraInfo> known = new List<CameraInfo>();

        public TrayMenu(App app)
        {
            this.app = app;
            using (var s = typeof(TrayMenu).Assembly.GetManifestResourceStream("Menu.xaml"))
                menu.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(s));
            Build();
        }

        /// <summary>Monta os itens no idioma atual; chamado de novo quando o idioma muda.</summary>
        public void Build()
        {
            menu.Items.Clear();
            refreshers.Clear();

            Add(menu, "Mostrar webcam", "M8,1 A5.5,5.5 0 1 1 7.99,1 M8,4.5 A2,2 0 1 1 7.99,4.5 M4,15 L12,15", "Ctrl+Alt+H", () => app.Visible, app.ToggleVisible, false);
            menu.Items.Add(new Separator());

            cameras = Group("Câmera", "M1,4.5 L4.5,4.5 L6,2.5 L10,2.5 L11.5,4.5 L15,4.5 L15,13 L1,13 Z M8,6 A2.5,2.5 0 1 1 7.99,6", "");

            var shape = Group("Formato", "M1,5 L1,1 L5,1 M11,1 L15,1 L15,5 M15,11 L15,15 L11,15 M5,15 L1,15 L1,11", "Ctrl+Alt+Num 1");
            AddShape(shape, "Circular", PipShape.Circular, "M8,1 A7,7 0 1 1 7.99,1");
            AddShape(shape, "Arredondado", PipShape.Arredondado, "M5,1 L11,1 A4,4 0 0 1 15,5 L15,11 A4,4 0 0 1 11,15 L5,15 A4,4 0 0 1 1,11 L1,5 A4,4 0 0 1 5,1 Z");
            AddShape(shape, "Quadrado", PipShape.Quadrado, "M1,1 L15,1 L15,15 L1,15 Z");

            var size = Group("Tamanho", "M9,1 L15,1 L15,7 M15,1 L9,7 M7,15 L1,15 L1,9 M1,15 L7,9", "Ctrl+Alt  +  /  −");
            AddSize(size, "Pequeno", 200, 5);
            AddSize(size, "Médio", 280, 8);
            AddSize(size, "Grande", 380, 11);
            AddSize(size, "Extra grande", 520, 14);

            var pos = Group("Posição", "M8,1 L8,15 M1,8 L15,8 M6,3 L8,1 L10,3 M6,13 L8,15 L10,13 M3,6 L1,8 L3,10 M13,6 L15,8 L13,10", "");
            AddPosition(pos, "Superior esquerdo", PipPosition.SuperiorEsquerdo, "7 (2×)", 3, 3);
            AddPosition(pos, "Superior direito", PipPosition.SuperiorDireito, "9 (2×)", 9, 3);
            AddPosition(pos, "Centro", PipPosition.Centro, "5", 6, 6);
            AddPosition(pos, "Inferior esquerdo", PipPosition.InferiorEsquerdo, "7", 3, 9);
            AddPosition(pos, "Inferior direito", PipPosition.InferiorDireito, "9", 9, 9);

            var dock = Group("Encaixar na tela", "M1,2 L15,2 L15,14 L1,14 Z M6,2 L6,14 M2.5,5 L4.5,5 M2.5,8 L4.5,8", "");
            Add(dock, "Solto", "M1,2 L15,2 L15,14 L1,14 Z M9,8 L13,8 L13,12 L9,12 Z", "Ctrl+Alt+Num 0", () => app.Settings.Dock == DockSide.Solto, () => app.SetDock(DockSide.Solto), true);
            Add(dock, "Faixa à esquerda", "M1,2 L15,2 L15,14 L1,14 Z M6,2 L6,14", "Ctrl+Alt+Num 4", () => app.Settings.Dock == DockSide.Esquerda, () => app.SetDock(DockSide.Esquerda), true);
            Add(dock, "Faixa à direita", "M1,2 L15,2 L15,14 L1,14 Z M10,2 L10,14", "Ctrl+Alt+Num 6", () => app.Settings.Dock == DockSide.Direita, () => app.SetDock(DockSide.Direita), true);
            dock.Items.Add(new Separator());
            AddDockWidth(dock, "Largura: um quarto", DockWidth.Quarto, 5);
            AddDockWidth(dock, "Largura: vertical 9:16", DockWidth.Vertical, 6.5);
            AddDockWidth(dock, "Largura: metade", DockWidth.Metade, 8);
            dock.Items.Add(new Separator());
            Add(dock, "Ajustar a outra janela sozinho", "M6,2 L15,2 L15,14 L6,14 Z M1,8 L4,8 M2.5,6 L4.5,8 L2.5,10", "", () => app.Settings.AutoFit, app.ToggleAutoFit, true);

            menu.Items.Add(new Separator());
            var border = Group("Borda", "M1,1 L15,1 L15,15 L1,15 Z M4,4 L12,4 L12,12 L4,12 Z", "Ctrl+Alt+Num 2");
            AddBorder(border, "Sem borda", BorderKind.Nenhuma, "M2,2 L3,2 M6,2 L7,2 M10,2 L11,2 M14,2 L14,3 M14,6 L14,7 M14,10 L14,11 M14,14 L13,14 M10,14 L9,14 M6,14 L5,14 M2,14 L2,13 M2,10 L2,9 M2,6 L2,5");
            AddBorder(border, "Lisa", BorderKind.Lisa, "M2,2 L14,2 L14,14 L2,14 Z");
            AddBorder(border, "Neon", BorderKind.Neon, "M4,4 L12,4 L12,12 L4,12 Z M8,0.5 L8,1.5 M8,14.5 L8,15.5 M0.5,8 L1.5,8 M14.5,8 L15.5,8 M1.5,1.5 L2.2,2.2 M14.5,1.5 L13.8,2.2 M1.5,14.5 L2.2,13.8 M14.5,14.5 L13.8,13.8");
            border.Items.Add(new Separator());
            AddBorderWidth(border, "Fina", BorderWidth.Fina, 1);
            AddBorderWidth(border, "Média", BorderWidth.Media, 2.5);
            AddBorderWidth(border, "Grossa", BorderWidth.Grossa, 4.5);
            border.Items.Add(new Separator());
            Add(border, "Animar", "M2,8 A6,6 0 0 1 13,4.5 M13,1.5 L13,4.8 L9.8,4.8 M14,8 A6,6 0 0 1 3,11.5 M3,14.5 L3,11.2 L6.2,11.2", "", () => app.Settings.Animate, app.ToggleAnimate, true);

            var color = Group("Cor", "M8,1 C11,5 13,7.5 13,10 A5,5 0 0 1 3,10 C3,7.5 5,5 8,1 Z", "Ctrl+Alt+Num 3");
            bool mixed = false;
            foreach (var palette in Palette.All)
            {
                var c = palette;
                if (c.Mixed && !mixed) { color.Items.Add(new Separator()); mixed = true; }
                var item = Add(color, c.Name, "M0,0", "", () => app.Settings.Color == c.Id, () => app.SetColor(c.Id), true);
                item.Icon = new Ellipse { Width = 16, Height = 16, Fill = c.Brush(null, 0) };
            }

            var shadow = Group("Sombra", "M1,1 L11,1 L11,11 L1,11 Z M14,5 L14,14 L5,14", "");
            AddShadow(shadow, "Sem sombra", ShadowKind.Nenhuma, "M2,2 L14,2 L14,14 L2,14 Z M2,14 L14,2");
            AddShadow(shadow, "Suave", ShadowKind.Suave, "M1,1 L12,1 L12,12 L1,12 Z M14.5,4 L14.5,14.5 L4,14.5");
            AddShadow(shadow, "Forte", ShadowKind.Forte, "M1,1 L10,1 L10,10 L1,10 Z M12,3 L12,12 L3,12 M14.5,5 L14.5,14.5 L5,14.5");
            AddShadow(shadow, "Colorida (cor da borda)", ShadowKind.Colorida, "M8,4 A4,4 0 1 1 7.99,4 M8,1 A7,7 0 1 1 7.99,1");

            menu.Items.Add(new Separator());
            var balance = Group("Balanço de branco", "M6,9.2 L6,3 A2,2 0 0 1 10,3 L10,9.2 A3.6,3.6 0 1 1 6,9.2 M8,6 L8,12", "");
            var note = new MenuItem { Header = Lang.T("Indisponível: a câmera não tem este ajuste\nou está em uso por outro programa"), IsEnabled = false };
            refreshers.Add(() => note.Visibility = app.CanBalance ? Visibility.Collapsed : Visibility.Visible);
            balance.Items.Add(note);
            AddBalance(balance, "Automático", 0, 0);
            AddBalance(balance, "Muito frio", 3000, 0x2F7BFF);
            AddBalance(balance, "Frio", 4000, 0x8FC1FF);
            AddBalance(balance, "Neutro", 5000, 0xFFFFFF);
            AddBalance(balance, "Quente", 5800, 0xFFD08A);
            AddBalance(balance, "Muito quente", 6500, 0xFF9A3D);

            var filter = Group("Filtro", "M6,2 A4.2,4.2 0 1 1 5.99,2 M10,2 A4.2,4.2 0 1 1 9.99,2 M8,6 A4.2,4.2 0 1 1 7.99,6", "Ctrl+Alt+Num 8");
            foreach (var each in Filter.All)
            {
                var f = each;
                var item = Add(filter, f.Name, "M0,0", "", () => app.Settings.Filter == f.Id, () => app.SetFilter(f.Id), true);
                item.Icon = new Ellipse { Width = 16, Height = 16, Fill = f.Sample() };
            }

            Add(menu, "Espelhar imagem", "M8,1 L8,15 M5,4 L5,12 L1,12 Z M11,4 L11,12 L15,12 Z", "", () => app.Settings.Mirror, app.ToggleMirror, true);
            Add(menu, "Iniciar com o Windows", "M1,1 L7,1 L7,7 L1,7 Z M9,1 L15,1 L15,7 L9,7 Z M1,9 L7,9 L7,15 L1,15 Z M9,9 L15,9 L15,15 L9,15 Z", "",
                () => Startup.Enabled, () => Startup.Enabled = !Startup.Enabled, true);
            var language = Group("Idioma", "M8,1 A7,7 0 1 1 7.99,1 M8,1 A3.2,7 0 1 1 7.99,1 M1.5,6 L14.5,6 M1.5,10.5 L14.5,10.5", "");
            AddLanguage(language, "Português", Idioma.Portugues, "PT");
            AddLanguage(language, "English", Idioma.Ingles, "EN");
            AddLanguage(language, "Español", Idioma.Espanhol, "ES");
            menu.Items.Add(new Separator());
            Add(menu, "Sair", "M8,1 L8,8 M4.5,3.5 A6.2,6.2 0 1 0 11.5,3.5", "", null, app.Quit, false);

            FillCameras();
        }

        public void Open()
        {
            // Espera o clique terminar: abrir durante o evento do mouse faz o menu se fechar sozinho.
            app.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(delegate
            {
                Refresh();
                Native.SetForegroundWindow(owner.Handle);   // sem foco, o menu não fecharia ao clicar em outro programa
                menu.Placement = PlacementMode.MousePoint;
                menu.IsOpen = true;
                UpdateCameras();
            }));
        }

        /// <summary>Se a webcam aparecer com o menu já aberto, ela entra por baixo dele.</summary>
        public void KeepAbove(IntPtr window)
        {
            var popup = menu.IsOpen ? PresentationSource.FromVisual(menu) as HwndSource : null;
            if (popup != null) Native.SetWindowPos(window, popup.Handle, 0, 0, 0, 0, Native.SWP_NOSIZE | Native.SWP_NOMOVE | Native.SWP_NOACTIVATE);
        }

        public void Refresh() { foreach (var r in refreshers.ToArray()) r(); }

        private async void UpdateCameras()
        {
            try
            {
                known = await Camera.ListAsync();
                FillCameras();
            }
            catch (Exception ex) { Log.Write("Lista de câmeras: " + ex.Message.Trim()); }
        }

        private void FillCameras()
        {
            cameras.Items.Clear();
            if (known.Count == 0) { cameras.Items.Add(new MenuItem { Header = Lang.T("Nenhuma webcam encontrada"), IsEnabled = false }); return; }
            bool saved = known.Exists(c => c.Id == app.Settings.CameraId);
            for (int i = 0; i < known.Count; i++)
            {
                var c = known[i];
                var item = new MenuItem
                {
                    Header = new TextBlock { Text = c.Name },
                    IsChecked = saved ? c.Id == app.Settings.CameraId : i == 0
                };
                item.Click += delegate { app.SetCamera(c.Id); };
                cameras.Items.Add(item);
            }
        }

        private MenuItem Group(string text, string icon, string shortcut)
        {
            var item = new MenuItem { Header = Lang.T(text), Icon = Icon(icon), InputGestureText = shortcut };
            menu.Items.Add(item);
            return item;
        }

        private MenuItem Add(ItemsControl parent, string text, string icon, string shortcut, Func<bool> isChecked, Action click, bool stay)
        {
            var item = new MenuItem { Header = Lang.T(text), Icon = Icon(icon), InputGestureText = shortcut, StaysOpenOnClick = stay };
            item.Click += delegate { click(); Refresh(); };
            if (isChecked != null) refreshers.Add(() => item.IsChecked = isChecked());
            parent.Items.Add(item);
            return item;
        }

        // As opções visuais mantêm o menu aberto para comparar as opções ao vivo.
        private void AddShape(MenuItem parent, string text, PipShape shape, string icon)
        {
            Add(parent, text, icon, "", () => app.Settings.Shape == shape, () => app.SetShape(shape), true);
        }

        private void AddSize(MenuItem parent, string text, int size, int side)
        {
            double a = (16 - side) / 2.0, b = a + side;
            Add(parent, text, Square(a, a, b, b), "", () => app.Settings.Size == size && app.Settings.Dock == DockSide.Solto, () => { app.Settings.Dock = DockSide.Solto; app.SetSize(size); }, true);
        }

        private void AddPosition(MenuItem parent, string text, PipPosition p, string key, int x, int y)
        {
            Add(parent, text, "M1,1 L15,1 L15,15 L1,15 Z " + Square(x, y, x + 4, y + 4), "Ctrl+Alt+Num " + key,
                () => app.Settings.Position == p && app.Settings.Dock == DockSide.Solto, () => app.SetPosition(p), true);
        }

        private void AddDockWidth(MenuItem parent, string text, DockWidth w, double at)
        {
            Add(parent, text, "M1,2 L15,2 L15,14 L1,14 Z " + Square(1, 2, at, 14), "", () => app.Settings.DockWidth == w, () => app.SetDockWidth(w), true);
        }

        private void AddBorder(MenuItem parent, string text, BorderKind b, string icon)
        {
            Add(parent, text, icon, "", () => app.Settings.Border == b, () => app.SetBorder(b), true);
        }

        private void AddBorderWidth(MenuItem parent, string text, BorderWidth w, double thickness)
        {
            var item = Add(parent, text, "M1,8 L15,8", "", () => app.Settings.BorderWidth == w, () => app.SetBorderWidth(w), true);
            ((Path)item.Icon).StrokeThickness = thickness;
        }

        private void AddShadow(MenuItem parent, string text, ShadowKind s, string icon)
        {
            Add(parent, text, icon, "", () => app.Settings.Shadow == s, () => app.SetShadow(s), true);
        }

        private void AddBalance(MenuItem parent, string text, int kelvin, int rgb)
        {
            var item = Add(parent, text, "M0,0", kelvin == 0 ? "" : kelvin + " K", () => app.WhiteBalance == kelvin, () => app.SetWhiteBalance(kelvin), true);
            if (kelvin == 0) item.Icon = new TextBlock { Text = "A", FontSize = 12, FontWeight = FontWeights.SemiBold };
            else item.Icon = new Ellipse { Width = 16, Height = 16, Fill = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb)) };
            refreshers.Add(() => item.IsEnabled = app.CanBalance);
        }

        /// <summary>Cada idioma aparece no próprio nome, para ser achado por quem não lê o atual.</summary>
        private void AddLanguage(MenuItem parent, string name, Idioma idioma, string code)
        {
            var item = Add(parent, name, "M0,0", "", () => Lang.Current == idioma, () => app.SetLanguage(idioma), false);
            item.Icon = new TextBlock { Text = code, FontSize = 11, FontWeight = FontWeights.SemiBold };
        }

        private static string Square(double l, double t, double r, double b)
        {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "M{0},{1} L{2},{1} L{2},{3} L{0},{3} Z", l, t, r, b);
        }

        private static Path Icon(string data)
        {
            return new Path
            {
                Data = Geometry.Parse(data), Width = 16, Height = 16, StrokeThickness = 1.3,
                Stroke = new SolidColorBrush(Color.FromRgb(0xF3, 0xF4, 0xF7)),
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
            };
        }
    }
}
