using System;
using System.IO;
using System.Threading;
using DotNet.Util;
using Xunit;

namespace DotNet.Util.Tests.Util
{
    /// <summary>
    /// FileLogUtil 测试
    ///
    /// 说明：FileLogUtil 采用"内存队列 + 后台长任务线程"异步落盘（见源码：
    /// 静态构造里启动 WriteTask，WriteLog 只 Enqueue 并 Set 信号，磁盘写入在
    /// 后台线程执行），因此测试必须等待后台线程 flush 后才能真正断言文件内容。
    /// 这里用临时目录（Path.GetTempPath() 下子目录）验证"写日志 → 落盘 → 内容可读"，
    /// 结束后清理临时文件。
    /// </summary>
    [Collection(CompatibilitySwitchTestCollection.Name)]
    public class FileLogUtilTests
    {
        [Fact]
        public void WriteLog_CustomDirectory_FileCreatedWithContent()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "FileLogUtilTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var fileName = "test_" + DateTime.Now.ToString("yyyyMMddHHmmss") + "_0.log";
                var content = "FileLogUtil smoke test content " + Guid.NewGuid().ToString("N");

                FileLogUtil.WriteLog(tempDir, fileName, content, "log");

                // 后台线程异步落盘：轮询等待（最多 5 秒）
                var filePath = string.Empty;
                var deadline = DateTime.Now.AddSeconds(5);
                while (DateTime.Now < deadline)
                {
                    var files = Directory.GetFiles(tempDir, "test_*", SearchOption.TopDirectoryOnly);
                    if (files.Length > 0)
                    {
                        filePath = files[0];
                        break;
                    }
                    Thread.Sleep(50);
                }

                Assert.False(string.IsNullOrEmpty(filePath), "后台写日志线程未在 5 秒内落盘");
                var text = File.ReadAllText(filePath);
                Assert.Contains(content, text);
                // 追加了 Queue Time 标记
                Assert.Contains("[Queue Time is ", text);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        [Fact]
        public void WriteLog_ExistingFile_AppendsContent()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "FileLogUtilTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                var fileName = "append_" + DateTime.Now.ToString("yyyyMMddHHmmss") + "_0.log";
                FileLogUtil.WriteLog(tempDir, fileName, "first line", "log");
                FileLogUtil.WriteLog(tempDir, fileName, "second line", "log");

                var deadline = DateTime.Now.AddSeconds(5);
                string text = string.Empty;
                while (DateTime.Now < deadline)
                {
                    var files = Directory.GetFiles(tempDir, "append_*", SearchOption.TopDirectoryOnly);
                    if (files.Length > 0)
                    {
                        text = File.ReadAllText(files[0]);
                        if (text.Contains("first line") && text.Contains("second line"))
                        {
                            break;
                        }
                    }
                    Thread.Sleep(50);
                }

                Assert.Contains("first line", text);
                Assert.Contains("second line", text);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        [Fact]
        public void WriteLog_BareFileNameWithoutUnderscore_AppendsExtension()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "FileLogUtilTests_" + Guid.NewGuid().ToString("N"));
            try
            {
                FileLogUtil.WriteLog(tempDir, "barelog", "bare line", "log");

                var expectedPath = Path.Combine(tempDir, "barelog.log");
                var deadline = DateTime.Now.AddSeconds(5);
                while (!File.Exists(expectedPath) && DateTime.Now < deadline)
                {
                    Thread.Sleep(50);
                }

                Assert.True(File.Exists(expectedPath), "裸文件名未生成带 .log 扩展名的日志文件");
                Assert.Contains("bare line", File.ReadAllText(expectedPath));
                Assert.False(File.Exists(Path.Combine(tempDir, "barelog")), "不应生成无扩展名日志文件");
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        [Fact]
        public void WriteLog_ExternalFileDeleted_RecreatesFileAndAppends()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "FileLogUtilTests_" + Guid.NewGuid().ToString("N"));
            var tag = Guid.NewGuid().ToString("N");
            try
            {
                var fileName = "deleted_" + tag + "_0.log";
                var expectedPath = Path.Combine(tempDir, fileName);
                FileLogUtil.WriteLog(tempDir, fileName, "before deletion " + tag, "log");
                WaitForContent(expectedPath, "before deletion " + tag);

                // 外部清理日志文件后，后台写线程应重新解析路径并重建文件
                File.Delete(expectedPath);
                Assert.False(File.Exists(expectedPath));

                FileLogUtil.WriteLog(tempDir, fileName, "after deletion " + tag, "log");
                WaitForContent(expectedPath, "after deletion " + tag);

                Assert.Contains("after deletion " + tag, File.ReadAllText(expectedPath));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        [Fact]
        public void WriteLog_ExternalDirectoryDeleted_RecreatesDirectory()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "FileLogUtilTests_" + Guid.NewGuid().ToString("N"));
            var tag = Guid.NewGuid().ToString("N");
            try
            {
                var fileName = "deldir_" + tag + "_0.log";
                var expectedPath = Path.Combine(tempDir, fileName);
                FileLogUtil.WriteLog(tempDir, fileName, "before dir deletion " + tag, "log");
                WaitForContent(expectedPath, "before dir deletion " + tag);

                Directory.Delete(tempDir, true);
                Assert.False(Directory.Exists(tempDir));

                FileLogUtil.WriteLog(tempDir, fileName, "after dir deletion " + tag, "log");
                WaitForContent(expectedPath, "after dir deletion " + tag);

                Assert.Contains("after dir deletion " + tag, File.ReadAllText(expectedPath));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        [Fact]
        public void WriteLog_ExceedsLogFileMaxSize_RotatesToNextSequence()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "FileLogUtilTests_" + Guid.NewGuid().ToString("N"));
            var tag = Guid.NewGuid().ToString("N");
            var oldMaxSize = BaseSystemInfo.LogFileMaxSize;
            try
            {
                BaseSystemInfo.LogFileMaxSize = 40;
                var fileName = "rotate_" + tag + "_0.log";
                var firstPath = Path.Combine(tempDir, fileName);
                FileLogUtil.WriteLog(tempDir, fileName, "first payload " + tag, "log");
                WaitForContent(firstPath, "first payload " + tag);
                Assert.True(new FileInfo(firstPath).Length > BaseSystemInfo.LogFileMaxSize);

                // 超过大小上限时，后台写线程应轮转到 _1.log
                FileLogUtil.WriteLog(tempDir, fileName, "second payload " + tag, "log");
                var secondPath = Path.Combine(tempDir, "rotate_" + tag + "_1.log");
                var deadline = DateTime.Now.AddSeconds(5);
                while (!File.Exists(secondPath) && DateTime.Now < deadline)
                {
                    Thread.Sleep(50);
                }

                Assert.True(File.Exists(secondPath), "超过 LogFileMaxSize 后未轮转到下一序号日志");
                Assert.Contains("second payload " + tag, File.ReadAllText(secondPath));
            }
            finally
            {
                BaseSystemInfo.LogFileMaxSize = oldMaxSize;
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
        }

        private static void WaitForContent(string filePath, string expectedContent)
        {
            var deadline = DateTime.Now.AddSeconds(5);
            while (DateTime.Now < deadline)
            {
                if (File.Exists(filePath))
                {
                    try
                    {
                        if (File.ReadAllText(filePath).Contains(expectedContent))
                        {
                            return;
                        }
                    }
                    catch (IOException)
                    {
                        // 后台线程正在写盘，稍后重试
                    }
                }
                Thread.Sleep(50);
            }

            Assert.True(false, "后台写日志线程未在 5 秒内落盘：" + expectedContent);
        }
    }
}
