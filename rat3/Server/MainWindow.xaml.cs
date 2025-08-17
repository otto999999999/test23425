using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Net.Sockets;
using System.Net;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics; // Added this line
using System.ComponentModel; // Added this line
using System.Linq; // Added this line

namespace Server;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window, INotifyPropertyChanged
{
    private TcpListener? _tcpListener;
    private ObservableCollection<ClientInfo> _connectedClients = new ObservableCollection<ClientInfo>();
    private int _nextClientId = 1;

    public ObservableCollection<ClientInfo> ConnectedClients => _connectedClients;

    private string _clientFilename = "Client.exe"; // Default filename
    public string ClientFilename
    {
        get => _clientFilename;
        set
        {
            if (_clientFilename != value)
            {
                _clientFilename = value;
                OnPropertyChanged(nameof(ClientFilename));
            }
        }
    }

    

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public MainWindow()
    {
        InitializeComponent();
        this.DataContext = this; // Set DataContext for data binding
        StartServer();
    }

    private void Log(string message)
    {
        // Assuming a TextBox named LogTextBox exists in MainWindow.xaml
        // This needs to be dispatched to the UI thread
        Dispatcher.Invoke(() =>
        {
            LogTextBox.AppendText($"{message}\n");
            LogTextBox.ScrollToEnd();
        });
    }

    private async void StartServer()
    {
        try
        {
            _tcpListener = new TcpListener(IPAddress.Any, 4444); 
            _tcpListener.Start();
            Log("Server started. Listening for connections on port 4444....");

            _ = AcceptClientsAsync(); // Start accepting clients without awaiting
        }
        catch (Exception ex)
        {
            Log($"Error starting server: {ex.Message}\n");
        }
    }

    private async Task AcceptClientsAsync()
    {
        while (_tcpListener != null && _tcpListener.Server.IsBound)
        {
            try
            {
                TcpClient client = await _tcpListener.AcceptTcpClientAsync();
                ClientInfo newClientInfo = new ClientInfo(_nextClientId++, client);
                NetworkStream stream = newClientInfo.Client.GetStream();
                newClientInfo.Reader = new StreamReader(stream, Encoding.UTF8);
                newClientInfo.Writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

                // Check if a client with the same IP address AND ProcessId already exists
                // This check will happen after initial info is read in HandleClientAsync
                // For now, just add the client and let HandleClientAsync process it.
                // The deduplication logic will be moved to HandleClientAsync.
                _connectedClients.Add(newClientInfo);
                Log($"Client connected: {newClientInfo.IpAddress} (ID: {newClientInfo.Id})\n");
                _ = HandleClientAsync(newClientInfo); // Handle communication with new client
            }
            catch (ObjectDisposedException)
            {
                // Listener was stopped
                break;
            }
            catch (Exception ex)
            {
                Log($"Error accepting client: {ex.Message}\n");
            }
        }
    }

    private async Task HandleClientAsync(ClientInfo clientInfo)
    {
        try
        {
            NetworkStream stream = clientInfo.Client.GetStream();
            clientInfo.Reader = new StreamReader(stream, Encoding.UTF8);
            clientInfo.Writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            // Example: Read initial client information (OS, Username, etc.)
            await clientInfo.Writer.WriteLineAsync("MSG|Hello from server!"); // Send a welcome message

            string? line;
            // Read initial client information (OS, Username, Architecture)
            if ((line = await clientInfo.Reader.ReadLineAsync()) != null)
            {
                if (line.StartsWith("INFO|"))
                {
                    string[] parts = line.Split('|');
                    if (parts.Length >= 4)
                    {
                        clientInfo.UserName = parts[1];
                        clientInfo.OperatingSystem = parts[2];
                        clientInfo.Architecture = parts[3];
                        Log($"Client {clientInfo.IpAddress} (ID: {clientInfo.Id}) Info: User={clientInfo.UserName}, OS={clientInfo.OperatingSystem}, Arch={clientInfo.Architecture}\n");
                    }
                }
            }

            while ((line = await clientInfo.Reader.ReadLineAsync()) != null)
            {
                Log($"Received from {clientInfo.IpAddress} (ID: {clientInfo.Id}): {line}\n");
                // Process client commands/data here
            }
        }
        catch (IOException)
        {
            Log($"Client disconnected: {clientInfo.IpAddress} (ID: {clientInfo.Id})\n");
        }
        catch (Exception ex)
        {
            Log($"Error handling client {clientInfo.IpAddress} (ID: {clientInfo.Id}): {ex.Message}\n");
        }
        finally
        {
            clientInfo.Client.Close();
            Dispatcher.Invoke(() => _connectedClients.Remove(clientInfo));
            clientInfo.Status = "Offline";
            clientInfo.StatusColor = System.Windows.Media.Brushes.Red;
        }
    }

    private void StopServer()
    {
        if (_tcpListener != null)
        {
            _tcpListener.Stop();
            Log("Server stopped.\n");
            foreach (var client in _connectedClients)
            {
                client.Client.Close();
            }
            _connectedClients.Clear();
        }
    }

    // Ensure server stops when window closes
    protected override void OnClosed(EventArgs e)
    {
        StopServer();
        base.OnClosed(e);
    }

    

    private async void BuildClientExe_Click(object sender, RoutedEventArgs e)
    {
        System.Windows.Controls.Button? buildButton = sender as System.Windows.Controls.Button;
        if (buildButton is System.Windows.Controls.Button controlButton)
        {
            controlButton.IsEnabled = false;
        }

        Log("Building Client.exe...");
        try
        {
            string clientProjectPath = "Client/Client.csproj";
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"publish {clientProjectPath} -c Release /p:OutputFileName={ClientFilename}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = @"c:\Users\Len Weith\Desktop\rat3\" // Set working directory to solution root
            };

            using (Process process = new Process { StartInfo = psi })
            {
                process.Start();
                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();

                if (process.ExitCode == 0)
                {
                    Log("Client.exe built successfully!");
                    Log($"Build Output:\n{output}");
                }
                else
                {
                    Log($"Error building Client.exe:\n{error}\n{output}");
                }
            }
        }
        catch (Exception ex)
        {
            Log($"An error occurred during client build: {ex.Message}");
        }
        finally
        {
            if (buildButton != null)
            {
                buildButton.IsEnabled = true;
            }
        }
    }
}
