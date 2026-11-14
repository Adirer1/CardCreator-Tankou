using System;
using System.Collections.Generic;
using System.Text;

namespace Tankou.Core.Models
{
    public sealed record OcrResultSentences(IReadOnlyList<DetectedSentence> Sentences, int FrameWidth, int FrameHeight);    
        
}
