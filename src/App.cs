using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("Webcam PiP")]
[assembly: AssemblyProduct("Webcam PiP")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace WebcamPip
{
    internal sealed class App : Application
    {
        private static readonly TimeSpan FrameTimeout = TimeSpan.FromSeconds(8);

        public readonly Settings Settings;
        public bool Visible { get; private set; }

        private readonly PipWindow window;
        private readonly Camera camera;
        private readonly TrayMenu menu;
        private readonly Dock dock;
        private readonly Forms.NotifyIcon tray;
        private readonly Dictionary<int, Action> hotkeys = new Dictionary<int, Action>();
        private readonly DispatcherTimer watchdog = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        private readonly string extraArguments;
        private int framePending, startCount;
        private bool starting, failed, onScreen;
        private DateTime lastFrame, firstFrame;

        [STAThread]
        private static void Main(string[] args)
        {
            string folder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WebcamPip");
            bool hidden = false, test = false;
            string testImage = null, wanted = null, extra = "";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--bandeja") hidden = true;
                else if (args[i] == "--teste")
                {
                    test = true;
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("--")) testImage = args[++i];
                }
                else if (args[i] == "--config" && i + 1 < args.Length) { folder = System.IO.Path.GetFullPath(args[++i]); extra = " --config \"" + folder + "\""; }
                else if (args[i] == "--acao" && i + 1 < args.Length) wanted = args[++i];
            }

            // Abrir de novo com o programa já rodando apenas mostra a webcam, ou repassa a ação da barra de tarefas.
            bool first;
            string name = "WebcamPip-" + folder.ToLowerInvariant().Replace('\\', '/');
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, name, out first))
            {
                var action = Array.Find(TaskbarMenu.Actions, a => a.Id == wanted);
                if (!first)
                {
                    Native.AllowSetForegroundWindow(-1);   // o clique foi nesta cópia; a outra precisa do foco para abrir o menu
                    if (action == null) signal.Set();
                    else using (var request = new EventWaitHandle(false, EventResetMode.AutoReset, name + "-" + action.Id)) request.Set();
                    return;
                }
                if (wanted == "sair") return;              // já estava fechado

                var app = new App(folder, test, testImage, extra);
                app.Listen(signal, a => a.SetVisible(true));
                foreach (var a in TaskbarMenu.Actions)
                    app.Listen(new EventWaitHandle(false, EventResetMode.AutoReset, name + "-" + a.Id), a.Run);
                if (!hidden) app.SetVisible(true);
                if (action != null && action.Id != "mostrar") action.Run(app);
                app.Run();
            }
        }

        /// <summary>Executa a ação na interface sempre que outra cópia do programa sinalizar.</summary>
        private void Listen(EventWaitHandle signal, Action<App> run)
        {
            ThreadPool.RegisterWaitForSingleObject(signal,
                delegate { Dispatcher.BeginInvoke(new Action(delegate { run(this); menu.Refresh(); })); }, null, -1, false);
        }

        private App(string folder, bool test, string testImage, string extraArguments)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Settings = new Settings(folder);
            Lang.Current = Settings.Language;
            Log.Start(folder);
            DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { Log.Write("Erro: " + e.Exception); };

            window = new PipWindow(Settings);
            window.MenuRequested += OpenMenu;
            window.ResizeRequested += delegate(int d) { if (Settings.Dock == DockSide.Solto) { Settings.Size = Settings.Clamp(Settings.Size + d); Changed(false); } };
            window.PulledOut += delegate { Settings.Dock = DockSide.Solto; Changed(false); };
            window.Moved += delegate { Changed(false); };
            dock = new Dock(window.Handle, Settings);
            window.Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (tray.Visible) { e.Cancel = true; SetVisible(false); } };

            camera = new Camera(test, testImage);
            Ignore(camera.SetWhiteBalanceAsync(Settings.WhiteBalance));
            camera.Frame += OnFrame;
            camera.Failed += delegate(string m) { Dispatcher.BeginInvoke(new Action(delegate { OnCameraFailed(m); })); };

            menu = new TrayMenu(this);
            this.extraArguments = extraArguments;
            TaskbarMenu.Update(this, extraArguments);
            tray = new Forms.NotifyIcon { Text = "Webcam PiP", Icon = LoadIcon(), Visible = true };
            tray.MouseUp += delegate { OpenMenu(); };

            RegisterHotkeys();
            watchdog.Tick += delegate { CheckCamera(); };
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SessionEnding += delegate { Settings.Save(); };
        }

        // ---------- ações do menu e dos atalhos ----------

        public void ToggleVisible() { SetVisible(!Visible); }

        public void SetVisible(bool on)
        {
            if (on == Visible) return;
            Visible = on;
            failed = false;
            firstFrame = DateTime.MinValue;
            if (on)
            {
                // A janela só aparece com o primeiro quadro (ou aviso de erro), sem piscar vazia na gravação.
                StartCamera();
                watchdog.Start();
            }
            else
            {
                watchdog.Stop();
                window.Hide();
                onScreen = false;
                dock.Release(false);
                Ignore(camera.StopAsync());
            }
        }

        public void SetShape(PipShape s) { Settings.Shape = s; Changed(); }
        public void NextShape() { SetShape((PipShape)(((int)Settings.Shape + 1) % 3)); }
        public void SetSize(int size) { Settings.Size = Settings.Clamp(size); Changed(); }

        /// <summary>Aumentar/diminuir: solto muda o tamanho; encaixado muda a largura da faixa.</summary>
        public void Step(int direction)
        {
            if (Settings.Dock == DockSide.Solto) { SetSize(Settings.Size + 40 * direction); return; }
            SetDockWidth((DockWidth)Math.Max(0, Math.Min(2, (int)Settings.DockWidth + direction)));
        }

        /// <summary>Escolher um canto também tira o PiP da faixa encaixada.</summary>
        public void SetPosition(PipPosition p) { Settings.Position = p; Settings.Dock = DockSide.Solto; Changed(); }

        /// <summary>Um toque leva ao canto de baixo, o mais usado; outro, ao de cima.</summary>
        private void Corner(PipPosition bottom, PipPosition top)
        {
            SetPosition(Settings.Dock == DockSide.Solto && Settings.Position == bottom ? top : bottom);
        }

        public void SetDock(DockSide side) { Settings.Dock = side; Changed(); }
        public void ToggleDock(DockSide side) { SetDock(Settings.Dock == side ? DockSide.Solto : side); }
        public void SetDockWidth(DockWidth w) { Settings.DockWidth = w; Changed(); }
        public void ToggleAutoFit()
        {
            Settings.AutoFit = !Settings.AutoFit;
            if (Settings.AutoFit && dock.Reserved) dock.FitLast();
            Settings.Save();
        }

        public void SetBorder(BorderKind b) { Settings.Border = b; StyleChanged(); }
        public void NextBorder() { SetBorder((BorderKind)(((int)Settings.Border + 1) % 3)); }
        public void SetBorderWidth(BorderWidth w) { Settings.BorderWidth = w; StyleChanged(); }
        public void SetShadow(ShadowKind s) { Settings.Shadow = s; StyleChanged(); }
        public void SetColor(string id) { Settings.Color = id; StyleChanged(); }
        public void NextColor() { SetColor(Palette.All[(Array.FindIndex(Palette.All, p => p.Id == Settings.Color) + 1) % Palette.All.Length].Id); }
        public void ToggleAnimate() { Settings.Animate = !Settings.Animate; StyleChanged(); }
        public void ToggleMirror() { Settings.Mirror = !Settings.Mirror; window.ApplyMirror(); Settings.Save(); }

        public void SetFilter(string id) { Settings.Filter = id; window.ApplyFilter(); Settings.Save(); }
        public void NextFilter() { SetFilter(Filter.All[(Array.FindIndex(Filter.All, f => f.Id == Settings.Filter) + 1) % Filter.All.Length].Id); }

        public bool CanBalance { get { return camera.CanBalance; } }

        /// <summary>Sem escolha feita, mostra como a câmera já estava.</summary>
        public int WhiteBalance { get { return Settings.WhiteBalance >= 0 ? Settings.WhiteBalance : camera.ActualBalance; } }

        public void SetWhiteBalance(int kelvin)
        {
            Settings.WhiteBalance = kelvin;
            Settings.Save();
            Ignore(camera.SetWhiteBalanceAsync(kelvin));
        }

        public void SetLanguage(Idioma idioma)
        {
            Lang.Current = Settings.Language = idioma;
            Settings.Save();
            menu.Build();
            TaskbarMenu.Update(this, extraArguments);
        }

        public void SetCamera(string id)
        {
            Settings.CameraId = id;
            Settings.Save();
            if (Visible) StartCamera(); else SetVisible(true);
        }

        public void Quit()
        {
            Settings.Save();
            watchdog.Stop();
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            foreach (int id in hotkeys.Keys) Native.UnregisterHotKey(window.Handle, id);
            dock.Close();
            tray.Visible = false;
            tray.Dispose();
            window.Hide();
            Visible = false;
            FinishAsync();
        }

        private async void FinishAsync()
        {
            // Dá tempo de apagar a luz da webcam, mas nunca prende o encerramento.
            await System.Threading.Tasks.Task.WhenAny(camera.StopAsync(), System.Threading.Tasks.Task.Delay(3000));
            Shutdown();
        }

        /// <summary>Atalhos e menu deslizam até o novo lugar; o mouse responde na hora.</summary>
        private void Changed(bool animate = true)
        {
            Arrange(animate);
            Settings.Save();
        }

        private void StyleChanged()
        {
            window.ApplyStyle();
            Changed(false);                   // a margem dentro da faixa depende do estilo
        }

        /// <summary>O Windows avisou que a tela mudou. No meio de um arraste, quem manda é o mouse.</summary>
        private void Rearrange() { if (!window.Dragging) Arrange(false); }

        /// <summary>Posiciona o PiP: solto na tela ou na faixa reservada, com a janela em uso ocupando o resto.</summary>
        private void Arrange(bool animate)
        {
            if (Settings.Dock == DockSide.Solto)
            {
                dock.Release(true);
                window.PlaceFloating(animate);
                return;
            }
            if (!onScreen) return;            // oculto não reserva espaço
            bool entering = !dock.Reserved;
            window.PlaceDocked(dock.Reserve(window.Monitor().rcMonitor), animate);
            if (entering) dock.FitLast();
        }

        public void OpenMenu() { menu.Open(); }

        // ---------- webcam ----------

        private async void StartCamera()
        {
            int mine = ++startCount;
            starting = true;
            await camera.StartAsync(Settings.CameraId);
            if (mine != startCount) return;   // outra partida mais nova está em andamento
            starting = false;
            lastFrame = DateTime.UtcNow;
        }

        private void OnFrame(byte[] pixels, int w, int h)
        {
            // Se a interface ainda não desenhou o quadro anterior, descarta este em vez de acumular atraso.
            if (Interlocked.CompareExchange(ref framePending, 1, 0) != 0) { camera.Recycle(pixels); return; }
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(delegate
            {
                Interlocked.Exchange(ref framePending, 0);
                bool ready = false;
                if (Visible)
                {
                    lastFrame = DateTime.UtcNow;
                    failed = false;
                    window.ShowFrame(pixels, w, h);
                    if (firstFrame == DateTime.MinValue) firstFrame = lastFrame;
                    // Webcams abrem com alguns quadros pretos; espera a imagem clarear, no máximo 0,8 s.
                    ready = window.IsVisible || !IsDark(pixels) || (lastFrame - firstFrame).TotalMilliseconds > 800;
                }
                camera.Recycle(pixels);
                if (ready) Reveal();
            }));
        }

        private static bool IsDark(byte[] pixels)
        {
            long sum = 0; int count = 0;
            for (int i = 1; i < pixels.Length; i += 4 * 97) { sum += pixels[i]; count++; }
            return sum < count * 10L;
        }

        private void OnCameraFailed(string message)
        {
            if (!Visible) return;
            failed = true;
            window.ShowMessage(Lang.T(message));
            Reveal();
        }

        private void Reveal()
        {
            if (window.IsVisible) return;
            onScreen = true;
            Arrange(false);
            window.Show();
            menu.KeepAbove(window.Handle);
            Arrange(false);
        }

        /// <summary>Tenta religar a webcam quando ela falha ou para de enviar imagem.</summary>
        private void CheckCamera()
        {
            if (!Visible || starting) return;
            if (!failed && DateTime.UtcNow - lastFrame < FrameTimeout) return;
            if (!failed) { Log.Write("Sem quadros, reiniciando a webcam"); OnCameraFailed("A webcam parou de enviar imagem"); }
            StartCamera();
        }

        // ---------- atalhos ----------

        private void RegisterHotkeys()
        {
            HwndSource.FromHwnd(window.Handle).AddHook(OnMessage);
            var busy = new List<string>();
            Hotkey(busy, "Ctrl+Alt+H", ToggleVisible, 0x48);
            Hotkey(busy, "Ctrl+Alt++", delegate { Step(1); }, 0x6B, 0xBB);
            Hotkey(busy, "Ctrl+Alt+-", delegate { Step(-1); }, 0x6D, 0xBD);

            // Teclado numérico: 1 a 3 aparência, 4/6/0 encaixe, 7/9/5 posição, 8 filtro.
            Hotkey(busy, "Ctrl+Alt+Num 1", NextShape, 0x61);
            Hotkey(busy, "Ctrl+Alt+Num 2", NextBorder, 0x62);
            Hotkey(busy, "Ctrl+Alt+Num 3", NextColor, 0x63);
            Hotkey(busy, "Ctrl+Alt+Num 4", delegate { ToggleDock(DockSide.Esquerda); }, 0x64);
            Hotkey(busy, "Ctrl+Alt+Num 6", delegate { ToggleDock(DockSide.Direita); }, 0x66);
            Hotkey(busy, "Ctrl+Alt+Num 0", delegate { SetDock(DockSide.Solto); }, 0x60);
            Hotkey(busy, "Ctrl+Alt+Num 7", delegate { Corner(PipPosition.InferiorEsquerdo, PipPosition.SuperiorEsquerdo); }, 0x67);
            Hotkey(busy, "Ctrl+Alt+Num 9", delegate { Corner(PipPosition.InferiorDireito, PipPosition.SuperiorDireito); }, 0x69);
            Hotkey(busy, "Ctrl+Alt+Num 5", delegate { SetPosition(PipPosition.Centro); }, 0x65);
            Hotkey(busy, "Ctrl+Alt+Num 8", NextFilter, 0x68);
            if (busy.Count > 0)
                tray.ShowBalloonTip(6000, "Webcam PiP", Lang.T("Atalhos já usados por outro programa: ") + string.Join(", ", busy.ToArray()), Forms.ToolTipIcon.Warning);
        }

        private void Hotkey(List<string> busy, string label, Action action, params uint[] keys)
        {
            foreach (uint vk in keys)
            {
                int id = hotkeys.Count + 1;
                hotkeys[id] = action;
                if (Native.RegisterHotKey(window.Handle, id, Native.MOD_CONTROL | Native.MOD_ALT, vk)) continue;
                Log.Write("Atalho ocupado: " + label + " (tecla 0x" + vk.ToString("X2") + ")");
                if (!busy.Contains(label)) busy.Add(label);
            }
        }

        private IntPtr OnMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            Action action;
            if (msg == Native.WM_HOTKEY && hotkeys.TryGetValue(wParam.ToInt32(), out action))
            {
                handled = true;
                action();
                menu.Refresh();
            }
            // A barra de tarefas ou a área útil mudou: reposiciona depois que o Windows terminar de avisar todo mundo.
            else if ((uint)msg == dock.Callback && wParam.ToInt32() == 1
                  || msg == Native.WM_SETTINGCHANGE && wParam.ToInt32() == Native.SPI_SETWORKAREA && Settings.Dock == DockSide.Solto)
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Rearrange));
            return IntPtr.Zero;
        }

        // ---------- apoio ----------

        private void OnDisplayChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(Rearrange));
        }

        private static System.Drawing.Icon LoadIcon()
        {
            using (Stream s = typeof(App).Assembly.GetManifestResourceStream("app.ico"))
                return new System.Drawing.Icon(s, Forms.SystemInformation.SmallIconSize);
        }

        private static async void Ignore(System.Threading.Tasks.Task t)
        {
            try { await t; } catch (Exception ex) { Log.Write("Webcam: " + ex.Message.Trim()); }
        }
    }
}
