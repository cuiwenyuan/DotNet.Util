using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DotNet.Util
{
    public partial class JsonUtil
    {
        /// <summary>
        /// 分隔Json字符串为字典集合。
        /// </summary>
        internal class JsonSplit
        {
            internal static bool IsJson(string json)
            {
                int errIndex;
                return IsJson(json, out errIndex);
            }
            internal static bool IsJson(string json, out int errIndex)
            {
                errIndex = 0;
                if (!json.IsNullOrEmpty() && json.Length > 1 &&
                    ((json[0] == '{' && json[json.Length - 1] == '}') || (json[0] == '[' && json[json.Length - 1] == ']')))
                {
                    var cs = new CharState();
                    char c;
                    for (var i = 0; i < json.Length; i++)
                    {
                        c = json[i];
                        if (SetCharState(c, ref cs) && cs.ChildrenStart)//设置关键符号状态。
                        {
                            var item = json.Substring(i);
                            int err;
                            var length = GetValueLength(item, true, out err);
                            cs.ChildrenStart = false;
                            if (err > 0)
                            {
                                errIndex = i + err;
                                return false;
                            }
                            i = i + length - 1;
                        }
                        if (cs.IsError)
                        {
                            errIndex = i;
                            return false;
                        }
                    }

                    return !cs.ArrayStart && !cs.JsonStart;
                }
                return false;
            }
            internal static List<Dictionary<string, string>> Split(string json)
            {
                var result = new List<Dictionary<string, string>>();

                if (!json.IsNullOrEmpty())
                {
                    // 修复 R9-5：JSON 键大小写敏感，原 OrdinalIgnoreCase 会导致 "Id"/"id" 这类
                    // 大小写变体键被 ContainsKey 判重而静默丢数据；改用 Ordinal。
                    var dic = new Dictionary<string, string>(StringComparer.Ordinal);
                    var key = string.Empty;
                    var value = PoolUtil.StringBuilder.Get();
                    // 修复 R13-1：记录当前值是否以引号开始，取代 json[i - 5] == ':' 的位置猜测
                    var valueWasQuoted = false;
                    var cs = new CharState();
                    try
                    {
                        #region 核心逻辑
                        char c;
                        for (var i = 0; i < json.Length; i++)
                        {
                            c = json[i];
                            if (!SetCharState(c, ref cs))//设置关键符号状态。
                            {
                                if (cs.JsonStart)//Json进行中。。。
                                {
                                    if (cs.KeyStart > 0)
                                    {
                                        key += c;
                                    }
                                    else if (cs.ValueStart > 0)
                                    {
                                        value.Append(c);
                                        //value += c;
                                    }
                                }
                                else if (!cs.ArrayStart)//json结束，又不是数组，则退出。
                                {
                                    break;
                                }
                            }
                            else if (cs.ValueStart == 2 || cs.ValueStart == 3)
                            {
                                // 开引号进入字符串值（SetCharState 返回 true 且 ValueStart 置为 2/3）
                                valueWasQuoted = true;
                            }
                            else if (cs.ChildrenStart)//正常字符，值状态下。
                            {
                                var item = json.Substring(i);
                                int temp;
                                var length = GetValueLength(item, false, out temp);
                                if (length <= 0)
                                {
                                    // 嵌套子值未正常闭合时 GetValueLength 返回 0；直接终止解析，避免 i 不前进在同一点死循环
                                    break;
                                }
                                //value = item.Substring(0, length);
                                value.Length = 0;
                                value.Append(item.Substring(0, length));
                                cs.ChildrenStart = false;
                                cs.ValueStart = 0;
                                //cs.state = 0;
                                cs.SetDicValue = true;
                                i = i + length - 1;
                            }
                            if (cs.SetDicValue)//设置键值对。
                            {
                                var dicKey = UnescapeJsonString(key);
                                if (!dicKey.IsNullOrEmpty() && !dic.ContainsKey(dicKey))
                                {
                                    var text = value.ToString();
                                    // 修复 R18：带引号的字符串值按 JSON 规则还原转义序列（\n、\t、\"、\uXXXX 等）
                                    if (valueWasQuoted)
                                    {
                                        text = UnescapeJsonString(text);
                                    }
                                    // 仅未加引号的字面量 null 视为空值；带引号的 "null" 保留为字符串
                                    var trimmed = text.Trim();
                                    var isNull = !valueWasQuoted && trimmed.Length == 4 && trimmed == "null";
                                    dic.Add(dicKey, isNull ? string.Empty : text);
                                }
                                cs.SetDicValue = false;
                                key = string.Empty;
                                value.Length = 0;
                                valueWasQuoted = false;
                            }

                            if (!cs.JsonStart && dic.Count > 0)
                            {
                                result.Add(dic);
                                if (cs.ArrayStart)//处理数组。
                                {
                                    // 修复 R9-5：数组内每个对象同样用 Ordinal（见上）
                                    dic = new Dictionary<string, string>(StringComparer.Ordinal);
                                }
                            }
                        }
                        #endregion
                    }
                    catch (Exception ex)
                    {
                        LogUtil.WriteException(ex, "JsonSplit.Split");
                        throw;
                    }
                    finally
                    {
                        key = null;
                        value.Length = 0;
                        value.Capacity = 16;
                        PoolUtil.StringBuilder.Return(value);
                        value = null;
                    }
                }
                return result;
            }

            /// <summary>
            /// 还原 JSON 字符串中的转义序列（\" \\ \/ \b \f \n \r \t \uXXXX）。
            /// 修复 R18：解析阶段改为保留反斜杠原样，此处统一还原；无法识别的转义按原样保留。
            /// </summary>
            private static string UnescapeJsonString(string value)
            {
                if (value.IsNullOrEmpty() || value.IndexOf('\\') < 0)
                {
                    return value;
                }
                var sb = PoolUtil.StringBuilder.Get();
                for (var i = 0; i < value.Length; i++)
                {
                    var c = value[i];
                    if (c != '\\' || i + 1 >= value.Length)
                    {
                        sb.Append(c);
                        continue;
                    }
                    var next = value[++i];
                    switch (next)
                    {
                        case '"':
                        case '\\':
                        case '/':
                            sb.Append(next);
                            break;
                        case 'b':
                            sb.Append('\b');
                            break;
                        case 'f':
                            sb.Append('\f');
                            break;
                        case 'n':
                            sb.Append('\n');
                            break;
                        case 'r':
                            sb.Append('\r');
                            break;
                        case 't':
                            sb.Append('\t');
                            break;
                        case 'u':
                            if (i + 4 < value.Length
                                && ushort.TryParse(value.Substring(i + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                            {
                                sb.Append((char)code);
                                i += 4;
                            }
                            else
                            {
                                sb.Append('\\').Append('u');
                            }
                            break;
                        default:
                            // 未知转义保持原样（含反斜杠）
                            sb.Append('\\').Append(next);
                            break;
                    }
                }
                return sb.Return();
            }

            /// <summary>
            /// 获取值的长度（当Json值嵌套以"{"或"["开头时）
            /// </summary>
            private static int GetValueLength(string json, bool breakOnErr, out int errIndex)
            {
                errIndex = 0;
                var len = 0;
                if (!json.IsNullOrEmpty())
                {
                    var cs = new CharState();
                    char c;
                    for (var i = 0; i < json.Length; i++)
                    {
                        c = json[i];
                        if (!SetCharState(c, ref cs))//设置关键符号状态。
                        {
                            if (!cs.JsonStart && !cs.ArrayStart)//json结束，又不是数组，则退出。
                            {
                                break;
                            }
                        }
                        else if (cs.ChildrenStart)//正常字符，值状态下。
                        {
                            var length = GetValueLength(json.Substring(i), breakOnErr, out errIndex);//递归子值，返回一个长度。。。
                            if (length <= 0)
                            {
                                // 子值未闭合返回 0：breakOnErr 时记录错误位置让 IsJson 判失败；否则退出当前层并返回 0 交由上层终止，杜绝死循环
                                if (breakOnErr)
                                {
                                    errIndex = i;
                                    return i + 1;
                                }
                                break;
                            }
                            cs.ChildrenStart = false;
                            cs.ValueStart = 0;
                            //cs.state = 0;
                            i = i + length - 1;
                        }
                        if (breakOnErr && cs.IsError)
                        {
                            errIndex = i;
                            return i;
                        }
                        if (!cs.JsonStart && !cs.ArrayStart)//记录当前结束位置。
                        {
                            len = i + 1;//长度比索引+1
                            break;
                        }
                    }
                }
                return len;
            }
            /// <summary>
            /// 字符状态
            /// </summary>
            private class CharState
            {
                internal bool JsonStart = false;//以 "{"开始了...
                internal bool SetDicValue = false;// 可以设置字典值了。
                internal bool EscapeChar = false;//以"\"转义符号开始了
                /// <summary>
                /// 数组开始【仅第一开头才算】，值嵌套的以【childrenStart】来标识。
                /// </summary>
                internal bool ArrayStart = false;//以"[" 符号开始了
                internal bool ChildrenStart = false;//子级嵌套开始了。
                /// <summary>
                /// 【0 取名称中】；【1 取值中】
                /// </summary>
                internal int State = -1;

                /// <summary>
                /// 【-1 未初始化】【0 未开始】【1 无引号开始】【2 单引号开始】【3 双引号开始】
                /// </summary>
                internal int KeyStart = -1;
                /// <summary>
                /// 【-1 未初始化】【0 未开始】【1 无引号开始】【2 单引号开始】【3 双引号开始】
                /// </summary>
                internal int ValueStart = -1;
                internal bool IsError = false;//是否语法错误。

                internal void CheckIsError(char c)//只当成一级处理（因为GetLength会递归到每一个子项处理）
                {
                    switch (c)
                    {
                        case '{'://[{ "[{A}]":[{"[{B}]":3,"m":"C"}]}]
                            IsError = JsonStart && State == 0;//重复开始错误 同时不是值处理。
                            break;
                        case '}':
                            IsError = !JsonStart || (KeyStart > -1 && State == 0);//重复结束错误 或者 提前结束。
                            break;
                        case '[':
                            IsError = ArrayStart && State == 0;//重复开始错误
                            break;
                        case ']':
                            IsError = !ArrayStart;//重复开始错误
                            break;
                        case '"':
                        case '\'':
                            IsError = !JsonStart;//未开始Json
                            break;
                        case ':':
                            IsError = !JsonStart || (JsonStart && KeyStart < 2 && ValueStart < 2 && State == 1);//未开始Json 同时 只能处理在取值之前。
                            break;
                        case ',':
                            IsError = (!JsonStart && !ArrayStart) || (JsonStart && KeyStart < 2 && ValueStart < 2 && State == 0);//未开始Json 同时 只能处理在取值之后。
                            break;
                        default: //值开头。。
                            IsError = !JsonStart || (KeyStart == 0 && ValueStart == 0 && State == 0);//
                            break;
                    }
                    //if (isError)
                    //{

                    //}
                }
            }
            /// <summary>
            /// 设置字符状态(返回true则为关键词，返回false则当为普通字符处理）
            /// </summary>
            private static bool SetCharState(char c, ref CharState cs)
            {
                switch (c)
                {
                    case '{'://[{ "[{A}]":[{"[{B}]":3,"m":"C"}]}]
                        #region 大括号
                        if (cs.KeyStart <= 0 && cs.ValueStart <= 0)
                        {
                            cs.CheckIsError(c);
                            if (cs.JsonStart && cs.State == 1)
                            {
                                cs.ValueStart = 0;
                                cs.ChildrenStart = true;
                            }
                            else
                            {
                                cs.State = 0;
                            }
                            cs.JsonStart = true;//开始。
                            return true;
                        }
                        #endregion
                        break;
                    case '}':
                        #region 大括号结束
                        if (cs.KeyStart <= 0 && cs.ValueStart < 2)
                        {
                            cs.CheckIsError(c);
                            if (cs.JsonStart)
                            {
                                cs.JsonStart = false;//正常结束。
                                cs.ValueStart = 0;
                                cs.SetDicValue = true;
                            }
                            return true;
                        }
                        // cs.isError = !cs.jsonStart && cs.state == 0;
                        #endregion
                        break;
                    case '[':
                        #region 中括号开始
                        if (!cs.JsonStart)
                        {
                            cs.CheckIsError(c);
                            cs.ArrayStart = true;
                            return true;
                        }
                        else if (cs.JsonStart && cs.State == 1 && cs.ValueStart < 2)
                        {
                            cs.CheckIsError(c);
                            //cs.valueStart = 1;
                            cs.ChildrenStart = true;
                            return true;
                        }
                        #endregion
                        break;
                    case ']':
                        #region 中括号结束
                        if (!cs.JsonStart && cs.KeyStart <= 0 && cs.ValueStart <= 0)
                        {
                            cs.CheckIsError(c);
                            if (cs.ArrayStart)// && !cs.childrenStart
                            {
                                cs.ArrayStart = false;
                            }
                            return true;
                        }
                        #endregion
                        break;
                    case '"':
                    case '\'':
                        cs.CheckIsError(c);
                        #region 引号
                        if (cs.JsonStart)
                        {
                            if (cs.State == 0)//key阶段
                            {
                                cs.KeyStart = cs.KeyStart <= 0 ? (c == '"' ? 3 : 2) : 0;
                                return true;
                            }
                            else if (cs.State == 1)//值阶段
                            {
                                if (cs.ValueStart <= 0)
                                {
                                    cs.ValueStart = c == '"' ? 3 : 2;
                                    return true;
                                }
                                else if ((cs.ValueStart == 2 && c == '\'') || (cs.ValueStart == 3 && c == '"'))
                                {
                                    if (!cs.EscapeChar)
                                    {
                                        cs.ValueStart = 0;
                                        return true;
                                    }
                                    else
                                    {
                                        cs.EscapeChar = false;
                                    }
                                }

                            }
                        }
                        #endregion
                        break;
                    case ':':
                        cs.CheckIsError(c);
                        #region 冒号
                        if (cs.JsonStart && cs.KeyStart < 2 && cs.ValueStart < 2 && cs.State == 0)
                        {
                            cs.KeyStart = 0;
                            cs.State = 1;
                            return true;
                        }
                        // cs.isError = !cs.jsonStart || (cs.keyStart < 2 && cs.valueStart < 2 && cs.state == 1);
                        #endregion
                        break;
                    case ',':
                        cs.CheckIsError(c);
                        #region 逗号
                        if (cs.JsonStart && cs.KeyStart < 2 && cs.ValueStart < 2 && cs.State == 1)
                        {
                            cs.State = 0;
                            cs.ValueStart = 0;
                            cs.SetDicValue = true;
                            return true;
                        }
                        else if (cs.ArrayStart && !cs.JsonStart)
                        {
                            return true;
                        }
                        #endregion
                        break;
                    case ' ':
                    case '\r':
                    case '\n':
                        if (cs.JsonStart && cs.KeyStart <= 0 && cs.ValueStart <= 0)
                        {
                            return true;//跳过空格。
                        }
                        break;
                    default: //值开头。。
                        cs.CheckIsError(c);
                        if (c == '\\') //转义符号
                        {
                            if (cs.EscapeChar)
                            {
                                cs.EscapeChar = false;
                            }
                            else
                            {
                                // 修复 R18：原实现在此 return true（把反斜杠当关键符号吞掉），
                                // 导致 "\n" 只剩 "n"、"\u4e2d" 只剩 "u4e2d"，JSON 转义全部被破坏。
                                // 现在保留反斜杠原样进入值，最后由 UnescapeJsonString 统一还原转义。
                                cs.EscapeChar = true;
                            }
                        }
                        else
                        {
                            cs.EscapeChar = false;
                        }
                        if (cs.JsonStart)
                        {
                            if (cs.KeyStart <= 0 && cs.State <= 0)
                            {
                                cs.KeyStart = 1;//无引号的
                            }
                            else if (cs.ValueStart <= 0 && cs.State == 1)
                            {
                                cs.ValueStart = 1;//无引号的
                            }
                        }
                        break;
                }
                return false;
            }


        }
    }
}
