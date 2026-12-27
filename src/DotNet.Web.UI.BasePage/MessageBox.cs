//-----------------------------------------------------------------
// All Rights Reserved. Copyright (c) 2026, DotNet.
//-----------------------------------------------------------------

using System;
using System.Web.UI;
using DotNet.Util;
/// <summary>
/// 消息框
/// 修复 R20：原实现把 message/url 直接字符串拼接进 <script>，未做 JS 转义
/// （同程序集 Msg 类已有 JsEncode 却未复用），消息含单引号时 JS 语法错误甚至被注入；
/// 且 ShowAlert(message, layerAlert) 把 layerAlert 误当 Msg.LayerAlert 的 fail 参数，
/// 默认调用会弹红色错误图标。现统一复用 Msg.JsEncode 转义。
/// </summary>
public static class MessageBox
{
    #region public static void ShowAlert(string message) 显示消息，不需要确认

    /// <summary>
    /// 弹出消息
    /// </summary>
    /// <param name="message">信息</param>
    /// <param name="layerAlert">是否使用 Layer 提示</param>
    public static void ShowAlert(string message, bool layerAlert = true)
    {
        if (layerAlert)
        {
            // 修复 R20：原 Msg.LayerAlert(message, true) 把 layerAlert 传成 fail 参数，默认调用弹红色错误图标
            Msg.LayerAlert(message);
        }
        else
        {
            var page = (Page)System.Web.HttpContext.Current.Handler;
            message = "<script>alert('" + Msg.JsEncode(message) + "');</script>";
            page.ClientScript.RegisterStartupScript(page.GetType(), "message", message);
        }
    }
    #endregion

    #region public static void ShowAlert(string message,string url) 显示消息，不需要确认，并跳转到url
    /// <summary>
    /// 弹出消息，并跳转到url
    /// </summary>
    /// <param name="message"></param>
    /// <param name="url"></param>
    public static void ShowAlert(string message, string url)
    {
        var page = (Page)System.Web.HttpContext.Current.Handler;
        message = "<script>alert('" + Msg.JsEncode(message) + "');location='" + Msg.JsEncode(url) + "';</script>";
        page.ClientScript.RegisterStartupScript(page.GetType(), "message", message);
    }
    #endregion

    #region public static void ShowAlert(string message, string url, bool isRedirect) 弹出消息，自定义是否跳转到url
    /// <summary>
    /// 弹出消息，自定义是否跳转到url
    /// </summary>
    /// <param name="message"></param>
    /// <param name="url"></param>
    /// <param name="isRedirect"></param>
    public static void ShowAlert(string message, string url, bool isRedirect)
    {
        if (isRedirect)
            ShowAlert(message, url);
        else
            ShowAlert(message);
    }
    #endregion

    #region public static void ShowConfirmAlert(string message, string confirmurl,bool closeWindow=false) 弹出确认消息，跳转到url
    /// <summary>
    /// 弹出确认消息，跳转到url
    /// </summary>
    /// <param name="message">消息</param>
    /// <param name="confirmUrl">确认Url</param>
    /// <param name="closeWindow">是否关闭窗口</param>
    public static void ShowConfirmAlert(string message, string confirmUrl, bool closeWindow = false)
    {
        var page = (Page)System.Web.HttpContext.Current.Handler;
        message = "<script Language=Javascript>if( confirm('" + Msg.JsEncode(message) + "') ) {document.location.href='" + Msg.JsEncode(confirmUrl) +
                  "'; } else { window.history.back(); }";

        if (closeWindow)
            message += " window.close();";
        message+="</script>";
        page.ClientScript.RegisterStartupScript(page.GetType(), "message", message);
    }
    #endregion

    #region public static void ShowConfirmAlert(string message, string confirmurl, string cancelurl,bool closeWindow=false)弹出确认消息，根据用户选择跳转到不同的url
    /// <summary>
    /// 弹出确认消息，根据用户选择跳转到不同的url
    /// </summary>
    /// <param name="message">消息</param>
    /// <param name="confirmUrl">确认Url</param>
    /// <param name="cancelUrl">取消Url</param>
    /// <param name="closeWindow">是否关闭窗口</param>
    public static void ShowConfirmAlert(string message, string confirmUrl, string cancelUrl,bool closeWindow=false)
    {
        var page = (Page)System.Web.HttpContext.Current.Handler;
        message = "<script Language=Javascript>if( confirm('" + Msg.JsEncode(message) + "') ) {document.location.href='" + Msg.JsEncode(confirmUrl) +
                  "'; } else { document.location.href='" + Msg.JsEncode(cancelUrl) + "' }";
        if (closeWindow)
            message += " window.close();";
        message+="</script>";
        page.ClientScript.RegisterStartupScript(page.GetType(), "message", message);
    }
    #endregion

    #region public static void Redirect(string url) url跳转
    /// <summary>
    /// url跳转
    /// </summary>
    /// <param name="url"></param>
    public static void Redirect(string url)
    {
        var page = (Page)System.Web.HttpContext.Current.Handler;
        if(url.IsNullOrEmpty())
            // 修复 R20：原实现把纯文本注册为启动脚本（输出 <script>跳转地址不能为空。</script> 触发 JS 语法错误），改为弹窗提示
            page.ClientScript.RegisterStartupScript(page.GetType(), "message", "<script>alert('跳转地址不能为空。');</script>");
        else
            page.ClientScript.RegisterStartupScript(page.GetType(), "message", "<script>location='" + Msg.JsEncode(url) + "';</script>");
    }
    #endregion
}
