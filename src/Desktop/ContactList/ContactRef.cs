namespace Memoria.ToDo.Desktop.ContactList;

/// <summary>A contact's place: its group's file name and its alias.</summary>
internal sealed record ContactRef(string GroupName, string Alias);
