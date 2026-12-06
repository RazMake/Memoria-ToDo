using Memoria.ToDo.Desktop.Configure;
using Memoria.ToDo.Desktop.ContactList;
using Memoria.ToDo.Desktop.FormattedView;
using Memoria.ToDo.Api.Contract;
using Memoria.ToDo.Desktop.LocalAPI;
using Memoria.ToDo.Desktop.Logs;
using Memoria.ToDo.Desktop.McpBridge;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Desktop.Shell;
using Memoria.ToDo.Desktop.TaskEditor;
using Memoria.ToDo.Desktop.TaskList;
using Memoria.ToDo.Desktop.Updates;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Shared.Tasks;
using Velopack;
using Velopack.Locators;
using Velopack.Logging;

namespace Memoria.ToDo.Desktop.App;

/// <summary>The composition root: the only place that chooses the implementations the modules use.</summary>
internal static class Program
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    [STAThread]
    private static int Main(string[] args)
    {
        // Velopack's install, update, and uninstall steps must run before anything else.
        // Each hook builds its steps when it runs, so the starter's path is read once Velopack has found its install.
        VelopackApp.Build()
            .SetAutoApplyOnStartup(false) // Updates applies an update when the user or the night run says so, never at a start.
            .OnAfterInstallFastCallback(_ =>
            {
                HookSteps().Install();
                SyncBridgeForVelopack();
            })
            .OnAfterUpdateFastCallback(_ => SyncBridgeForVelopack())
            .OnBeforeUninstallFastCallback(_ =>
            {
                HookSteps().Uninstall();
                UninstallBridgeForVelopack();
            })
            .Run();

        if (StartArguments.IsMcpBridge(args))
        {
            // Old AI-assistant configs still launch the main app with --mcp; tell them where to copy the new connection lines and exit.
            return LegacyMcpBridge.Run(Console.Error);
        }

        // The log is made after Velopack's steps, so an install or uninstall hook, which logs to Velopack's own log, leaves no file here.
        var log = AppLog.Create(AppLog.Folder);
        // Raised at the end of Main and by Environment.Exit, so an app ended by an error flushes the log too.
        AppDomain.CurrentDomain.ProcessExit += (_, _) => log.Dispose();

        CloneReloads? reloads = null;
        HandEditSyncWait? handEdits = null;
        SharedHoverCardMode? hoverMode = null;
        var exitCode = AppRunner.Run(() =>
        {
            var files = new LocalFileSystem(new WindowsDirectoryIdentity());
            var repository = new SyncedRepository(log.ForModule("Platform"));
            var tasks = TaskStore.Create(files, new WpfImageEncoder(log.ForModule("App")), TimeProvider.System, DraftFolder(), repository, log.ForModule("Tasks"));
            var contacts = ContactStore.Create(files, repository, log.ForModule("Contacts"));
            var theme = new WindowsTheme(new WindowsThemeSetting());
            var clipboard = new WpfClipboard();
            var imageFiles = new WpfImageFileChooser();
            var browser = new ShellDefaultBrowser();
            var deviceFolder = DeviceFolder();
            var appLog = log.ForModule("App");
            // The identity files (key, trusted hosts, device name) live in the folder both apps share; everything else stays in deviceFolder.
            var sharedFolder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Memoria");
            DeviceFolderMove.Run(files, deviceFolder, sharedFolder, appLog);
            var isInstalled = InstalledStarter.Find() is not null;
            if (isInstalled)
            {
                McpBridgeCopy.Sync(files, new WindowsBridgeProcesses(), System.IO.Path.Combine(AppContext.BaseDirectory, BridgeExecutable.FileName), deviceFolder, appLog);
            }
            // Load calls this only after the whole composition is built, when the reloads exist; they need Sync, which needs this selection.
            var repositories = SavedRepositorySelection.Create(
                files,
                selected => reloads!.Select(selected, repository.Select),
                System.IO.Path.Combine(deviceFolder, "repository-folder.txt"),
                null,
                appLog);
            var closeWindowKeys = new CloseWindowKeys();
            // Each open of a description web view serves the folder the repository is in then.
            Func<IDescriptionWebView> createWebView = () => new WpfDescriptionWebView(
                repository.Folder, tasks.EditImagesFolder, BrowserDataFolder(), files, tasks.Synchronization.Files, appLog);
            var pointer = new MousePointer();
            hoverMode = new SharedHoverCardMode(tasks.Settings, appLog);
            var updates = AppUpdates.Create(
                new VelopackUpdates(ReleaseRule.RepositoryUrl), files, deviceFolder, TimeProvider.System, theme, createWebView, browser, closeWindowKeys,
                pointer, hoverMode, log.ForModule("Updates"));
            var saveKeys = new SaveKeys();
            var sync = SyncService.Create(
                repository,
                tasks.Synchronization,
                contacts.Files,
                files,
                new WindowsDeviceKeyStore(files, new WindowsUserProtection(), sharedFolder),
                repositories,
                TimeProvider.System,
                sharedFolder,
                Environment.MachineName,
                TimeSpan.FromMinutes(30),
                importsSiblingBranch: true,
                log.ForModule("Sync"));
            // Records this app's clone in the shared repositories.json; Sync's setup keeps it alive and calls it on every change.
            var repositoriesFile = new RepositoriesFile(files, System.IO.Path.Combine(sharedFolder, "repositories.json"), appLog);
            _ = new RepositoriesRecorder(sync.Setup, repositoriesFile);
            // The watch starts only when the selection loads, after Sync exists.
            handEdits = new HandEditSyncWait(sync, contacts.Files, TimeProvider.System, appLog);
            reloads = new CloneReloads(new WindowsFolderWatcher(), repository, handEdits, TimeProvider.System, appLog);
            // Created here, on the UI thread, because the session lock reports to this thread's dispatcher.
            var keepAwake = KeepAwake.KeepAwake.Create(new PowerDisplayRequest(), new WtsSessionLock(), files, deviceFolder, log.ForModule("Keep awake"));
            var (add, viewTasks) = TaskWindows.Create(
                tasks,
                contacts.Contacts,
                theme,
                TimeProvider.System,
                clipboard,
                imageFiles,
                files,
                createWebView,
                browser,
                sync,
                closeWindowKeys,
                updates,
                saveKeys,
                pointer,
                hoverMode,
                keepAwake,
                deviceFolder,
                log.ForModule("Task editor"),
                log.ForModule("Task list"));
            var logSource = new LogFileSource(AppLog.Folder, () => log.WriteProblem, appLog);
            var logs = LogsWindow.Create(logSource, theme, closeWindowKeys, TimeProvider.System, log.ForModule("Logs"));
            var startWithWindows = StartWithWindows(appLog);
            var mcpServer = MCPServer.McpServer.Create(
                tasks, tasks.Direct, tasks.TagColors, tasks.TagOrder, tasks.Settings, contacts.Contacts, sync, updates, startWithWindows, logSource, files,
                deviceFolder, PipeName.ForCurrentUser(), McpBridgeCopy.BridgePath(AppContext.BaseDirectory, deviceFolder, isInstalled), TimeProvider.System,
                log.ForModule("MCP server"));
            return TrayApp.Create(
                new TrayIcon(),
                add,
                viewTasks,
                ContactsWindow.Create(contacts.Contacts, theme, TimeProvider.System, closeWindowKeys, saveKeys, pointer, log.ForModule("Contact list")),
                ConfigureWindow.Create(
                    startWithWindows,
                    tasks.Settings,
                    sync,
                    new WindowsSetupActions(browser),
                    closeWindowKeys,
                    theme,
                    updates,
                    mcpServer,
                    saveKeys,
                    keepAwake,
                    new RepositoryExamples(files, tasks.Synchronization.Files, contacts.Files, ExampleBundle.Read(), appLog),
                                        repositoriesFile,
                    log.ForModule("Configure")),
                logs,
                updates,
                LocalApiServer.Create(tasks, contacts.Contacts, sync, LocalApiPipe.ForCurrentUser(), log.ForModule("Local API")),
                mcpServer,
                keepAwake,
                new HotKeyShortcut(),
                new NamedSignalOneInstance(NamedSignalOneInstance.AppSignalName),
                StartArguments.IsStartAtSignIn(args),
                sync,
                log.ForModule("Shell"));
        }, TimeSpan.FromSeconds(40), log.ForModule("Platform"));
        reloads?.Dispose();
        handEdits?.Dispose();
        hoverMode?.Dispose();
        return exitCode;
    }

    private static RunKeyStartWithWindows StartWithWindows(Serilog.ILogger logger) => new(RunKeyPath, InstalledStarter.Find(), logger);

    // Under %LocalAppData%, apart from Velopack's install folder, so updating or uninstalling leaves it. The one
    // authority for the device's own files, outside every repository clone; the saved repository folder stays in it.
    private static string DeviceFolder() => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName.Value);

    // The draft lives on this device only, apart from Velopack's install folder.
    private static string DraftFolder() => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName.Value, "draft");

    // The web view's browser data lives on this device only, apart from Velopack's install folder.
    private static string BrowserDataFolder() => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName.Value, "WebView2");

    // The bridge steps of a hook log to Velopack's own log file through a Serilog logger, so a hook leaves no log file of its own.
    private static void SyncBridgeForVelopack() => McpBridgeCopy.Sync(
        new LocalFileSystem(new WindowsDirectoryIdentity()),
        new WindowsBridgeProcesses(),
        System.IO.Path.Combine(AppContext.BaseDirectory, BridgeExecutable.FileName),
        DeviceFolder(),
        VelopackHookLog());

    private static void UninstallBridgeForVelopack() => McpBridgeCopy.Uninstall(
        new LocalFileSystem(new WindowsDirectoryIdentity()), new WindowsBridgeProcesses(), DeviceFolder(), VelopackHookLog());

    private static Serilog.ILogger VelopackHookLog() =>
        new Serilog.LoggerConfiguration().WriteTo.Sink(new VelopackLogSink(VelopackLocator.Current.Log)).CreateLogger();

    // A hook shows no window and runs before the log exists, so a failed step goes to Velopack's log file and the step itself logs nothing.
    private static StartWithWindowsSteps HookSteps() => new(
        StartWithWindows(Serilog.Core.Logger.None),
        failure => VelopackLocator.Current.Log.Log(VelopackLogLevel.Error, "The Start with Windows step failed.", failure));
}
