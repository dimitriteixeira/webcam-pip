using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace WebcamPip
{
    internal enum DockSide { Solto, Esquerda, Direita }
    internal enum DockWidth { Quarto, Vertical, Metade }

    /// <summary>
    /// Reserva uma faixa da tela do mesmo jeito que a barra de tarefas (AppBar). O Windows encolhe a área útil,
    /// então toda janela maximizada passa a ocupar exatamente o espaço que sobra.
    /// </summary>
    internal sealed class Dock
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct APPBARDATA { public int cbSize; public IntPtr hWnd; public uint uCallbackMessage, uEdge; public Native.RECT rc; public IntPtr lParam; }

        private delegate bool EnumProc(IntPtr h, IntPtr l);
        private delegate void WinEventProc(IntPtr hook, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time);

        [DllImport("shell32.dll")] private static extern IntPtr SHAppBarMessage(uint msg, ref APPBARDATA d);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string s);
        [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr mod, WinEventProc proc, uint pid, uint tid, uint flags);
        [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] private static extern bool ShowWindowAsync(IntPtr h, int cmd);
        [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc p, IntPtr l);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);

        private const uint ABM_NEW = 0, ABM_REMOVE = 1, ABM_QUERYPOS = 2, ABM_SETPOS = 3, ABE_LEFT = 0, ABE_RIGHT = 2;
        private const int SW_MAXIMIZE = 3, SW_SHOWNOACTIVATE = 4;
        private const uint SWP_ASYNC = 0x4000;
        private const int WS_THICKFRAME = 0x40000, WS_MAXIMIZEBOX = 0x10000, GWL_STYLE = -16;

        /// <summary>Mensagem que o Windows manda quando a barra de tarefas ou outra faixa muda (wParam 1).</summary>
        public readonly uint Callback = RegisterWindowMessage("WebcamPipAppBar");
        public bool Reserved { get; private set; }

        private readonly IntPtr hwnd;
        private readonly Settings settings;
        private readonly WinEventProc proc;         // referência viva: o Windows guarda o ponteiro
        private readonly IntPtr hook;
        private readonly HashSet<IntPtr> seen = new HashSet<IntPtr>();       // cada janela é encaixada uma vez só
        private readonly HashSet<IntPtr> maximized = new HashSet<IntPtr>();  // devolvidas ao tamanho antigo ao soltar
        private readonly Dictionary<IntPtr, Native.RECT> before = new Dictionary<IntPtr, Native.RECT>();
        private IntPtr last;                        // última janela usada pela pessoa

        public Dock(IntPtr hwnd, Settings settings)
        {
            this.hwnd = hwnd;
            this.settings = settings;
            last = GetForegroundWindow();
            proc = delegate(IntPtr hk, uint ev, IntPtr h, int obj, int child, uint thread, uint time)
            {
                if (obj != 0 || !Fits(h)) return;
                last = h;
                if (Reserved) Fit(h);
            };
            hook = SetWinEventHook(3, 3, IntPtr.Zero, proc, 0, 0, 2);   // troca de janela ativa, exceto as nossas
        }

        /// <summary>Reserva (ou ajusta) a faixa e devolve o retângulo concedido, em pixels.</summary>
        public Native.RECT Reserve(Native.RECT monitor)
        {
            var d = Data();
            if (!Reserved)
            {
                Remember();
                SHAppBarMessage(ABM_NEW, ref d);
                Reserved = true;
            }
            bool left = settings.Dock == DockSide.Esquerda;
            d.uEdge = left ? ABE_LEFT : ABE_RIGHT;
            d.rc = Strip(monitor, monitor.Height, left);
            SHAppBarMessage(ABM_QUERYPOS, ref d);           // desconta a barra de tarefas
            var free = monitor;
            free.Top = d.rc.Top; free.Bottom = d.rc.Bottom;
            if (left) free.Left = d.rc.Left; else free.Right = d.rc.Right;
            d.rc = Strip(free, free.Height, left);          // 9:16 da altura que sobrou
            SHAppBarMessage(ABM_SETPOS, ref d);
            return d.rc;
        }

        public void FitLast() { if (Fits(last)) Fit(last); }

        /// <summary>Devolve a área à tela. Com "restore", as janelas que nós maximizamos voltam ao tamanho antigo.</summary>
        public void Release(bool restore)
        {
            if (Reserved)
            {
                var d = Data();
                SHAppBarMessage(ABM_REMOVE, ref d);
                Reserved = false;
            }
            if (!restore) return;
            foreach (var w in before) PutBack(w.Key, w.Value);
            before.Clear();
            maximized.Clear();
            seen.Clear();
        }

        /// <summary>O Windows empurra as janelas soltas para fora da faixa; guarda onde estavam para devolver depois.</summary>
        private void Remember()
        {
            EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!before.ContainsKey(h) && Fits(h) && !IsZoomed(h)) before[h] = Bounds(h);
                return true;
            }, IntPtr.Zero);
        }

        private void PutBack(IntPtr h, Native.RECT old)
        {
            if (!IsWindow(h) || IsIconic(h)) return;
            if (maximized.Contains(h) && IsZoomed(h)) ShowWindowAsync(h, SW_SHOWNOACTIVATE);
            else
            {
                // Se a pessoa mexeu na janela nesse meio-tempo, fica como ela deixou.
                var now = Bounds(h);
                if (IsZoomed(h) || now.Left == old.Left || now.Top != old.Top || now.Width != old.Width || now.Height != old.Height) return;
            }
            // Pedidos assíncronos: um programa travado não prende o nosso.
            Native.SetWindowPos(h, IntPtr.Zero, old.Left, old.Top, old.Width, old.Height, Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | SWP_ASYNC);
        }

        private static Native.RECT Bounds(IntPtr h)
        {
            Native.RECT r;
            Native.GetWindowRect(h, out r);
            return r;
        }

        public void Close() { Release(true); UnhookWinEvent(hook); }

        private Native.RECT Strip(Native.RECT area, int height, bool left)
        {
            int w = settings.DockWidth == DockWidth.Vertical ? (int)Math.Round(height * 9 / 16.0)
                  : settings.DockWidth == DockWidth.Quarto ? area.Width / 4 : area.Width / 2;
            w = Math.Min(w, area.Width / 2);                // em monitor em pé, nunca passa da metade
            if (left) area.Right = area.Left + w; else area.Left = area.Right - w;
            return area;
        }

        private void Fit(IntPtr h)
        {
            if (!settings.AutoFit || !seen.Add(h) || IsZoomed(h)) return;
            if (MonitorFromWindow(h, 2) != MonitorFromWindow(hwnd, 2)) return;
            if (!before.ContainsKey(h)) before[h] = Bounds(h);   // janela aberta depois do encaixe
            maximized.Add(h);
            ShowWindowAsync(h, SW_MAXIMIZE);
        }

        /// <summary>Só janelas principais e redimensionáveis; diálogos, menus e a área de trabalho ficam de fora.</summary>
        private static bool Fits(IntPtr h)
        {
            if (h == IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h) || GetWindow(h, 4) != IntPtr.Zero) return false;
            const int need = WS_THICKFRAME | WS_MAXIMIZEBOX;
            if ((Native.GetWindowLong(h, GWL_STYLE) & need) != need) return false;
            if ((Native.GetWindowLong(h, Native.GWL_EXSTYLE) & Native.WS_EX_TOOLWINDOW) != 0) return false;
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pid == System.Diagnostics.Process.GetCurrentProcess().Id) return false;
            int cloaked;
            if (DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return false;
            var name = new StringBuilder(64);
            GetClassName(h, name, 64);
            string c = name.ToString();
            return c != "Progman" && c != "WorkerW" && c != "Shell_TrayWnd";
        }

        private APPBARDATA Data()
        {
            var d = new APPBARDATA { hWnd = hwnd, uCallbackMessage = Callback };
            d.cbSize = Marshal.SizeOf(typeof(APPBARDATA));
            return d;
        }
    }
}
