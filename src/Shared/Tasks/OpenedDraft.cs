namespace Memoria.ToDo.Shared.Tasks;

/// <summary>The draft Add opens with, and the message to show, "" when there's none.</summary>
public readonly record struct OpenedDraft(TaskDraft Draft, string Message);
