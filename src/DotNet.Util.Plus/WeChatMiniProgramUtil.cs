using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Net;
using System.Xml;
using Newtonsoft.Json;

namespace DotNet.Util
{
    /// <summary>
    /// 微信小程序工具
    /// </summary>
    public partial class WeChatMiniProgramUtil
    {
        #region GetQrCode
        /// <summary>
        /// 获取带参数小程序码并保存到服务器上，返回小程序码图片路径
        /// </summary>
        /// <param name="typeId">1：普通二维码（无参数），2：微信小程序码有数量限制（可把参数放path里面），3：微信小程序码无数量限制（scene传参数，开发后台须配置普通链接二维码规则）。客户端6.5.7版本以上才可识别小程序码。</param>
        /// <param name="path">页面，注意pages前没有/，最大长度128字节，不能为空</param>
        /// <param name="width">默认屏幕尺寸px，最小280，最大1280。（请按照43像素的整数倍设置）</param>
        /// <param name="scene">TypeId为3时才生效！传参数如：id=1，最大32个可见字符，只支持数字，大小写英文以及部分特殊字符：!#$&amp;'()*+,/:;=?@-._~，其它字符请自行编码为合法字符（因不支持%，中文无法使用 urlencode 处理，请使用其他编码方式）</param>
        /// <param name="autoColor">TypeId为2、3时才生效！自动配置线条颜色，如果颜色依然是黑色，则说明不建议配置主色调</param>
        /// <param name="lineColorR">TypeId为2、3时才生效！auto_color 为 false 时生效，使用 rgb 设置颜色，十进制表示</param>
        /// <param name="lineColorG">TypeId为2、3时才生效！auto_color 为 false 时生效，使用 rgb 设置颜色，十进制表示</param>
        /// <param name="lineColorB">TypeId为2、3时才生效！auto_color 为 false 时生效，使用 rgb 设置颜色，十进制表示</param>
        /// <param name="isHyaline">TypeId为2、3时才生效！是否需要透明底色，为 true 时，生成透明底色的小程序码</param>
        /// <returns></returns>
        public static string GetQrCode(int typeId, string path = "pages/default/default", string scene = null, int width = 430, bool autoColor = false, string lineColorR = null, string lineColorG = null, string lineColorB = null, bool isHyaline = false)
        {
            var result = string.Empty;
            var accessToken = GetAccessToken();

            if (lineColorR.IsNullOrEmpty())
            {
                lineColorR = "0";
            }
            if (lineColorG.IsNullOrEmpty())
            {
                lineColorG = "0";
            }
            if (lineColorB.IsNullOrEmpty())
            {
                lineColorB = "0";
            }

            if (!accessToken.IsNullOrEmpty())
            {
                //默认1：普通微信二维码
                var postUrl = $"https://api.weixin.qq.com/cgi-bin/wxaapp/createwxaqrcode?access_token={accessToken}";

                switch (typeId)
                {
                    case 1:
                        //普通微信二维码
                        postUrl = $"https://api.weixin.qq.com/cgi-bin/wxaapp/createwxaqrcode?access_token={accessToken}";
                        var data1 = new
                        {
                            access_token = accessToken,
                            path = path,
                            width = width

                        };
                        result = DownloadBufferImage(postUrl, JsonConvert.SerializeObject(data1));
                        break;
                    case 2:
                        //微信小程序码（有数量限制）
                        postUrl = $"https://api.weixin.qq.com/wxa/getwxacode?access_token={accessToken}";
                        var data2 = new
                        {
                            path = path,
                            width = width,
                            auto_color = autoColor,
                            line_color = new { r = lineColorR, g = lineColorG, b = lineColorB },
                            is_hyaline = isHyaline
                        };
                        var json2 = JsonConvert.SerializeObject(data2);
                        result = DownloadBufferImage(postUrl, json2);
                        break;
                    case 3:
                        //微信小程序码（无数量限制）,需要提前设置：开发》配置普通链接二维码规则
                        postUrl = $"https://api.weixin.qq.com/wxa/getwxacodeunlimit?access_token={accessToken}";
                        //注意page = path，很特别！
                        var data3 = new
                        {
                            scene = scene,
                            page = path,
                            width = width,
                            auto_color = autoColor,
                            line_color = new { r = lineColorR, g = lineColorG, b = lineColorB },
                            is_hyaline = isHyaline
                        };
                        var json3 = JsonConvert.SerializeObject(data3);
                        //修复：json3 已是 JSON 字符串，再次序列化会将其转义成带引号的字符串导致请求体非法
                        result = DownloadBufferImage(postUrl, json3);
                        break;
                }
            }

            return result;
        }

