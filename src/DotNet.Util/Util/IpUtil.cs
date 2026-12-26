//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Collections.Specialized;

namespace DotNet.Util
{
    /// <summary>
    /// Ip信息
    /// </summary>
    public class IpInfo
    {
        /// <summary>
        /// 省份
        /// </summary>
        public string Province { get; set; }
        /// <summary>
        /// 城市
        /// </summary>
        public string City { get; set; }
        /// <summary>
        /// IP地址
        /// </summary>
        public string Ip { get; set; }
    }
    /// <summary>
    /// Ip地址信息，17monipdb来自IPIP.net
    /// </summary>
    public partial class IpUtil
    {
        #region P-4 静态只读正则（避免方法内 new Regex 每次调用重新解析模式并构建自动机）
        // 模式串与原实现逐字一致，匹配语义不变。
        private static readonly Regex Ipv4Regex =
            new(@"((?:(?:25[0-5]|2[0-4]\d|((1\d{2})|([1-9]?\d)))\.){3}(?:25[0-5]|2[0-4]\d|((1\d{2})|([1-9]?\d))))", RegexOptions.None, TimeSpan.FromSeconds(1));
        #endregion

        //readonly string ipBinaryFilePath = HttpRuntime.AppDomainAppPath + "\\DataSource\\17monipdb.dat";
        string _ipBinaryFilePath = string.Empty;
        readonly byte[] _dataBuffer, _indexBuffer;
        readonly uint[] _index = new uint[256];
        readonly int _offset;

        private static IpUtil _instance;

        private static object _lock = new object();
        /// <summary>
        /// 获取实例
        /// </summary>
        /// <returns></returns>
        public static IpUtil GetInstance()
        {
            if (_instance == null)
            {
                lock (_lock)
                {
                    if (_instance == null)
                    {
                        _instance = new IpUtil();
                        return _instance;
                    }
                }
            }
            return _instance;
        }

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="filePath"></param>
        public IpUtil(string filePath = null)
        {
            try
            {
                if (!filePath.IsNullOrEmpty())
                {
                    _ipBinaryFilePath = filePath;
                }
                else
                {
                    // 修复 C8：NewLife.PathHelper.CombinePath 支持多段路径并跨 Windows/Linux 规范分隔符
                    _ipBinaryFilePath = PathHelper.CombinePath(AppDomain.CurrentDomain.BaseDirectory, "Database", "17monipdb.dat");
                }

                var file = new FileInfo(_ipBinaryFilePath);
                _dataBuffer = new byte[file.Length];
                using (var fs = new FileStream(file.FullName, FileMode.Open, FileAccess.Read))
                {
                    // 修复：Stream.Read 不保证一次读满缓冲区，循环读取直到读满或到达文件尾
                    var ipBytesRead = 0;
                    while (ipBytesRead < _dataBuffer.Length)
                    {
                        var n = fs.Read(_dataBuffer, ipBytesRead, _dataBuffer.Length - ipBytesRead);
                        if (n == 0) break;
                        ipBytesRead += n;
                    }
                }

                var indexLength = BytesToLong(_dataBuffer[0], _dataBuffer[1], _dataBuffer[2], _dataBuffer[3]);
                _indexBuffer = new byte[indexLength];
                Array.Copy(_dataBuffer, 4, _indexBuffer, 0, indexLength);
                _offset = (int)indexLength;

                for (var loop = 0; loop < 256; loop++)
                {
                    _index[loop] = BytesToLong(_indexBuffer[loop * 4 + 3], _indexBuffer[loop * 4 + 2], _indexBuffer[loop * 4 + 1], _indexBuffer[loop * 4]);
                }
            }
            catch (Exception)
            {
            }
        }

        private static uint BytesToLong(byte a, byte b, byte c, byte d)
        {
            return ((uint)a << 24) | ((uint)b << 16) | ((uint)c << 8) | (uint)d;
        }

