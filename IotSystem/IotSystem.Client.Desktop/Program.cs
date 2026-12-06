using System;
using System.Collections.Generic;
using System.CommandLine.Parsing;
using Avalonia;
using Avalonia.Threading;
using IotSystem.Client.Model;

namespace IotSystem.Client.Desktop;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static int Main(string[] args)
    {
        List<ParseError> errors = new List<ParseError>();
        ClientParameters? clientParameters = ClientParameters.Parse(args, errors);
        
        if (clientParameters is null)
        {
            Console.Error.WriteLine("Invalid command line arguments:");
            foreach (var error in errors)
            {
                Console.WriteLine(error);
            }

            return 1;
        }
        
        return BuildAvaloniaApp(clientParameters)
            .StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp(ICertificateProvider cp)
        => AppBuilder.Configure<App>(() => new App(cp))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}