using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// Launches WoW Forever through Battle.net, stays alive while the game runs,
// then closes Battle.net again if this program was the one that opened it.
// Keeps Battle.net minimized if you have that option in your settings.
//
// Tried to make comments as detailed as I could so anyone can edit this to their liking :)


class WoWForeverLauncher
{
    // ---- Settings you might want to edit --------------------------------
    const string DefaultBattleNetPath = @"C:\Program Files (x86)\Battle.net\Battle.net.exe";
    const string GameCode = "WoWF";          // case-sensitive Battle.net game code (do not change!)
    const string GameProcess = "Wow";        // Wow.exe, written without ".exe"
    const string ColdStartArgs = "--autostarted"; // lets Battle.net start minimized to the tray. Be sure you have this checked in yuor settings!                                             
    const int BattleNetStartupSeconds = 5;   // wait after opening Battle.net cold
    const int RetryIntervalSeconds = 15;     // resend the launch command this often
    const int MaxLaunchAttempts = 6;         // but never more than this many times
    const int StartTimeoutSeconds = 300;     // give up waiting for the game after this
    const int EarlyExitWindowSeconds = 120;  // a game that vanishes this soon may just be restarting
    const int EarlyExitConfirmSeconds = 10;  // so double-check for this long in that case
    const int NormalExitConfirmSeconds = 2;  // after a normal session, confirm only briefly
    const int ForceCloseAfterSeconds = 5;    // force Battle.net shut if it ignores the polite close. You can set to 0 if you don't want this.
                                             
    // ----------------------------------------------------------------------

    static void Log(string message)
    {
        Console.WriteLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message);
    }

    // For error popups
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);

    static void ShowError(string message)
    {
        Log(message);
        MessageBox(IntPtr.Zero, message, "WoW Forever Launcher", 0x10); // error icon
    }

    static bool IsRunning(string processName)
    {
        return Process.GetProcessesByName(processName).Length > 0;
    }

    static void RunTaskkill(string arguments)
    {
        ProcessStartInfo kill = new ProcessStartInfo("taskkill", arguments);
        kill.CreateNoWindow = true;
        kill.UseShellExecute = false;
        Process.Start(kill);
    }

    static int Main(string[] args)
    {
        // Optional: Battle.net path passed as the first argument.
        string battleNetPath = args.Length > 0 ? args[0] : DefaultBattleNetPath;

        // 1. Make sure Battle.net is where we expect it. You can either put the correct path yourself, or you can put it in Steams launch options.
        if (!File.Exists(battleNetPath))
        {
            ShowError("Battle.net.exe was not found at:\n" + battleNetPath +
                "\n\nPut the correct full path in Steam's Launch Options (in quotes), " +
                "or edit DefaultBattleNetPath in the source and rebuild.");
            return 1;
        }

        // 2. Start Battle.net only if it isn't already running.
        bool startedBattleNet = false;
        if (!IsRunning("Battle.net"))
        {
            Log("Starting Battle.net...");
            Process.Start(battleNetPath, ColdStartArgs);
            startedBattleNet = true;
            Thread.Sleep(BattleNetStartupSeconds * 1000);
        }
        else
        {
            Log("Battle.net is already running.");
        }

        // 3. Send the launch command, and resend it if the game hasn't appeared yet 
        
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

            // 4. Wait for it to exit. Checks once a second. If the game vanishes
			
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
            ShowError("WoW Forever did not start within " + (StartTimeoutSeconds / 60) +
                " minutes. Make sure Battle.net is logged in, then try again.");
        }

        // 5. Close Battle.net, but only if we opened it. If it's still running, just force it to quit. Still working on making this a bit more seamless but it depends
		
        if (startedBattleNet)
        {
            Log("Closing Battle.net.");
            RunTaskkill("/IM Battle.net.exe");

            for (int i = 0; i < ForceCloseAfterSeconds && IsRunning("Battle.net"); i++)
            {
                Thread.Sleep(1000);
            }
            if (ForceCloseAfterSeconds > 0 && IsRunning("Battle.net"))
            {
                Log("Battle.net did not close; forcing it.");
                RunTaskkill("/F /IM Battle.net.exe");
            }
        }

        return 0;
    }
}