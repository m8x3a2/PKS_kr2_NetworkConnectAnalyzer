using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;

namespace NetworkConnectionAnalyzer
{
    public partial class MainWindow : Window
    {
        private readonly List<string> _urlHistory = new();

        public MainWindow()
        {
            InitializeComponent();
            LoadNetworkInterfaces();
        }

        private void LoadNetworkInterfaces()
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();
            foreach (var ni in interfaces)
            {
                InterfaceListBox.Items.Add(ni.Name);
            }
        }

        private void InterfaceListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (InterfaceListBox.SelectedItem is not string selectedName)
                return;

            var interfaces = NetworkInterface.GetAllNetworkInterfaces();
            var ni = Array.Find(interfaces, x => x.Name == selectedName);
            if (ni == null)
                return;

            // MAC address
            var mac = ni.GetPhysicalAddress().ToString();
            TxtMacAddress.Text = mac.Length > 0
                ? string.Join(":", Enumerable.Range(0, mac.Length / 2).Select(i => mac.Substring(i * 2, 2)))
                : "-";

            // Status
            TxtStatus.Text = ni.OperationalStatus.ToString();

            // Speed
            try
            {
                TxtSpeed.Text = ni.Speed > 0 ? (ni.Speed / 1_000_000).ToString() : "-";
            }
            catch
            {
                TxtSpeed.Text = "-";
            }

            // Type
            TxtType.Text = ni.NetworkInterfaceType.ToString();

            // IP / Subnet
            var ipProps = ni.GetIPProperties();
            var ipv4 = ipProps.UnicastAddresses
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork);

            if (ipv4 != null)
            {
                TxtIpAddress.Text = ipv4.Address.ToString();
                TxtSubnetMask.Text = ipv4.IPv4Mask.ToString();
            }
            else
            {
                TxtIpAddress.Text = "-";
                TxtSubnetMask.Text = "-";
            }
        }

        private void BtnParse_Click(object sender, RoutedEventArgs e)
        {
            var input = TxtUrl.Text.Trim();
            if (string.IsNullOrEmpty(input))
            {
                TxtLog.Text = "Введите URL.";
                return;
            }

            if (!Uri.TryCreate(input, UriKind.Absolute, out var uri))
            {
                TxtLog.Text = "Некорректный URL.";
                return;
            }

            TxtScheme.Text = uri.Scheme;
            TxtHost.Text = uri.Host;
            TxtPort.Text = uri.IsDefaultPort ? "(по умолчанию)" : uri.Port.ToString();
            TxtPath.Text = uri.AbsolutePath;
            TxtQuery.Text = string.IsNullOrEmpty(uri.Query) ? "-" : uri.Query;
            TxtFragment.Text = string.IsNullOrEmpty(uri.Fragment) ? "-" : uri.Fragment;
            TxtAddrType.Text = GetAddressType(uri.Host);
            TxtLog.Text = $"URL разобран успешно.\nХост: {uri.Host}";

            AddToHistory(input);
        }

        private async void BtnPing_Click(object sender, RoutedEventArgs e)
        {
            var input = TxtUrl.Text.Trim();
            if (string.IsNullOrEmpty(input))
            {
                TxtLog.Text = "Введите URL.";
                return;
            }

            string host = input;
            if (Uri.TryCreate(input, UriKind.Absolute, out var uri))
                host = uri.Host;

            TxtLog.Text = $"Ping {host}...\n";

            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(host, 3000);
                TxtLog.Text += reply.Status == IPStatus.Success
                    ? $"Успешно: время = {reply.RoundtripTime} мс, TTL = {reply.Options?.Ttl}"
                    : $"Не удалось: {reply.Status}";
            }
            catch (Exception ex)
            {
                TxtLog.Text += $"Ошибка: {ex.Message}";
            }
        }

        private async void BtnDns_Click(object sender, RoutedEventArgs e)
        {
            var input = TxtUrl.Text.Trim();
            if (string.IsNullOrEmpty(input))
            {
                TxtLog.Text = "Введите URL.";
                return;
            }

            string host = input;
            if (Uri.TryCreate(input, UriKind.Absolute, out var uri))
                host = uri.Host;

            TxtLog.Text = $"DNS для {host}:\nIP-адреса:\n";

            try
            {
                var entry = await Dns.GetHostEntryAsync(host);
                foreach (var ip in entry.AddressList)
                    TxtLog.Text += $"  - {ip}\n";

                TxtLog.Text += new string('-', 40) + "\n";

                AddToHistory(input);
            }
            catch (Exception ex)
            {
                TxtLog.Text += $"Ошибка: {ex.Message}";
            }
        }

        private static string GetAddressType(string host)
        {
            if (host == "localhost" || host == "::1" || host == "127.0.0.1")
                return "loopback";

            if (IPAddress.TryParse(host, out var ip))
            {
                var bytes = ip.GetAddressBytes();
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                {
                    if (bytes[0] == 10) return "локальный";
                    if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return "локальный";
                    if (bytes[0] == 192 && bytes[1] == 168) return "локальный";
                }
                return "публичный";
            }

            return "публичный";
        }

        private void AddToHistory(string url)
        {
            if (!_urlHistory.Contains(url))
                _urlHistory.Add(url);

            TxtHistory.Text = string.Join("\n", _urlHistory);
        }
    }
}
