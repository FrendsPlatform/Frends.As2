namespace Frends.As2.ValidateAndParsePayload.Definitions;

/// <summary>
/// Specifies how the extracted payload is returned.
/// </summary>
public enum PayloadType
{
    /// <summary>
    /// The payload is returned as text in Result.Payload. Binary content will be corrupted.
    /// </summary>
    Text,

    /// <summary>
    /// The payload is returned as raw bytes in Result.PayloadBytes.
    /// </summary>
    Binary,
}
