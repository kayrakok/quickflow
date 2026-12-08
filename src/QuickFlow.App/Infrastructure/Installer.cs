using System.Diagnostics;
using System.Globalization;
using System.IO;
using Microsoft.Win32;
using QuickFlow.App.Views;
using QuickFlow.Core.Localization;

namespace QuickFlow.App.Infrastructure;

/// <summary>
/// QuickFlow installs and uninstalls itself: the downloaded QuickFlow-x.y.z-win-x64.exe is the app. There is no
/// separate setup or uninstall program, because Smart App Control blocks unknown unsigned helpers such as an NSIS
/// uninstaller, while it lets this single-file app run. Installation is per user (no administrator rights):
/// %LOCALAPPDATA%\Programs\QuickFlow\QuickFlow.exe, a Start menu shortcut, the "Start with Windows" entry and the
/// entry in Settings → Apps, whose uninstall command is "QuickFlow.exe --uninstall".
/// </summary>
public static class Installer
{
    public const string AppName = "QuickFlow";
    private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\QuickFlow";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static string InstallDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);
    public static string InstalledExe => Path.Combine(InstallDir, "QuickFlow.exe");
    public static string StartMenuLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "QuickFlow.lnk");
    private static string DesktopLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "QuickFlow.lnk");

    public static bool IsRunningInstalled => SamePath(AppPaths.ExePath, InstalledExe);

    /// <summary>Started from anywhere but the install folder (typically Downloads): this copy is the setup.</summary>
    public static bool ShouldOfferSetup(App.StartupOptions o) =>
        !o.NoSetup && o.SmokeTestDir is null && o.DataDir is null && (o.Command is null or "show") && !o.Minimized
        && !Debugger.IsAttached && !IsRunningInstalled && !File.Exists(Path.Combine(AppPaths.ExeDir, "portable.txt"));

    /// <summary>Setup and uninstall log to %TEMP%\quickflow.log: the data folder may not exist or may be deleted.</summary>
    public static void InitLog() => Log.Init(Path.GetTempPath());

    public static string? InstalledVersion()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(UninstallKey);
            return File.Exists(InstalledExe) ? k?.GetValue("DisplayVersion") as string ?? "?" : null;
        }
        catch { return null; }
    }

    /// <summary>Language of the setup dialogs: the Windows display language (Turkish or English).</summary>
    public static void UseWindowsLanguage() =>
        L.Current = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? AppLanguage.Turkish : AppLanguage.English;

    /// <summary>Interactive or silent setup. Returns the process exit code.</summary>
    public static int RunSetup(bool silent)
    {
        var installed = InstalledVersion();
        if (!silent)
        {
            var body = installed is null
                ? L.F("setup.body", AppServices.Version)
                : L.F("setup.bodyUpdate", installed, AppServices.Version);
            if (!ConfirmDialog.Ask(null, L.F("setup.title", AppServices.Version), body,
                    L.T(installed is null ? "setup.install" : "setup.update")))
                return 1;
        }
        try
        {
            Install(AppPaths.ExePath);
        }
        catch (Exception ex)
        {
            Log.Error("Install failed", ex);
            if (!silent) ConfirmDialog.Info(null, L.T("setup.failedTitle"), L.T("setup.failed") + "\n\n" + ex.Message);
            return 2;
        }
        if (!silent)
        {
            try { Process.Start(new ProcessStartInfo(InstalledExe) { UseShellExecute = false, WorkingDirectory = InstallDir }); }
            catch (Exception ex) { Log.Error("Start after install", ex); }
        }
        return 0;
    }

    /// <summary>Copies <paramref name="sourceExe"/> into the install folder and registers it with Windows.</summary>
    public static void Install(string sourceExe)
    {
        StopRunningCopies();
        Directory.CreateDirectory(InstallDir);
        // Earlier versions (1.1.x and before) installed many files and an NSIS uninstaller: remove them all.
        // The folder is QuickFlow's own (…\Programs\QuickFlow), so everything in it belongs to QuickFlow.
        foreach (var dir in Directory.GetDirectories(InstallDir)) Directory.Delete(dir, true);
        foreach (var file in Directory.GetFiles(InstallDir))
            if (!SamePath(file, sourceExe)) File.Delete(file);
        if (!SamePath(sourceExe, InstalledExe)) File.Copy(sourceExe, InstalledExe, true);

        CreateShortcut(StartMenuLink, InstalledExe, "--studio");
        using (var run = Registry.CurrentUser.CreateSubKey(RunKey))
            run.SetValue(AppName, $"\"{InstalledExe}\" --minimized");
        using var k = Registry.CurrentUser.CreateSubKey(UninstallKey);
        k.SetValue("DisplayName", AppName);
        k.SetValue("DisplayVersion", AppServices.Version);
        k.SetValue("Publisher", "kayrakok");
        k.SetValue("DisplayIcon", $"\"{InstalledExe}\",0");
        k.SetValue("InstallLocation", InstallDir);
        k.SetValue("UninstallString", $"\"{InstalledExe}\" --uninstall");
        k.SetValue("QuietUninstallString", $"\"{InstalledExe}\" --uninstall --silent");
        k.SetValue("URLInfoAbout", "https://github.com/kayrakok/quickflow");
        k.SetValue("NoModify", 1, RegistryValueKind.DWord);
        k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        k.SetValue("EstimatedSize", (int)(new FileInfo(InstalledExe).Length / 1024), RegistryValueKind.DWord);
        Log.Info($"Installed {AppServices.Version} to {InstallDir}");
    }

    /// <summary>Interactive or silent uninstall. Returns the process exit code.</summary>
    public static int RunUninstall(bool silent, bool removeData)
    {
        if (!silent)
        {
            var answer = ConfirmDialog.AskWithOption(L.T("uninstall.title"), L.T("uninstall.body"), L.T("uninstall.ok"),
                L.T("uninstall.removeData"), danger: true);
            if (answer is null) return 1;
            removeData = answer.Value;
        }
        try
        {
            Uninstall(removeData);
        }
        catch (Exception ex)
        {
            Log.Error("Uninstall failed", ex);
            if (!silent) ConfirmDialog.Info(null, L.T("uninstall.title"), L.T("uninstall.failed") + "\n\n" + ex.Message);
            return 2;
        }
        if (!silent) ConfirmDialog.Info(null, L.T("uninstall.title"), L.T("uninstall.done"));
        return 0;
    }

    public static void Uninstall(bool removeData)
    {
        StopRunningCopies();
        using (var run = Registry.CurrentUser.OpenSubKey(RunKey, true))
            if (run?.GetValue(AppName) is not null) run.DeleteValue(AppName);
        foreach (var link in new[] { StartMenuLink, DesktopLink })
            if (File.Exists(link)) File.Delete(link);
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        if (removeData && Directory.Exists(AppPaths.DefaultDataDir))
        {
            // Only the default data folder; a folder chosen in Settings may hold other files and is left alone.
            Directory.Delete(AppPaths.DefaultDataDir, true);
        }
        RemoveInstallFolder();
    }

    /// <summary>
    /// Deletes the install folder. This exe may be running from it, so what cannot be deleted now is removed by a
    /// hidden cmd.exe once this process has exited (cmd is part of Windows, so Smart App Control allows it).
    /// </summary>
    private static void RemoveInstallFolder()
    {
        if (!Directory.Exists(InstallDir)) return;
        foreach (var file in Directory.GetFiles(InstallDir))
            if (!SamePath(file, AppPaths.ExePath)) TryDelete(file);
        foreach (var dir in Directory.GetDirectories(InstallDir))
            try { Directory.Delete(dir, true); } catch { }
        try { Directory.Delete(InstallDir); return; } catch { /* still in use: this process */ }
        var temp = Path.GetTempPath();
        var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = temp,
            Arguments = $"/c for /l %i in (1,1,30) do (ping -n 2 127.0.0.1 >nul & rmdir /s /q \"{InstallDir}\" 2>nul & if not exist \"{InstallDir}\" exit /b 0)",
        };
        Process.Start(psi);
    }

    /// <summary>Asks a running QuickFlow to quit (it saves its data) and waits for every copy in the install folder.</summary>
    private static void StopRunningCopies()
    {
        SingleInstance.SendToRunning("quit");
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            var copies = OtherCopiesInInstallDir();
            if (copies.Count == 0) return;
            if (DateTime.UtcNow > deadline)
            {
                foreach (var p in copies)
                    try { p.Kill(); p.WaitForExit(5000); } catch { }
                return;
            }
            Thread.Sleep(250);
        }
    }

    private static List<Process> OtherCopiesInInstallDir()
    {
        var list = new List<Process>();
        foreach (var p in Process.GetProcessesByName("QuickFlow"))
        {
            if (p.Id == Environment.ProcessId) continue;
            try
            {
                var path = p.MainModule?.FileName;
                if (path is not null && SamePath(Path.GetDirectoryName(path)!, InstallDir)) list.Add(p);
            }
            catch { }
        }
        return list;
    }

    private static void CreateShortcut(string link, string target, string arguments)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(link)!);
            var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("WScript.Shell");
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic lnk = shell.CreateShortcut(link);
            lnk.TargetPath = target;
            lnk.Arguments = arguments;
            lnk.WorkingDirectory = Path.GetDirectoryName(target);
            lnk.IconLocation = target + ",0";
            lnk.Description = "QuickFlow";
            lnk.Save();
        }
        catch (Exception ex)
        {
            Log.Warn("Shortcut failed: " + ex.GetType().Name);
        }
    }

    private static void TryDelete(string file)
    {
        try { File.Delete(file); } catch { }
    }

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
}
