using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Devices.Enumeration;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;

namespace WebcamPip
{
    internal sealed class CameraInfo { public string Id, Name; }

    /// <summary>Lê quadros BGRA da webcam. Os eventos chegam fora da thread de interface.</summary>
    internal sealed class Camera
    {
        public event Action<byte[], int, int> Frame;
        public event Action<string> Failed;

        private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);
        private readonly bool synthetic;
        private readonly string image;
        private MediaCapture capture;
        private MediaFrameReader reader;
        private Timer syntheticTimer;
        private int generation;               // invalida partidas antigas quando há Start/Stop em sequência
        private int frames;
        private DateTime firstFrame;
        private readonly object copying = new object();
        private readonly ConcurrentBag<byte[]> spare = new ConcurrentBag<byte[]>();
        private Windows.Storage.Streams.Buffer buffer;
        private volatile int whiteBalance;

        /// <summary>Balanço de branco: UntouchedBalance não mexe na câmera, 0 é automático e o resto é a temperatura em kelvin.</summary>
        public const int UntouchedBalance = -1;

        /// <summary>Ajuste em que a câmera está de fato; UntouchedBalance se não deu para ler.</summary>
        public int ActualBalance { get; private set; }

        /// <summary>Falso quando a câmera não tem o controle ou quando outro programa manda nela.</summary>
        public bool CanBalance { get; private set; }

        public Camera(bool synthetic, string image) 
        {
            this.synthetic = synthetic; this.image = image;
            whiteBalance = ActualBalance = UntouchedBalance;
            CanBalance = !synthetic;         // foto de teste não tem o que ajustar
        }

        public static async Task<List<CameraInfo>> ListAsync()
        {
            var found = await DeviceInformation.FindAllAsync(DeviceClass.VideoCapture);
            return found.Where(d => d.IsEnabled).Select(d => new CameraInfo { Id = d.Id, Name = d.Name }).ToList();
        }

        public async Task StartAsync(string preferredId)
        {
            int mine = Interlocked.Increment(ref generation);
            await gate.WaitAsync();
            try
            {
                Exception error = null;
                try
                {
                    await CloseAsync();
                    if (mine != generation) return;
                    frames = 0;
                    if (synthetic) { StartSynthetic(); return; }
                    await OpenAsync(preferredId);
                }
                catch (Exception ex) { error = ex; }   // C# 5 não aceita await dentro do catch

                if (error != null) Log.Write("Webcam: " + error.GetType().Name + " 0x" + error.HResult.ToString("X8") + " " + error.Message.Trim());
                if (error != null || mine != generation) await CloseAsync();
                if (error != null && mine == generation) Raise(Describe(error));
            }
            finally { gate.Release(); }
        }

        public async Task StopAsync()
        {
            Interlocked.Increment(ref generation);
            await gate.WaitAsync();
            try { await CloseAsync(); }
            finally { gate.Release(); }
        }

        public async Task SetWhiteBalanceAsync(int kelvin)
        {
            whiteBalance = kelvin;
            await gate.WaitAsync();
            try { if (reader != null && CanBalance) await Task.Run(new Action(ApplyWhiteBalance)); }
            finally { gate.Release(); }
        }

        /// <summary>Usa o controle da própria câmera. Sem escolha feita, só lê, para respeitar o ajuste de outro programa.</summary>
        private void ApplyWhiteBalance()
        {
            try
            {
                var control = capture.VideoDeviceController.WhiteBalance;
                var range = control.Capabilities;
                CanBalance = range.Supported && range.Max > range.Min;
                if (!CanBalance) { Log.Write("Balanço de branco: a câmera não tem este controle"); return; }

                int want = whiteBalance;
                bool ok = true;
                if (want == 0) ok = control.TrySetAuto(true);
                else if (want > 0)
                {
                    double step = range.Step > 0 ? range.Step : 1;
                    double value = Math.Max(range.Min, Math.Min(range.Max, want));
                    value = range.Min + Math.Floor((value - range.Min) / step) * step;
                    ok = control.TrySetAuto(false) & control.TrySetValue(value);
                }

                bool auto; double now;
                ActualBalance = control.TryGetAuto(out auto) && auto ? 0 : control.TryGetValue(out now) ? (int)now : UntouchedBalance;
                Log.Write(string.Format("Balanço de branco: pedido {0}, câmera em {1}, de {2} a {3}{4}", want, ActualBalance, range.Min, range.Max, ok ? "" : " (recusado)"));
            }
            catch (Exception ex)
            {
                CanBalance = false;
                Log.Write("Balanço de branco: " + ex.Message.Trim());
            }
        }

