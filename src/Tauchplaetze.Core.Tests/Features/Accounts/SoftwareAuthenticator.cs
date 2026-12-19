using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Tauchplaetze.Core.Tests.Features.Accounts;

/// <summary>Browser und Authenticator im Speicher: ein echter ES256-Schlüssel, Antworten im Format von WebAuthn ohne Attestation.</summary>
internal sealed class SoftwareAuthenticator(string origin)
{
    private const byte UserPresent = 0x01;

    private const byte Verified = 0x04;

    private const byte HasCredential = 0x40;

    private readonly ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    private readonly byte[] credentialId = RandomNumberGenerator.GetBytes(32);

    private string userHandle = "";

    private uint signCount;

    public string Origin { get; set; } = origin;

    /// <summary>Fingerabdruck, Gesicht oder PIN geprüft.</summary>
    public bool UserVerified { get; set; } = true;

    private byte Flags => (byte)(UserVerified ? UserPresent | Verified : UserPresent);

    public string Create(string optionsJson)
    {
        using var options = JsonDocument.Parse(optionsJson);
        userHandle = options.RootElement.GetProperty("user").GetProperty("id").GetString()!;
        var rpId = options.RootElement.GetProperty("rp").GetProperty("id").GetString()!;
        byte[] authenticatorData =
        [
            .. AuthenticatorData(rpId, (byte)(Flags | HasCredential)),
            .. new byte[16],
            0, (byte)credentialId.Length, .. credentialId,
            .. PublicKey(),
        ];
        byte[] attestation = [0xA3, .. Text("fmt"), .. Text("none"), .. Text("attStmt"), 0xA0, .. Text("authData"), .. Bytes(authenticatorData)];
        return Credential(new
        {
            clientDataJSON = Base64Url.EncodeToString(ClientData("webauthn.create", options)),
            attestationObject = Base64Url.EncodeToString(attestation),
            transports = new[] { "internal" },
        });
    }

    public string Get(string optionsJson)
    {
        using var options = JsonDocument.Parse(optionsJson);
        signCount++;
        var authenticatorData = AuthenticatorData(options.RootElement.GetProperty("rpId").GetString()!, Flags);
        var clientData = ClientData("webauthn.get", options);
        var signature = key.SignData([.. authenticatorData, .. SHA256.HashData(clientData)], HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        return Credential(new
        {
            clientDataJSON = Base64Url.EncodeToString(clientData),
            authenticatorData = Base64Url.EncodeToString(authenticatorData),
            signature = Base64Url.EncodeToString(signature),
            userHandle,
        });
    }

    private string Credential(object response)
    {
        var id = Base64Url.EncodeToString(credentialId);
        return JsonSerializer.Serialize(new { id, rawId = id, type = "public-key", clientExtensionResults = new { }, response });
    }

    private byte[] ClientData(string type, JsonDocument options) => JsonSerializer.SerializeToUtf8Bytes(new
    {
        type,
        challenge = options.RootElement.GetProperty("challenge").GetString(),
        origin = Origin,
        crossOrigin = false,
    });

    private byte[] AuthenticatorData(string rpId, byte flags)
    {
        var counter = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(counter, signCount);
        return [.. SHA256.HashData(Encoding.UTF8.GetBytes(rpId)), flags, .. counter];
    }

    /// <summary>COSE: Typ EC2, ES256, P-256, x und y.</summary>
    private byte[] PublicKey()
    {
        var point = key.ExportParameters(false).Q;
        return [0xA5, 0x01, 0x02, 0x03, 0x26, 0x20, 0x01, 0x21, .. Bytes(point.X!), 0x22, .. Bytes(point.Y!)];
    }

    private static byte[] Text(string value) => [(byte)(0x60 + value.Length), .. Encoding.ASCII.GetBytes(value)];

    private static byte[] Bytes(byte[] value) => [0x58, checked((byte)value.Length), .. value];
}
