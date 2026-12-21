namespace PbzSaveCrypto;

public sealed class SaveFormatException : Exception
{
    public string Title { get; }
    public SaveFormatException(string title, string message) : base(message) { Title = title; }
}
