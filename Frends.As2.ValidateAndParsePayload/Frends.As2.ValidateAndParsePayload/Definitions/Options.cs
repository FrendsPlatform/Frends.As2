using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Frends.As2.ValidateAndParsePayload.Definitions;

/// <summary>
/// Additional parameters.
/// </summary>
public class Options
{
    /// <summary>
    /// Defines how the payload is returned: as text in Payload or as raw bytes in PayloadBytes.
    /// Only one of them is filled. Use Binary for files such as images, archives or PDFs.
    /// </summary>
    /// <example>Text</example>
    [DefaultValue(PayloadType.Text)]
    public PayloadType PayloadType { get; set; } = PayloadType.Text;

    /// <summary>
    /// Whether to throw an error on failure.
    /// </summary>
    /// <example>false</example>
    [DefaultValue(true)]
    public bool ThrowErrorOnFailure { get; set; } = true;

    /// <summary>
    /// Overrides the error message on failure.
    /// </summary>
    /// <example>Custom error message</example>
    [DisplayFormat(DataFormatString = "Text")]
    [DefaultValue("")]
    public string ErrorMessageOnFailure { get; set; }
}
