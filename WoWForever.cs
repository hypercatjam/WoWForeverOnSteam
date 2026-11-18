using System;
using System.Diagnostics;
using System.IO;
using System.Threading;


// Automatically launches WoW: Forever from Steam with working Steam Overlay and closes Battle.net upon exiting the game

class WoWForeverLauncher
{
    // Settings
    const string DefaultBattleNetPath = @"C:\Program Files (x86)\Battle.net\Battle.net.exe"; // Make sure this is the right path or this won't work! Alternatively, you can paste the correct path in Steam's launch options.
    const string GameProcess = "Wow";        // Wow.exe var, written without ".exe"
    const int BattleNetStartupSeconds = 5;   // wait after opening Battle.net cold. Adjust it as you wish, but I find 5s works well enough for everything to load and update
    const int RetryIntervalSeconds = 15;     // resend the launch command this often. Again, adjust if you feel you need to. This and the vars below are just redundancy for errors
    const int MaxLaunchAttempts = 6;         // Maax launch attemps for the retry
    const int StartTimeoutSeconds = 300;     // give up waiting for the game after this
    const int EarlyExitWindowSeconds = 120;  // If game vanishes this soon may just be restarting (again, error redundancy)
    const int EarlyExitConfirmSeconds = 10;  // double check for this long in that case (again, error redundancy)
    const int NormalExitConfirmSeconds = 2;  // after a normal session, confirm only briefly
    

    static void Log(string message)
    {
        Console.WriteLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message);
    }

    static bool IsRunning(string processName)
    {
        return Process.GetProcessesByName(processName).Length > 0;
    }

    static int Main(string[] args)
    {
        // Battle.net path passed as the first argument
        string battleNetPath = args.Length > 0 ? args[0] : DefaultBattleNetPath;

        // 1. Make sure Battle.net is where xpected
        if (!File.Exists(battleNetPath))
        {
            Log("Battle.net.exe was not found at:");
            Log(battleNetPath);
            Log("Put the correct full path in Steam's Launch Options (in quotes).");
            Thread.Sleep(20000); // keep the window readable
            return 1;
        }

        // 2. Start Battle.net only if it isn't already running
        bool startedBattleNet = false;
        if (!IsRunning("Battle.net"))
        {
            Log("Starting Battle.net...");
            Process.Start(battleNetPath);
            startedBattleNet = true;
            Thread.Sleep(BattleNetStartupSeconds * 1000);
        }
        else
        {
            Log("Battle.net is already running.");
        }

        // 3. Send the launch command and resend it if the game hasn't appeared yet. Checks on
        Checks once a second
        string launchArgs = "--exec=\"launch " + GameCode + "\"";
        int elapsed = 0;
        int attempts = 0;
        while (!IsRunning(GameProcess) && elapsed < StartTimeoutSeconds)
        {
            if (elapsed % RetryIntervalSeconds == 0 && attempts < MaxLaunchAttempts)
            {
                attempts++;
                Log("Sending launch command for " + GameCode + " (attempt " + attempts + ")...");
                Process.Start(battleNetPath, launchArgs);
            }
            Thread.Sleep(1000);
            elapsed++;
        }

        if (IsRunning(GameProcess))
        {
            Log("Game is running.");

            // 4. Wait for it to exit. Checks once a second            
            DateTime gameSeen = DateTime.Now;
            while (true)
            {
                Thread.Sleep(1000);
                if (IsRunning(GameProcess)) continue;

                double sessionSeconds = (DateTime.Now - gameSeen).TotalSeconds;
                int confirmSeconds = sessionSeconds < EarlyExitWindowSeconds
                    ? EarlyExitConfirmSeconds
                    : NormalExitConfirmSeconds;
                Thread.Sleep(confirmSeconds * 1000);
                if (!IsRunning(GameProcess)) break;
            }
            Log("Game closed.");
        }
        else
        {
            Log("Game never started; giving up.");
        }

        // 5. Closes Battle.net, but only if the script opened it
        if (startedBattleNet)
        {
            Log("Closing Battle.net.");
            ProcessStartInfo kill = new ProcessStartInfo("taskkill", "/IM Battle.net.exe");
            kill.CreateNoWindow = true;
            kill.UseShellExecute = false;
            Process.Start(kill);
        }

        return 0;
    }
}