//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace DotNet.Util
{
    /// <summary>
    ///	StringUtil
    /// 字符串辅助类
    ///
    ///
    /// 修改记录
    ///
    ///		2016.01.12 版本：1.0	SongBiao
    ///
    /// <author>
    ///		<name>SongBiao</name>
    ///		<date>2016.01.12</date>
    /// </author>
    /// </summary>

    public static partial class StringUtil
    {
        #region 获取子查询条件，这需要处理多个模糊匹配的字符
        /// <summary>
        /// 获取子查询条件，这需要处理多个模糊匹配的字符
        /// </summary>
        /// <param name="field">字段</param>
        /// <param name="search">模糊查询</param>
        /// <returns>表达式</returns>
        public static string GetLike(string field, string search)
        {
            // 修复 R8-8：原空 search 返回非法 SQL "()"；且未转义 LIKE 通配符与单引号。
            if (string.IsNullOrEmpty(search))
            {
                return string.Empty;
            }

            // 修复 P-7：循环内不再逐次 result +=，改为 StringBuilder 一次成型
            var sb = PoolUtil.StringBuilder.Get();
            foreach (var t in search)
            {
                // 转义 LIKE 通配符 [% _] 与单引号，避免语法错误/注入
                var ch = t.ToString()
                    .Replace("[", "[[]")
                    .Replace("%", "[%]")
                    .Replace("_", "[_]")
                    .Replace("'", "''");
                sb.Append(field);
                sb.Append(" LIKE '%");
                sb.Append(ch);
                sb.Append("%' AND ");
            }

            var text = sb.Return();
            if (!text.IsNullOrEmpty())
            {
                text = text.Substring(0, text.Length - 5);
            }

            return "(" + text + ")";
        }
        #endregion

        #region 获取查询字符串

        /// <summary>
        /// 获取查询字符串
        /// </summary>
        /// <param name="searchKey">查询字符</param>
        /// <param name="allLike">是否所有的匹配都查询，建议传递"%"字符</param>
        /// <returns>字符串</returns>
        public static string GetSearchString(string searchKey, bool allLike = false)
        {
            if (!searchKey.IsNullOrEmpty())
            {
                searchKey = searchKey.Trim();
                searchKey = SecretUtil.SqlSafe(searchKey);
                if (searchKey.Length > 0)
                {
                    // 修正 R8-11：转义 LIKE 通配符，字面 '[' -> '[[]'，字面 ']' -> '[]]'，避免改变查询语义
                    var likeSb = new System.Text.StringBuilder(searchKey.Length);
                    foreach (var c in searchKey)
                    {
                        if (c == '[')
                        {
                            likeSb.Append("[[]");
                        }
                        else if (c == ']')
                        {
                            likeSb.Append("[]]");
                        }
                        else
                        {
                            likeSb.Append(c);
                        }
                    }
                    searchKey = likeSb.ToString();
                }

                if (searchKey == "%")
                {
                    searchKey = "[%]";
                }

                if ((searchKey.Length > 0) && (searchKey.IndexOf('%') < 0) && (searchKey.IndexOf('_') < 0))
                {
                    if (allLike)
                    {
                        var searchLike = string.Empty;
                        for (var i = 0; i < searchKey.Length; i++)
                        {
                            searchLike += "%" + searchKey[i];
                        }

                        searchKey = searchLike + "%";
                    }
                    else
                    {
                        searchKey = "%" + searchKey + "%";
                    }
                }
            }

            return searchKey;
        }

        #endregion

        #region 获取查询字符串

        /// <summary>
        /// 获取查询字符串
        /// </summary>
        /// <param name="searchKey">查询字符</param>
        /// <returns>字符串</returns>
        public static string GetLikeSearchKey(string searchKey)
        {
            if (!searchKey.IsNullOrEmpty())
            {
                //必须[放在%替换前面
                searchKey = searchKey.Replace("[", "[[]");
                searchKey = searchKey.Replace("%", "[%]");
                searchKey = searchKey.Replace("_", "[_]");
                searchKey = searchKey.Replace("^", "[^]");
                searchKey = searchKey.Replace("*", "[*]");
            }

            return searchKey;
        }

        #endregion

        #region 判断是否包含的方法

        /// <summary>
        /// 判断是否包含的方法
        /// </summary>
        /// <param name="ids">数组</param>
        /// <param name="targetString">目标值</param>
        /// <returns>包含</returns>
        public static bool Exists(string[] ids, string targetString)
        {
            var result = false;

            if (ids != null && !targetString.IsNullOrEmpty())
            {
                foreach (var i in ids)
                {
                    if (i.Equals(targetString))
                    {
                        result = true;
                        break;
                    }
                }
            }

            return result;
        }

        #endregion

        /// <summary>
        /// 将字符串加入到字符串数组
        /// </summary>
        /// <param name="ids"></param>
        /// <param name="id"></param>
        /// <returns></returns>
        public static string[] Concat(string[] ids, string id)
        {
            return Concat(ids, new string[] { id });
        }

        /// <summary>
        /// 合并数组
        /// </summary>
        /// <param name="ids">数组</param>
        /// <returns>数组</returns>
        public static string[] Concat(params string[][] ids)
        {
            // 进行合并
            var result = new List<string>();

            if (ids != null)
            {
                foreach (var i in ids)
                {
                    if (i != null)
                    {
                        for (var j = 0; j < i.Length; j++)
                        {
                            if (!i[j].IsNullOrEmpty())
                            {
                                if (!result.Contains(i[j]))
                                {
                                    result.Add(i[j]);
                                }
                            }
                        }
                    }
                }
            }

            //  返回合并结果
            return result.ToArray();
        }

        /// <summary>
        /// 从目标数组中去除某个数组
        /// </summary>
        /// <param name="ids">数组</param>
        /// <param name="removeIds">目标值数组</param>
        /// <returns>数组</returns>
        public static string[] Remove(string[] ids, string[] removeIds)
        {
            // 进行合并
            var keys = new List<string>();
            if (ids != null)
            {
                foreach (var i in ids)
                {
                    if (i != null)
                    {
                        if (!Exists(removeIds, i))
                        {
                            keys.Add(i);
                        }
                    }
                }
            }

            // 返回合并结果
            return keys.ToArray();
        }

        /// <summary>
        /// 从字符串数组中移除指定字符
        /// </summary>
        /// <param name="ids"></param>
        /// <param name="id"></param>
        /// <returns></returns>
        public static string[] Remove(string[] ids, string id)
        {
            if (!id.IsNullOrEmpty())
            {
                return Remove(ids, new string[] { id });
            }

            return ids;
        }

        #region 字符串转IN查询字符串

        /// <summary>
        /// 字符串转IN查询字符串
        /// </summary>
        /// <param name="id"></param>
        /// <param name="separativeSign"></param>
        /// <param name="newSeparativeSign"></param>
        /// <returns></returns>
        public static string StringToInList(string id, string separativeSign = ",", string newSeparativeSign = "','")
        {
            // 修复 R8-7：原 id 为 null 直接 NRE；且值内单引号未转义，生成 'O'Brien' 导致 SQL 语法错误/注入。
            // 契约保持：调用方负责在外层包裹引号，本方法产出 "a','b','c" 形式（仅转义值内单引号为 ''）。
            if (string.IsNullOrEmpty(id))
            {
                return string.Empty;
            }
            //var ids = id.Split(separativeSign.ToCharArray());
            //return ArrayToList(ids, string.Empty);
            return id.TrimEnd(separativeSign.ToCharArray())
                .Replace("'", "''")
                .Replace(separativeSign, newSeparativeSign);

        }

        #endregion

        /// <summary>
        /// 数组转字符串
        /// </summary>
        /// <param name="ids"></param>
        /// <returns></returns>
        public static string ArrayToList(string[] ids)
        {
            return ArrayToList(ids, string.Empty);
        }

        /// <summary>
        /// 数组转字符串 指定分隔符
        /// </summary>
        /// <param name="ids"></param>
        /// <param name="separativeSign"></param>
        /// <returns></returns>
        public static string ArrayToList(string[] ids, string separativeSign)
        {
            var rowCount = 0;
            // 修复 P-7：循环内不再逐次 result +=，改为 StringBuilder 一次成型
            var sb = PoolUtil.StringBuilder.Get();
            foreach (var id in ids)
            {
                rowCount++;
                sb.Append(separativeSign);
                sb.Append(id);
                sb.Append(separativeSign);
                sb.Append(',');
            }

            if (rowCount == 0)
            {
                sb.Return(false);
                return "";
            }
            // 去掉末尾逗号，与原 result.TrimEnd(',') 等价（末尾只可能是单个逗号）
            return sb.Return().TrimEnd(',');
        }

        /// <summary>
        /// 重复字符串
        /// </summary>
        /// <param name="targetString">目标字符串</param>
        /// <param name="repeatCount">重复次数</param>
        /// <returns>结果字符串</returns>
        public static string RepeatString(string targetString, int repeatCount)
        {
            if (repeatCount <= 0 || targetString == null) return string.Empty;

            // 修复 P-7：循环内不再逐次 result +=，改为 StringBuilder 一次成型。
            // 仅在总长度不会溢出 int 时预分配容量，避免与原实现的失败模式产生差异。
            var sb = PoolUtil.StringBuilder.Get();
            var total = (long)targetString.Length * repeatCount;
            if (total <= int.MaxValue) sb.EnsureCapacity((int)total);
            for (var i = 0; i < repeatCount; i++)
            {
                sb.Append(targetString);
            }

            return sb.Return();
        }

        /// <summary>
        /// 删除不可见字符
        /// </summary>
        /// <param name="sourceString"></param>
        /// <returns></returns>
        public static string DeleteUnVisibleChar(string sourceString)
        {
            if (sourceString == null)
            {
                return string.Empty;
            }
            var sb = PoolUtil.StringBuilder.Get();
            foreach (var t in sourceString)
            {
                int unicode = t;
                if (unicode >= 16)
                {
                    sb.Append(t.ToString());
                }
            }

            return sb.Return();
        }

        /// <summary>
        /// 手机号码分割
        /// </summary>
        /// <param name="mobiles"></param>
        /// <param name="mobileOnly"></param>
        /// <param name="distinct"></param>
        /// <returns></returns>
        public static string[] SplitMobile(string mobiles, bool mobileOnly = true, bool distinct = true)
        {
            // 修复 R17：null 时 mobiles.Trim() 抛 NRE
            if (string.IsNullOrEmpty(mobiles))
            {
                return new string[0];
            }
            // 把常用的风格符号都用上，全角半角的
            mobiles = Regex.Replace(mobiles.Trim(), "\\s+", " ", RegexOptions.None, TimeSpan.FromSeconds(1));
            var mobile = mobiles.Replace("\r\n", "\r").Replace("，", ",").Replace("；", ",").Replace(";", ",")
                .Split(' ');
            var mobileList = new List<string>();
            foreach (var cellPhone in mobile)
            {
                var phones = cellPhone.Trim();
                if (!phones.IsNullOrEmpty())
                {
                    // 用回车分割，然后再用,符号分割
                    var phone = phones.Split(',');
                    foreach (var p in phone)
                    {
                        // 手机号码长度对的，才可以发送
                        if (mobileOnly && p.Trim().Length == 11)
                        {
                            mobileList.Add(p.Trim());
                        }
                        else
                        {
                            if (!p.Trim().IsNullOrEmpty())
                            {
                                mobileList.Add(p.Trim());
                            }
                        }
                    }
                }
            }

            // 去掉重复，不要空的，有时候需要发重复的短信的，因为有多个包裹时，需要有重复的信息
            if (distinct)
            {
                mobile = mobileList.Distinct<string>().Where(t => !t.IsNullOrEmpty()).ToArray();
            }
            else
            {
                mobile = mobileList.Where(t => !t.IsNullOrEmpty()).ToArray();
            }

            return mobile;
        }

        /// <summary>
        /// 字符串转为UniCode码字符串
        /// 避免生成的json中有特殊字符造成的问题
        /// </summary>
        /// <param name="target"></param>
        /// <returns></returns>
        public static string StringToUnicode(string target)
        {
            // 修复 R17：null 时 target.ToCharArray() 抛 NRE
            if (target == null)
            {
                return string.Empty;
            }
            target = string.Equals(target, "N/A", StringComparison.OrdinalIgnoreCase) ? "" : target;
            var charbuffers = target.ToCharArray();
            byte[] buffer;
            var sb = PoolUtil.StringBuilder.Get();
            foreach (var t in charbuffers)
            {
                buffer = Encoding.Unicode.GetBytes(t.ToString());
                sb.Append(string.Format("\\u{0:X2}{1:X2}", buffer[1], buffer[0]));
            }

            return sb.Return();
        }

        #region 截取固定长度字符

        /// <summary>
        /// 截取固定长度字符
        /// </summary>
        /// <param name="inputString"></param>
        /// <param name="len"></param>
        /// <returns></returns>
        public static string CutString(string inputString, int len)
        {
            if (inputString == null)
            {
                return string.Empty;
            }
            var tempLen = 0;
            var tempString = "";
            //修复：原实现用 ASCII 字节数当作字符下标，遇到中文会越界或截断错位；
            //改为按字符遍历，非 ASCII（中文等）按 2 个宽度计，与原逻辑一致
            for (var i = 0; i < inputString.Length; i++)
            {
                var ch = inputString[i];
                //非 ASCII 字符按 3 个宽度计（UTF-8）
                tempLen += ch > 255 ? 3 : 1;
                tempString += ch;
                if (tempLen > len)
                    break;
            }

            //如果截过则加上半个省略号
            var mybyte = Encoding.UTF8.GetBytes(inputString);
            if (mybyte.Length > len)
                tempString += "..";
            return tempString;
        }

        #endregion

        /// <summary>
        /// 二进制转字符串
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static string BytesToHexString(byte[] input)
        {
            // 修复 R17：null 时 foreach 抛 NRE
            if (input == null || input.Length == 0)
            {
                return string.Empty;
            }
            var sb = PoolUtil.StringBuilder.Get();
            foreach (var t in input)
            {
                sb.Append(string.Format("{0:X2}", t));
            }

            return sb.Return();
        }

        /// <summary>
        /// 16进制转二进制
        /// </summary>
        /// <param name="hex"></param>
        /// <returns></returns>
        public static byte[] HexStringToBytes(string hex)
        {
            if (hex.Length == 0)
            {
                return new byte[] { 0 };
            }

            if (hex.Length % 2 == 1)
            {
                hex = "0" + hex;
            }

            var result = new byte[hex.Length / 2];

            for (var i = 0; i < hex.Length / 2; i++)
            {
                result[i] = byte.TryParse(hex.Substring(2 * i, 2), System.Globalization.NumberStyles.AllowHexSpecifier, System.Globalization.CultureInfo.InvariantCulture, out var hexByte) ? hexByte : (byte)0;
            }

            return result;
        }

        #region 字符串中多个连续空格转为一个空格
        /// <summary>
        /// 字符串中多个连续空格转为一个空格
        /// </summary>
        /// <param name="str">待处理的字符串</param>
        /// <returns>合并空格后的字符串</returns>
        public static string MergeSpace(string str)
        {
            if (!str.IsNullOrEmpty() && str.Length > 0)
            {
                str = new System.Text.RegularExpressions.Regex("[\\s]+").Replace(str, " ");
            }
            return str;
        }
        #endregion

        #region
        /// <summary>
        /// 从字符串中截取指定两个字符之间的字符
        /// </summary>
        /// <param name="source">源字符串</param>
        /// <param name="start">开始字符(串)</param>
        /// <param name="end">结束字符(串)</param>
        /// <returns></returns>
        public static string CutString(string source, string start, string end)
        {
            var result = string.Empty;
            if (!source.IsNullOrEmpty() && source.Contains(start) && source.Contains(end))
            {
                int startIndex, endIndex;
                try
                {
                    startIndex = source.IndexOf(start);
                    if (startIndex == -1) return result;
                    var tmpstr = source.Substring(startIndex + start.Length);
                    endIndex = tmpstr.IndexOf(end);
                    if (endIndex == -1) return result;
                    result = tmpstr.Remove(endIndex);
                }
                catch (Exception ex)
                {
                    LogUtil.WriteException(ex);
                }
            }

            return result;
        }
        #endregion

        #region 敏感信息处理


        /// <summary>
        /// 隐藏敏感信息
        /// </summary>
        /// <param name="info">信息</param>
        /// <param name="left">左边保留的字符数</param>
        /// <param name="right">右边保留的字符数</param>
        /// <param name="basedOnLeft">当长度异常时，是否显示左边 </param>
        /// <returns></returns>
        public static string HideSensitiveInfo(this string info, int left, int right, bool basedOnLeft = true)
        {
            if (info.IsNullOrEmpty())
            {
                return "";
            }
            var sb = PoolUtil.StringBuilder.Get();
            var hiddenCharCount = info.Length - left - right;
            if (hiddenCharCount > 0)
            {
                string prefix = info.Substring(0, left), suffix = info.Substring(info.Length - right);
                sb.Append(prefix);
                for (var i = 0; i < hiddenCharCount; i++)
                {
                    sb.Append("*");
                }
                sb.Append(suffix);
            }
            else
            {
                if (basedOnLeft)
                {
                    if (info.Length > left && left > 0)
                    {
                        sb.Append(info.Substring(0, left) + "****");
                    }
                    else
                    {
                        sb.Append(info.Substring(0, 1) + "****");
                    }
                }
                else
                {
                    if (info.Length > right && right > 0)
                    {
                        sb.Append("****" + info.Substring(info.Length - right));
                    }
                    else
                    {
                        sb.Append("****" + info.Substring(info.Length - 1));
                    }
                }
            }
            return sb.Return();
        }

        /// <summary>
        /// 隐藏敏感信息
        /// </summary>
        /// <param name="info">信息</param>
        /// <param name="ratio">信息总长与左子串（或右子串）的比例</param>
        /// <param name="basedOnLeft">当长度异常时，是否显示左边，默认true，默认显示左边</param>
        /// <code>true</code>显示左边，<code>false</code>显示右边
        /// <returns></returns>
        public static string HideSensitiveInfo(this string info, int ratio = 3, bool basedOnLeft = true)
        {
            if (info.IsNullOrEmpty())
            {
                return "";
            }
            if (ratio <= 1)
            {
                ratio = 3;
            }
            var subLength = info.Length / ratio;
            if (subLength > 0 && info.Length > (subLength * 2))
            {
                string prefix = info.Substring(0, subLength), suffix = info.Substring(info.Length - subLength);
                return prefix + "****" + suffix;
            }
            else
            {
                if (basedOnLeft)
                {
                    var prefix = subLength > 0 ? info.Substring(0, subLength) : info.Substring(0, 1);
                    return prefix + "****";
                }
                else
                {
                    var suffix = subLength > 0 ? info.Substring(info.Length - subLength) : info.Substring(info.Length - 1);
                    return "****" + suffix;
                }
            }
        }

        /// <summary>
        /// 隐藏邮件详情
        /// </summary>
        /// <param name="email">邮件地址</param>
        /// <param name="left">邮件头保留字符个数，默认值设置为3</param>
        /// <returns></returns>
        public static string HideEmailDetails(this string email, int left = 3)
        {
            if (email.IsNullOrEmpty())
            {
                return "";
            }
            if (Regex.IsMatch(email, @"\w+([-+.]\w+)*@\w+([-.]\w+)*\.\w+([-.]\w+)*", RegexOptions.None, TimeSpan.FromSeconds(1)))//如果是邮件地址
            {
                var suffixLen = email.Length - email.LastIndexOf('@');
                return HideSensitiveInfo(email, left, suffixLen, false);
            }
            else
            {
                return HideSensitiveInfo(email);
            }
        }

        #endregion
    }
}
