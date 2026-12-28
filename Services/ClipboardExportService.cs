using System.Runtime.InteropServices.WindowsRuntime;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace ZukaiPad.Services;

/// <summary>
/// 描画済みピクセルバッファを切り抜き、PNG としてクリップボードへコピー・ファイル出力するサービス。
/// </summary>
public sealed class ClipboardExportService
{
    private InMemoryRandomAccessStream? _lastClipboardStream;

    public async Task CopyBgra8RegionAsPngAsync(
        IBuffer pixelBuffer,
        int fullWidth,
        int fullHeight,
        int cropX,
        int cropY,
        int cropWidth,
        int cropHeight,
        double dpiScale)
    {
        var stream = new InMemoryRandomAccessStream();
        try
        {
            await EncodeBgra8RegionAsPngAsync(
                stream,
                pixelBuffer,
                fullWidth,
                fullHeight,
                cropX,
                cropY,
                cropWidth,
                cropHeight,
                dpiScale);

            stream.Seek(0);

            var dataPackage = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Copy
            };
            dataPackage.SetBitmap(RandomAccessStreamReference.CreateFromStream(stream));

            Clipboard.SetContent(dataPackage);
            Clipboard.Flush();

            InMemoryRandomAccessStream? previous = _lastClipboardStream;
            _lastClipboardStream = stream;
            previous?.Dispose();
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    public async Task SaveBgra8RegionAsPngAsync(
        string filePath,
        IBuffer pixelBuffer,
        int fullWidth,
        int fullHeight,
        int cropX,
        int cropY,
        int cropWidth,
        int cropHeight,
        double dpiScale)
    {
        using var memoryStream = new InMemoryRandomAccessStream();
        await EncodeBgra8RegionAsPngAsync(
            memoryStream,
            pixelBuffer,
            fullWidth,
            fullHeight,
            cropX,
            cropY,
            cropWidth,
            cropHeight,
            dpiScale);

        memoryStream.Seek(0);
        await using FileStream fileStream = File.Create(filePath);
        await memoryStream.AsStreamForRead().CopyToAsync(fileStream);
    }

    private static async Task EncodeBgra8RegionAsPngAsync(
        IRandomAccessStream targetStream,
        IBuffer pixelBuffer,
        int fullWidth,
        int fullHeight,
        int cropX,
        int cropY,
        int cropWidth,
        int cropHeight,
        double dpiScale)
    {
        if (fullWidth <= 0 || fullHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fullWidth), "Rendered image dimensions must be positive.");
        }

        int clampedX = Math.Clamp(cropX, 0, fullWidth);
        int clampedY = Math.Clamp(cropY, 0, fullHeight);
        int clampedRight = Math.Clamp(cropX + cropWidth, clampedX, fullWidth);
        int clampedBottom = Math.Clamp(cropY + cropHeight, clampedY, fullHeight);
        int finalWidth = clampedRight - clampedX;
        int finalHeight = clampedBottom - clampedY;

        if (finalWidth <= 0 || finalHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cropWidth), "Crop region must be non-empty.");
        }

        byte[] fullPixels = pixelBuffer.ToArray();
        int sourceStride = fullWidth * 4;
        int targetStride = finalWidth * 4;
        byte[] croppedPixels = new byte[targetStride * finalHeight];

        for (int row = 0; row < finalHeight; row++)
        {
            int sourceOffset = ((clampedY + row) * sourceStride) + (clampedX * 4);
            int targetOffset = row * targetStride;
            System.Buffer.BlockCopy(fullPixels, sourceOffset, croppedPixels, targetOffset, targetStride);
        }

        double dpi = 96.0 * (dpiScale > 0 ? dpiScale : 1.0);
        BitmapEncoder encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, targetStream);
        encoder.SetPixelData(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            (uint)finalWidth,
            (uint)finalHeight,
            dpi,
            dpi,
            croppedPixels);
        await encoder.FlushAsync();
    }
}
