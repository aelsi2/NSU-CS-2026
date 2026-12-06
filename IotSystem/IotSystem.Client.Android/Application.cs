using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace IotSystem.Client.Android
{
    [Application]
    public class Application : AvaloniaAndroidApplication<App>
    {
        protected Application(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }

        protected override AppBuilder CreateAppBuilder()
        {
            return AppBuilder.Configure(() => new App(new AndroidCertificateProvider())).UseAndroid();
        }

        protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
        {
            return base.CustomizeAppBuilder(builder)
                .WithInterFont();
        }
    }
}