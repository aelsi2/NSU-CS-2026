using System;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using IotSystem.Protocol;

namespace IotSystem.Client.Model;

public class ConnectionFactory : IConnectionFactory, IDisposable
{
    private readonly string _hostName;
    private readonly ushort _port;

    private readonly SslClientAuthenticationOptions _authenticationOptions;

    public ConnectionFactory(string hostName, ushort port,
        X509Certificate2 clientCertificate, X509Certificate2 serverCaCertificate)
    {
        _hostName = hostName;
        _port = port;
        _authenticationOptions = new SslClientAuthenticationOptions
        {
            ClientCertificates = new X509Certificate2Collection(clientCertificate),
            CertificateChainPolicy = new X509ChainPolicy
            {
                TrustMode = X509ChainTrustMode.CustomRootTrust,
                CustomTrustStore = { serverCaCertificate },
                RevocationMode = X509RevocationMode.NoCheck
            },
            RemoteCertificateValidationCallback = (_, _, _, sslPolicyErrors) =>
                sslPolicyErrors is SslPolicyErrors.None or SslPolicyErrors.RemoteCertificateNameMismatch
        };
    }

    public async Task<Connection> CreateAsync(CancellationToken cancellationToken = default)
    {
        TcpClient? tcpClient = new TcpClient();
        SslStream? sslStream = null;
        try
        {
            await tcpClient.ConnectAsync(_hostName, _port, cancellationToken);
            sslStream = new SslStream(tcpClient.GetStream(), leaveInnerStreamOpen: false);
            await sslStream.AuthenticateAsClientAsync(_authenticationOptions, cancellationToken);
            return new Connection(sslStream);
        }
        catch
        {
            if (sslStream != null)
            {
                await sslStream.DisposeAsync();
            }

            tcpClient?.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        // TODO release managed resources here
    }
}