        /// <summary>
        /// 根据当前日期 判断Access_Token 是否超期  如果超期返回新的Access_Token，否则返回之前的Access_Token
        /// </summary>
        /// <returns></returns>
        public static string GetAccessToken()
        {

            var token = string.Empty;
            var expirationTime = DateTime.Now;
            // 读取XML文件中的数据，并显示出来 ，注意文件路径

            var appid = "";
            var secret = "";
            // 路径需要修改下
            var filePath = Utils.GetMapPath("~/xmlconfig/WeChatMiniProgram.config");
            XmlDocument doc = null;
            try
            {
                doc = XmlUtil.LoadXmlDocSafe(filePath);
                if (doc == null) return token;
                appid = doc.SelectSingleNode(@"Root/appid")?.InnerText;
                secret = doc.SelectSingleNode(@"Root/secret")?.InnerText;

                token = doc.SelectSingleNode(@"Root/Access_Token")?.InnerText;
                var expirationTimeString = doc.SelectSingleNode(@"Root/Access_ExpirationTime")?.InnerText;
                // 修复 R15-6：配合写入格式改为 "yyyy-MM-dd HH:mm:ss.fff"，按 InvariantCulture 解析过期时间；
                // 原写入格式 "yyyy-MM-dd HH:mm:ss:ffff" 无法解析，导致每次调用都重新请求 token（会耗尽每日 2000 次配额）
                if (DateTime.TryParse(expirationTimeString, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var parsedExpirationTime))
                {
                    expirationTime = parsedExpirationTime;
                }

                if (!appid.IsNullOrEmpty() && !secret.IsNullOrEmpty() && (token.IsNullOrEmpty() || DateTime.Now > expirationTime))
                {
                    expirationTime = DateTime.Now;
                    var strUrl = "https://api.weixin.qq.com/cgi-bin/token?grant_type=client_credential&appid=" + appid + "&secret=" + secret;
                    var model = new AccessToken();

                    var returnContent = HttpRequestUtil.HwGet(strUrl);

                    var accessToken = JsonUtil.JsonToObject<AccessToken>(returnContent);
                    model.access_token = accessToken.access_token;
                    model.expires_in = accessToken.expires_in;

                    doc.SelectSingleNode(@"Root/Access_Token").InnerText = model.access_token;
                    expirationTime = expirationTime.AddSeconds(int.TryParse(model.expires_in, out var expiresIn) ? expiresIn : 7200);
                    // 修复 R15-6：原格式秒与毫秒之间用冒号（"HH:mm:ss:ffff"）不可解析，改为标准的 "." 分隔并固定区域性
                    doc.SelectSingleNode(@"Root/Access_ExpirationTime").InnerText = expirationTime.ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture);
                    doc.Save(filePath);
                    token = model.access_token;
                }
            }
            catch (Exception ex)
            {
                LogUtil.WriteException(ex);
            }
            return token;
        }

        /// <summary>
        /// 保存接口返回二进制流为文件方法
        /// </summary>
        /// <param name="requestUri">接口地址</param>
        /// <param name="jsonString">json数据对象</param>
        /// <returns></returns>
        public static string DownloadBufferImage(string requestUri, string jsonString)
        {
            var result = string.Empty;
            try
            {
                using (var httpContent = new StringContent(jsonString))
                {
                    httpContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");

                    // 修复 R15-20：原实现 HttpClient.PostAsync(...).ContinueWith(...).Wait(5000) 超时后会先释放 HttpClient，
                    // 回调里继续访问已被释放的响应；且超时/异常时 result 恒为空。改为同步调用并同步释放响应。
                    using (var httpClient = new HttpClient())
                    using (var response = httpClient.PostAsync(requestUri, httpContent).ConfigureAwait(false).GetAwaiter().GetResult())
                    {
                        response.EnsureSuccessStatusCode();

                        var contentType = response.Content.Headers.ContentType;
                        if (contentType != null && contentType.CharSet.IsNullOrEmpty())
                        {
                            contentType.CharSet = "utf-8";
                        }
                        var data = response.Content.ReadAsByteArrayAsync().ConfigureAwait(false).GetAwaiter().GetResult();
                        LogUtil.WriteLog(data.LongLength.ToString(), "QRCode");

                        var fileName = string.Empty;

                        //会出现113个字节的内容，所以放大十倍
                        if (data.Length > 1130)
                        {
                            fileName = Guid.NewGuid().ToString("D") + ".jpg";
                            // 修复 R15-20：原路径硬编码 "\QRCode\"，Linux 下会生成带反斜杠的非法文件名
                            var filePath = PathHelper.CombinePath(AppDomain.CurrentDomain.BaseDirectory, "QRCode", fileName);

                            var folder = Path.GetDirectoryName(filePath);
                            if (!Directory.Exists(folder))
                            {
                                Directory.CreateDirectory(folder);
                            }

                            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
                            {
                                fs.Write(data, 0, data.Length);
                                fs.Flush();
                            }

                            result = "/QRCode/" + fileName;
                        }
                        else
                        {
                            LogUtil.WriteLog(Encoding.UTF8.GetString(data), "QRCode");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogUtil.WriteException(ex);
            }

            return result;
        }

        /// <summary>
        ///Access_token 的摘要说明
        /// </summary>
        public class AccessToken
        {
            /// <summary>
            /// 获取到的凭证
            /// </summary>
            public string access_token { get; set; }

            /// <summary>
            /// 凭证有效时间，单位：秒
            /// </summary>
            public string expires_in { get; set; }
        }
        #endregion

    }
}
