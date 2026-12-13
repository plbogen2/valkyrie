using System;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Ionic.Zip;
using ValkyrieTools;
using System.Threading;
using Assets.Scripts;

public class ZipManager : MonoBehaviour
{
    private static readonly object JobLock = new object();
    static private Thread _jobHandle;
    static private bool _job_started = false;

    static private void _Execute(string tempPath, string questPath, string archivePath, bool update)
    {
        try
        {
            if (!update)
            {
                // New savefile with quest
                using (ZipFile zip = new ZipFile())
                {
                    zip.AddFile(Path.Combine(tempPath, "save.ini"), "");
                    zip.AddFile(Path.Combine(tempPath, "image.png"), "");
                    zip.AddDirectory(questPath, "quest");
                    zip.Save(archivePath);
                }
            }
            else
            {
                // Update savefile without quest
                using (ZipFile zip = ZipFile.Read(archivePath))
                {
                    zip.UpdateFile(Path.Combine(tempPath, "save.ini"), "");
                    zip.UpdateFile(Path.Combine(tempPath, "image.png"), "");
                    zip.Save();
                }
            }
        }
        catch (System.Exception e)
        {
            ValkyrieDebug.Log("Warning: Unable to create/update container file: " + archivePath + "\nException: " + e.ToString());
        }
    }

    static public void WriteZipAsync(string tempPath, string quest_path, string archive_path, bool update)
    {
        lock (JobLock)
        {
            if (_job_started && _jobHandle != null)
            {
                _jobHandle.Join();
                _job_started = false;
            }

            _jobHandle = new Thread(() => _Execute(tempPath, quest_path, archive_path, update));
            _job_started = true;
            _jobHandle.Start();
        }
    }

    static public void Wait4PreviousSave()
    {
        lock (JobLock)
        {
            if (_job_started && _jobHandle != null)
            {
                _jobHandle.Join();
                _job_started = false;
            }
        }
    }

    public enum Extract_mode
    {
        ZIPMANAGER_EXTRACT_FULL=0,
        ZIPMANAGER_EXTRACT_INI_TXT,
        ZIPMANAGER_EXTRACT_INI_TXT_PIC,
        ZIPMANAGER_EXTRACT_SAVE_INI_PIC
    };

    static public void ExtractZipAsync(string target_path, string archive_name, Extract_mode mode)
    {
        lock (JobLock)
        {
            if (_job_started && _jobHandle != null)
            {
                _jobHandle.Join();
                _job_started = false;
            }

            _jobHandle = new Thread(() => Extract(target_path, archive_name, mode));
            _job_started = true;
            _jobHandle.Start();
        }
    }

    private static string NormalizeBasePath(string targetPath)
    {
        string basePath = Path.GetFullPath(targetPath);
        if (!basePath.EndsWith(Path.DirectorySeparatorChar.ToString()) && !basePath.EndsWith(Path.AltDirectorySeparatorChar.ToString()))
            basePath += Path.DirectorySeparatorChar;
        return basePath;
    }

    public static bool IsEntryPathSafe(string basePath, string entryFileName)
    {
        if (string.IsNullOrEmpty(entryFileName) || Path.IsPathRooted(entryFileName))
            return false;

        string destinationPath = Path.GetFullPath(Path.Combine(basePath, entryFileName));
        StringComparison cmp = Path.DirectorySeparatorChar == '\\'
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        return destinationPath.StartsWith(basePath, cmp);
    }

    private static void ExtractMatchingEntries(ZipFile zip, string targetPath, string basePath, Func<ZipEntry, bool> predicate)
    {
        foreach (ZipEntry e in zip.Entries)
        {
            if (!predicate(e))
                continue;

            if (!IsEntryPathSafe(basePath, e.FileName))
            {
                ValkyrieDebug.Log($"Warning: Path traversal attempt blocked for entry: {e.FileName}");
                continue;
            }

            e.Extract(targetPath, ExtractExistingFileAction.OverwriteSilently);
        }
    }

    private static bool IsLocalizationFile(string fileName, bool allowSubdir)
    {
        string name = allowSubdir ? Path.GetFileName(fileName) : fileName.Replace('\\', '/');
        return Regex.IsMatch(name, @"^Localization\.[^/\\]+\.txt$", RegexOptions.IgnoreCase);
    }

