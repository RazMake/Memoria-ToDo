using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Testing;
using Serilog.Core;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests.AddWindow;

using AddWindow = Memoria.ToDo.Desktop.TaskEditor.AddWindow;

/// <summary>What <see cref="AddWindow.Create"/> and the editors require: every part, the platform's Close window keys and Save keys included.</summary>
[Unit]
public class AddWindowCreateTests
{
    [Fact]
    public void Rejects_missing_Close_window_keys()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => AddWindow.Create(
            services.Tasks, services.TagColors, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, null!, services.Updates, services.SaveKeys, services.MessageBox, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("closeWindowKeys", failure.ParamName);
    }

    [Fact]
    public void Rejects_a_missing_message_box()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => AddWindow.Create(
            services.Tasks, services.TagColors, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, services.CloseWindowKeys, services.Updates, services.SaveKeys, null!, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("messageBox", failure.ParamName);
    }

    [Fact]
    public void Rejects_a_missing_hover_card_mode()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => AddWindow.Create(
            services.Tasks, services.TagColors, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, services.CloseWindowKeys, services.Updates, services.SaveKeys, services.MessageBox, services.Pointer, null!, Logger.None));

        Assert.Equal("mode", failure.ParamName);
    }

    [WpfFact]
    public void The_Title_editor_rejects_a_missing_hover_card_mode()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new TitleEditor(
            services.Tasks, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.SaveKeys, services.Pointer, null!, Logger.None));

        Assert.Equal("mode", failure.ParamName);
    }

    [Fact]
    public void Rejects_a_missing_update_status()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => AddWindow.Create(
            services.Tasks, services.TagColors, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, services.CloseWindowKeys, null!, services.SaveKeys, services.MessageBox, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("updates", failure.ParamName);
    }

    [Fact]
    public void Rejects_missing_Save_keys()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => AddWindow.Create(
            services.Tasks, services.TagColors, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, services.CloseWindowKeys, services.Updates, null!, services.MessageBox, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("saveKeys", failure.ParamName);
    }

    [Fact]
    public void Rejects_a_missing_logger()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => AddWindow.Create(
            services.Tasks, services.TagColors, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, services.CloseWindowKeys, services.Updates, services.SaveKeys, services.MessageBox, services.Pointer, services.Mode, null!));

        Assert.Equal("logger", failure.ParamName);
    }

    [Fact]
    public void The_editor_rejects_missing_Save_keys()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new TaskEditorControl(
            services.Tasks, services.TagColors, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, null!, services.Pointer, services.Mode, Serilog.Core.Logger.None));

        Assert.Equal("saveKeys", failure.ParamName);
    }

    [Fact]
    public void The_Add_window_rejects_missing_contacts()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => AddWindow.Create(
            services.Tasks, services.TagColors, null!, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, services.CloseWindowKeys, services.Updates, services.SaveKeys, services.MessageBox, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("contacts", failure.ParamName);
    }

    [Fact]
    public void The_editor_rejects_missing_contacts()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new TaskEditorControl(
            services.Tasks, services.TagColors, null!, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles,
            services.Files, services.SaveKeys, services.Pointer, services.Mode, Serilog.Core.Logger.None));

        Assert.Equal("contacts", failure.ParamName);
    }

    [Fact]
    public void The_Title_editor_rejects_missing_contacts()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new TitleEditor(
            services.Tasks, null!, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.SaveKeys, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("contacts", failure.ParamName);
    }

    [Fact]
    public void The_Description_editor_rejects_missing_contacts()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new DescriptionEditor(
            services.Tasks, null!, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles, services.Files,
            services.SaveKeys, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("contacts", failure.ParamName);
    }

    [Fact]
    public void The_Title_editor_rejects_missing_Save_keys()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new TitleEditor(
            services.Tasks, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, null!, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("saveKeys", failure.ParamName);
    }

    [Fact]
    public void The_Description_editor_rejects_missing_Save_keys()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new DescriptionEditor(
            services.Tasks, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles, services.Files, null!, services.Pointer, services.Mode, Logger.None));

        Assert.Equal("saveKeys", failure.ParamName);
    }

    [Fact]
    public void Creating_the_TitleEditor_without_a_logger_is_refused()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new TitleEditor(
            services.Tasks, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.SaveKeys, services.Pointer, services.Mode, null!));

        Assert.Equal("logger", failure.ParamName);
    }

    [Fact]
    public void Creating_the_DescriptionEditor_without_a_logger_is_refused()
    {
        var services = new EditorServices();

        var failure = Assert.Throws<ArgumentNullException>(() => new DescriptionEditor(
            services.Tasks, services.Contacts, Palette.Colors, services.Theme, services.Time, services.Clipboard, services.ImageFiles, services.Files,
            services.SaveKeys, services.Pointer, services.Mode, null!));

        Assert.Equal("logger", failure.ParamName);
    }
}
