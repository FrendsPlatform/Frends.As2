namespace Frends.As2.SendMessage.Definitions;

/// <summary>
/// Specifies how the message file is read before it is sent.
/// </summary>
public enum FileType
{
    /// <summary>
    /// The file is read as text.
    /// </summary>
    PlainText,

    /// <summary>
    /// The file is read as raw bytes and sent without any modification.
    /// </summary>
    Binary,
}
