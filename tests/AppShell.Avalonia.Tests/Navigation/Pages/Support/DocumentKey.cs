namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

internal readonly record struct DocumentKey
{
    internal DocumentKey(int accountId, int documentId)
    {
        AccountId = accountId;
        DocumentId = documentId;
    }

    internal int AccountId { get; }
    internal int DocumentId { get; }
}
