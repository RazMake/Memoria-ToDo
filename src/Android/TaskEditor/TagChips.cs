using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// The tag chips of Add: the five most-used tags, then the checked tags outside them, and the order the tags were checked in.
/// A chip never moves when it's checked or cleared; an extra chip goes when it's cleared.
/// </summary>
internal sealed class TagChips(ITasks tasks, ITagColors colors, ILogger logger)
{
    private const int TopCount = 5;

    private List<string> _top = [];
    private List<string> _checked = [];

    /// <summary>The tags in the order they were checked, which is the order the task keeps them in.</summary>
    public IReadOnlyList<string> Checked => _checked;

    public bool CanAdd => _checked.Count < TagName.MaxPerTask;

    /// <summary>Starts over with these checked tags and the five most-used tags in use now.</summary>
    public void Reset(IReadOnlyList<string> checkedTags)
    {
        _top = [.. tasks.TagsInUse().Take(TopCount).Select(use => use.Tag)];
        _checked = [.. checkedTags];
    }

    public IReadOnlyList<TagChip> Chips() =>
    [
        .. _top.Concat(_checked.Where(tag => !_top.Contains(tag))).Select(tag =>
        {
            var isChecked = _checked.Contains(tag);
            return new TagChip(tag, isChecked, isChecked || CanAdd, ColorOf(tag));
        }),
    ];

    /// <exception cref="ArgumentException">No chip shows this tag.</exception>
    public void Toggle(string tag)
    {
        if (_checked.Remove(tag))
        {
            logger.Debug("Add cleared the tag chip {Tag}, {Count} tags left", tag, _checked.Count);
            return;
        }

        if (!_top.Contains(tag))
        {
            throw new ArgumentException($"No chip shows the tag '{tag}'.", nameof(tag));
        }

        if (!CanAdd)
        {
            logger.Debug("Add ignored the tag chip {Tag}: the task already has {Limit} tags", tag, TagName.MaxPerTask);
            return;
        }

        _checked.Add(tag);
        logger.Debug("Add checked the tag chip {Tag}, {Count} tags now", tag, _checked.Count);
    }

    /// <summary>Checks the typed tag, normalized, at the end. Adds nothing for text that normalizes to nothing, or at the limit.</summary>
    public void Add(string typed)
    {
        var tag = TagName.Normalize(typed);
        if (tag.Length == 0)
        {
            logger.Debug("Add rejected the typed tag: it normalizes to nothing");
            return;
        }

        if (_checked.Contains(tag))
        {
            logger.Debug("Add ignored the typed tag {Tag}: it is already checked", tag);
            return;
        }

        if (!CanAdd)
        {
            logger.Debug("Add ignored the typed tag {Tag}: the task already has {Limit} tags", tag, TagName.MaxPerTask);
            return;
        }

        _checked = [.. tasks.WithTag(_checked, typed)];
        logger.Debug("Add checked the typed tag {Tag}, {Count} tags now", tag, _checked.Count);
    }

    private TagColor ColorOf(string tag) => TagColors.ForTag(tag, colors.ColorOf(tag));
}
