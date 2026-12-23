using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Frends.As2.ValidateAndParsePayload.Definitions;
using Frends.As2.ValidateAndParsePayload.Helpers;
using nsoftware.async.IPWorksEDI;

namespace Frends.As2.ValidateAndParsePayload;

/// <summary>
/// Task class.
/// </summary>
public static class As2
{
    /// <summary>
    /// Task to validate an incoming AS2 message, extracts the EDI payload, and generates an MDN receipt.
    /// [Documentation](https://tasks.frends.com/tasks/frends-tasks/Frends-As2-ValidateAndParsePayload)
    /// </summary>
    /// <param name="input">Essential parameters.</param>
    /// <param name="connection">Connection parameters.</param>
    /// <param name="options">Additional parameters.</param>
    /// <param name="cancellationToken">A cancellation token provided by Frends Platform.</param>
    /// <returns>object {
    /// bool Success, string Payload, byte[] PayloadBytes, string As2From, string As2To, string MessageId, MdnData MdnReceipt, object Error { string Message, Exception AdditionalInfo } }</returns>
    public static async Task<Result> ValidateAndParsePayload(
        [PropertyTab] Input input,
        [PropertyTab] Connection connection,
        [PropertyTab] Options options,
        CancellationToken cancellationToken)
    {
        try
        {
            if (input.Body.Length == 0 || input.Headers.Count == 0)
                throw new ArgumentException("Input body or headers were empty.");
            using var as2 = NSoftware.Activation.NSoftware.ActivateAs2Receiver();
            var headersString = ConvertHeadersToString(input.Headers);
            as2.RequestHeadersString = headersString;
            using var ms = new MemoryStream(input.Body);
            await as2.SetRequestStream(ms, cancellationToken);
            if (connection.RequireSigned)
            {
                as2.SignerCert = new Certificate(connection.PartnerCertificatePath);
            }

            if (connection.RequireSigned || connection.RequireEncrypted)
            {
                as2.Certificate = new Certificate(
                    CertStoreTypes.cstAuto,
                    connection.OwnCertificatePath,
                    connection.OwnCertificatePassword,
                    "*");
            }

            await as2.ProcessRequest(cancellationToken);

            var isBinary = options.PayloadType == PayloadType.Binary;

            return new Result
            {
                Success = true,
                As2From = as2.AS2From,
                As2To = as2.AS2To,
                MessageId = as2.MessageId,
                Payload = isBinary ? string.Empty : as2.EDIData?.Data ?? string.Empty,
                PayloadBytes = isBinary ? as2.EDIData?.DataB ?? [] : [],
                MdnReceipt = new MdnData
                {
                    Headers = as2.MDNReceipt.Headers,
                    Message = as2.MDNReceipt.Message,
                    Content = as2.MDNReceipt.Content,
                    MicValue = as2.MDNReceipt.MICValue,
                },
            };
        }
        catch (Exception e)
        {
            return ErrorHandler.Handle(e, options.ThrowErrorOnFailure, options.ErrorMessageOnFailure);
        }
    }

    private static string ConvertHeadersToString(Dictionary<string, string> headers)
    {
        var sb = new StringBuilder();
        foreach (var kvp in headers)
        {
            sb.Append($"{kvp.Key}: {kvp.Value}\r\n");
        }

        return sb.ToString();
    }
}
