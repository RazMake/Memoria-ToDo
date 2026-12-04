using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Shared.Contacts;

internal sealed partial class ContactService
{
    public void Save(string groupName, Contact contact)
    {
        ArgumentNullException.ThrowIfNull(groupName);
        ArgumentNullException.ThrowIfNull(contact);
        Save(groupName, contact.Alias, _ => contact);
    }

    public void Save(string groupName, string alias, Func<Contact?, Contact> change)
    {
        ArgumentNullException.ThrowIfNull(groupName);
        ArgumentNullException.ThrowIfNull(alias);
        ArgumentNullException.ThrowIfNull(change);
        Contact? saved = null;
        Change(
            current =>
            {
                var group = WritableGroup(current, groupName);
                saved = change(MemberWithAlias(group, alias)?.Contact) ?? throw new ArgumentException("The change returned no contact.", nameof(change));
                if (!string.Equals(saved.Alias, alias, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("A change cannot replace the contact's alias.", nameof(change));
                return [SaveInto(current, group, saved)];
            },
            written => logger.Information("Saved contact {ContactAlias} {ContactName} in {GroupFile}", saved!.Alias, saved.FullName, GroupFileOf(written[0])),
            () => saved);
    }

    public void Delete(string groupName, string alias)
    {
        ArgumentNullException.ThrowIfNull(groupName);
        ArgumentNullException.ThrowIfNull(alias);
        Contact? deleted = null;
        Change(
            current =>
            {
                if (GroupNames.IsMe(groupName))
                    throw new ArgumentException("The user's own contact can't be deleted.", nameof(groupName));
                var group = WritableGroup(current, groupName);
                var member = MemberWithAlias(group, alias) ?? throw new ArgumentException($"The group has no contact '{alias}'.", nameof(alias));
                deleted = member.Contact;
                return [group.WithMembers(group.Members.Where(other => !ReferenceEquals(other, member)))];
            },
            written => logger.Information("Deleted contact {ContactAlias} {ContactName} from {GroupFile}", deleted!.Alias, deleted.FullName, GroupFileOf(written[0])));
    }

    public void MoveGroup(string groupName, string? previousGroup, string? nextGroup)
    {
        ArgumentNullException.ThrowIfNull(groupName);
        Change(current => GroupOrder.Plan(current, groupName, previousGroup, nextGroup), _ =>
            logger.Information("Moved the group in {GroupFile}", ContactLayout.GroupRelativePath(groupName)));
    }

    public void MoveTemplateFirst(string template)
    {
        ArgumentNullException.ThrowIfNull(template);
        var (wrote, listChanged) = repository.LockedChange(clone => MoveTemplateFirstIn(clone ?? throw new NoRepositoryFolderException(), template));
        if (wrote)
            Announce(null, null);
        else if (listChanged)
            Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Moves the template first in the file as it is on disk now. Returns whether it wrote, and, when it didn't, whether the list
    /// changed to the file as read. Call inside the repository lock.
    /// </summary>
    private (bool Wrote, bool ListChanged) MoveTemplateFirstIn(string root, string template)
    {
        const string path = ContactLayout.TemplatesRelativePath;
        if (snapshot.Skipped.Any(file => file.RelativePath == path))
            return NothingToMove(template, "the latest load skipped the file", null);
        var load = folder.ReadTemplates(root);
        if (load.Require() is not { } file)
            return NothingToMove(template, load.Present ? "the file is empty" : "the file is missing", TemplatesFileFormat.Default);
        var at = file.Templates.ToList().IndexOf(template);
        if (at <= 0)
            return NothingToMove(template, at < 0 ? "the file doesn't list the template" : "the template is already first", file.Templates);

        var moved = file.WithFirst(at);
        folder.WriteTemplates(root, moved);
        snapshot = snapshot.WithTemplates(moved.Templates);
        logger.Information("Moved the mention template {Template} first in {TemplatesFile}, from place {OldPlace}", template, path, at + 1);
        return (true, false);
    }

    /// <summary>Logs why nothing moved, then keeps <paramref name="read"/> (null: leave the list) as the list.</summary>
    private (bool Wrote, bool ListChanged) NothingToMove(string template, string reason, IReadOnlyList<string>? read)
    {
        logger.Debug("Left the mention template {Template} where it is in {TemplatesFile}: {Reason}", template, ContactLayout.TemplatesRelativePath, reason);
        if (read is null || snapshot.Templates.SequenceEqual(read))
            return (false, false);
        snapshot = snapshot.WithTemplates(read);
        return (false, true);
    }

    private static string GroupFileOf(GroupFile group) => ContactLayout.GroupRelativePath(group.Name);

    /// <summary>
    /// Writes the group files the plan names, one by one, under the lock, then announces what was written outside it.
    /// A write that fails partway still publishes the files already written. Then Changed is raised and the local save reported,
    /// each even when the other fails. When only they fail, <see cref="NoticeFailedException{T}"/> holds their failures, in that order,
    /// and <paramref name="savedContact"/>'s contact (null: the change saves none). When the write failed too, an
    /// <see cref="AggregateException"/> holds the write's failure first, then Changed's, then the report's.
    /// <paramref name="logWritten"/> logs the operation under the lock once files were written, given the files written, so it is logged even when a notice then fails.
    /// </summary>
    private void Change(Func<ContactSnapshot, IReadOnlyList<GroupFile>> plan, Action<IReadOnlyList<GroupFile>> logWritten, Func<Contact?>? savedContact = null)
    {
        var (wrote, writeFailure) = repository.LockedChange(clone =>
        {
            var root = clone ?? throw new NoRepositoryFolderException();
            var written = new List<GroupFile>();
            Exception? failed = null;
            try
            {
                foreach (var group in plan(snapshot))
                {
                    folder.Write(root, group);
                    written.Add(group);
                }
            }
            catch (Exception e) when (written.Count > 0)
            {
                failed = e;
            }

            if (written.Count > 0)
            {
                snapshot = snapshot.With(written);
                if (failed is null)
                    logWritten(written);
            }

            return (written.Count > 0, failed);
        });
        if (wrote)
            Announce(writeFailure, savedContact?.Invoke());
    }

    /// <summary>
    /// Raises Changed, then reports the local save, each even when the other fails. Throws what failed, in order: <paramref name="writeFailure"/>'s,
    /// Changed's, the report's, as an <see cref="AggregateException"/> or the one failure. Without a write failure, it throws
    /// <see cref="NoticeFailedException{T}"/> with <paramref name="saved"/> instead, for even one failure.
    /// </summary>
    private void Announce(Exception? writeFailure, Contact? saved)
    {
        var failures = new FailureList();
        if (writeFailure is not null)
            failures.Add(writeFailure);
        failures.Attempt(() => Changed?.Invoke(this, EventArgs.Empty));
        failures.Attempt(repository.ReportLocalSave);
        if (writeFailure is null)
            failures.ThrowIfAnyAfterSave(saved);
        else
            failures.ThrowIfAny();
    }

    private static GroupFile SaveInto(ContactSnapshot current, GroupFile group, Contact contact)
    {
        if (ContactRules.Problem(contact) is { } problem)
            throw new ArgumentException(problem, nameof(contact));
        var existing = MemberWithAlias(group, contact.Alias);
        if (existing is null && group.IsMe)
            throw new ArgumentException("The user's own contact can't be added or get a new alias.", nameof(contact));
        CheckNames(current, existing?.Contact, contact);
        CheckKeys(current, existing?.Contact, contact);
        return group.WithMembers(existing is null
            ? group.Members.Append(StoredContact.Of(contact))
            : group.Members.Select(member => ReferenceEquals(member, existing) ? member.With(contact) : member));
    }

    private static GroupFile WritableGroup(ContactSnapshot current, string groupName)
    {
        current.ThrowIfSkipped(groupName);
        return current.GroupNamed(groupName) ?? throw new ArgumentException($"There is no group '{groupName}'.", nameof(groupName));
    }

    private static StoredContact? MemberWithAlias(GroupFile group, string alias) =>
        group.Members.FirstOrDefault(member => member.Contact.Alias.Equals(alias, StringComparison.OrdinalIgnoreCase));

    /// <summary>A name another contact holds is refused, unless the contact being replaced held it already.</summary>
    private static void CheckNames(ContactSnapshot current, Contact? old, Contact contact)
    {
        if (old is null && current.Names.IsHeldByAnother(contact.Alias, null))
            throw new ArgumentException($"Another contact holds the alias '{contact.Alias}'.", nameof(contact));
    }

    /// <summary>A key must be one its data type lists, unless the contact being replaced held it already.</summary>
    private static void CheckKeys(ContactSnapshot current, Contact? old, Contact contact)
    {
        foreach (var field in KeyFields.All)
        {
            if (field.KeyOf(contact) is not { Length: > 0 } key || key == (old is null ? null : field.KeyOf(old)))
                continue;
            var listed = current.DataTypes.Any(type => type.KeyField == field.Field
                && type.Entries.Any(entry => entry.Id.Equals(key, StringComparison.OrdinalIgnoreCase)));
            if (!listed)
                throw new ArgumentException($"'{key}' isn't listed for '{field.Field}'.", nameof(contact));
        }
    }
}
