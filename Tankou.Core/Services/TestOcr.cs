using System;
using System.Collections.Generic;
using System.Text;
using Tankou.Core.Models;

namespace Tankou.Core.Services
{
    public class TestOcr
    {
        readonly Action<byte, byte, byte> showColor;

        public TestOcr(Action<byte, byte, byte> showColor)
        {
            this.showColor = showColor;
        }

        public Task ReadFrameAsync(RgbaFrame frame)
        {
            long r = 0, g = 0, b = 0;
            byte[] p = frame.Pixels;
            for (int i = 0; i < p.Length; i += 4)
            {
                r += p[i];
                g += p[i + 1];
                b += p[i + 2];
            }
            long count = p.Length / 4;
            showColor((byte)(r / count), (byte)(g / count), (byte)(b / count));
            return Task.CompletedTask;
        }
    }
}
