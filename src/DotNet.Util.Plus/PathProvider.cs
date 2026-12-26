#if NETSTANDARD2_0_OR_GREATER || NET5_0_OR_GREATER
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using Microsoft.AspNetCore.Hosting;


namespace DotNet.Util
{
    /// <summary>
    /// PathProvider
    /// </summary>
    public class PathProvider : IPathProvider
    {
        private readonly IHostingEnvironment _hostingEnvironment;
        /// <summary>
        /// PathProvider
        /// </summary>
        /// <param name="environment"></param>
        public PathProvider(IHostingEnvironment environment)
        {
            _hostingEnvironment = environment;
        }
        /// <summary>
        /// MapPath
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        public string MapPath(string path)
        {
            // 修复 R11-9：去掉前导分隔符避免绝对路径覆盖 WebRootPath，并用 PathHelper 规范跨平台分隔符
            var relativePath = (path ?? string.Empty).TrimStart('/', '\\');
            return Path.GetFullPath(PathHelper.CombinePath(
                _hostingEnvironment.WebRootPath ?? AppDomain.CurrentDomain.BaseDirectory, relativePath));
        }
    }
}
#endif