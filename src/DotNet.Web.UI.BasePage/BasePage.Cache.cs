//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Collections;
using System.Linq;
using System.Web;
using System.Web.Caching;
using DotNet.Model;
using DotNet.Business;
using DotNet.Util;
using System.Data;


/// <remarks>
/// BasePage
/// 基础网页类
/// 
/// 修改记录
/// 
///	版本：1.0 2016.10.26    Troy.Cui    整理代码。
///	
/// 版本：1.0
/// <author>  
///		<name>Troy.Cui</name>
///		<date>2016.10.26</date>
/// </author> 
/// </remarks>
public partial class BasePage : System.Web.UI.Page
{
    // 修复：原共用全局 BaseSystemInfo.UserLock，与权限/人员等互不相关操作互相阻塞；改为本页面类独立锁
    private static readonly object _cacheClearLock = new object();

    #region protected void ListServerCache() 清除服务器Runtime缓存
    /// <summary>
    /// 清除服务器Runtime缓存
    /// </summary>
    protected DataTable ListServerCache()
    {
        var dt = new DataTable();
        dt.Columns.Add("CacheKey", typeof(string));
        dt.Columns.Add("CacheSize", typeof(long));

        var enumerator = HttpRuntime.Cache.GetEnumerator();
        // 修复 R20：原实现在 while 循环里对每条缓存都执行 GC.Collect() + GC.WaitForFullGCComplete()，
        // 大缓存应用上诊断页每次打开都会触发成百上千次全代 GC（秒级卡顿），现仅在统计前收集一次
        GC.Collect();
        GC.WaitForFullGCComplete();
        var start = GC.GetTotalMemory(true);
        //循环读取
        while (enumerator.MoveNext())
        {
            var row = dt.NewRow();
            if (enumerator.Key != null)
            {
                row["CacheKey"] = enumerator.Key.ToString();
                var end = GC.GetTotalMemory(false);
                var size = end - start;
                start = end;
                row["CacheSize"] = size;
            }

            dt.Rows.Add(row);
        }
        return dt;
    }
    #endregion

    #region protected void ClearServerCache() 清除服务器Runtime缓存
    /// <summary>
    /// 清除服务器Runtime缓存
    /// </summary>
    public void ClearServerCache()
    {
        lock (_cacheClearLock)
        {
            var keys = new List<string>();
            // retrieve application Cache enumerator 
            var enumerator = HttpRuntime.Cache.GetEnumerator();
            //循环读取
            while (enumerator.MoveNext())
            {
                if (enumerator.Key != null) keys.Add(enumerator.Key.ToString());
            }
            //循环删除
            foreach (var t in keys)
            {
                HttpRuntime.Cache.Remove(t);
            }
        }
    }
    #endregion

    #region 清空客户端页面缓存

    /// <summary>
    /// 清空客户端页面缓存
    /// </summary>
    public void ClearClientPageCache()
    {
        HttpContext.Current.Response.Buffer = true;
        HttpContext.Current.Response.Expires = 0;
        HttpContext.Current.Response.ExpiresAbsolute = DateTime.Now.AddDays(-1);
        HttpContext.Current.Response.AddHeader("pragma", "no-cache");
        HttpContext.Current.Response.AddHeader("cache-control", "private");
        HttpContext.Current.Response.CacheControl = "no-cache";
    }

    #endregion
}