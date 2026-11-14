using Tankou.Core.Models;

namespace Tankou.Core.Services
{
    public interface IOcrService
    {
        Task<OcrResultSentences> ReadFrameAsync(RgbaFrame frame);
    }
}
