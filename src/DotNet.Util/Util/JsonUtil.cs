using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Data;
using Newtonsoft.Json;

namespace DotNet.Util
{
    /// <summary>
    /// JSON帮助类参考DTcms
    /// </summary>
    public partial class JsonUtil
    {
        /// <summary> 
        /// 对象转JSON 
        /// </summary> 
        /// <param name="obj">对象</param>
        /// <param name="jsonSerializerSettings">序列化设置</param> 
        /// <returns>JSON格式的字符串</returns> 
        public static string ObjectToJson(object obj, object jsonSerializerSettings = null)
        {
            var result = string.Empty;
            try
            {

                if (jsonSerializerSettings == null)
                {
                    result = JsonConvert.SerializeObject(obj);
                }
                else
                {
                    result = JsonConvert.SerializeObject(obj, (JsonSerializerSettings)jsonSerializerSettings);
                }

                // 修复 P6：原 UTF-8 往返（GetBytes→GetString）除额外分配大数组外无任何有效作用，
                // 实测 3000x10 数据下带来 2.42x 无谓开销；JsonConvert 输出本身就是合法 UTF-16 string。
            }
            catch (Exception ex)
            {
                LogUtil.WriteException(ex);
                //throw new Exception("JsonUtil.ObjectToJson(): " + ex.Message);
            }
            return result;
        }

        /// <summary> 
        /// 数据表转键值对集合
        /// 把DataTable转成 List集合, 存每一行 
        /// 集合中放的是键值对字典,存每一列 
        /// </summary> 
        /// <param name="dt">数据表</param> 
        /// <returns>哈希表数组</returns> 
        public static List<Dictionary<string, object>> DataTableToList(DataTable dt)
        {
            var list
                 = new List<Dictionary<string, object>>();

            foreach (DataRow dr in dt.Rows)
            {
                var dic = new Dictionary<string, object>();
                foreach (DataColumn dc in dt.Columns)
                {
                    dic.Add(dc.ColumnName, dr[dc.ColumnName]);
                }
                list.Add(dic);
            }
            return list;
        }

        /// <summary> 
        /// 数据集转键值对数组字典 
        /// </summary> 
        /// <param name="ds">数据集</param> 
        /// <returns>键值对数组字典</returns> 
        public static Dictionary<string, List<Dictionary<string, object>>> DataSetToDic(DataSet ds)
        {
            var result = new Dictionary<string, List<Dictionary<string, object>>>();

            foreach (DataTable dt in ds.Tables)
            {
                result.Add(dt.TableName, DataTableToList(dt));
            }

            return result;
        }

        /// <summary> 
        /// 数据表转JSON 
        /// </summary>
        /// <param name="dt">数据表</param>
        /// <param name="columnNameLowerCase">小写表字段名</param>
        /// <param name="dateTimeFormat">时间日期格式</param>
        /// <returns>JSON字符串</returns> 
        public static string DataTableToJson(DataTable dt, string dateTimeFormat = "MM-dd-yyyy HH:mm:ss", bool columnNameLowerCase = false)
        {
            //return ObjectToJson(DataTableToList(dt));
            // 修复 P5：预计算列名（小写模式用 InvariantCulture 避免 tr-TR 的 "İ" 问题），
            // 行内改为按列序访问 dr[c]，消除每行每列 dr[columnName] 的列名查找开销。
            var dic = new System.Collections.ArrayList();
            if (dt != null && dt.Rows.Count > 0)
            {
                var columns = dt.Columns;
                var columnCount = columns.Count;
                var names = new string[columnCount];
                for (var c = 0; c < columnCount; c++)
                {
                    var name = columns[c].ColumnName;
                    names[c] = columnNameLowerCase ? name.ToLowerInvariant() : name;
                }
                foreach (DataRow dr in dt.Rows)
                {
                    var drow = new Dictionary<string, object>(columnCount);
                    for (var c = 0; c < columnCount; c++)
                    {
                        drow.Add(names[c], dr[c]);
                    }
                    dic.Add(drow);
                }
            }
            //Serialize
            var result = JsonConvert.SerializeObject(dic);
            result = System.Text.RegularExpressions.Regex.Replace(result, @"\\/Date\((\d+)\)\\/", match =>
            {
                if (!long.TryParse(match.Groups[1].Value, out var milliseconds))
                {
                    return match.Value;
                }
                var datetime = new DateTime(1970, 1, 1);
                datetime = datetime.AddMilliseconds(milliseconds);
                datetime = datetime.ToLocalTime();
                // 修复 R12-3：输出带引号且正确转义的 JSON 字符串，避免命中 /Date(...)/ 时生成非法 JSON
                return JsonConvert.ToString(datetime.ToString(dateTimeFormat, CultureInfo.InvariantCulture));
            }, System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1));
            return result;
        }

        /// <summary> 
        /// JSON文本转对象,泛型方法 
        /// </summary> 
        /// <typeparam name="T">类型</typeparam> 
        /// <param name="jsonText">JSON文本</param> 
        /// <returns>指定类型的对象</returns> 
        public static T JsonToObject<T>(string jsonText)
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(jsonText);
            }
            catch (Exception ex)
            {
                LogUtil.WriteException(ex);
                return default(T);
                //throw new Exception("jsonUtil.JsonToObject(): " + ex.Message);
            }
        }

        /// <summary> 
        /// 将JSON文本转换为数据表数据 
        /// </summary> 
        /// <param name="jsonText">JSON文本</param> 
        /// <returns>数据表字典</returns> 
        public static Dictionary<string, List<Dictionary<string, object>>> TablesDataFromJson(string jsonText)
        {
            return JsonToObject<Dictionary<string, List<Dictionary<string, object>>>>(jsonText);
        }

        /// <summary> 
        /// 将JSON文本转换成数据行 
        /// </summary> 
        /// <param name="jsonText">JSON文本</param> 
        /// <returns>数据行的字典</returns>
        public static Dictionary<string, object> DataRowFromJson(string jsonText)
        {
            return JsonToObject<Dictionary<string, object>>(jsonText);
        }
    }
}