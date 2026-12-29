namespace Frends.As2.SendMessage.Definitions;

/// <summary>
/// Algorithm used to encrypt the message.
/// </summary>
public enum EncryptionAlgorithm
{
    /// <summary>
    /// AES with a 256-bit key in CBC mode. This is the default.
    /// </summary>
    AesCbc256,

    /// <summary>
    /// AES with a 192-bit key in CBC mode.
    /// </summary>
    AesCbc192,

    /// <summary>
    /// AES with a 128-bit key in CBC mode.
    /// </summary>
    AesCbc128,

    /// <summary>
    /// Triple DES.
    /// </summary>
    TripleDes,

    /// <summary>
    /// DES. Legacy algorithm, use only for interoperability with old partners.
    /// </summary>
    Des,

    /// <summary>
    /// AES with a 256-bit key in GCM mode.
    /// </summary>
    AesGcm256,

    /// <summary>
    /// AES with a 192-bit key in GCM mode.
    /// </summary>
    AesGcm192,

    /// <summary>
    /// AES with a 128-bit key in GCM mode.
    /// </summary>
    AesGcm128,
}
