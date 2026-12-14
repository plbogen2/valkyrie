using System.IO;
using System.Text;
using UnityEngine;
using Firebase.Crashlytics;

public class DebugManager : MonoBehaviour
{
    private const int MAX_LOG_SIZE_BYTES = 25 * 1024 * 1024;
    private static readonly object LogLock = new object();
    private static string logPath;
    private static bool stopWriting = false;
    private static bool enabled = false;

    public static string GetLogPath()
    {
        if (string.IsNullOrEmpty(logPath))
        {
            logPath = Path.Combine(Application.persistentDataPath, "session.log");
        }
        return logPath;
    }

    static public void Enable()
    {
        if (enabled) return;
        enabled = true;

        Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => {
            var dependencyStatus = task.Result;
            if (dependencyStatus == Firebase.DependencyStatus.Available)
            {
                _ = Firebase.FirebaseApp.DefaultInstance;
            }
            else
            {
                UnityEngine.Debug.LogError(System.String.Format(
                  "Could not resolve all Firebase dependencies: {0}", dependencyStatus));
            }
        });

        InitSessionLog();
        Application.logMessageReceivedThreaded += HandleLog;
    }

    static public void Disable()
    {
        if (!enabled) return;
        enabled = false;
        Application.logMessageReceivedThreaded -= HandleLog;
    }

    private static void InitSessionLog()
    {
        if (Application.platform != RuntimePlatform.Android) return;
        GetLogPath();
        stopWriting = false;
        try
        {
            File.WriteAllText(logPath, "--- Log Start ---\n");
        }
        catch (System.Exception e)
        {
            Debug.LogError("DebugManager session log failed to initialize: " + e.Message);
            stopWriting = true;
        }
    }

    static void HandleLog(string logString, string stackTrace, LogType type)
    {
        if (Application.platform != RuntimePlatform.Android) return;

        Game game = Game.Get();
        if (game != null && game.mainThread != null && game.mainThread.Equals(System.Threading.Thread.CurrentThread))
        {
            Crashlytics.Log(logString);
        }

        WriteSessionLog(logString, stackTrace, type);
    }

    private static void WriteSessionLog(string logString, string stackTrace, LogType type)
    {
        if (stopWriting) return;

        try
        {
            lock (LogLock)
            {
                if (stopWriting) return;
                var fileInfo = new FileInfo(GetLogPath());
                if (fileInfo.Exists && fileInfo.Length > MAX_LOG_SIZE_BYTES)
                {
                    stopWriting = true;
                    File.AppendAllText(logPath, "\n[DebugManager] Log size limit reached. Stopping log capture.");
                    return;
                }

                StringBuilder sb = new StringBuilder();
                sb.Append("[");
                sb.Append(System.DateTime.Now.ToString("HH:mm:ss.fff"));
                sb.Append("] ");
                sb.Append(type.ToString().ToUpper());
                sb.Append(": ");
                sb.Append(logString);
                sb.Append("\n");
                if (type == LogType.Exception || type == LogType.Error)
                {
                    sb.Append(stackTrace);
                    sb.Append("\n");
                }
                File.AppendAllText(logPath, sb.ToString());
            }
        }
        catch (System.Exception)
        {
            stopWriting = true;
        }
    }

    static public void Crash()
    {
       GameObject go_dbg = new GameObject("DebugManager");
       go_dbg.AddComponent<CrashlyticsTester>();
    }
}


public class CrashlyticsTester : MonoBehaviour
{

    int updatesBeforeException;

    // Use this for initialization
    void Start()
    {
        updatesBeforeException = 0;
    }

    // Update is called once per frame
    void Update()
    {
        // Call the exception-throwing method here so that it's run
        // every frame update
        throwExceptionEvery60Updates();
    }

    // A method that tests your Crashlytics implementation by throwing an
    // exception every 60 frame updates. You should see non-fatal errors in the
    // Firebase console a few minutes after running your app with this method.
    void throwExceptionEvery60Updates()
    {
        if (updatesBeforeException > 0)
        {
            updatesBeforeException--;
        }
        else
        {
            // Set the counter to 60 updates
            updatesBeforeException = 60;

            // Throw an exception to test your Crashlytics implementation
            throw new System.Exception("test exception please ignore");
        }
    }
}
