#if NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

namespace DotNet.Util
{
    /// <summary>
    /// DrawingUtil
    /// </summary>
    public static class DrawingUtil
    {//颜色列表，用于验证码、噪线、噪点 
        private static readonly Color[] _colors = new[] { Color.Black, Color.Red, Color.Blue, Color.Green, Color.Orange, Color.Brown, Color.Brown, Color.DarkBlue };
        // 仅用于验证码噪线/噪点坐标的普通随机数（验证码值本身由 RandomUtil 加密安全随机源生成）
        private static readonly Random _noiseRandom = new Random();
        private static readonly object _noiseRandomLock = new object();

        /// <summary>
        /// 绘制验证码图片，返回图片的字节数组
        /// </summary>
        /// <param name="code"></param>
        /// <param name="length">验证码长度</param>
        /// <returns></returns>
        public static byte[] DrawVerifyCode(out string code, int length = 6)
        {
            code = RandomUtil.GetNumber(length);
            // 修复 R16：Pen/SolidBrush/Font/MemoryStream 原实现全部未释放，高频出验证码会累积 GDI 与内存句柄
            using (var bmp = new Bitmap(4 + 16 * code.Length, 40))
            using (var font = new Font("Times New Roman", 16))
            using (var g = Graphics.FromImage(bmp))
            using (var ms = new MemoryStream())
            {
                g.Clear(Color.White);
                //画噪线。Random 非线程安全，坐标生成整段加锁。
                lock (_noiseRandomLock)
                {
                    for (var i = 0; i < 4; i++)
                    {
                        var x1 = _noiseRandom.Next(bmp.Width);
                        var y1 = _noiseRandom.Next(bmp.Height);
                        var x2 = _noiseRandom.Next(bmp.Width);
                        var y2 = _noiseRandom.Next(bmp.Height);
                        using (var pen = new Pen(_colors.RandomGet()))
                        {
                            g.DrawLine(pen, x1, y1, x2, y2);
                        }
                    }
                }

                //画验证码字符串 
                for (var i = 0; i < code.Length; i++)
                {
                    using (var brush = new SolidBrush(_colors.RandomGet()))
                    {
                        g.DrawString(code[i].ToString(), font, brush, (float)i * 16 + 2, 8);
                    }
                }

            //将验证码图片写入内存流，并将其以 "image/Png" 格式输出 
            try
            {
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
            catch (Exception)
            {
                return null;
            }
            }
        }

        /// <summary>
        /// 绘制验证码图片，返回图片的Base64字符串
        /// </summary>
        /// <param name="code"></param>
        /// <param name="length">验证码长度</param>
        /// <returns></returns>
        public static string DrawVerifyCodeBase64String(out string code, int length = 6)
        {
            var bytes = DrawVerifyCode(out code, length);
            // 修复 R16：原实现 bytes 为 null 时 Convert.ToBase64String 抛 ArgumentNullException
            if (bytes == null)
            {
                return string.Empty;
            }

            return "data:image/png;base64," + Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// 随机获取数组中的一个
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="arr"></param>
        /// <returns></returns>
        public static T RandomGet<T>(this T[] arr)
        {
            if (arr == null || !arr.Any())
                return default(T);

            lock (_noiseRandomLock)
            {
                return arr[_noiseRandom.Next(arr.Length)];
            }
        }
    }
}
#endif
