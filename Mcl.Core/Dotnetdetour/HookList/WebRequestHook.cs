using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// 确保引用你的框架

// 引入上面的 WpfConfig 命名空间

namespace Mcl.Core.Dotnetdetour.HookList;

public class WebRequestProxyHook : IMethodHook
{
    private static readonly HttpClient _httpClient = new();
    private static HttpListener _listener;
    private static string _proxyPrefix;
    private static bool _isListening;

    static WebRequestProxyHook()
    {
        StartProxyServer();
    }

    // ==========================================
    // 核心：动态端口与服务器初始化
    // ==========================================
    private static void StartProxyServer()
    {
        try
        {
            // 获取系统分配的空闲端口
            var randomPort = GetAvailablePort();
            _proxyPrefix = $"http://127.0.0.1:{randomPort}/";

            _listener = new HttpListener();
            _listener.Prefixes.Add(_proxyPrefix);
            _listener.Start();
            _isListening = true;

            Task.Run(() => ProxyLoop());
            Console.WriteLine($"[+] 核心劫持模块：本地暗网代理已在端口 {randomPort} 启动");
        }
        catch (Exception ex)
        {
            Console.WriteLine("[-] 本地代理服务器启动失败: " + ex.Message);
        }
    }

    private static int GetAvailablePort()
    {
        // 利用 TcpListener 绑定端口 0，系统会自动分配一个空闲端口，提取后马上释放
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    // ==========================================
    // 1. Hook 流量入口
    // ==========================================
    [OriginalMethod]
    public static WebRequest CreateString(string requestUriString)
    {
        return null;
    }

    [HookMethod("System.Net.WebRequest", "Create")]
    public static WebRequest CreateStringHook(string requestUriString)
    {
        if (!_isListening) return CreateString(requestUriString);

        // 【功能 1】：拦截并绕过基岩版 patch.json 更新
        if (WpfConfig.BypassBedrockUpdate &&
            requestUriString.Equals(WpfConfig.FakeCheckInfo.Url, StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("\n[+] 拦截到更新校验，正在注入假动作...");
            // 转发给我们的本地代理处理
            return CreateString(_proxyPrefix + "fakepatch");
        }

        // 【功能 2】：拦截大型文件下载
        if (WpfConfig.EnableMultiThreadDownload &&
            !requestUriString.StartsWith(_proxyPrefix) &&
            (requestUriString.EndsWith(".7z") || requestUriString.Contains(".7z?")))
        {
            var b64Url = Convert.ToBase64String(Encoding.UTF8.GetBytes(requestUriString));
            var proxyUrl = _proxyPrefix + "dl/" + b64Url + "/"; // 加上 dl/ 前缀区分
            return CreateString(proxyUrl);
        }

        // 其他请求，走原版网络逻辑
        return CreateString(requestUriString);
    }

    // ==========================================
    // 2. 路由分发处理器
    // ==========================================
    private static async Task ProxyLoop()
    {
        while (_isListening)
            try
            {
                var context = await _listener.GetContextAsync();
                _ = Task.Run(() => HandleLauncherRequest(context));
            }
            catch
            {
            }
    }

    private static async Task HandleLauncherRequest(HttpListenerContext context)
    {
        var path = context.Request.Url.AbsolutePath.Trim('/');

        try
        {
            // 分支 1：处理假更新包
            if (path.Equals("fakepatch", StringComparison.OrdinalIgnoreCase))
            {
                await HandleFakePatchRequest(context);
                return;
            }

            // 分支 2：处理流式多线程下载
            if (path.StartsWith("dl/")) await HandleFileDownloadRequest(context, path.Substring(3));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[-] 代理服务器异常: {ex.Message}");
            context.Response.StatusCode = 500;
            context.Response.Close();
        }
    }

    // ==========================================
    // 3. 拦截更新 (Fake Patch) 实现
    // ==========================================
    private static async Task HandleFakePatchRequest(HttpListenerContext context)
    {
        var fakeJson = $"{{\"dirs\":[], \"md5\":{{\"Minecraft.Windows.exe\":\"{WpfConfig.FakeCheckInfo.ExeMd5}\"}}}}";
        var buffer = Encoding.UTF8.GetBytes(fakeJson);

        context.Response.ContentType = "application/json";
        context.Response.ContentLength64 = buffer.Length;
        context.Response.StatusCode = 200;

        await context.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
        context.Response.Close();

        Console.WriteLine("[+] 成功篡改 patch.json 返回值，基岩版更新已绕过！");
    }

    // ==========================================
    // 4. 多线程流式代理实现
    // ==========================================
    private static async Task HandleFileDownloadRequest(HttpListenerContext context, string b64UrlPath)
    {
        string tempFile = null;
        try
        {
            var originalUrl = Encoding.UTF8.GetString(Convert.FromBase64String(b64UrlPath.Trim('/')));
            var fileName = Path.GetFileNameWithoutExtension(originalUrl.Split('?')[0]);

            long startOffset = 0;
            var rangeHeader = context.Request.Headers["Range"];
            if (!string.IsNullOrEmpty(rangeHeader) && rangeHeader.StartsWith("bytes="))
            {
                var parts = rangeHeader.Substring(6).Split('-');
                if (parts.Length > 0) long.TryParse(parts[0], out startOffset);
            }

            var lengthReq = new HttpRequestMessage(HttpMethod.Get, originalUrl);
            lengthReq.Headers.Range = new RangeHeaderValue(0, 0);
            var lengthRes = await _httpClient.SendAsync(lengthReq, HttpCompletionOption.ResponseHeadersRead);

            var totalLength = lengthRes.Content.Headers.ContentRange?.Length ??
                              lengthRes.Content.Headers.ContentLength ?? 0;
            var remainingBytes = totalLength - startOffset;

            // 【校验阈值与线程数】
            var threadCount = WpfConfig.DownloadThreadCount;
            if (totalLength < WpfConfig.MultiThreadDownloadThresholdMB * 1024 * 1024)
            {
                threadCount = 1; // 如果小于阈值，自动回退到单线程下载
                Console.WriteLine($"\n[+] 文件小于 {WpfConfig.MultiThreadDownloadThresholdMB}MB，回退为单线程加速。");
            }
            else
            {
                Console.WriteLine(
                    $"\n[+] 触发引擎加速: {fileName} | 大小: {remainingBytes / 1048576.0:F2} MB | 并发数: {threadCount}");
            }

            // 【Temp 文件夹与随机命名机制】
            var tempDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Temp");
            if (!Directory.Exists(tempDir)) Directory.CreateDirectory(tempDir);

            tempFile = Path.Combine(tempDir, Guid.NewGuid().ToString("N") + ".tmp");

            using (var fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
            {
                fs.SetLength(totalLength);
            }

            // 立即返回 Header 给启动器，防止 60s 超时
            context.Response.ContentLength64 = remainingBytes;
            context.Response.ContentType = "application/octet-stream";
            if (startOffset > 0)
            {
                context.Response.StatusCode = 206;
                context.Response.AddHeader("Content-Range", $"bytes {startOffset}-{totalLength - 1}/{totalLength}");
            }
            else
            {
                context.Response.StatusCode = 200;
            }

            var chunkSize = remainingBytes / threadCount;
            var threadProgress = new long[threadCount];
            var tasks = new List<Task>();

            for (var i = 0; i < threadCount; i++)
            {
                var threadIndex = i;
                var blockStart = startOffset + i * chunkSize;
                var blockEnd = i == threadCount - 1 ? totalLength - 1 : blockStart + chunkSize - 1;
                tasks.Add(Task.Run(() =>
                    DownloadChunkAsync(originalUrl, tempFile, blockStart, blockEnd, threadIndex, threadProgress)));
            }

            var cts = new CancellationTokenSource();
            _ = Task.Run(async () =>
            {
                long lastDown = 0;
                while (!cts.IsCancellationRequested)
                {
                    await Task.Delay(1000);
                    long currentDown = 0;
                    for (var i = 0; i < threadCount; i++) currentDown += Interlocked.Read(ref threadProgress[i]);

                    var speedBytes = currentDown - lastDown;
                    lastDown = currentDown;
                    var percent = remainingBytes > 0 ? (double)currentDown / remainingBytes * 100 : 0;
                    var speedMb = speedBytes / 1048576.0;
                    var eta = speedBytes > 0
                        ? TimeSpan.FromSeconds((remainingBytes - currentDown) / speedBytes)
                        : TimeSpan.Zero;

                    Console.Write(
                        $"\r[引擎加速中] 进度: {percent:F1}% | {currentDown / 1048576.0:F2} MB | 速度: {speedMb:F2} MB/s | 剩余: {eta:hh\\:mm\\:ss}   ");
                }
            });

            // 流式读取并传输
            long readPos = 0;
            using (var readFs = new FileStream(tempFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                while (readPos < remainingBytes)
                {
                    var currentChunkIndex = (int)(readPos / chunkSize);
                    if (currentChunkIndex >= threadCount) currentChunkIndex = threadCount - 1;

                    var chunkStartOffset = currentChunkIndex * chunkSize;
                    var bytesDownloadedInThisChunk = Interlocked.Read(ref threadProgress[currentChunkIndex]);
                    var availableBytesToRead = chunkStartOffset + bytesDownloadedInThisChunk - readPos;

                    if (availableBytesToRead > 0)
                    {
                        var toRead = (int)Math.Min(availableBytesToRead, 81920); // 80KB 缓冲区
                        var buffer = new byte[toRead];

                        readFs.Seek(startOffset + readPos, SeekOrigin.Begin);
                        var readCount = await readFs.ReadAsync(buffer, 0, toRead);

                        if (readCount > 0)
                        {
                            await context.Response.OutputStream.WriteAsync(buffer, 0, readCount);
                            readPos += readCount;
                        }
                    }
                    else
                    {
                        await Task.Delay(50);
                    }
                }
            }

            cts.Cancel();
            await Task.WhenAll(tasks);
            context.Response.Close();
            Console.WriteLine("\n[+] 流式投递完成！");
        }
        finally
        {
            // 清理随机命名的 Temp 文件
            if (tempFile != null)
                try
                {
                    File.Delete(tempFile);
                }
                catch
                {
                }
        }
    }

    private static async Task DownloadChunkAsync(string url, string destPath, long start, long end, int threadIndex,
        long[] progressArray)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new RangeHeaderValue(start, end);
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        using var stream = await response.Content.ReadAsStreamAsync();

        using var fileStream = new FileStream(destPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite);
        fileStream.Seek(start, SeekOrigin.Begin);

        var buffer = new byte[81920];
        int bytesRead;
        long totalRead = 0;
        while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            await fileStream.WriteAsync(buffer, 0, bytesRead);
            totalRead += bytesRead;
            Interlocked.Exchange(ref progressArray[threadIndex], totalRead);
        }
    }
}