using System;
using System.Collections.Generic;
using System.Text;
using System.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DotNet.Util
{
    /// <summary>
    /// JSON帮助类扩展参考DTcms
    /// </summary>
    public partial class JsonUtil
    {
        #region json 处理

        /// <summary>
        /// 拼接json的字符串;
        /// 比如："{\"ret\":\"err\",\"stadname\":\"未知\"}"
        /// </summary>
        /// <param name="jsonDict"></param>
        /// <returns></returns>
        public static string GetJsonStr(Dictionary<string, string> jsonDict)
        {
            // 修复 R9-6：原实现字符串拼接且不转义，键值含 " \ 控制字符时产出非法 JSON；
            // 改用 Newtonsoft 序列化（自动正确转义），并兼容 null 入参。
            return JsonConvert.SerializeObject(jsonDict ?? new Dictionary<string, string>());
        }

        /// <summary>
        /// json转化为Dictionay集合
        /// </summary>
        /// <param name="jsonData"></param>
        /// <returns></returns>
        public static Dictionary<string, object> JsonToDictionary(string jsonData)
        {
            try
            {
                //将指定的 JSON 字符串转换为 Dictionary<string, object> 类型的对象
                return JsonConvert.DeserializeObject<Dictionary<string, object>>(jsonData);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }

        }

        #endregion

        #region cyqdata扩展
        /// <summary>
        /// 检测是否Json格式的字符串
        /// </summary>
        /// <param name="json">要检测的字符串</param>
        public static bool IsJson(string json)
        {
            return JsonSplit.IsJson(json);
        }
        /// <summary>
        /// 检测是否Json格式的字符串
        /// </summary>
        /// <param name="json">要检测的字符串</param>
        /// <param name="errIndex">错误的字符索引</param>
        /// <returns></returns>
        public static bool IsJson(string json, out int errIndex)
        {
            return JsonSplit.IsJson(json, out errIndex);
        }

        /// <summary>
        /// 获取Json字符串的值
        /// </summary>
        /// <param name="json">Json字符串</param>
        /// <param name="key">键值</param>
        /// <returns></returns>
        public static string GetJosnValue(string json, string key)
        {
            if (json.IsNullOrEmpty() || key.IsNullOrEmpty())
            {
                return string.Empty;
            }

            try
            {
                var token = JToken.Parse(json);
                JToken found = null;
                if (token is JObject obj)
                {
                    found = obj[key];
                }
                else if (token is JArray array)
                {
                    foreach (var item in array)
                    {
                        if (item is JObject child && child[key] != null)
                        {
                            found = child[key];
                            break;
                        }
                    }
                }

                if (found == null || found.Type == JTokenType.Null)
                {
                    return string.Empty;
                }

                if (found.Type == JTokenType.String)
                {
                    return found.Value<string>() ?? string.Empty;
                }

                return found.ToString(Formatting.None);
            }
            catch (JsonException)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// 将Json分隔成键值对。
        /// </summary>
        public static Dictionary<string, string> Split(string json)
        {
            var result = JsonSplit.Split(json);
            if (result != null && result.Count > 0)
            {
                return result[0];
            }
            return null;
        }
        /// <summary>
        /// 将Json 数组分隔成多个键值对。
        /// </summary>
        public static List<Dictionary<string, string>> SplitArray(string jsonArray)
        {
            if (jsonArray.IsNullOrEmpty())
            {
                return null;
            }
            jsonArray = jsonArray.Trim();
            return JsonSplit.Split(jsonArray);
        }

        #endregion 

        #region cyqdata扩展：Json转Xml
        /// <summary>
        /// 将一个Json转成Xml
        /// </summary>
        /// <param name="json">Json字符串</param>
        public static string ToXml(string json)
        {
            return ToXml(json, true);
        }
        /// <summary>
        /// 将一个Json转成Xml
        /// </summary>
        /// <param name="json">Json字符串</param>
        /// <param name="isWithAttr">是否转成属性，默认true</param>
        /// <returns></returns>
        public static string ToXml(string json, bool isWithAttr)
        {
            var sb = PoolUtil.StringBuilder.Get();
            sb.Append("<?xml version=\"1.0\"  standalone=\"yes\"?>");
            var dicList = JsonSplit.Split(json);
            if (dicList != null && dicList.Count > 0)
            {
                var addRoot = dicList.Count > 1 || dicList[0].Count > 1;
                if (addRoot)
                {
                    sb.Append("<root>");//</root>";
                }

                sb.Append(GetXmlList(dicList, isWithAttr));

                if (addRoot)
                {
                    sb.Append("</root>");//</root>";
                }

            }
            return sb.Return();
        }

        private static string GetXmlList(List<Dictionary<string, string>> dicList, bool isWithAttr)
        {
            if (dicList == null || dicList.Count == 0)
            {
                return string.Empty;
            }
            var sb = PoolUtil.StringBuilder.Get();
            for (var i = 0; i < dicList.Count; i++)
            {
                sb.Append(GetXml(dicList[i], isWithAttr));
            }
            return sb.Return();
        }

        private static string GetXml(Dictionary<string, string> dic, bool isWithAttr)
        {
            var sb = PoolUtil.StringBuilder.Get();
            var isJson = false;
            foreach (var item in dic)
            {
                isJson = IsJson(item.Value);
                if (!isJson)
                {
                    sb.AppendFormat("<{0}>{1}</{0}>", item.Key, FormatCdata(item.Value));
                }
                else
                {
                    var jsonList = JsonSplit.Split(item.Value);
                    if (jsonList != null && jsonList.Count > 0)
                    {
                        if (!isWithAttr)
                        {
                            sb.AppendFormat("<{0}>", item.Key);
                        }
                        for (var j = 0; j < jsonList.Count; j++)
                        {
                            if (isWithAttr)
                            {
                                sb.Append(GetXmlElement(item.Key, jsonList[j]));
                            }
                            else
                            {
                                sb.Append(GetXml(jsonList[j], isWithAttr));
                            }
                        }
                        if (!isWithAttr)
                        {
                            sb.AppendFormat("</{0}>", item.Key);
                        }
                    }
                    else // 空Json {}
                    {
                        sb.AppendFormat("<{0}></{0}>", item.Key);
                    }
                }
            }
            return sb.Return();
        }

        private static string GetXmlElement(string parentName, Dictionary<string, string> dic)
        {
            var sb = PoolUtil.StringBuilder.Get();
            var jsonDic = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            sb.Append("<" + parentName);
            foreach (var kv in dic)
            {
                if (kv.Value.IndexOf('"') > -1 || IsJson(kv.Value)) // 属性不能带双引号，所以转到元素处理。
                {
                    jsonDic.Add(kv.Key, kv.Value);
                }
            }
            //InnerText 节点存在=》（如果有元素节点，则当属性处理；若无，则当InnerText）
            var useForInnerText = dic.ContainsKey(parentName) && jsonDic.Count == 0;
            foreach (var kv in dic)
            {
                if (!jsonDic.ContainsKey(kv.Key) && (kv.Key != parentName || !useForInnerText))
                {
                    sb.AppendFormat(" {0}=\"{1}\"", kv.Key, EscapeXmlAttribute(kv.Value));//先忽略同名属性，内部InnerText节点，
                }
            }
            sb.Append(">");
            if (useForInnerText)
            {
                sb.Append(FormatCdata(dic[parentName]));//InnerText。
            }
            else if (jsonDic.Count > 0)
            {
                sb.Append(GetXml(jsonDic, true));//数组，当元素处理。
            }
            sb.Append("</" + parentName + ">");

            return sb.Return();
        }
        private static string EscapeXmlAttribute(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value ?? string.Empty;
            }

            return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }

        private static string FormatCdata(string text)
        {
            if (text.LastIndexOfAny(new char[] { '<', '>', '&' }) > -1 && !text.StartsWith("<![CDATA["))
            {
                text = "<![CDATA[" + text.Trim() + "]]>";
            }
            return text;
        }
        #endregion

        #region Json to Datatable
        /// <summary>
        /// 将json转换为DataTable
        /// </summary>
        /// <param name="json">得到的json</param>
        /// <returns></returns>
        public static DataTable JsonToDataTable(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            JToken token;
            try
            {
                token = JToken.Parse(json);
            }
            catch (JsonException)
            {
                // 与原正则实现的容错行为保持一致：非法 JSON 返回 null 而不是把 JsonReaderException 抛给调用方
                return null;
            }

            JArray rows = null;
            var tableName = string.Empty;
            if (token is JObject root)
            {
                foreach (var property in root.Properties())
                {
                    if (property.Value is JArray array)
                    {
                        tableName = property.Name;
                        rows = array;
                        break;
                    }
                }
            }
            else if (token is JArray array)
            {
                rows = array;
            }

            if (rows == null)
            {
                return null;
            }

            var tb = new DataTable(tableName);
            foreach (var item in rows)
            {
                if (!(item is JObject rowObject))
                {
                    continue;
                }

                foreach (var property in rowObject.Properties())
                {
                    if (!tb.Columns.Contains(property.Name))
                    {
                        tb.Columns.Add(property.Name, typeof(string));
                    }
                }

                var dr = tb.NewRow();
                foreach (var property in rowObject.Properties())
                {
                    dr[property.Name] = property.Value == null || property.Value.Type == JTokenType.Null
                        ? string.Empty
                        : property.Value.Type == JTokenType.String
                            ? property.Value.Value<string>()
                            : property.Value.ToString(Formatting.None);
                }

                tb.Rows.Add(dr);
            }

            // 空数组或非对象元素（未解析出任何列）时返回 null，与旧实现对空数组返回 null 的约定一致
            return tb.Columns.Count == 0 ? null : tb;
        }
        #endregion
    }
}