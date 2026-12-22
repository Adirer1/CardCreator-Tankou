using System;
using System.Collections.Generic;
using System.Text;

namespace Tankou.Core.Models
{
    public struct Reading
    {
        public string text;
        public string[] replacementTextsArray;
        public int distanceToCurrentText;
    }
}
