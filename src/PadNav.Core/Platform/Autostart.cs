using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;
using PadNav.Core.Diagnostics;

namespace PadNav.Core.Platform;

/// <summary>
/// "Start with Windows" via a Task Scheduler logon task that runs PadNav with highest privileges,
/// so its virtual mouse also works in admin windows and nobody sees a UAC prompt at sign-in.
/// </summary>
public static class Autostart
{
    public const string TaskName = "PadNav";

    public static bool IsElevated
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    public static bool IsInstalled() => RunSchtasks($"/Query /TN {TaskName}", elevate: false) == 0;

    /// <summary>Registers the task for the current user. Shows a UAC prompt unless already elevated.</summary>
    /// <returns>schtasks exit code (0 = success), or -1 if the UAC prompt was declined.</returns>
    public static int Install(string executablePath)
    {
        string user;
        using (var identity = WindowsIdentity.GetCurrent())
        {
            user = identity.Name;
        }

        string xmlPath = Path.Combine(Path.GetTempPath(), $"padnav-task-{Guid.NewGuid():N}.xml");
        try
        {
            // Task Scheduler expects UTF-16 task definitions.
            File.WriteAllText(xmlPath, TaskXml(executablePath, user), Encoding.Unicode);
            return RunSchtasks($"/Create /TN {TaskName} /XML \"{xmlPath}\" /F", elevate: !IsElevated);
        }
        finally
        {
            TryDelete(xmlPath);
        }
    }

    /// <returns>schtasks exit code (0 = success), or -1 if the UAC prompt was declined.</returns>
    public static int Uninstall() => RunSchtasks($"/Delete /TN {TaskName} /F", elevate: !IsElevated);

    /// <summary>
    /// Task definition: logon trigger for this user, highest privileges, no time limit, runs on battery.
    /// The exe is started through ShellExecute (rundll32 ShellExec_RunDLL) rather than directly: Task
    /// Scheduler uses CreateProcess, which fails with ERROR_ELEVATION_REQUIRED for a uiAccess build,
    /// while ShellExecute goes through the AppInfo service and keeps the task's elevated token.
    /// </summary>
    public static string TaskXml(string executablePath, string userId)
    {
        string exe = SecurityElement.Escape(executablePath);
        string rundll32 = SecurityElement.Escape(Path.Combine(Environment.SystemDirectory, "rundll32.exe"));
        string user = SecurityElement.Escape(userId);
        return $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <RegistrationInfo>
                <Description>Starts PadNav (controller navigation) when you sign in.</Description>
                <URI>\{TaskName}</URI>
              </RegistrationInfo>
              <Triggers>
                <LogonTrigger>
                  <Enabled>true</Enabled>
                  <UserId>{user}</UserId>
                </LogonTrigger>
              </Triggers>
              <Principals>
                <Principal id="Author">
                  <UserId>{user}</UserId>
                  <LogonType>InteractiveToken</LogonType>
                  <RunLevel>HighestAvailable</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>
                <Priority>4</Priority>
                <Enabled>true</Enabled>
              </Settings>
              <Actions Context="Author">
                <Exec>
                  <Command>"{rundll32}"</Command>
                  <Arguments>shell32.dll,ShellExec_RunDLL "{exe}"</Arguments>
                </Exec>
              </Actions>
            </Task>
            """;
    }

    /// <summary>Starts the logon task now (no UAC prompt). Returns false if the task doesn't exist.</summary>
    public static bool RunNow() => RunSchtasks($"/Run /TN {TaskName}", elevate: false) == 0;

    private static int RunSchtasks(string arguments, bool elevate)
    {
        try
        {
            var info = new ProcessStartInfo("schtasks.exe", arguments)
            {
                UseShellExecute = elevate,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            if (elevate)
            {
                info.Verb = "runas";
            }
            else
            {
                info.RedirectStandardOutput = true;
                info.RedirectStandardError = true;
            }

            using var process = Process.Start(info);
            if (process == null)
            {
                return -1;
            }

            process.WaitForExit(15_000);
            return process.ExitCode;
        }
        catch (Win32Exception ex)
        {
            Log.Error($"schtasks {arguments} was cancelled or failed", ex);
            return -1;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
    }
}
