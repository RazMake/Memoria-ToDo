using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using Android.Runtime;
using Google.Android.Material.Color;
using Memoria.ToDo.Android.Configure;
using Memoria.ToDo.Android.Platform;
using Memoria.ToDo.Android.Shell;
using Memoria.ToDo.Android.SyncAdapters;
using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Shared.Tasks;
using Serilog;
using Serilog.Core;

namespace Memoria.ToDo.Android.App;

/// <summary>
/// The composition root. Android makes it before any screen, so it builds the logger and every module here, Shell last.
/// </summary>
[Application]
internal sealed class MemoriaApplication(IntPtr handle, JniHandleOwnership ownership) : Application(handle, ownership)
{
    public override void OnCreate()
    {
        base.OnCreate();
        DynamicColors.ApplyToActivitiesIfAvailable(this);

        var root = new LoggerConfiguration().MinimumLevel.Debug().WriteTo.Sink(new LogcatSink()).CreateLogger();
        ILogger ForComponent(string name) => root.ForContext(Constants.SourceContextPropertyName, name);
        var log = ForComponent("App");

        // Android ends the app after an error nobody handles, on any thread, including one thrown while building the
        // modules below; this is the one hook that sees each of them, once.
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log.Fatal(e.ExceptionObject as Exception, "An error no module handled ended the app");

        var opener = new ScreenOpener(this);
        var files = AndroidFileSystem.Create();
        var repository = new SyncedRepository(ForComponent("Platform"));
        var deviceFolder = Path.Combine(FilesDir!.AbsolutePath, "device");

        // The phone always has a repository folder: the saved one, or "clone" until the user sets up sync, which makes a
        // folder of its own. Every store registers before selection, which loads them before Sync or any screen is built.
        var defaultFolder = Directory.CreateDirectory(Path.Combine(FilesDir.AbsolutePath, "clone")).FullName;

        var tasks = TaskStore.Create(
            files, new BitmapImageEncoder(ForComponent("App")), TimeProvider.System, deviceFolder, repository, ForComponent("Tasks"));
        var contacts = ContactStore.Create(files, repository, ForComponent("Contacts"));
        var repositories = SavedRepositorySelection.Create(
            files, repository.Select, Path.Combine(deviceFolder, "repository-folder.txt"), defaultFolder, ForComponent("App"));
        repositories.Load();
        var sync = SyncService.Create(
            repository, tasks.Synchronization, contacts.Files, files, KeystoreDeviceKeys.Create(ForComponent("Sync")), repositories,
            TimeProvider.System, deviceFolder, PhoneName(), periodicInterval: null, importsSiblingBranch: false, ForComponent("Sync"));

        var add = AddScreen.Create(tasks, contacts.Contacts, tasks.TagColors, TimeProvider.System, opener, ForComponent("Task editor"));
        var edit = EditScreen.Create(tasks, contacts.Contacts, tasks.TagColors, TimeProvider.System, opener, ForComponent("Task editor"));
        var configure = ConfigureScreen.Create(tasks.Settings,
            new OnOffSettingFile(files, Path.Combine(deviceFolder, "swipe-left-resolves.txt"),
                false, "Swipe direction's file", ForComponent("Configure")),
            sync, repository, tasks.Synchronization.Files, files, TimeProvider.System, FilesDir.AbsolutePath, opener, ForComponent("Configure"));
        // Each open of a description web view serves the folder the repository is in then, as the desktop's does.
        PageImages Images() => new(files, tasks.Synchronization.Files,
            [repository.Folder ?? throw new InvalidOperationException("No repository folder is selected.")], ForComponent("Task list"));
        var taskView = TaskViewScreen.Create(tasks, contacts.Contacts, tasks.TagOrder, tasks.TagColors,
            () => DescriptionWebView.ForDescription(this, Images()), () => DescriptionWebView.ForImage(this, Images()), new DefaultBrowser(this), add, edit, sync, configure.Show,
            TimeProvider.System, opener, ForComponent("Task list"));
        var topTasks = TopTasks.Create(tasks, contacts.Contacts, ForComponent("Task list"));
        AppEntry.Connect(taskView, add, configure, sync, topTasks, VersionName(), files, deviceFolder, ForComponent("Shell"));

        log.Information("The app started, version {Version}", VersionName());
    }

    // The name the user gave the phone, or its model when that's blank.
    private string PhoneName()
    {
        var name = Settings.Global.GetString(ContentResolver, Settings.Global.DeviceName);
        return string.IsNullOrWhiteSpace(name) ? Build.Model! : name;
    }

    private string VersionName()
    {
        var packages = PackageManager!;
        var info = OperatingSystem.IsAndroidVersionAtLeast(33)
            ? packages.GetPackageInfo(PackageName!, PackageManager.PackageInfoFlags.Of(0L))
            : packages.GetPackageInfo(PackageName!, 0);
        return info!.VersionName ?? throw new InvalidOperationException("Android gave the app no version name.");
    }
}
