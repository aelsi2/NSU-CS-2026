using System.CommandLine.Parsing;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;

namespace IotSystem.WebServer;

internal class Program
{
    private static async Task<int> Main(string[] args)
    {
        List<ParseError> errors = new List<ParseError>();
        ServerParameters? serverParameters = ServerParameters.Parse(args, errors);
        if (serverParameters is null)
        {
            Console.Error.WriteLine("Invalid command line arguments:");
            foreach (var error in errors)
            {
                Console.WriteLine(error);
            }

            return 1;
        }

        try
        {
            IPAddress address = serverParameters.ListenAddress;
            ushort port = serverParameters.ListenPort;
            string caCertPath = serverParameters.ClientCAFile;
            string serverCertPath = serverParameters.ServerCertFile;
            string? revocationListFile = serverParameters.RevocationListFile;
            string[] revocationList =
                revocationListFile != null ? await File.ReadAllLinesAsync(revocationListFile) : [];

            using X509Certificate2 clientCaCertificate = X509CertificateLoader.LoadCertificateFromFile(caCertPath);
            using X509Certificate2 serverCertificate = X509CertificateLoader.LoadPkcs12FromFile(serverCertPath, null);
            using TcpListener listener = new TcpListener(address, port);
            listener.Start();
            using Server server = new Server(listener, serverCertificate, clientCaCertificate, revocationList);
            await server.Run();
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Error: {exception}");
        }

        return 1;
    }
}