        private string[] Find(string ip)
        {
            //处理端口号的异常数据
            if (ip.IndexOf(':') > 0)
            {
                ip = ip.Split(':')[0];
            }
            var match = Ipv4Regex;
            if (!match.IsMatch(ip))
            {
                return new[] { "", "", "", "" };
            }
            var ips = ip.Split('.');
            
            var ipPrefixValue = ips[0].ToInt();
            if (!(byte.TryParse(ips[0], out var ipByte0) && byte.TryParse(ips[1], out var ipByte1) && byte.TryParse(ips[2], out var ipByte2) && byte.TryParse(ips[3], out var ipByte3)))
            {
                return new[] { "", "", "", "" };
            }
            long ip2LongValue = BytesToLong(ipByte0, ipByte1, ipByte2, ipByte3);
            var start = _index[ipPrefixValue];
            var maxCompLen = _offset - 1028;
            long indexOffset = -1;
            var indexLength = -1;
            byte b = 0;
            for (start = start * 8 + 1024; start < maxCompLen; start += 8)
            {
                if (BytesToLong(_indexBuffer[start + 0], _indexBuffer[start + 1], _indexBuffer[start + 2], _indexBuffer[start + 3]) >= ip2LongValue)
                {
                    indexOffset = BytesToLong(b, _indexBuffer[start + 6], _indexBuffer[start + 5], _indexBuffer[start + 4]);
                    indexLength = 0xFF & _indexBuffer[start + 7];
                    break;
                }
            }
            if (indexLength > 0)
            {
                var areaBytes = new byte[indexLength];
                Array.Copy(_dataBuffer, _offset + (int)indexOffset - 1024, areaBytes, 0, indexLength);
                return Encoding.UTF8.GetString(areaBytes).Split('\t');
            }
            return null;
        }
        /// <summary>
        /// 查找IP
        /// </summary>
        /// <param name="ip"></param>
        /// <returns></returns>
        public IpInfo FindIp(string ip)
        {
            ip = ip.Split(',')[0].Trim();
            if (string.IsNullOrWhiteSpace(ip) || ip.Length < 7)
            {
                // 错误的地址，不进行处理
                return null;
            }

            var location = Find(ip);
            if (location == null)
            {
                return null;
            }
            else if (location[2].IsNullOrEmpty())
            {
                location[2] = location[1];
            }
            return new IpInfo { Province = location[1], City = location[2], Ip = ip };
        }
        /// <summary>
        /// FindName
        /// </summary>
        /// <param name="ip"></param>
        /// <returns></returns>
        public string FindName(string ip)
        {
            var result = string.Empty;
            var ipInfo = FindIp(ip);
            if (ipInfo != null)
            {
                if (!ipInfo.Province.IsNullOrEmpty())
                {
                    result = ipInfo.Province;
                    if (!ipInfo.City.IsNullOrEmpty())
                    {
                        if (!ipInfo.Province.Equals(ipInfo.City))
                        {
                            result += "-" + ipInfo.City;
                        }
                    }
                }
            }
            return result;
        }
        /// <summary>
        /// 是否本地IP
        /// </summary>
        /// <param name="ipAddress"></param>
        /// <returns></returns>
        public static bool IsLocalIp(string ipAddress)
        {
            var result = false;
            if (!ipAddress.IsNullOrEmpty())
            {
                if (ipAddress.StartsWith("192.168.")
                    || IsPrivate172(ipAddress)
                    || ipAddress.StartsWith("10.")
                    || ipAddress.StartsWith("127."))
                {
                    result = true;
                }
                // 检查是否在公司新任的列表里
                if (!result)
                {
                    if (!BaseSystemInfo.WhiteList.IsNullOrEmpty())
                    {
                        var whiteLists = BaseSystemInfo.WhiteList.Split(',');
                        for (var i = 0; i < whiteLists.Length; i++)
                        {
                            if (whiteLists[i].Equals(ipAddress))
                            {
                                result = true;
                                break;
                            }
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 是否处于 RFC1918 私网 172.16.0.0/12 段（即 172.16.x.x ~ 172.31.x.x）
        /// 修正 R8-10：原 StartsWith("172.") 误覆盖整个 172.0.0.0/8，会把公网 172.32.x.x 等误判为本地
        /// </summary>
        /// <param name="ipAddress"></param>
        /// <returns></returns>
        private static bool IsPrivate172(string ipAddress)
        {
            if (!ipAddress.StartsWith("172."))
            {
                return false;
            }
            var segments = ipAddress.Split('.');
            if (segments.Length < 2)
            {
                return false;
            }
            return int.TryParse(segments[1], out var second) && second >= 16 && second <= 31;
        }
    }
}
