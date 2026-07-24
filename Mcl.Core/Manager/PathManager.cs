using System;
using System.IO;
using Mcl.Core.Utils;

namespace Mcl.Core.Manager;

public class PathManager
{
    public static string GetOrInitializeDownloadPath()
    {
        // 1. 从注册表读取现有的 DownloadPath
        string currentPath = RegistryHelper.GetValue("DownloadPath")?.Trim();

        // 2. 检查现有的路径是否有效且具备读写权限
        if (HasWritePermission(currentPath))
        {
            return currentPath;
        }

        // ==========================================
        // 3. 还原 tb.h() 的逻辑：优先尝试当前程序所在的盘符
        // ==========================================
        string currentDriveRoot = Path.GetPathRoot(AppDomain.CurrentDomain.BaseDirectory);
        if (!string.IsNullOrEmpty(currentDriveRoot))
        {
            // 默认前缀，如果原程序 tb.d 有值（比如 "MCL_"），可以加在这里
            string defaultPrefix = ""; 
            string defaultPath = Path.Combine(currentDriveRoot, defaultPrefix + "MCLDownload");

            if (HasWritePermission(defaultPath))
            {
                // 记录到注册表并返回
                RegistryHelper.SetValue("DownloadPath", defaultPath);
                return defaultPath;
            }
        }

        // 4. 如果连当前程序所在盘符都无法写入（比如在 C:\Program Files\ 且没管理员权限）
        // 则开始遍历所有固定磁盘，寻找可用盘符
        DriveInfo[] drives = DriveInfo.GetDrives();
        foreach (DriveInfo drive in drives)
        {
            if (drive.IsReady && drive.DriveType == DriveType.Fixed)
            {
                string testPath = Path.Combine(drive.Name, "MCLDownload");

                if (HasWritePermission(testPath))
                {
                    RegistryHelper.SetValue("DownloadPath", testPath);
                    return testPath;
                }
            }
        }

        // 5. 极端情况：所有盘符都不可写，只能返回旧的/空的路径
        return currentPath;
    }

    // 之前写的权限检测方法，保持不变
    private static bool HasWritePermission(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;

        try
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            // 创建并删除临时文件以测试真实写入权限
            string tempFile = Path.Combine(path, Guid.NewGuid().ToString() + ".tmp");
            using (FileStream fs = File.Create(tempFile, 1, FileOptions.DeleteOnClose)) 
            { 
            }

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}