using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using IotSystem.Protocol;

namespace IotSystem.WebServer;

public class Server : IDisposable
{
    private readonly TcpListener _tcpListener;
    private readonly X509Certificate2 _serverCertificate;
    private readonly X509Certificate2 _clientCaCertificate;

    private readonly SslServerAuthenticationOptions _authenticationOptions;

    public Server(TcpListener tcpListener, X509Certificate2 serverCertificate, X509Certificate2 clientCaCertificate)
    {
        _tcpListener = tcpListener;
        _serverCertificate = serverCertificate;
        _clientCaCertificate = clientCaCertificate;
        _authenticationOptions = new SslServerAuthenticationOptions
        {
            ServerCertificate = _serverCertificate,
            ClientCertificateRequired = true,
            RemoteCertificateValidationCallback = ValidateAgainstCustomCa,
        };
    }

    private bool ValidateAgainstCustomCa(object sender, X509Certificate? certificate, X509Chain? clientChain,
        SslPolicyErrors sslPolicyErrors)
    {
        if (certificate is null)
        {
            return false;
        }

        using var chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(_clientCaCertificate);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return chain.Build(new X509Certificate2(certificate));
    }

    public async Task Run(CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationToken clientToken = cts.Token;

        try
        {
            Console.Error.WriteLine($"Listening on {_tcpListener.Server.LocalEndPoint}");
            while (true)
            {
                TcpClient tcpClient = await _tcpListener.AcceptTcpClientAsync(cancellationToken);
                Console.Error.WriteLine($"Connection attempt from {tcpClient.Client.RemoteEndPoint}");
                SslStream? sslStream = null;
                try
                {
                    sslStream = new SslStream(tcpClient.GetStream(), leaveInnerStreamOpen: false);
                    await sslStream.AuthenticateAsServerAsync(_authenticationOptions, cancellationToken);
                    _ = Task.Run(async () => await HandleClient(sslStream, clientToken), clientToken);
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine($"Error during handshake: {exception}");
                    if (sslStream is not null)
                    {
                        await sslStream.DisposeAsync();
                    }
                    tcpClient.Dispose();
                }
            }
        }
        finally
        {
            await cts.CancelAsync();
        }
    }

    private async Task HandleClient(SslStream sslStream, CancellationToken cancellationToken = default)
    {
        try
        {
            await using Connection connection = new Connection(sslStream);
            Console.Error.WriteLine($"Client connected: {connection.Name}");
            await using Client client = new Client(connection);
            await client.Handle(cancellationToken);
            Console.Error.WriteLine($"Client disconnected: {connection.Name}");
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Client disconnected with error: {exception}");
        }
    }

    public void Dispose()
    {
        _tcpListener.Dispose();
        _serverCertificate.Dispose();
        _clientCaCertificate.Dispose();
    }
}