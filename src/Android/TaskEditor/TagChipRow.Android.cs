using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Views;
using Android.Widget;
using Google.Android.Material.Chip;

namespace Memoria.ToDo.Android.TaskEditor;

public interface ITagChipRow
{
    View View { get; }
    void Show(IReadOnlyList<TagChip> chips);
    event EventHandler<string>? Tapped;
}

public static class TagChipRow
{
    public static ITagChipRow Create(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return new NativeTagChipRow(context);
    }
}

internal sealed class NativeTagChipRow : ITagChipRow
{
    private readonly Context _context;
    private readonly ChipGroup _group;
    private IReadOnlyList<TagChip> _shown = [];

    public NativeTagChipRow(Context context)
    {
        _context = context;
        _group = new ChipGroup(context);
        _group.SingleLine = true;
        var scroll = new HorizontalScrollView(context) { HorizontalScrollBarEnabled = false };
        scroll.AddView(_group);
        View = scroll;
    }

    public View View { get; }
    public event EventHandler<string>? Tapped;

    public void Show(IReadOnlyList<TagChip> chips)
    {
        ArgumentNullException.ThrowIfNull(chips);
        if (_shown.SequenceEqual(chips))
        {
            return;
        }

        var dark = (_context.Resources!.Configuration!.UiMode & UiMode.NightMask) == UiMode.NightYes;
        var prepared = chips.Select(tag =>
        {
            ArgumentNullException.ThrowIfNull(tag);
            ArgumentException.ThrowIfNullOrWhiteSpace(tag.Tag);
            ArgumentNullException.ThrowIfNull(tag.Color);
            var fill = dark ? tag.Color.Dark : tag.Color.Light;
            ArgumentNullException.ThrowIfNull(fill);
            return (Tag: tag, Background: Color.ParseColor(fill.Background), Text: Color.ParseColor(fill.Text));
        }).ToArray();

        _shown = [.. prepared.Select(chip => chip.Tag)];
        _group.RemoveAllViews();
        foreach (var (tag, background, text) in prepared)
        {
            var chip = new Chip(_context)
            {
                Text = tag.Tag,
                Checkable = true,
                Checked = tag.IsChecked,
                Enabled = tag.IsEnabled,
                ChipBackgroundColor = ColorStateList.ValueOf(background),
                CheckedIconTint = ColorStateList.ValueOf(text),
                Alpha = tag.IsChecked ? 1f : 0.65f,
            };
            chip.SetTextColor(text);
            chip.Click += (_, _) => Tapped?.Invoke(this, tag.Tag);
            _group.AddView(chip);
        }
    }
}
