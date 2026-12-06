using System;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace IotSystem.Client.ViewModel;

public partial class GreetingViewModel : ViewModelBase
{
    public struct ConnectEventArgs(string hostName, ushort port)
    {
        public readonly string HostName = hostName;
        public readonly ushort Port = port;
    }
    
    [ObservableProperty] public partial string HostName { get; set; } = "localhost";
    
    [ObservableProperty] public partial ushort Port { get; set; } = 4443;

    private readonly RelayCommand _connectCommand;
    public ICommand ConnectCommand => _connectCommand;

    public event EventHandler<ConnectEventArgs>? Connect;

    public GreetingViewModel()
    {
        _connectCommand = new RelayCommand(OnConnect);
    }

    private void OnConnect()
    {
        Connect?.Invoke(this, new ConnectEventArgs(HostName, Port));
    }

}