        private async Task OpenAsync(string preferredId)
        {
            var cameras = await ListAsync();
            if (cameras.Count == 0) throw new CameraException("Nenhuma webcam encontrada");
            var camera = cameras.FirstOrDefault(c => c.Id == preferredId) ?? cameras[0];

            // Exclusivo permite escolher a resolução; compartilhado funciona se outro programa já abriu a câmera.
            bool exclusive = true;
            Exception refused = null;
            try { capture = await InitializeAsync(camera.Id, MediaCaptureSharingMode.ExclusiveControl); }
            catch (UnauthorizedAccessException) { throw; }
            catch (Exception ex) { refused = ex; }
            if (refused != null)
            {
                Log.Write("Modo exclusivo recusado (0x" + refused.HResult.ToString("X8") + "), tentando compartilhado");
                exclusive = false;
                capture = await InitializeAsync(camera.Id, MediaCaptureSharingMode.SharedReadOnly);
            }
            capture.Failed += OnCaptureFailed;

            var source = capture.FrameSources.Values
                .Where(s => s.Info.SourceKind == MediaFrameSourceKind.Color)
                .OrderBy(s => s.Info.MediaStreamType == MediaStreamType.VideoPreview ? 0 : 1)
                .FirstOrDefault();
            if (source == null) throw new CameraException("Esta câmera não oferece vídeo colorido");

            if (exclusive)
            {
                var format = source.SupportedFormats.Where(f => f.VideoFormat != null).OrderBy(Score).FirstOrDefault();
                if (format != null)
                {
                    try { await source.SetFormatAsync(format); }
                    catch (Exception ex) { Log.Write("Formato recusado, usando o padrão: " + ex.Message.Trim()); }
                }
            }

            reader = await capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8);
            reader.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
            reader.FrameArrived += OnFrameArrived;
            var status = await reader.StartAsync();
            if (status == MediaFrameReaderStartStatus.ExclusiveControlNotAvailable) throw new CameraException("Webcam em uso por outro programa");
            if (status != MediaFrameReaderStartStatus.Success) throw new CameraException("Não foi possível iniciar a webcam");
            var cur = source.CurrentFormat;
            Log.Write(string.Format("Webcam \"{0}\" {1}x{2} {3} {4}", camera.Name, cur.VideoFormat.Width, cur.VideoFormat.Height, cur.Subtype, exclusive ? "exclusivo" : "compartilhado"));

