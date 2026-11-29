

namespace Tankou.Core.Models
{
    public sealed record DetectedSentence(string Text, IReadOnlyList<TextBox> Boxes);
    
}