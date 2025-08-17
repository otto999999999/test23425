using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net;
using System.Net.Sockets;
using System.Windows.Media;
using System.Threading.Tasks;
using System.IO;

namespace Server
{
    public class ClientInfo : INotifyPropertyChanged
    {
        public int Id { get; }
        public TcpClient Client { get; set; }
        public string IpAddress { get; }
        public int ProcessId { get; set; } // Added ProcessId
        public string? Hostname { get; private set; }
        private string _operatingSystem;
        public string OperatingSystem
        {
            get => _operatingSystem;
            set { _operatingSystem = value; OnPropertyChanged(nameof(OperatingSystem)); }
        }

        private string _userName;
        public string UserName
        {
            get => _userName;
            set { _userName = value; OnPropertyChanged(nameof(UserName)); }
        }

        public string OSVersion { get; set; } = "N/A"; // This property is not directly set by client info string

        private string _architecture;
        public string Architecture
        {
            get => _architecture;
            set { _architecture = value; OnPropertyChanged(nameof(Architecture)); }
        }

        public StreamReader? Reader { get; set; }
        public StreamWriter? Writer { get; set; }

        private string _status = "Online";
        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(nameof(Status)); }
        }

        private System.Windows.Media.Brush _statusColor = System.Windows.Media.Brushes.Green;
        public System.Windows.Media.Brush StatusColor
        {
            get => _statusColor;
            set { _statusColor = value; OnPropertyChanged(nameof(StatusColor)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public ClientInfo(int id, TcpClient client)
        {
            Id = id;
            Client = client;
            IpAddress = ((IPEndPoint)client.Client.RemoteEndPoint!).Address.ToString();
            ProcessId = 0; // Initialize ProcessId
            _operatingSystem = "N/A"; // Initialize backing field
            _userName = "N/A";       // Initialize backing field
            _architecture = "N/A";    // Initialize backing field
            _ = ResolveHostname();
        }

        private async Task ResolveHostname()
        {
            try
            {
                IPHostEntry hostEntry = await Dns.GetHostEntryAsync(IpAddress);
                Hostname = hostEntry.HostName;
            }
            catch { Hostname = "N/A"; }
            finally { OnPropertyChanged(nameof(Hostname)); }
        }
    }
}