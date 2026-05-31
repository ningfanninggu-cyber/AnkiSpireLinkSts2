using System.Diagnostics;
using AnkiSpireLinkSts2.Core.Anki;

namespace AnkiSpireLinkSts2.Mod.Sts2;

internal sealed class DesktopApplicationController : IExternalApplicationController
{
    private static readonly TimeSpan FocusCommandTimeout = TimeSpan.FromSeconds(2);

    private readonly AnkiSpireLinkConfig config;

    public DesktopApplicationController(AnkiSpireLinkConfig config)
    {
        this.config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public bool SwitchesFocus => config.SwitchFocusToAnki && SupportsFocusSwitching();

    public Task FocusAnkiAsync(CancellationToken cancellationToken = default) =>
        FocusApplicationAsync(config.AnkiApplicationName, config.AnkiProcessName, cancellationToken);

    public Task FocusGameAsync(CancellationToken cancellationToken = default) =>
        FocusApplicationAsync(config.GameApplicationName, config.GameProcessName, cancellationToken);

    private static bool SupportsFocusSwitching() =>
        OperatingSystem.IsMacOS() || OperatingSystem.IsWindows();

    private static Task FocusApplicationAsync(
        string applicationName,
        string processName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(applicationName))
        {
            return Task.CompletedTask;
        }

        if (OperatingSystem.IsMacOS())
        {
            return FocusMacApplicationAsync(applicationName, processName, cancellationToken);
        }

        if (OperatingSystem.IsWindows())
        {
            return RunProcessAsync(
                "powershell.exe",
                new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", WindowsFocusScript(applicationName, processName) },
                applicationName,
                cancellationToken);
        }

        return Task.CompletedTask;
    }

    private static async Task FocusMacApplicationAsync(
        string applicationName,
        string processName,
        CancellationToken cancellationToken)
    {
        bool activated = await RunProcessAsync(
            "/usr/bin/osascript",
            new[] { "-e", MacFocusScript(applicationName, processName) },
            applicationName,
            cancellationToken,
            logFailure: false).ConfigureAwait(false);
        if (activated)
        {
            return;
        }

        bool opened = await RunProcessAsync(
            "/usr/bin/open",
            new[] { "-a", applicationName },
            applicationName,
            cancellationToken,
            logFailure: false).ConfigureAwait(false);
        if (!opened)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Could not focus {applicationName}: osascript and open -a both failed.");
        }
    }

    private static string MacFocusScript(string applicationName, string processName)
    {
        string escapedApplicationName = EscapeAppleScriptDoubleQuotedLiteral(applicationName);
        return $"tell application \"{escapedApplicationName}\" to activate";
    }

    private static string WindowsFocusScript(string applicationName, string processName)
    {
        string escapedApplicationName = EscapePowerShellSingleQuotedLiteral(applicationName);
        string escapedProcessName = EscapePowerShellSingleQuotedLiteral(WindowsProcessNameForLookup(processName));
        return "$shell = New-Object -ComObject WScript.Shell; "
            + $"if ($shell.AppActivate('{escapedApplicationName}')) {{ exit 0 }}; "
            + $"$process = Get-Process -Name '{escapedProcessName}' -ErrorAction SilentlyContinue | Where-Object {{ $_.MainWindowHandle -ne 0 }} | Select-Object -First 1; "
            + "if ($process -and $shell.AppActivate($process.Id)) { exit 0 }; "
            + "exit 1";
    }

    private static string WindowsProcessNameForLookup(string processName)
    {
        string cleaned = processName.Trim();
        return cleaned.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? cleaned[..^4]
            : cleaned;
    }

    private static string EscapePowerShellSingleQuotedLiteral(string value) =>
        value.Replace("'", "''", StringComparison.Ordinal);

    private static string EscapeAppleScriptDoubleQuotedLiteral(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);

    private static async Task<bool> RunProcessAsync(
        string fileName,
        IEnumerable<string> arguments,
        string applicationName,
        CancellationToken cancellationToken,
        bool logFailure = true)
    {
        try
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = fileName,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            foreach (string argument in arguments)
            {
                startInfo.ArgumentList.Add(argument);
            }

            using Process? process = Process.Start(startInfo);
            if (process is null)
            {
                if (logFailure)
                {
                    AnkiSpireLinkSts2Main.Logger.Warn($"Could not focus {applicationName}: failed to start {fileName}.");
                }

                return false;
            }

            Task waitForExit = process.WaitForExitAsync(cancellationToken);
            Task completed = await Task.WhenAny(waitForExit, Task.Delay(FocusCommandTimeout, CancellationToken.None))
                .ConfigureAwait(false);
            if (completed != waitForExit)
            {
                TryKillProcess(process);
                if (logFailure)
                {
                    AnkiSpireLinkSts2Main.Logger.Warn($"Could not focus {applicationName}: {fileName} timed out after {FocusCommandTimeout.TotalSeconds:0.#} seconds.");
                }

                return false;
            }

            await waitForExit.ConfigureAwait(false);
            if (process.ExitCode != 0)
            {
                if (logFailure)
                {
                    AnkiSpireLinkSts2Main.Logger.Warn($"Could not focus {applicationName}: {fileName} exited with code {process.ExitCode}.");
                }

                return false;
            }

            return true;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            if (logFailure)
            {
                AnkiSpireLinkSts2Main.Logger.Warn($"Could not focus {applicationName}: {exception.Message}");
            }

            return false;
        }
    }

    private static void TryKillProcess(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Could not stop timed-out focus command: {exception.Message}");
        }
    }
}
