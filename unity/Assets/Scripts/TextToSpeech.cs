using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

/// <summary>
/// Cross-platform text-to-speech fallback preferring neural voices (edge-tts) cached as MP3
/// and played through Audio.Play(..., isVoice: true), with OS speech fallback when offline.
/// </summary>
public static class TextToSpeech
{
    public const string DefaultNeuralVoice = "en-US-AndrewMultilingualNeural";

    private static readonly Regex TagRegex = new Regex(@"\[/?[a-zA-Z0-9=#'""\s]+\]|</?[a-zA-Z0-9=#'""\s]+>|\{[^}]+\}", RegexOptions.Compiled);
    private static readonly Regex WhitespaceRegex = new Regex(@"\s+", RegexOptions.Compiled);
    private static readonly Regex SafeVoiceRegex = new Regex(@"^[A-Za-z0-9\-_]+$", RegexOptions.Compiled);
    private static Process activeProcess;
    private static readonly object ProcessLock = new object();
    private static readonly object ExeLock = new object();
    private static readonly ConcurrentQueue<Action> MainThreadActions = new ConcurrentQueue<Action>();
    private static int speechGeneration = 0;
    private static int warmedUp = 0;
    private static bool edgeExeProbed = false;
    private static string cachedEdgeExe = null;

    public static bool IsEnabled()
    {
        Game game = Game.Get();
        if (game == null || game.config == null || game.config.data == null)
        {
            return false;
        }
        return game.config.data.Get("UserConfig", "tts") == "1";
    }

    public static string SanitizeVoiceArgument(string voice)
    {
        if (string.IsNullOrWhiteSpace(voice)) return DefaultNeuralVoice;
        string trimmed = voice.Trim();
        return SafeVoiceRegex.IsMatch(trimmed) ? trimmed : DefaultNeuralVoice;
    }

    public static string GetConfiguredVoice()
    {
        Game game = Game.Get();
        if (game != null && game.config != null && game.config.data != null)
        {
            string configured = game.config.data.Get("UserConfig", "ttsVoice");
            if (!string.IsNullOrEmpty(configured)) return SanitizeVoiceArgument(configured);
        }
        return DefaultNeuralVoice;
    }

    public static string StripRichText(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        string cleaned = input.Replace("\\n", " ").Replace("\r", " ").Replace("\n", " ");
        cleaned = TagRegex.Replace(cleaned, "");
        cleaned = WhitespaceRegex.Replace(cleaned, " ").Trim();
        return cleaned;
    }

