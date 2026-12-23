using System;
using System.ComponentModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Frends.As2.SendMessage.Definitions;
using Frends.As2.SendMessage.Helpers;
using nsoftware.async.IPWorksEDI;

namespace Frends.As2.SendMessage;

/// <summary>
/// Task class
/// </summary>
public static class As2
{
    /// <summary>
    /// As2 SendMessage task sends a message to an AS2 server using the provided parameters
    /// [Documentation](https://tasks.frends.com/tasks/frends-tasks/Frends-As2-SendMessage)
    /// </summary>
    /// <param name="input">Essential parameters.</param>
    /// <param name="connection">Connection parameters.</param>
    /// <param name="options">Additional parameters.</param>
    /// <param name="cancellationToken">A cancellation token provided by Frends Platform.</param>
    /// <returns>object { bool Success, string PartnerResponse, string MessageId, bool IsMdnPending, string MdnStatus, string MdnMessage, string MdnIntegrityCheck, object Error { string Message, Exception AdditionalInfo } }</returns>
    public static async Task<Result> SendMessage(
        [PropertyTab] Input input,
        [PropertyTab] Connection connection,
        [PropertyTab] Options options,
        CancellationToken cancellationToken)
    {
        try
        {
            if (options.MdnMode == MdnMode.Async && string.IsNullOrWhiteSpace(options.AsyncMdnUrl))
            {
                throw new ArgumentException("AsyncMdnUrl must be provided when MdnMode is set to Async");
            }

            using var as2 = NSoftware.Activation.NSoftware.ActivateAs2Sender();
            as2.AS2From = input.SenderAs2Id;
            as2.AS2To = input.ReceiverAs2Id;

            if (input.AdditionalHeaders != null)
            {
                foreach (var header in input.AdditionalHeaders)
                {
                    if (string.IsNullOrWhiteSpace(header?.Name))
                        continue;

                    if (header.Name.Equals("AS2-From", StringComparison.OrdinalIgnoreCase) ||
                        header.Name.Equals("AS2-To", StringComparison.OrdinalIgnoreCase) ||
                        header.Name.Equals("Message-ID", StringComparison.OrdinalIgnoreCase) ||
                        header.Name.Equals("Subject", StringComparison.OrdinalIgnoreCase))
                        continue;

                    await as2.SetRequestHeader(header.Name, header.Value, cancellationToken);
                }
            }

            as2.Subject = input.Subject;
            as2.URL = connection.As2EndpointUrl;

            var uri = new Uri(connection.As2EndpointUrl);
            as2.MessageId = $"<{Guid.NewGuid()}@{uri.Host}>";
            ConfigureServerCertificateValidation(as2, options);

            if (options.MdnMode == MdnMode.Async)
            {
                as2.MDNDeliveryOption = options.AsyncMdnUrl;
            }

            as2.MDNTo = connection.MdnReceiver;

            if (connection.EncryptMessage ||
                (connection.SignMessage && !string.IsNullOrWhiteSpace(connection.ReceiverCertificatePath)))
            {
                as2.RecipientCerts.Add(new Certificate(connection.ReceiverCertificatePath));
            }

            if (connection.SignMessage)
            {
                var password = connection.SenderCertificatePassword;
                as2.SigningCert =
                    new Certificate(CertStoreTypes.cstAuto, connection.SenderCertificatePath, password, "*");
            }

            if (!connection.SignMessage || string.IsNullOrWhiteSpace(connection.ReceiverCertificatePath))
            {
                as2.MDNOptions = string.Empty;
            }

            as2.EncryptionAlgorithm = connection.EncryptMessage
                ? ToIpWorksAlgorithm(connection.EncryptionAlgorithm)
                : string.Empty;

            as2.EDIData = new EDIData();
            as2.EDIData.EDIType = connection.ContentTypeHeader;

            if (input.FileType == FileType.Binary)
                as2.EDIData.DataB = await File.ReadAllBytesAsync(input.MessageFilePath, cancellationToken);
            else
                as2.EDIData.Data = await File.ReadAllTextAsync(input.MessageFilePath, cancellationToken);

            as2.LogDirectory = "logs";

            await as2.Post(cancellationToken);

            var mdn = as2.MDNReceipt;

            var result = new Result
            {
                Success = true,
                PartnerResponse = mdn.Content,
                MessageId = as2.MessageId,
                IsMdnPending = options.MdnMode == MdnMode.Async,
                MdnStatus = options.MdnMode == MdnMode.Async
                    ? "Async MDN requested - MDN will be sent to: " + options.AsyncMdnUrl
                    : MdnStatusParser.GetDisposition(mdn.MDN),
                MdnMessage = options.MdnMode == MdnMode.Async ? "MDN delivery pending" : mdn.Message,
                MdnIntegrityCheck = options.MdnMode == MdnMode.Async ? null : mdn.MICValue,
                Error = null,
            };

            return result;
        }
        catch (Exception ex)
        {
            return ex.Handle(options);
        }
    }

    private static string ToIpWorksAlgorithm(EncryptionAlgorithm algorithm) => algorithm switch
    {
        EncryptionAlgorithm.AesCbc256 => "AESCBC256",
        EncryptionAlgorithm.AesCbc192 => "AESCBC192",
        EncryptionAlgorithm.AesCbc128 => "AESCBC128",
        EncryptionAlgorithm.TripleDes => "3DES",
        EncryptionAlgorithm.Des => "DES",
        EncryptionAlgorithm.AesGcm256 => "AESGCM256",
        EncryptionAlgorithm.AesGcm192 => "AESGCM192",
        EncryptionAlgorithm.AesGcm128 => "AESGCM128",
        _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm, "Unsupported encryption algorithm."),
    };

    private static void ConfigureServerCertificateValidation(AS2Sender as2, Options options)
    {
        if (options.AllowInvalidCertificate)
        {
            as2.OnSSLServerAuthentication += (_, e) => e.Accept = true;

            return;
        }

        if (string.IsNullOrWhiteSpace(options.TrustedCertificateBase64)) return;

        byte[] trustedCertificateBytes;

        try
        {
            trustedCertificateBytes = Convert.FromBase64String(options.TrustedCertificateBase64);
        }
        catch (FormatException ex)
        {
            throw new ArgumentException("TrustedCertificateBase64 is not a valid base64-encoded string.", ex);
        }

        as2.SSLAcceptServerCert = new Certificate(trustedCertificateBytes);
    }
}
