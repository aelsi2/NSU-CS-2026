using System.CommandLine;
using System.CommandLine.Parsing;
using System.Net;

namespace IotSystem.WebServer;

public class ServerParameters
{
    public required IPAddress ListenAddress { get; init; }
    public required ushort ListenPort { get; init; }
    public required string ServerCertFile { get; init; }
    public required string ClientCAFile { get; init; }
    public required string? RevocationListFile { get; init; }

    public static ServerParameters? Parse(string[] args, ICollection<ParseError> errors)
    {
        RootCommand rootCommand = new RootCommand();

        Option<IPAddress> listenAddressOption = new Option<IPAddress>("--address")
        {
            Description = "The address to listen on",
            CustomParser = result =>
            {
                if (IPAddress.TryParse(result.Tokens.FirstOrDefault()?.Value, out IPAddress? address))
                {
                    return address;
                }

                result.AddError("Invalid IP address");
                return null;
            },
            DefaultValueFactory = _ => IPAddress.Any
        };
        Option<ushort> listenPortOption = new Option<ushort>("--port")
        {
            Description = "The port to listen on",
            DefaultValueFactory = _ => 4443
        };
        Option<string> serverCertOption = new Option<string>("--server-cert")
        {
            Description = "Path to the server certificate for mTLS",
            Required = true
        };
        Option<string> clientCaOption = new Option<string>("--client-ca")
        {
            Description = "Path to the client certificate authority for mTLS",
            Required = true
        };
        Option<string?> revocationListFileOption = new Option<string?>("--revocation-list")
        {
            Description = "Path to the file containing revoked client cert serial numbers"
        };

        rootCommand.Add(listenAddressOption);
        rootCommand.Add(listenPortOption);
        rootCommand.Add(serverCertOption);
        rootCommand.Add(clientCaOption);
        rootCommand.Add(revocationListFileOption);

        ParseResult parseResult = rootCommand.Parse(args);
        if (parseResult.Errors.Count != 0)
        {
            foreach (ParseError parseError in parseResult.Errors)
            {
                errors.Add(parseError);
            }

            return null;
        }

        return new ServerParameters
        {
            ListenAddress = parseResult.GetValue(listenAddressOption)!,
            ListenPort = parseResult.GetValue(listenPortOption),
            ClientCAFile = parseResult.GetValue(clientCaOption)!,
            ServerCertFile = parseResult.GetValue(serverCertOption)!,
            RevocationListFile = parseResult.GetValue(revocationListFileOption),
        };
    }
}