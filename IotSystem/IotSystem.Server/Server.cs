using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using IotSystem.Protocol;
using IotSystem.Protocol.Packets;

namespace IotSystem.WebServer;

public class Server : IDisposable
{
    private readonly TcpListener _tcpListener;
    private readonly X509Certificate2 _serverCertificate;
    private readonly X509Certificate2 _clientCaCertificate;
    private readonly HashSet<string> _connectedClients;
    private readonly HashSet<string> _revokedClients;

    private readonly SslServerAuthenticationOptions _authenticationOptions;

    public Server(TcpListener tcpListener, X509Certificate2 serverCertificate, X509Certificate2 clientCaCertificate,
        IEnumerable<string>? revokedClients = null)
    {
        _tcpListener = tcpListener;
        _serverCertificate = serverCertificate;
        _clientCaCertificate = clientCaCertificate;
        _connectedClients = new HashSet<string>();
        _revokedClients = revokedClients?.ToHashSet() ?? [];
        _authenticationOptions = new SslServerAuthenticationOptions
        {
            ServerCertificateContext = SslStreamCertificateContext.Create(
                serverCertificate,
                additionalCertificates: null,
                offline: false,
                trust: SslCertificateTrust.CreateForX509Collection(
                    new X509Certificate2Collection(clientCaCertificate),
                    sendTrustInHandshake: true)),
            ServerCertificate = serverCertificate,
            ClientCertificateRequired = true,
            CertificateChainPolicy = new X509ChainPolicy
            {
                TrustMode = X509ChainTrustMode.CustomRootTrust,
                CustomTrustStore = { clientCaCertificate },
                RevocationMode = X509RevocationMode.NoCheck
            },
            RemoteCertificateValidationCallback = ValidateRemoteClient
        };
    }

    private bool ValidateRemoteClient(object sender, X509Certificate? cert, X509Chain? chain,
        SslPolicyErrors sslPolicyErrors)
    {
        if (sslPolicyErrors != SslPolicyErrors.None)
        {
            return false;
        }

        if (cert is not X509Certificate2 cert2)
        {
            return false;
        }
        
        string serial = cert2.SerialNumber;
        if (_revokedClients.Contains(serial))
        {
            return false;
        }

        return true;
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

            bool duplicateConnection = false;
            
            lock (_connectedClients)
            {
                if (_connectedClients.Contains(connection.UniqueId))
                {
                    duplicateConnection = true;
                }
                _connectedClients.Add(connection.UniqueId);
            }

            if (duplicateConnection)
            {
                await connection.SendAsync(new ErrorPacket(ErrorCode.DuplicateConnection), cancellationToken);
                Console.Error.WriteLine($"Second connection attempt: {connection.Name}");
                return;
            }

            try
            {
                await client.Handle(cancellationToken);
            }
            finally
            {
                lock (_connectedClients)
                {
                    _connectedClients.Remove(connection.UniqueId);
                }
            }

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