    static public void Extract(string target_path, string archive_name, Extract_mode mode)
    {
        // make sure save is done, to not manipulate file being currently written
        lock (JobLock)
        {
            if (_job_started && _jobHandle != null && Thread.CurrentThread != _jobHandle)
            {
                _jobHandle.Join();
                _job_started = false;
            }
        }

        try
        {
            if (!Directory.Exists(target_path))
            {
                Directory.CreateDirectory(target_path);
            }

            string basePath = NormalizeBasePath(target_path);

            using (ZipFile zip = ZipFile.Read(archive_name))
            {
                if (mode == Extract_mode.ZIPMANAGER_EXTRACT_FULL)
                {
                    int i = 0;
                    foreach (ZipEntry e in zip.Entries)
                    {
                        if (!IsEntryPathSafe(basePath, e.FileName))
                        {
                            ValkyrieDebug.Log($"Warning: Path traversal attempt blocked for entry: {e.FileName}");
                            continue;
                        }

                        float percentage = (((i + 1) * 100f) / zip.Entries.Count);
                        ValkyrieDebug.Log($"Extracting zip ({percentage.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}%): {e.FileName}");
                        e.Extract(target_path, ExtractExistingFileAction.OverwriteSilently);
                        i++;
                    }
                }

                if (mode == Extract_mode.ZIPMANAGER_EXTRACT_INI_TXT || mode == Extract_mode.ZIPMANAGER_EXTRACT_INI_TXT_PIC)
                {
                    ExtractMatchingEntries(zip, target_path, basePath, e =>
                    {
                        string normalized = e.FileName.Replace('\\', '/');
                        return string.Equals(normalized, "quest.ini", StringComparison.OrdinalIgnoreCase) ||
                               IsLocalizationFile(e.FileName, false);
                    });

                    if (mode == Extract_mode.ZIPMANAGER_EXTRACT_INI_TXT_PIC)
                    {
                        Dictionary<string, string> iniData = IniRead.ReadFromIni(target_path + ValkyrieConstants.QuestIniFilePath, "Quest");
                        if (iniData != null && iniData.TryGetValue("image", out string imageRelPath) && !string.IsNullOrEmpty(imageRelPath))
                        {
                            string expectedImage = imageRelPath.Replace('\\', '/');
                            ExtractMatchingEntries(zip, target_path, basePath, e =>
                                string.Equals(e.FileName.Replace('\\', '/'), expectedImage, StringComparison.OrdinalIgnoreCase));
                        }
                    }
                }

                if (mode == Extract_mode.ZIPMANAGER_EXTRACT_SAVE_INI_PIC)
                {
                    ExtractMatchingEntries(zip, target_path, basePath, e =>
                    {
                        string normalized = e.FileName.Replace('\\', '/');
                        string fileName = Path.GetFileName(e.FileName);
                        return string.Equals(normalized, "save.ini", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(normalized, "image.png", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(fileName, "quest.ini", StringComparison.OrdinalIgnoreCase) ||
                               IsLocalizationFile(e.FileName, true);
                    });
                }
            }
        }
        catch (System.Exception e)
        {
            ValkyrieDebug.Log("Warning: Error while extracting container file: " + archive_name + "\nException" + e.ToString());
        }
    }

    public static void CopyDirectory(string sourceDir, string destinationDir)
    {
        DirectoryInfo dir = new DirectoryInfo(sourceDir);

        if (!dir.Exists)
        {
            throw new DirectoryNotFoundException("Source directory does not exist or could not be found: " + sourceDir);
        }

        DirectoryInfo[] dirs = dir.GetDirectories();
        Directory.CreateDirectory(destinationDir);

        FileInfo[] files = dir.GetFiles();
        foreach (FileInfo file in files)
        {
            string tempPath = Path.Combine(destinationDir, file.Name);
            file.CopyTo(tempPath, true);
        }

        foreach (DirectoryInfo subdir in dirs)
        {
            string tempPath = Path.Combine(destinationDir, subdir.Name);
            CopyDirectory(subdir.FullName, tempPath);
        }
    }

}