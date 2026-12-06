using System.IO;
using System.Security.Cryptography.X509Certificates;
using IotSystem.Client.Model;

namespace IotSystem.Client.Android;

public class AndroidCertificateProvider : ICertificateProvider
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

    private void ReadCerts()
    {
        _clientCertificate ??= X509CertificateLoader.LoadPkcs12(ReadAndroidAsset("Certs/client.pfx"), null);
        _serverCaCertificate ??= X509CertificateLoader.LoadCertificate(ReadAndroidAsset("Certs/server-ca.crt"));
    }
    
    private static byte[] ReadAndroidAsset(string assetPath)
    {
        using var stream = Application.Context.Assets!.Open(assetPath);
        using var memoryStream = new MemoryStream();
        stream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }
}