using System.Security.Cryptography.X509Certificates;

namespace IotSystem.Client.Model;

public interface ICertificateProvider
{
    public X509Certificate2 ClientCertificate { get; }
    public X509Certificate2 ServerCaCertificate { get; }
}