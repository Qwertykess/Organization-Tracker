using Sdcb.SimdCodecs;
using Sdcb.SimdCodecs.Abstractions;
using Sdcb.SimdPaddleOCR;
using Sdcb.SimdPaddleOCR.Models.ChineseV6Small;

namespace Organization_Tracker_System.Services;

public class OcrReader : IOcrReader, IDisposable
{
    private PaddleOcrAll? ocr;
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<string> ReadText(byte[] imageBytes)
    {
        await gate.WaitAsync();
        try
        {
            // the model is loaded once and reused
            ocr ??= await PaddleOcrAll.LoadAsync(ChineseV6SmallModels.Default);

            // ApplyOrientation makes phone photos upright
            using PixelBuffer image = ImageCodecs.Decode(imageBytes, PixelFormat.Bgr24, new DecodeOptions { ApplyOrientation = true });
            PaddleOcrResult result = ocr.Run(image.Pixels, image.Width, image.Height, image.Stride);

            return result.Text;
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose()
    {
        ocr?.Dispose();
    }
}