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
    ///		2018.03.15 版本：1.0	Troy.Cui
    ///	
    /// <author>
    ///		<name>Troy.Cui</name>
    ///		<date>2018.03.15</date>
    /// </author> 
    /// </summary>

    public static partial class StringUtil
    {
        #region 代码风格化

        /// <summary>
        /// 转换为Pascal风格-每一个单词的首字母大写
        /// </summary>
        /// <param name="fieldName">字段名</param>
        /// <param name="fieldDelimiter">分隔符</param>
        /// <param name="allEnglishLetterUpperCaseToLowerCaseEnabled">是否启用全英文大写字母转为小写</param>
        /// <returns></returns>
        public static string ConvertToPascal(string fieldName, string fieldDelimiter, bool allEnglishLetterUpperCaseToLowerCaseEnabled = true)
        {
            var result = string.Empty;
            if (string.IsNullOrWhiteSpace(fieldName))
            {
                result = fieldName;
            }
            else
            {
                if (fieldName.Length == 1)
                {
                    result = fieldName.ToUpperInvariant();
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(fieldDelimiter))
                    {
                        result = fieldName.Substring(0, 1).ToUpperInvariant() + fieldName.Substring(1);
                    }
                    else
                    {
                        if (fieldName.Contains(fieldDelimiter))
                        {
                            //全部小写
                            var array = fieldName.ToLowerInvariant().Split(fieldDelimiter.ToCharArray());
                            // 修复 P-7：循环内不再逐次 result +=，改为 StringBuilder 一次成型
                            var sb = PoolUtil.StringBuilder.Get();
                            foreach (var t in array)
                            {
                                //万一多个分隔符连续，会有空值产生
                                if (!string.IsNullOrWhiteSpace(t))
                                {
                                    //首字母大写
                                    sb.Append(t.Substring(0, 1).ToUpperInvariant());
                                    sb.Append(t.Substring(1));
                                }
                            }
                            result = sb.Return();
                        }
                        else if (allEnglishLetterUpperCaseToLowerCaseEnabled && IsAllEnglishLetterUpperCase(fieldName))
                        {
                            //如果字段中的英文字符全部都是大写的，特别针对Oracle数据库的字段
                            result = fieldName.Substring(0, 1).ToUpperInvariant() + fieldName.Substring(1).ToLowerInvariant();
                        }
                        else
                        {
                            result = fieldName.Substring(0, 1).ToUpperInvariant() + fieldName.Substring(1);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 转换为Camel风格-第一个单词小写，其后每个单词首字母大写
        /// </summary>
        /// <param name="fieldName">字段名</param>
        /// <param name="fieldDelimiter">分隔符</param>
        /// <param name="allEnglishLetterUpperCaseToLowerCaseEnabled">是否启用全英文大写字母转为小写</param>
        /// <returns></returns>
        public static string ConvertToCamel(string fieldName, string fieldDelimiter, bool allEnglishLetterUpperCaseToLowerCaseEnabled = true)
        {
            //先Pascal
            var result = ConvertToPascal(fieldName, fieldDelimiter, allEnglishLetterUpperCaseToLowerCaseEnabled);
            // 修复 R17：fieldName 为 null/空时 ConvertToPascal 返回 null，原实现直接访问 result.Length 抛 NRE
            if (string.IsNullOrEmpty(result))
            {
                return result;
            }
            //然后首字母小写
            if (result.Length == 1)
            {
                result = result.ToLowerInvariant();
            }
            else
            {
                result = result.Substring(0, 1).ToLowerInvariant() + result.Substring(1);
            }
            return result;
        }

        /// <summary>
        /// 判断给定字符串中是否所有的英文字母都是大写的
        /// </summary>
        /// <param name="fieldName"></param>
        /// <returns></returns>
        public static bool IsAllEnglishLetterUpperCase(string fieldName)
        {
            // 修复 R17：null 时 foreach 抛 NRE（与空串一致返回 true）
            if (string.IsNullOrEmpty(fieldName))
            {
                return true;
            }
            var result = true;
            foreach (var t in fieldName)
            {
                //先判断是否是英文字母
                if (Regex.IsMatch(t.ToString(), "[a-zA-Z]+", RegexOptions.None, TimeSpan.FromSeconds(1)))
                {
                    //再判断是否是小写
                    if (Regex.IsMatch(t.ToString(), "[a-z]+", RegexOptions.None, TimeSpan.FromSeconds(1)))
                    {
                        result = false;
                        //立即跳出循环
                        break;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 判断给定字符串中是否所有的英文字母都是小写的
        /// </summary>
        /// <param name="fieldName"></param>
        /// <returns></returns>
        public static bool IsAllEnglishLetterLowerCase(string fieldName)
        {
            // 修复 R17：null 时 foreach 抛 NRE（与空串一致返回 true）
            if (string.IsNullOrEmpty(fieldName))
            {
                return true;
            }
            var result = true;
            foreach (var t in fieldName)
            {
                //先判断是否是英文字母
                if (Regex.IsMatch(t.ToString(), "[a-zA-Z]+", RegexOptions.None, TimeSpan.FromSeconds(1)))
                {
                    //再判断是否是大写
                    if (Regex.IsMatch(t.ToString(), "[A-Z]+", RegexOptions.None, TimeSpan.FromSeconds(1)))
                    {
                        result = false;
                        //立即跳出循环
                        break;
                    }
                }
            }

            return result;
        }
        /// <summary>
        /// 替换制定字符串中第一个指定字符为替代字符
        /// </summary>
        /// <param name="fieldName"></param>
        /// <param name="fieldDelimiter"></param>
        /// <param name="replacement"></param>
        /// <returns></returns>
        public static string ReplaceFirst(string fieldName, string fieldDelimiter, string replacement)
        {
            var result = fieldName;
            if (!string.IsNullOrWhiteSpace(fieldName) && !string.IsNullOrWhiteSpace(fieldDelimiter))
            {
                // 修复 R14-5：fieldDelimiter 按字面量匹配；原 new Regex(fieldDelimiter) 会把 "." 等元字符当通配符，
                // 例如 ReplaceFirst("a.b", ".", "-") 误替换首字符 'a' 得到 "-.b"
                var index = fieldName.IndexOf(fieldDelimiter, StringComparison.Ordinal);
                if (index >= 0)
                {
                    result = fieldName.Substring(0, index) + (replacement ?? string.Empty)
                             + fieldName.Substring(index + fieldDelimiter.Length);
                }
            }
            return result;
        }

        #endregion
    }
}