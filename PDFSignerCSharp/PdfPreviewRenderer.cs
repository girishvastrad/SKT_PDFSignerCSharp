using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using iText.Kernel.Pdf;
using Windows.Data.Pdf;
using Windows.Storage.Streams;

namespace GlowDigitTechnologiesPDFSigner
{
    /// <summary>
    /// Renders real PDF pages to GDI+ Bitmaps asynchronously using Windows' built-in
    /// Windows.Data.Pdf engine (no third-party rendering DLLs required) and reads
    /// exact page dimensions in PDF points via iText7 for 1:1 coordinate accuracy.
    /// </summary>
    public sealed class PdfPreviewRenderer : IDisposable
    {
        private FileStream? _pdfFileStream;
        private IRandomAccessStream? _pdfWinStream;
        private Windows.Data.Pdf.PdfDocument? _winPdfDoc;
        private readonly List<SizeF> _pageSizesPt = new List<SizeF>();
        private readonly SemaphoreSlim _renderLock = new SemaphoreSlim(1, 1);
        private bool _disposed;

        public string? FilePath { get; private set; }
        public string? LastError { get; private set; }
        public int PageCount => _pageSizesPt.Count;
        public bool IsLoaded => _winPdfDoc != null && _pageSizesPt.Count > 0;

        public async Task<bool> LoadAsync(string? pdfPath, CancellationToken ct = default)
        {
            DisposeDocument();
            FilePath = null;
            LastError = null;

            if (string.IsNullOrWhiteSpace(pdfPath) || !File.Exists(pdfPath))
                return false;

            try
            {
                // 1. Read exact page dimensions in PDF points (read-only) using existing iText7
                var sizes = await Task.Run(() =>
                {
                    var list = new List<SizeF>();
                    using var fs = new FileStream(pdfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    using var reader = new PdfReader(fs);
                    using var doc = new iText.Kernel.Pdf.PdfDocument(reader);
                    int count = doc.GetNumberOfPages();
                    for (int i = 1; i <= count; i++)
                    {
                        var pageSize = doc.GetPage(i).GetPageSizeWithRotation();
                        list.Add(new SizeF(pageSize.GetWidth(), pageSize.GetHeight()));
                    }
                    return list;
                }, ct);

                if (sizes.Count == 0 || ct.IsCancellationRequested)
                    return false;

                // 2. Open PDF read-only via FileStream -> RandomAccessStream (more reliable than StorageFile)
                var fileStream = new FileStream(pdfPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var winStream = fileStream.AsRandomAccessStream();
                Windows.Data.Pdf.PdfDocument winDoc = await Windows.Data.Pdf.PdfDocument.LoadFromStreamAsync(winStream);

                if (ct.IsCancellationRequested || winDoc.PageCount == 0)
                {
                    winStream.Dispose();
                    fileStream.Dispose();
                    return false;
                }

                _pdfFileStream = fileStream;
                _pdfWinStream = winStream;
                _pageSizesPt.Clear();
                _pageSizesPt.AddRange(sizes);
                _winPdfDoc = winDoc;
                FilePath = pdfPath;
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                System.Diagnostics.Debug.WriteLine($"[PdfPreviewRenderer.LoadAsync] Failed to load '{pdfPath}': {ex}");
                DisposeDocument();
                return false;
            }
        }

        public SizeF GetPageSizePoints(int pageIndex0Based)
        {
            if (pageIndex0Based >= 0 && pageIndex0Based < _pageSizesPt.Count)
                return _pageSizesPt[pageIndex0Based];
            return new SizeF(600f, 842f); // Default A4 fallback
        }

        /// <summary>
        /// Renders the requested 0-based page to an opaque white-backed GDI+ Bitmap.
        /// Caller owns and must dispose the returned Bitmap.
        /// </summary>
        public async Task<Bitmap?> RenderPageAsync(int pageIndex0Based, int targetWidthPx, CancellationToken ct = default)
        {
            if (_disposed || _winPdfDoc == null)
                return null;

            if (pageIndex0Based < 0 || pageIndex0Based >= (int)_winPdfDoc.PageCount)
                return null;

            await _renderLock.WaitAsync(ct);
            try
            {
                if (_disposed || _winPdfDoc == null || ct.IsCancellationRequested)
                    return null;

                using Windows.Data.Pdf.PdfPage page = _winPdfDoc.GetPage((uint)pageIndex0Based);
                await page.PreparePageAsync();

                if (ct.IsCancellationRequested)
                    return null;

                // Preserve exact aspect ratio and clamp resolution for smooth UI & reasonable memory
                double pageW = page.Size.Width > 0 ? page.Size.Width : 600.0;
                double pageH = page.Size.Height > 0 ? page.Size.Height : 842.0;
                uint destWidth = (uint)Math.Clamp(targetWidthPx, 600, 1800);
                uint destHeight = (uint)Math.Max(1, Math.Round(destWidth * (pageH / pageW)));

                var options = new PdfPageRenderOptions
                {
                    DestinationWidth = destWidth,
                    DestinationHeight = destHeight
                };

                using var winStream = new InMemoryRandomAccessStream();
                await page.RenderToStreamAsync(winStream, options);
                await winStream.FlushAsync();

                if (ct.IsCancellationRequested)
                    return null;

                if (winStream.Size == 0)
                {
                    LastError = "Rendered PDF page stream was empty.";
                    return null;
                }

                // Copy rendered image bytes into a managed MemoryStream so GDI+ decoding is rock-solid
                winStream.Seek(0);
                byte[] buffer = new byte[winStream.Size];
                using (var netRead = winStream.AsStreamForRead())
                {
                    int totalRead = 0;
                    while (totalRead < buffer.Length)
                    {
                        int read = await netRead.ReadAsync(buffer, totalRead, buffer.Length - totalRead, ct);
                        if (read <= 0) break;
                        totalRead += read;
                    }
                }

                if (ct.IsCancellationRequested)
                    return null;

                using var ms = new MemoryStream(buffer, writable: false);
                using var decoded = new Bitmap(ms);

                // Composite onto a clean opaque white Format32bppArgb bitmap
                var result = new Bitmap(decoded.Width, decoded.Height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(result))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(decoded, 0, 0, decoded.Width, decoded.Height);
                }

                LastError = null;
                return result;
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                System.Diagnostics.Debug.WriteLine($"[PdfPreviewRenderer.RenderPageAsync] Page {pageIndex0Based} failed: {ex}");
                return null;
            }
            finally
            {
                _renderLock.Release();
            }
        }

        private void DisposeDocument()
        {
            _winPdfDoc = null;
            _pageSizesPt.Clear();
            _pdfWinStream?.Dispose();
            _pdfWinStream = null;
            _pdfFileStream?.Dispose();
            _pdfFileStream = null;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            DisposeDocument();
            _renderLock.Dispose();
        }
    }
}
