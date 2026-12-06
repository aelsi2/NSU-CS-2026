using System.Collections.Generic;
using System.CommandLine;
using System.CommandLine.Parsing;
using System.Security.Cryptography.X509Certificates;
using IotSystem.Client.Model;

namespace IotSystem.Client.Desktop;

public class ClientParameters : ICertificateProvider
{
    private X509Certificate2? _clientCertificate;
    private X509Certificate2? _serverCaCertificate;

    public X509Certificate2 ClientCertificate
    {
        get
        {
            ReadCerts();
            return _clientCertificate!;
        }
    }

    public X509Certificate2 ServerCaCertificate
    {
        get
        {
            ReadCerts();
            return _serverCaCertificate!;
        }
    }

    public required string ClientCertFile { get; init; }
    public required string ServerCaFile { get; init; }

    public static ClientParameters? Parse(string[] args, ICollection<ParseError> errors)
    {
        RootCommand rootCommand = new RootCommand();

        Option<string> clientCertOption = new Option<string>("--client-cert")
        {
            Description = "Path to the client certificate for mTLS",
            Required = true
        };
        Option<string> serverCaOption = new Option<string>("--server-ca")
        {
            Description = "Path to the server certificate authority for mTLS",
            Required = true
        };

        rootCommand.Add(clientCertOption);
        rootCommand.Add(serverCaOption);

        ParseResult parseResult = rootCommand.Parse(args);
        if (parseResult.Errors.Count != 0)
        {
            foreach (ParseError parseError in parseResult.Errors)
            {
                errors.Add(parseError);
            }

            return null;
        }

        return new ClientParameters
        {
            ServerCaFile = parseResult.GetValue(serverCaOption)!,
            ClientCertFile = parseResult.GetValue(clientCertOption)!,
        };
    }

    private void ReadCerts()
    {
        _serverCaCertificate ??= X509CertificateLoader.LoadCertificateFromFile(ServerCaFile);
        _clientCertificate ??= X509CertificateLoader.LoadPkcs12FromFile(ClientCertFile, null);
    }
}