    public static string GetCachePath(string cacheDir, string voice, string text)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes((voice ?? DefaultNeuralVoice) + "\n" + (text ?? "")));
            var sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return Path.Combine(cacheDir, sb.ToString() + ".mp3");
        }
    }

    public static void GetSynthesisTempPaths(string cacheFile, int generation, out string tempFile, out string textFile)
    {
        string suffix = "." + generation;
        tempFile = cacheFile + suffix + ".tmp";
        textFile = cacheFile + suffix + ".txt";
    }

    public static bool IsGenerationActive(int generation)
    {
        return Volatile.Read(ref speechGeneration) == generation;
    }

    public static string FindEdgeTtsExecutable()
    {
        string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] candidates =
        {
            Path.Combine(userProfile, ".local", "bin", "edge-tts.exe"),
            Path.Combine(userProfile, ".local", "bin", "edge-tts"),
            "edge-tts.exe",
            "edge-tts"
        };
        foreach (string candidate in candidates)
        {
            if (Path.IsPathRooted(candidate) && File.Exists(candidate))
            {
                return candidate;
            }
        }
        string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (string dir in pathEnv.Split(Path.PathSeparator))
        {
            if (string.IsNullOrEmpty(dir)) continue;
            foreach (string exe in new[] { "edge-tts.exe", "edge-tts" })
            {
                string full = Path.Combine(dir.Trim(), exe);
                if (File.Exists(full)) return full;
            }
        }

        foreach (string pythonRoot in new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Python"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Python")
        })
        {
            if (string.IsNullOrEmpty(pythonRoot) || !Directory.Exists(pythonRoot)) continue;
            try
            {
                foreach (string dir in Directory.GetDirectories(pythonRoot))
                {
                    string scriptsExe = Path.Combine(dir, "Scripts", "edge-tts.exe");
                    if (File.Exists(scriptsExe)) return scriptsExe;
                }
            }
            catch
            {
                // Ignore inaccessible Python directories
            }
        }
        return null;
    }

    private static string GetCachedEdgeTtsExecutable()
    {
        lock (ExeLock)
        {
            if (!edgeExeProbed)
            {
                cachedEdgeExe = FindEdgeTtsExecutable();
                edgeExeProbed = true;
            }
            return cachedEdgeExe;
        }
    }

    /// <summary>
    /// Pre-warms executable discovery, cache directory, and TTS process/runtime in the background
    /// so the first spoken line does not stall or time out on cold start.
    /// </summary>
    public static void WarmUp(string baseCachePath = null)
    {
        if (Interlocked.CompareExchange(ref warmedUp, 1, 0) != 0)
        {
            return;
        }

        string cacheRoot = !string.IsNullOrEmpty(baseCachePath) ? baseCachePath : Application.temporaryCachePath;
        RuntimePlatform platform = Application.platform;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                if (!string.IsNullOrEmpty(cacheRoot))
                {
                    Directory.CreateDirectory(Path.Combine(cacheRoot, "tts_cache"));
                }

                string edgeExe = GetCachedEdgeTtsExecutable();
                if (!string.IsNullOrEmpty(edgeExe))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = edgeExe,
                        Arguments = "--version",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (Process proc = Process.Start(psi))
                    {
                        if (proc != null && !proc.WaitForExit(10000))
                        {
                            TryKillProcess(proc);
                        }
                    }
                }
                else if (platform == RuntimePlatform.WindowsPlayer || platform == RuntimePlatform.WindowsEditor)
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -Command \"Add-Type -AssemblyName System.Speech; [void](New-Object System.Speech.Synthesis.SpeechSynthesizer)\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using (Process proc = Process.Start(psi))
                    {
                        if (proc != null && !proc.WaitForExit(10000))
                        {
                            TryKillProcess(proc);
                        }
                    }
                }
            }
            catch
            {
                // Warm-up is best-effort
            }
        });
    }

    public static void DrainMainThreadActions()
    {
        while (MainThreadActions.TryDequeue(out Action act))
        {
            act?.Invoke();
        }
    }

    public static void Speak(string rawText)
    {
        if (!IsEnabled()) return;
        string text = StripRichText(rawText);
        if (string.IsNullOrEmpty(text)) return;

        Stop();
        int gen = Interlocked.Increment(ref speechGeneration);
        string voice = GetConfiguredVoice();
        string cacheDir = Path.Combine(Application.temporaryCachePath, "tts_cache");
        string cacheFile = GetCachePath(cacheDir, voice, text);

        if (File.Exists(cacheFile) && new FileInfo(cacheFile).Length > 0)
        {
            PlayCachedAudio(cacheFile, gen);
            return;
        }

        string edgeExe = GetCachedEdgeTtsExecutable();
        if (!string.IsNullOrEmpty(edgeExe))
        {
            ThreadPool.QueueUserWorkItem(_ => SynthesizeNeuralAndPlay(edgeExe, voice, text, cacheDir, cacheFile, gen));
            return;
        }

        SpeakOfflineFallback(text, gen);
    }

    private static void SynthesizeNeuralAndPlay(string edgeExe, string voice, string text, string cacheDir, string cacheFile, int gen)
    {
        GetSynthesisTempPaths(cacheFile, gen, out string tempFile, out string textFile);
        try
        {
            Directory.CreateDirectory(cacheDir);
            File.WriteAllText(textFile, text, Encoding.UTF8);

            string safeVoice = SanitizeVoiceArgument(voice);
            var psi = new ProcessStartInfo
            {
                FileName = edgeExe,
                Arguments = string.Format("--voice \"{0}\" --file \"{1}\" --write-media \"{2}\"", safeVoice, textFile.Replace("\"", ""), tempFile.Replace("\"", "")),
                UseShellExecute = false,
                CreateNoWindow = true
            };
            int exitCode = -1;
            using (Process proc = Process.Start(psi))
            {
                if (proc != null)
                {
                    int waitedMs = 0;
                    const int timeoutMs = 30000;
                    const int stepMs = 250;
                    while (!proc.WaitForExit(stepMs))
                    {
                        waitedMs += stepMs;
                        if (!IsGenerationActive(gen) || waitedMs >= timeoutMs)
                        {
                            TryKillProcess(proc);
                            break;
                        }
                    }
                    if (proc.HasExited)
                    {
                        exitCode = proc.ExitCode;
                    }
                }
            }

            if (exitCode == 0 && File.Exists(tempFile) && new FileInfo(tempFile).Length > 0)
            {
                if (!File.Exists(cacheFile))
                {
                    try
                    {
                        File.Move(tempFile, cacheFile);
                    }
                    catch
                    {
                        if (!File.Exists(cacheFile)) throw;
                    }
                }
                if (IsGenerationActive(gen))
                {
                    MainThreadActions.Enqueue(() => PlayCachedAudio(cacheFile, gen));
                }
                return;
            }
        }
        catch (Exception ex)
        {
            ValkyrieTools.ValkyrieDebug.Log("Warning: neural TTS failed, falling back: " + ex.Message);
        }
        finally
        {
            try { if (File.Exists(textFile)) File.Delete(textFile); } catch { }
            try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
        }

        if (IsGenerationActive(gen))
        {
            MainThreadActions.Enqueue(() => SpeakOfflineFallback(text, gen));
        }
    }

    private static void TryKillProcess(Process proc)
    {
        try
        {
            if (proc != null && !proc.HasExited)
            {
                proc.Kill();
            }
        }
        catch
        {
            // Ignore already-exited process
        }
    }

    private static void PlayCachedAudio(string filePath, int gen)
    {
        if (!IsGenerationActive(gen)) return;
        Game game = Game.Get();
        if (game != null && game.audioControl != null)
        {
            game.audioControl.Play(filePath, true);
        }
    }

    private static void SpeakOfflineFallback(string text, int gen)
    {
        if (!IsGenerationActive(gen)) return;
        try
        {
            ProcessStartInfo psi = BuildStartInfo();
            if (psi == null) return;

            Process proc = Process.Start(psi);
            if (proc == null) return;

            lock (ProcessLock)
            {
                if (activeProcess != null)
                {
                    TryKillProcess(activeProcess);
                    try { activeProcess.Dispose(); } catch { }
                }
                activeProcess = proc;
            }

            proc.StandardInput.Write(text);
            proc.StandardInput.Close();
        }
        catch (Exception ex)
        {
            ValkyrieTools.ValkyrieDebug.Log("Warning: TTS failed: " + ex.Message);
        }
    }

    public static void Stop()
    {
        Interlocked.Increment(ref speechGeneration);
        Game game = Game.Get();
        if (game != null && game.audioControl != null)
        {
            game.audioControl.StopAudioEffect();
        }
        lock (ProcessLock)
        {
            if (activeProcess != null)
            {
                TryKillProcess(activeProcess);
                try { activeProcess.Dispose(); } catch { }
                activeProcess = null;
            }
        }
    }

    private static ProcessStartInfo BuildStartInfo()
    {
        string fileName = null;
        string args = null;

        if (Application.platform == RuntimePlatform.WindowsPlayer ||
            Application.platform == RuntimePlatform.WindowsEditor)
        {
            fileName = "powershell.exe";
            args = "-NoProfile -NonInteractive -WindowStyle Hidden -Command \"Add-Type -AssemblyName System.Speech; $s = New-Object System.Speech.Synthesis.SpeechSynthesizer; $s.Speak([Console]::In.ReadToEnd())\"";
        }
        else if (Application.platform == RuntimePlatform.OSXPlayer ||
                 Application.platform == RuntimePlatform.OSXEditor)
        {
            fileName = "say";
            args = "-f -";
        }
        else if (Application.platform == RuntimePlatform.LinuxPlayer ||
                 Application.platform == RuntimePlatform.LinuxEditor)
        {
            fileName = "spd-say";
            args = "-e";
        }

        if (fileName == null) return null;

        return new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = true
        };
    }
}
