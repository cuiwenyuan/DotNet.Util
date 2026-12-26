using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace DotNet.Util
{
    /// <summary>
    /// FileLogUtil多线程，高并发，文本持久化日志
    /// </summary>
    public static class FileLogUtil
    {
        /// <summary>
        /// 日志路径缓存条目。FilePath 由后台写线程在轮转或失效时更新，队列项共享同一引用，
        /// 因此调用线程命中缓存时无需任何文件系统检查。
        /// </summary>
        private sealed class LogPathEntry
        {
            public string CacheKey;
            public string LogDir;
            public string FullFileName;
            public string Extension;
            public string FileNamePattern;
            public bool HasSequence;
            private string _filePath;

            public string FilePath
            {
                get { return Volatile.Read(ref _filePath); }
                set { Volatile.Write(ref _filePath, value); }
            }
        }

        static readonly ConcurrentQueue<Tuple<LogPathEntry, string>> LogQueue = new ConcurrentQueue<Tuple<LogPathEntry, string>>();
        static readonly object LogPathLock = new object();
        static readonly Dictionary<string, LogPathEntry> LogPathCache = new Dictionary<string, LogPathEntry>(StringComparer.OrdinalIgnoreCase);
        static Task WriteTask = default(Task);
        static readonly ManualResetEvent Pause = new ManualResetEvent(false);

        static FileLogUtil()
        {
            WriteTask = new Task((object obj) =>
            {
                while (true)
                {
                    //等待信号通知
                    Pause.WaitOne();
                    var val = default(Tuple<LogPathEntry, string>);
                    while (LogQueue.TryDequeue(out val))
                    {
                        // 保护后台写线程：单条日志的路径解析/目录创建/写盘异常不得终止整个长驻任务
                        try
                        {
                            var sb = PoolUtil.StringBuilder.Get();
                            // 修复 R16：日志时间固定 InvariantCulture，避免 th-TH 等区域性输出佛历年份
                            sb.Append(DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture));
                            sb.Append(" ");
                            sb.Append(Thread.CurrentThread.ManagedThreadId);
                            sb.Append(" ");
                            sb.Append(val.Item2);
                            Trace.WriteLine(sb);
                            //大并发时，写入文本日志速度太慢会积压，内存占用高
                            WriteLogEntry(val.Item1, sb.Return());
                        }
                        catch (Exception ex)
                        {
                            Trace.WriteLine("FileLogUtil background write failed: " + ex);
                        }
                    }
                    //重新设置信号
                    Pause.Reset();
                }
            }
                , null
                , TaskCreationOptions.LongRunning);
            WriteTask.Start();
        }

        /// <summary>
        /// WriteLog
        /// </summary>
        /// <param name="customDirectory">自定义目录</param>
        /// <param name="fileName">文件名</param>
        /// <param name="logContent">数据</param>
        /// <param name="extension">文件扩展名</param>
        public static void WriteLog(string customDirectory, string fileName, string logContent, string extension)
        {
            var entry = GetLogPathEntry(customDirectory, fileName, extension);
            var sb = PoolUtil.StringBuilder.Get();
            sb.Append(logContent);
            sb.Append(" [Queue Time is " + DateTime.Now.ToString(BaseSystemInfo.DateTimeLongFormat, System.Globalization.CultureInfo.InvariantCulture) + "]");
            //如果不给Log目录写入权限，日志队列积压将会导致内存暴增
            // ConcurrentQueue.Count性能特别差，所以暂时去掉了这里的判断
            //if (LogQueue.Count > 1024)
            //{
            //    sb.Append(" [LogQueue Count is " + LogQueue.Count + "]");
            //}
            LogQueue.Enqueue(new Tuple<LogPathEntry, string>(entry, sb.Return()));
            //通知线程往磁盘中写日志
            Pause.Set();
        }

        #region private GetLogPath & WriteText

        /// <summary>
        /// 获取日志路径（供诊断使用），热路径直接命中缓存，不再同步检查文件存在性与大小。
        /// </summary>
        private static string GetLogPath(string customDirectory, string fileName, string extension)
        {
            return GetLogPathEntry(customDirectory, fileName, extension).FilePath;
        }

        private static LogPathEntry GetLogPathEntry(string customDirectory, string fileName, string extension)
        {
            var logDir = customDirectory.IsNullOrEmpty() ? PathHelper.CombinePath(Environment.CurrentDirectory, "Log") : customDirectory;

            // 裸文件名没带扩展名时补齐 extension（如 fileName="App", extension="log" → "App.log"）。
            var extensionSuffix = string.IsNullOrEmpty(extension) ? string.Empty : "." + extension;
            var fullFileName = extensionSuffix.Length == 0 || fileName.EndsWith(extensionSuffix, StringComparison.OrdinalIgnoreCase)
                ? fileName
                : fileName + extensionSuffix;

            var underscore = fileName.LastIndexOf('_');
            // 文件名没有下划线时，不能退化为 *.ext，否则会写进同目录其他日志。
            var fileNamePattern = underscore < 0
                ? fullFileName
                : fileName.Substring(0, underscore + 1) + "*." + extension;
            var cacheKey = logDir + "|" + fileNamePattern;

            lock (LogPathLock)
            {
                LogPathEntry entry;
                if (LogPathCache.TryGetValue(cacheKey, out entry))
                {
                    return entry;
                }

                EnsureLogDirectory(logDir);
                entry = new LogPathEntry
                {
                    CacheKey = cacheKey,
                    LogDir = logDir,
                    FullFileName = fullFileName,
                    Extension = extension,
                    FileNamePattern = fileNamePattern,
                    HasSequence = underscore >= 0,
                    FilePath = ResolveLogPath(logDir, fullFileName, extension, fileNamePattern, underscore >= 0)
                };
                LogPathCache[cacheKey] = entry;
                return entry;
            }
        }

        private static void EnsureLogDirectory(string logDir)
        {
            if (!Directory.Exists(logDir))
            {
                Directory.CreateDirectory(logDir);
            }
        }

        /// <summary>
        /// 后台写线程在写盘前检查文件是否存在及是否超过 LogFileMaxSize，
        /// 必要时重新解析路径（轮转/外部删除后重建），保持与旧版一致的轮转语义。
        /// </summary>
        private static string EnsureWritablePath(LogPathEntry entry)
        {
            var path = entry.FilePath;
            if (File.Exists(path) && new FileInfo(path).Length <= BaseSystemInfo.LogFileMaxSize)
            {
                return path;
            }

            lock (LogPathLock)
            {
                path = entry.FilePath;
                if (File.Exists(path) && new FileInfo(path).Length <= BaseSystemInfo.LogFileMaxSize)
                {
                    return path;
                }

                EnsureLogDirectory(entry.LogDir);
                var newPath = ResolveLogPath(entry.LogDir, entry.FullFileName, entry.Extension, entry.FileNamePattern, entry.HasSequence);
                entry.FilePath = newPath;
                LogPathCache[entry.CacheKey] = entry;
                return newPath;
            }
        }

        private static void InvalidateCache(LogPathEntry entry)
        {
            lock (LogPathLock)
            {
                LogPathEntry current;
                if (LogPathCache.TryGetValue(entry.CacheKey, out current) && ReferenceEquals(current, entry))
                {
                    LogPathCache.Remove(entry.CacheKey);
                }
            }
        }

        /// <summary>
        /// 写盘；失败时使路径缓存失效并重解析一次后重试，仍失败则按原逻辑记录异常。
        /// </summary>
        private static void WriteLogEntry(LogPathEntry entry, string logContent)
        {
            var logPath = EnsureWritablePath(entry);
            try
            {
                WriteText(logPath, logContent);
            }
            catch (Exception ex)
            {
                InvalidateCache(entry);
                var retryPath = EnsureWritablePath(entry);
                if (string.Equals(retryPath, logPath, StringComparison.OrdinalIgnoreCase))
                {
                    LogWriteFailure(ex, logPath, logContent);
                    return;
                }

                try
                {
                    WriteText(retryPath, logContent);
                }
                catch (Exception retryEx)
                {
                    LogWriteFailure(retryEx, retryPath, logContent);
                }
            }
        }

        /// <summary>
        /// 记录写盘失败；错误日志本身再次失败时只写 Trace，避免自喂循环无限入队。
        /// </summary>
        private static void LogWriteFailure(Exception ex, string logPath, string logContent)
        {
            const string marker = "[FileLogUtilError]";
            if (logContent.IndexOf(marker, StringComparison.Ordinal) >= 0)
            {
                Trace.WriteLine("FileLogUtil background write failed: " + ex);
                return;
            }

            LogUtil.WriteException(ex);
            LogUtil.WriteLog(marker + " logPath:" + logPath + "logContent:" + logContent, "Exception");
        }

        private static string ResolveLogPath(string logDir, string fileName, string extension, string fileNamePattern, bool hasSequence)
        {
            var filePaths = Directory.GetFiles(logDir, fileNamePattern, SearchOption.TopDirectoryOnly);
            if (filePaths.Length == 0 || !hasSequence)
            {
                return PathHelper.CombinePath(logDir, fileName);
            }

            var fileMaxLen = filePaths.Max(d => d.Length);
            var lastFilePath = filePaths.Where(d => d.Length == fileMaxLen).OrderByDescending(d => d).FirstOrDefault();
            if (lastFilePath == null || new FileInfo(lastFilePath).Length <= BaseSystemInfo.LogFileMaxSize)
            {
                return lastFilePath ?? PathHelper.CombinePath(logDir, fileName);
            }

            var lastFileName = Path.GetFileName(lastFilePath);
            var marker = lastFileName.LastIndexOf('_');
            if (marker < 0)
            {
                return lastFilePath;
            }

            var no = lastFileName.Substring(marker + 1, lastFileName.Length - marker - 1 - extension.Length - 1);
            var tempNo = no.ToInt();
            var newFileName = lastFileName.Substring(0, marker + 1) + (tempNo + 1) + "." + extension;
            return PathHelper.CombinePath(logDir, newFileName);
        }

        /// <summary>
        /// WriteText
        /// </summary>
        /// <param name="logPath">日志路径</param>
        /// <param name="logContent">日志内容</param>
        private static void WriteText(string logPath, string logContent)
        {
            //FileMode.Append：追加内容，只能与枚举FileAccess.Write联合使用，文件不存在会自动创建一个新文件
            using (var fs = new FileStream(logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
            {
                using (var sw = new StreamWriter(fs, Encoding.UTF8))
                {
                    sw.AutoFlush = true;
                    sw.WriteLine(logContent);
                }
            }
        }
        #endregion
    }
}