            CanBalance = exclusive;          // compartilhada, a câmera obedece ao outro programa
            if (exclusive) await Task.Run(new Action(ApplyWhiteBalance));
        }

        private static async Task<MediaCapture> InitializeAsync(string id, MediaCaptureSharingMode mode)
        {
            var mc = new MediaCapture();
            try
            {
                await mc.InitializeAsync(new MediaCaptureInitializationSettings
                {
                    VideoDeviceId = id,
                    SharingMode = mode,
                    StreamingCaptureMode = StreamingCaptureMode.Video,
                    MemoryPreference = MediaCaptureMemoryPreference.Cpu
                });
                return mc;
            }
            catch { mc.Dispose(); throw; }
        }

        /// <summary>Menor é melhor: 1080p a 30 qps, para a faixa em altura total ficar nítida.</summary>
        private static double Score(MediaFrameFormat f)
        {
            double fps = f.FrameRate.Denominator == 0 ? 0 : (double)f.FrameRate.Numerator / f.FrameRate.Denominator;
            double score = Math.Abs((double)f.VideoFormat.Height - 1080);
            if (f.VideoFormat.Height < 1080) score += 300;
            if (f.VideoFormat.Width * 9 != f.VideoFormat.Height * 16) score += 20;   // 16:9 aproveita o sensor inteiro
            if (fps < 24) score += 5000;
            return score + Math.Abs(fps - 30);
        }

        private void OnFrameArrived(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
        {
            if (!Monitor.TryEnter(copying)) return;   // ainda copiando o quadro anterior
            try
            {
                using (var frame = sender.TryAcquireLatestFrame())
                {
                    if (frame == null || frame.VideoMediaFrame == null) return;
                    using (var bitmap = frame.VideoMediaFrame.SoftwareBitmap)
                    {
                        if (bitmap == null) return;
                        if (bitmap.BitmapPixelFormat == BitmapPixelFormat.Bgra8) Emit(bitmap);
                        else using (var bgra = SoftwareBitmap.Convert(bitmap, BitmapPixelFormat.Bgra8)) Emit(bgra);
                    }
                }
            }
            catch (Exception ex)
            {
                // Um quadro perdido durante o desligamento não deve derrubar o programa.
                Log.Write("Quadro descartado: " + ex.Message.Trim());
            }
            finally { Monitor.Exit(copying); }
        }

        private void Emit(SoftwareBitmap bitmap)
        {
            int w = bitmap.PixelWidth, h = bitmap.PixelHeight;
            uint length = (uint)(w * h * 4);
            if (buffer == null || buffer.Capacity != length) buffer = new Windows.Storage.Streams.Buffer(length);
            bitmap.CopyToBuffer(buffer);
            byte[] pixels;
            if (!spare.TryTake(out pixels) || pixels.Length != length) pixels = new byte[length];
            using (var data = DataReader.FromBuffer(buffer)) data.ReadBytes(pixels);
            Emit(pixels, w, h);
        }

        /// <summary>Devolve um quadro já desenhado para reutilizar a memória.</summary>
        public void Recycle(byte[] pixels) { if (spare.Count < 3) spare.Add(pixels); }

        private void Emit(byte[] pixels, int w, int h)
        {
            if (Interlocked.Increment(ref frames) == 1)
            {
                firstFrame = DateTime.UtcNow;
                long sum = 0; int count = 0;
                for (int i = 1; i < pixels.Length; i += 4 * 97) { sum += pixels[i]; count++; }
                Log.Write(string.Format("Primeiro quadro {0}x{1}, brilho médio {2}", w, h, sum / Math.Max(1, count)));
            }
            var handler = Frame;
            if (handler != null) handler(pixels, w, h);
        }

        private void OnCaptureFailed(MediaCapture sender, MediaCaptureFailedEventArgs e)
        {
            Log.Write("Webcam falhou: 0x" + e.Code.ToString("X8") + " " + e.Message.Trim());
            Raise("A webcam foi desconectada");
        }

        private void Raise(string message)
        {
            var handler = Failed;
            if (handler != null) handler(message);
        }

        private async Task CloseAsync()
        {
            if (syntheticTimer != null) { syntheticTimer.Dispose(); syntheticTimer = null; }
            if (reader != null)
            {
                var r = reader; reader = null;
                r.FrameArrived -= OnFrameArrived;
                try { await r.StopAsync(); } catch (Exception ex) { Log.Write("Ao parar: " + ex.Message.Trim()); }
                r.Dispose();
            }
            if (capture != null)
            {
                capture.Failed -= OnCaptureFailed;
                capture.Dispose();
                capture = null;
                if (frames > 1)
                    Log.Write(string.Format("Webcam desligada: {0} quadros, {1:0.0} qps", frames, frames / Math.Max(0.001, (DateTime.UtcNow - firstFrame).TotalSeconds)));
            }
        }

        private static string Describe(Exception ex)
        {
            if (ex is CameraException) return ex.Message;
            if (ex is UnauthorizedAccessException) return "O Windows bloqueou a webcam.\nLibere em Configurações › Privacidade › Câmera";
            return "Webcam indisponível ou em uso por outro programa";
        }

        /// <summary>Imagem de teste (--teste): permite conferir o PiP sem ligar a webcam.</summary>
        private void StartSynthetic()
        {
            if (image != null) { StartImage(); return; }
            const int w = 1280, h = 720;
            int tick = 0;
            syntheticTimer = new Timer(delegate
            {
                int t = Interlocked.Increment(ref tick);
                var p = new byte[w * h * 4];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = (y * w + x) * 4;
                        bool left = x < w / 2, bar = Math.Abs(x - (t * 8) % w) < 12;
                        p[i] = (byte)(bar ? 255 : left ? 200 : 60);
                        p[i + 1] = (byte)(bar ? 255 : 60 + y * 120 / h);
                        p[i + 2] = (byte)(bar ? 255 : left ? 40 : 220);
                        p[i + 3] = 255;
                    }
                Emit(p, w, h);
            }, null, 0, 33);
        }

        /// <summary>--teste arquivo.png: usa uma foto no lugar da webcam, para demonstrações.</summary>
        private void StartImage()
        {
            var photo = new FormatConvertedBitmap(new BitmapImage(new Uri(System.IO.Path.GetFullPath(image))), PixelFormats.Bgr32, null, 0);
            int w = photo.PixelWidth, h = photo.PixelHeight;
            var pixels = new byte[w * h * 4];
            photo.CopyPixels(pixels, w * 4, 0);
            syntheticTimer = new Timer(delegate { Emit((byte[])pixels.Clone(), w, h); }, null, 0, 33);
        }

        private sealed class CameraException : Exception { public CameraException(string m) : base(m) { } }
    }
}
