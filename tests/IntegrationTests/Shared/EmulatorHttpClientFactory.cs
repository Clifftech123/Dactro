using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using Amazon.Runtime;

namespace Dactro.Testing;

/// <summary>
/// Gives the AWS SDK an <see cref="HttpClient"/> that trusts the certificate authority the emulator created, and
/// nothing else.
/// </summary>
internal sealed class EmulatorHttpClientFactory(string certificateAuthorityFile) : HttpClientFactory
{
    private readonly X509Certificate2 _authority = X509CertificateLoader.LoadCertificateFromFile(certificateAuthorityFile);

    public override HttpClient CreateHttpClient(IClientConfig clientConfig) => CreateHttpClient();

    /// <summary>Creates an <see cref="HttpClient"/> that trusts only the emulator's certificate authority.</summary>
    internal HttpClient CreateHttpClient() =>
        new(new SocketsHttpHandler
        {
            SslOptions = new SslClientAuthenticationOptions { RemoteCertificateValidationCallback = IsTrusted },
        });

    // The emulator's certificate must chain to its own authority and match the host name; no other error is accepted.
    private bool IsTrusted(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors)
    {
        if (certificate is null || (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) != 0)
            return false;

        using var custom = new X509Chain();
        custom.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        custom.ChainPolicy.CustomTrustStore.Add(_authority);
        custom.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return custom.Build(new X509Certificate2(certificate));
    }
}
