using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace DotNet.Util
{
    /// <summary>
    /// 参考力软
    /// Troy Cui 2017.12.19
    /// </summary>
    public static partial class HttpUtil
    {
        #region POST
        /// <summary>
        /// HTTP POST方式请求数据
        /// </summary>
        /// <param name="url">URL.</param>
        /// <param name="param">POST的数据</param>
        /// <returns></returns>
        public static string Post(string url, string param = null)
        {
            HttpWebRequest request;

            //如果是发送HTTPS请求（不再全局跳过证书校验，避免影响整个进程的 TLS 安全）
            if (url.StartsWith("https", StringComparison.OrdinalIgnoreCase))
            {
                request = WebRequest.Create(url) as HttpWebRequest;
                request.ProtocolVersion = HttpVersion.Version10;
            }
            else
            {
                request = WebRequest.Create(url) as HttpWebRequest;
            }

            request.Method = "POST";
            request.ContentType = "application/x-www-form-urlencoded";
            request.Accept = "*/*";
            request.Timeout = 15000;
            request.AllowAutoRedirect = false;



            StreamWriter sw = null;
            WebResponse response = null;
            string responseStr = null;

            try
            {
                sw = new StreamWriter(request.GetRequestStream());
                sw.Write(param);
                sw.Close();

                response = request.GetResponse();
                if (response != null)
                {
                    //修复：使用 using 确保 StreamReader 在异常路径也释放
                    using (var sr = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    {
                        responseStr = sr.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                sw?.Dispose();
                response?.Dispose();
            }

            return responseStr;
        }


        /// <summary>
        /// 创建请求
        /// </summary>
        /// <param name="strUrl"></param>
        /// <param name="dicPara"></param>
        /// <param name="fileName"></param>
        /// <returns></returns>
        public static string BuildRequest(string strUrl, Dictionary<string, string> dicPara, string fileName)
        {
            var contentType = "image/jpeg";
            //待请求参数数组
            using var fs = new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var PicByte = new byte[fs.Length];
            // 修复：Stream.Read 不保证一次读满缓冲区，循环读取直到读满或到达文件尾
            var picBytesRead = 0;
            while (picBytesRead < PicByte.Length)
            {
                var n = fs.Read(PicByte, picBytesRead, PicByte.Length - picBytesRead);
                if (n == 0) break;
                picBytesRead += n;
            }
            var lengthFile = PicByte.Length;

            //构造请求地址

            //设置HttpWebRequest基本信息
            var request = (HttpWebRequest)HttpWebRequest.Create(strUrl);
            //设置请求方式：get、post
            request.Method = "POST";
            //设置boundaryValue
            var boundaryValue = DateTime.Now.Ticks.ToString("x");
            var boundary = "--" + boundaryValue;
            request.ContentType = "multipart/form-data; boundary=" + boundaryValue;
            //设置KeepAlive
            request.KeepAlive = true;
            //设置请求数据，拼接成字符串
            var sbHtml = PoolUtil.StringBuilder.Get();
            foreach (var key in dicPara)
            {
                sbHtml.Append(boundary + "\r\nContent-Disposition: form-data; name=\"" + key.Key + "\"\r\n\r\n" + key.Value + "\r\n");
            }
            sbHtml.Append(boundary + "\r\nContent-Disposition: form-data; name=\"pic\"; filename=\"");
            sbHtml.Append(fileName);
            sbHtml.Append("\"\r\nContent-Type: " + contentType + "\r\n\r\n");
            var postHeader = sbHtml.Return();
            //将请求数据字符串类型根据编码格式转换成字节流
            var code = Encoding.GetEncoding("UTF-8");
            var postHeaderBytes = code.GetBytes(postHeader);
            var boundayBytes = Encoding.ASCII.GetBytes("\r\n" + boundary + "--\r\n");
            //设置长度
            long length = postHeaderBytes.Length + lengthFile + boundayBytes.Length;
            request.ContentLength = length;

            //请求远程HTTP
            using (var rs = request.GetRequestStream())
            {
                try
                {
                    //发送数据请求服务器
                    rs.Write(postHeaderBytes, 0, postHeaderBytes.Length);
                    rs.Write(PicByte, 0, lengthFile);
                    rs.Write(boundayBytes, 0, boundayBytes.Length);
                    using (var httpWResp = (HttpWebResponse)request.GetResponse())
                    {
                        //在响应释放之前完成读取，避免从已释放的流中读取导致 ObjectDisposedException
                        using (var s = httpWResp.GetResponseStream())
                        {
                            if (s == null)
                            {
                                return "";
                            }
                            using var sr = new StreamReader(s, code);
                            var responseData = PoolUtil.StringBuilder.Get();
                            string line;
                            while ((line = sr.ReadLine()) != null)
                            {
                                responseData.Append(line);
                            }
                            return responseData.Return();
                        }
                    }
                }
                catch //(WebException e)
                {
                    //LogResult(e.Message);
                    return "";
                }
            }
        }
        #endregion

        #region Put
        /// <summary>
        /// HTTP Put方式请求数据.
        /// </summary>
        /// <param name="url">URL.</param>
        /// <param name="param">参数</param>
        /// <returns></returns>
        public static string Put(string url, string param = null)
        {
            HttpWebRequest request;

            //如果是发送HTTPS请求
            if (url.StartsWith("https", StringComparison.OrdinalIgnoreCase))
            {
                request = WebRequest.Create(url) as HttpWebRequest;
                request.ProtocolVersion = HttpVersion.Version10;
            }
            else
            {
                request = WebRequest.Create(url) as HttpWebRequest;
            }
            request.Method = "PUT";
            request.ContentType = "application/x-www-form-urlencoded";
            request.Accept = "*/*";
            request.Timeout = 15000;
            request.AllowAutoRedirect = false;

            StreamWriter sw = null;
            WebResponse response = null;
            string responseStr = null;

            try
            {
                sw = new StreamWriter(request.GetRequestStream());
                sw.Write(param);
                sw.Close();

                response = request.GetResponse();
                if (response != null)
                {
                    //修复：使用 using 确保 StreamReader 在异常路径也释放
                    using (var sr = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    {
                        responseStr = sr.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                sw?.Dispose();
                response?.Dispose();
            }

            return responseStr;
        }
        #endregion

        #region Delete
        /// <summary>
        /// HTTP Delete方式请求数据.
        /// </summary>
        /// <param name="url">URL.</param>
        /// <param name="param">参数</param>
        /// <returns></returns>
        public static string Delete(string url, string param = null)
        {
            HttpWebRequest request;

            //如果是发送HTTPS请求
            if (url.StartsWith("https", StringComparison.OrdinalIgnoreCase))
            {
                request = WebRequest.Create(url) as HttpWebRequest;
                request.ProtocolVersion = HttpVersion.Version10;
            }
            else
            {
                request = WebRequest.Create(url) as HttpWebRequest;
            }
            request.Method = "Delete";
            request.ContentType = "application/x-www-form-urlencoded";
            request.Accept = "*/*";
            request.Timeout = 15000;
            request.AllowAutoRedirect = false;

            StreamWriter sw = null;
            WebResponse response = null;
            string responseStr = null;

            try
            {
                sw = new StreamWriter(request.GetRequestStream());
                sw.Write(param);
                sw.Close();

                response = request.GetResponse();
                if (response != null)
                {
                    //修复：使用 using 确保 StreamReader 在异常路径也释放
                    using (var sr = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    {
                        responseStr = sr.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                // 修复 R17：与 Post/Put 对齐，异常路径也要释放请求流
                sw?.Dispose();
                response?.Dispose();
            }
            return responseStr;
        }
        #endregion

        #region Get
        /// <summary>
        /// HTTP GET方式请求数据.
        /// </summary>
        /// <param name="url">URL.</param>
        /// <param name="headht">Hashtable</param>
        /// <returns></returns>
        public static string Get(string url, Hashtable headht = null)
        {
            HttpWebRequest request;

            //如果是发送HTTPS请求
            if (url.StartsWith("https", StringComparison.OrdinalIgnoreCase))
            {
                request = WebRequest.Create(url) as HttpWebRequest;
                request.ProtocolVersion = HttpVersion.Version10;
            }
            else
            {
                request = WebRequest.Create(url) as HttpWebRequest;
            }
            request.Method = "GET";
            //request.ContentType = "application/x-www-form-urlencoded";
            request.Accept = "*/*";
            request.Timeout = 15000;
            request.AllowAutoRedirect = false;
            WebResponse response = null;
            string responseStr = null;
            if (headht != null)
            {
                foreach (DictionaryEntry item in headht)
                {
                    request.Headers.Add(item.Key.ToString(), item.Value.ToString());
                }
            }

            try
            {
                response = request.GetResponse();

                if (response != null)
                {
                    //修复：使用 using 确保 StreamReader 在异常路径也释放
                    using (var sr = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                    {
                        responseStr = sr.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                response?.Dispose();
            }
            return responseStr;
        }
        /// <summary>
        /// Get方法
        /// </summary>
        /// <param name="url"></param>
        /// <param name="encodeing"></param>
        /// <param name="headht"></param>
        /// <returns></returns>
        public static string Get(string url, Encoding encodeing, Hashtable headht = null)
        {
            HttpWebRequest request;

            //如果是发送HTTPS请求（不再全局跳过证书校验，避免影响整个进程的 TLS 安全）
            if (url.StartsWith("https", StringComparison.OrdinalIgnoreCase))
            {
                request = WebRequest.Create(url) as HttpWebRequest;
                request.ProtocolVersion = HttpVersion.Version10;
            }
            else
            {
                request = WebRequest.Create(url) as HttpWebRequest;
            }
            request.Method = "GET";
            //request.ContentType = "application/x-www-form-urlencoded";
            request.Accept = "*/*";
            request.Timeout = 15000;
            request.AllowAutoRedirect = false;
            WebResponse response = null;
            string responseStr = null;
            if (headht != null)
            {
                foreach (DictionaryEntry item in headht)
                {
                    request.Headers.Add(item.Key.ToString(), item.Value.ToString());
                }
            }

            try
            {
                response = request.GetResponse();

                if (response != null)
                {
                    //修复：使用 using 确保 StreamReader 在异常路径也释放
                    using (var sr = new StreamReader(response.GetResponseStream(), encodeing))
                    {
                        responseStr = sr.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                // 修复 R17：原实现缺少 finally，成功路径下 WebResponse 不释放，持续占用连接池连接
                response?.Dispose();
            }
            return responseStr;
        }
        #endregion

        #region Post With Pic
        /// <summary>
        /// HTTP POST方式请求数据(带图片)
        /// </summary>
        /// <param name="url">URL</param>
        /// <param name="param">POST的数据</param>
        /// <param name="fileByte">图片</param>
        /// <returns></returns>
        public static string Post(string url, IDictionary<object, object> param, byte[] fileByte)
        {
            return Post(url, param, fileByte, "upload.bin", "application/octet-stream");
        }

        /// <summary>
        /// HTTP POST方式请求数据(带图片)
        /// </summary>
        /// <param name="url">URL</param>
        /// <param name="param">POST的数据</param>
        /// <param name="fileByte">图片</param>
        /// <param name="fileName">上传文件名</param>
        /// <param name="contentType">文件内容类型</param>
        /// <returns></returns>
        public static string Post(string url, IDictionary<object, object> param, byte[] fileByte, string fileName, string contentType = "application/octet-stream")
        {
            var boundary = "---------------------------" + DateTime.Now.Ticks.ToString("x");
            var boundarybytes = Encoding.ASCII.GetBytes("\r\n--" + boundary + "\r\n");

            var wr = (HttpWebRequest)WebRequest.Create(url);
            wr.ContentType = "multipart/form-data; boundary=" + boundary;
            wr.Method = "POST";
            wr.KeepAlive = true;
            wr.Credentials = System.Net.CredentialCache.DefaultCredentials;

            string responseStr;
            using (var rs = wr.GetRequestStream())
            {
                var formdataTemplate = "Content-Disposition: form-data; name=\"{0}\"\r\n\r\n{1}";
                foreach (string key in param.Keys)
                {
                    rs.Write(boundarybytes, 0, boundarybytes.Length);
                    var formitem = string.Format(formdataTemplate, key, param[key]);
                    var formitembytes = Encoding.UTF8.GetBytes(formitem);
                    rs.Write(formitembytes, 0, formitembytes.Length);
                }
                rs.Write(boundarybytes, 0, boundarybytes.Length);

                var headerTemplate = "Content-Disposition: form-data; name=\"{0}\"; filename=\"{1}\"\r\nContent-Type: {2}\r\n\r\n";
                var header = string.Format(headerTemplate, "pic", fileName, contentType);
                var headerbytes = Encoding.UTF8.GetBytes(header);
                rs.Write(headerbytes, 0, headerbytes.Length);

                rs.Write(fileByte, 0, fileByte.Length);

                var trailer = Encoding.ASCII.GetBytes("\r\n--" + boundary + "--\r\n");
                rs.Write(trailer, 0, trailer.Length);
            }

            using (var wresp = wr.GetResponse())
            using (var stream2 = wresp.GetResponseStream())
            using (var sr = new StreamReader(stream2))
            {
                responseStr = sr.ReadToEnd();
            }
            return responseStr;
        }
        #endregion

        #region 下载图片 DownloadPicture

        /// <summary>
        /// 下载图片
        /// </summary>
        /// <param name="pictureUrl">图片Http地址</param>
        /// <param name="filePath">保存路径</param>
        /// <param name="folder">目录(前后不带/)</param>
        /// <param name="fileName"></param>
        /// <param name="fileExtension">文件后缀(以.开头)</param>
        /// <param name="timeOut">Request最大请求时间，如果为-1则无限制</param>
        /// <returns></returns>
        public static bool DownloadPicture(string pictureUrl, out string filePath, string folder = "WeChat", string fileName = null, string fileExtension = ".png", int timeOut = -1)
        {
            // 修复 R12-4：禁止绝对路径与 '..' 段越出应用根目录（folder/fileName 可能为外部输入）
            EnsureSafeRelativePath(folder, nameof(folder));
            EnsureSafeRelativePath(fileName, nameof(fileName));

            if (fileName.IsNullOrEmpty())
            {
                fileName = DateTime.Now.ToString("yyyyMMddHHmmssffff", System.Globalization.CultureInfo.InvariantCulture);
            }
            // 修复 C8：使用 NewLife.PathHelper.CombinePath，跨 Windows/Linux 自动规范路径拼接分隔符
            var folderPath = PathHelper.CombinePath(AppDomain.CurrentDomain.BaseDirectory, folder);
            filePath = PathHelper.CombinePath(folderPath, fileName + fileExtension);
            //是否存在文件夹,没存在则创建
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }
            var result = false;
            WebResponse response = null;
            Stream stream = null;
            try
            {
                var request = (HttpWebRequest)WebRequest.Create(pictureUrl);
                if (timeOut != -1) request.Timeout = timeOut;
                response = request.GetResponse();
                stream = response.GetResponseStream();
                // 修复 R15：ContentType 可能为 null；ToLower 受区域性影响，改用 OrdinalIgnoreCase
                if (string.IsNullOrEmpty(response.ContentType) || !response.ContentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
                    result = SaveBinaryFile(response, filePath);
            }
            catch (Exception e)
            {
                LogUtil.WriteException(e);
            }
            finally
            {
                stream?.Close();
                response?.Close();
            }
            return result;
        }

        private static void EnsureSafeRelativePath(string part, string paramName)
        {
            if (part.IsNullOrEmpty()) return;
            var normalized = part.Replace('\\', '/');
            if (Path.IsPathRooted(part) || normalized.StartsWith("/", StringComparison.Ordinal)
                || normalized.Split('/').Any(segment => segment == ".."))
            {
                throw new ArgumentException("路径不能为绝对路径或包含 '..' 段", paramName);
            }
        }

        private static bool SaveBinaryFile(WebResponse response, string savePath)
        {
            var result = false;
            var buffer = new byte[1024];
            Stream outStream = null;
            Stream inStream = null;
            try
            {
                if (File.Exists(savePath)) File.Delete(savePath);
                outStream = File.Create(savePath);
                inStream = response.GetResponseStream();
                int l;
                do
                {
                    l = inStream.Read(buffer, 0, buffer.Length);
                    if (l > 0) outStream.Write(buffer, 0, l);
                } while (l > 0);
                result = true;
            }
            finally
            {
                outStream?.Close();
                inStream?.Close();
            }
            return result;
        }

        #endregion

#if NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
        /// <summary>
        /// HttpPostAsync
        /// </summary>
        /// <param name="url"></param>
        /// <param name="postData"></param>
        /// <param name="contentType"></param>
        /// <param name="timeOut"></param>
        /// <param name="headers"></param>
        /// <returns></returns>
        public static async Task<string> HttpPostAsync(string url, string postData = null, string contentType = null, int timeOut = 30, Dictionary<string, string> headers = null)
        {
            // 修复 R12-2：不再把异常消息当响应正文返回（与同步 Get/Post 一致，异常直接抛给调用方）
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            if (!contentType.IsNullOrEmpty())
            {
                request.ContentType = contentType;
            }
            if (headers != null)
            {
                foreach (var header in headers)
                    request.Headers[header.Key] = header.Value;
            }
            request.Timeout = timeOut * 1000;

            var bytes = Encoding.UTF8.GetBytes(postData ?? "");
            using (var sendStream = await request.GetRequestStreamAsync())
            {
                await sendStream.WriteAsync(bytes, 0, bytes.Length);
            }

            using (var response = (HttpWebResponse)await request.GetResponseAsync())
            using (var sr = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                return await sr.ReadToEndAsync();
            }
        }
        /// <summary>
        /// HttpGetAsync
        /// </summary>
        /// <param name="url"></param>
        /// <param name="headers"></param>
        /// <returns></returns>
        public static async Task<string> HttpGetAsync(string url, Dictionary<string, string> headers = null)
        {
            // 修复 R12-2：不再把异常消息当响应正文返回，异常直接抛给调用方
            var request = (HttpWebRequest)WebRequest.Create(url);
            if (headers != null)
            {
                foreach (var header in headers)
                    request.Headers[header.Key] = header.Value;
            }
            using (var response = (HttpWebResponse)await request.GetResponseAsync())
            using (var sr = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                return await sr.ReadToEndAsync();
            }
        }
#endif
    }
}
