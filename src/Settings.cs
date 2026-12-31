using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace WebcamPip
{
    internal enum PipShape { Circular, Arredondado, Quadrado }
    internal enum PipPosition { SuperiorEsquerdo, SuperiorDireito, InferiorEsquerdo, InferiorDireito, Centro, Livre }

    /// <summary>Preferências lembradas entre execuções (arquivo texto chave=valor).</summary>
    internal sealed class Settings
    {
        public const int MinSize = 120, MaxSize = 800;

        public PipShape Shape = PipShape.Circular;
        public int Size = 280;
        public PipPosition Position = PipPosition.InferiorDireito;
        public int CenterX, CenterY;          // centro do PiP, em pixels da tela
        public bool HasCenter;
        public bool Mirror = true;
        public string CameraId = "";
        public Idioma Language = Idioma.Portugues;

        public BorderKind Border = BorderKind.Lisa;
        public BorderWidth BorderWidth = BorderWidth.Fina;
        public ShadowKind Shadow = ShadowKind.Suave;
        public string Color = "branco";
        public bool Animate = true;
        public string Filter = "natural";
        public int WhiteBalance = Camera.UntouchedBalance;

        public DockSide Dock = DockSide.Solto;
        public DockWidth DockWidth = DockWidth.Vertical;
        public bool AutoFit = true;           // encaixa a janela em uso no espaço que sobra

        public readonly string Folder;
        private string FilePath { get { return Path.Combine(Folder, "config.txt"); } }

        public Settings(string folder)
        {
            Folder = folder;
            Directory.CreateDirectory(folder);
            Load();
        }

        private void Load()
        {
            if (!File.Exists(FilePath)) return;
            var map = new Dictionary<string, string>();
            try
            {
                foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) map[line.Substring(0, i)] = line.Substring(i + 1);
                }
            }
            catch (IOException) { return; }

            string v; int n, x, y;
            Read(map, "formato", ref Shape);
            Read(map, "posicao", ref Position);
            Read(map, "idioma", ref Language);
            Read(map, "borda", ref Border);
            Read(map, "espessura", ref BorderWidth);
            Read(map, "sombra", ref Shadow);
            Read(map, "encaixe", ref Dock);
            Read(map, "largura", ref DockWidth);
            if (map.TryGetValue("cor", out v)) Color = Palette.Find(v).Id;
            if (map.TryGetValue("filtro", out v)) Filter = WebcamPip.Filter.Find(v).Id;
            if (map.TryGetValue("balancoDeBranco", out v) && int.TryParse(v, out n) && n >= 0) WhiteBalance = n;
            if (map.TryGetValue("animar", out v)) Animate = v == "1";
            if (map.TryGetValue("ajustarJanelas", out v)) AutoFit = v == "1";
            if (map.TryGetValue("tamanho", out v) && int.TryParse(v, out n)) Size = Clamp(n);
            if (map.TryGetValue("espelhar", out v)) Mirror = v == "1";
            if (map.TryGetValue("camera", out v)) CameraId = v;
            string sx, sy;
            if (map.TryGetValue("centroX", out sx) && map.TryGetValue("centroY", out sy) && int.TryParse(sx, out x) && int.TryParse(sy, out y))
            {
                CenterX = x; CenterY = y; HasCenter = true;
            }
        }

        private static void Read<T>(Dictionary<string, string> map, string key, ref T field) where T : struct
        {
            string v; T parsed;
            if (map.TryGetValue(key, out v) && Enum.TryParse(v, out parsed) && Enum.IsDefined(typeof(T), parsed)) field = parsed;
        }

        public void Save()
        {
            var lines = new List<string>
            {
                "formato=" + Shape,
                "tamanho=" + Size.ToString(CultureInfo.InvariantCulture),
                "posicao=" + Position,
                "espelhar=" + (Mirror ? "1" : "0"),
                "camera=" + CameraId,
                "idioma=" + Language,
                "borda=" + Border,
                "espessura=" + BorderWidth,
                "cor=" + Color,
                "sombra=" + Shadow,
                "animar=" + (Animate ? "1" : "0"),
                "filtro=" + Filter,
                "balancoDeBranco=" + WhiteBalance.ToString(CultureInfo.InvariantCulture),
                "encaixe=" + Dock,
                "largura=" + DockWidth,
                "ajustarJanelas=" + (AutoFit ? "1" : "0")
            };
            if (HasCenter)
            {
                lines.Add("centroX=" + CenterX.ToString(CultureInfo.InvariantCulture));
                lines.Add("centroY=" + CenterY.ToString(CultureInfo.InvariantCulture));
            }
            try { File.WriteAllLines(FilePath, lines.ToArray(), Encoding.UTF8); }
            catch (IOException ex) { Log.Write("Falha ao salvar: " + ex.Message); }
            catch (UnauthorizedAccessException ex) { Log.Write("Falha ao salvar: " + ex.Message); }
        }

        public static int Clamp(int size) { return Math.Max(MinSize, Math.Min(MaxSize, size)); }
    }

    /// <summary>Entrada "Iniciar com o Windows". Inicia só na bandeja, sem ligar a webcam.</summary>
    internal static class Startup
    {
        private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "WebcamPip";
        private static string Command
        {
            get { return "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\" --bandeja"; }
        }

        public static bool Enabled
        {
            get
            {
                using (var k = Registry.CurrentUser.OpenSubKey(Key))
                    return k != null && string.Equals(k.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase);
            }
            set
            {
                using (var k = Registry.CurrentUser.CreateSubKey(Key))
                {
                    if (value) k.SetValue(Name, Command);
                    else k.DeleteValue(Name, false);
                }
            }
        }
    }

    /// <summary>Registro curto da última execução, para diagnosticar problemas de webcam e atalhos.</summary>
    internal static class Log
    {
        private static readonly object Gate = new object();
        private static string path;

        public static void Start(string folder)
        {
            path = Path.Combine(folder, "log.txt");
            try { File.WriteAllText(path, "", Encoding.UTF8); } catch (IOException) { path = null; }
        }

        public static void Write(string text)
        {
            lock (Gate)
            {
                if (path == null) return;
                try { File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss.fff ") + text + Environment.NewLine, Encoding.UTF8); }
                catch (IOException) { }
            }
        }
    }
}
