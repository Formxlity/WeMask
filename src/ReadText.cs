using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Globalization;
using Windows.Storage.Streams;

static class ReadText {
    static Task<T> Complete<T>(Windows.Foundation.IAsyncOperation<T> op) {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        op.Completed = (value, status) => {
            try { result.TrySetResult(value.GetResults()); }
            catch (Exception e) { result.TrySetException(e); }
        };
        return result.Task;
    }
    public static async Task<OcrResult> Scan(byte[] png) {
        var engine = OcrEngine.TryCreateFromLanguage(new Language("zh-Hans-CN"))
                  ?? OcrEngine.TryCreateFromUserProfileLanguages();
        if (engine == null) throw new InvalidOperationException("OCR unavailable");
        using (var stream = new InMemoryRandomAccessStream()) {
            using (var writer = new DataWriter(stream)) {
                writer.WriteBytes(png);
                await Complete<uint>(writer.StoreAsync());
                writer.DetachStream();
            }
            stream.Seek(0);
            var decoder = await Complete<BitmapDecoder>(BitmapDecoder.CreateAsync(stream));
            using (var image = await Complete<SoftwareBitmap>(decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied)))
                return await Complete<OcrResult>(engine.RecognizeAsync(image));
        }
    }
}
