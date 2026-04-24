using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using OpticaPro.Models;
using OpticaPro.Services;
using OpticaProWPF.Views; // Comentado temporalmente si aún no tienes la carpeta Views configurada con las páginas

namespace OpticaProWPF
{
    public partial class MainWindow : Window
    {
        public static MainWindow Current { get; private set; }

        // Las ventanas secundarias se declaran como Window genérico temporalmente
        private Window _optotypeWindow;
        private Window _marketingWindow;

        private DispatcherTimer _safetyTimer;
        private bool _isRenewalDialogOpen = false;

        // Para simular el ContentDialog asíncrono
        private TaskCompletionSource<bool> _dialogTcs;

        public MainWindow()
        {
            InitializeComponent();
            Current = this;
            App.m_window = this;

            // TODO: Descomentar cuando migres DashboardPage.xaml a WPF
            ContentFrame.Navigate(new Views.DashboardPage());

            UpdateUserProfileUI();
            ApplyPermissions();

            SecurityService.OnProfileChanged += () =>
            {
                this.Dispatcher.InvokeAsync(() => UpdateUserProfileUI());
            };

            InitializeSecurityWatchdog();
            InitializeUpdateSystem();
        }

        private void OpenChildWindow(Window childWindow)
        {
            if (childWindow == null) return;
            childWindow.Owner = this;
            childWindow.Show();
            childWindow.Activate();
        }

        public async Task OpenMarketingAndSend(string phone, string message, string filePath = null)
        {
            // TODO: Descomentar y adaptar cuando migres MarketingWindow a WPF

            if (_marketingWindow == null)
            {
                _marketingWindow = new Views.MarketingWindow();
                _marketingWindow.Closed += (s, ev) => { _marketingWindow = null; GC.Collect(); };
                OpenChildWindow(_marketingWindow);
            }
            else
            {
                _marketingWindow.Activate();
            }
            await ((Views.MarketingWindow)_marketingWindow).EnviarMensajeDesdeOrders(phone, message, filePath);

            // MessageBox.Show("La ventana de Marketing aún no ha sido migrada.", "En construcción", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag != null)
            {
                string tag = btn.Tag.ToString();

                // Forzar limpieza
                GC.Collect();
                GC.WaitForPendingFinalizers();

                if (tag == "Logout")
                {
                    // Si ya tienes LoginWindow.xaml en la raíz o en Views, asegúrate de llamarlo correctamente.
                    // Asumimos que está accesible.
                    var loginWindow = new Views.LoginWindow();
                    App.m_window = loginWindow;
                    loginWindow.Show();
                    this.Close();
                    return;
                }

                // TODO: Descomentar cada línea conforme vayas creando las páginas WPF equivalentes
                switch (tag)
                {
                    case "Dashboard": ContentFrame.Navigate(new Views.DashboardPage()); break;
                    case "Patients": ContentFrame.Navigate(new Views.PatientsPage()); break;
                    case "AppointmentsPage": ContentFrame.Navigate(new Views.AppointmentsPage()); break;
                    case "Orders": ContentFrame.Navigate(new Views.OrdersPage()); break;
                    case "DirectSale": ContentFrame.Navigate(new Views.DirectSalePage()); break;
                    case "Inventory": ContentFrame.Navigate(new Views.InventoryPage()); break;
                    case "Suppliers": ContentFrame.Navigate(new Views.SuppliersPage()); break;
                    case "Prescriptions": ContentFrame.Navigate(new Views.PrescriptionsPage()); break;
                    case "Certificates": ContentFrame.Navigate(new Views.CertificatesPage()); break;
                    case "Financials": ContentFrame.Navigate(new Views.FinancialReportPage()); break;
                    case "Support": ContentFrame.Navigate(new Views.SupportPage()); break;
                    case "Users": ContentFrame.Navigate(new Views.UsersPage()); break;
                    case "Settings":
                        if (SecurityService.CurrentUserRole == "Admin") ContentFrame.Navigate(new Views.SettingsPage());
                        break;
                    case "Optotype":
                        if (_optotypeWindow == null)
                        {
                            _optotypeWindow = new Views.OptotypeWindow();
                            _optotypeWindow.Closed += (s, ev) => { _optotypeWindow = null; GC.Collect(); };
                            OpenChildWindow(_optotypeWindow);
                        }
                        else
                        {
                            _optotypeWindow.Activate();
                        }
                        break;

                    default:
                        MessageBox.Show($"La vista '{tag}' se está migrando a WPF V2.0 y pronto estará disponible.", "Módulo en progreso", MessageBoxButton.OK, MessageBoxImage.Information);
                        break;
                }
            }
        }

        public void UpdateUserProfileUI()
        {
            string name = SecurityService.CurrentUserName;
            string imgPath = SecurityService.CurrentProfileImage;

            SidebarProfileName.Text = string.IsNullOrEmpty(name) ? "Usuario" : name;

            if (!string.IsNullOrEmpty(imgPath) && File.Exists(imgPath))
            {
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(imgPath);
                    bmp.EndInit();
                    SidebarProfilePic.ImageSource = bmp;
                }
                catch { SidebarProfilePic.ImageSource = null; }
            }
            else
            {
                SidebarProfilePic.ImageSource = null;
            }
        }

        private void ApplyPermissions()
        {
            string role = SecurityService.CurrentUserRole;

            foreach (var item in MenuPanel.Children)
                if (item is UIElement uiItem) uiItem.Visibility = Visibility.Visible;

            if (role == "Optometrista")
            {
                HideMenuItem("Orders"); HideMenuItem("DirectSale"); HideMenuItem("Inventory");
                HideMenuItem("Suppliers"); HideMenuItem("Marketing"); HideMenuItem("Financials");
                HideMenuItem("Users"); HideMenuItem("Support"); HideMenuItem("Settings");
            }
            else if (role == "Vendedor")
            {
                HideMenuItem("Settings"); HideMenuItem("Users"); HideMenuItem("Financials");
            }
        }

        private void HideMenuItem(string tag)
        {
            var btn = MenuPanel.Children.OfType<Button>().FirstOrDefault(b => b.Tag?.ToString() == tag)
                      ?? FooterPanel.Children.OfType<Button>().FirstOrDefault(b => b.Tag?.ToString() == tag);

            if (btn != null) btn.Visibility = Visibility.Collapsed;
        }

        public void UpdateOrdersNotification(int count)
        {
            this.Dispatcher.InvokeAsync(() =>
            {
                if (count > 0)
                {
                    BadgeOrders.Visibility = Visibility.Visible;
                    TxtBadgeOrders.Text = count.ToString();
                }
                else BadgeOrders.Visibility = Visibility.Collapsed;
            });
        }

        public void UpdateSupportNotification(int count)
        {
            this.Dispatcher.InvokeAsync(() =>
            {
                if (count > 0)
                {
                    BadgeSupport.Visibility = Visibility.Visible;
                    TxtBadgeSupport.Text = count.ToString();
                }
                else BadgeSupport.Visibility = Visibility.Collapsed;
            });
        }

        // =========================================================
        // WATCHDOGS Y SEGURIDAD
        // =========================================================

        private async void InitializeSecurityWatchdog()
        {
            string key = SecurityService.GetLicenseKey();
            if (string.IsNullOrEmpty(key) || key == "OFFLINE-MODE") return;

            bool esValida = await SecurityService.IsLicenseValidOnline();
            if (!esValida) await ShowRenewalDialog("Tu licencia ha caducado.");

            await CheckUnreadMessages();

            await SupabaseService.StartLicenseWatchdog(key, () =>
            {
                this.Dispatcher.InvokeAsync(async () =>
                {
                    if (_safetyTimer != null) _safetyTimer.Stop();
                    await ShowRenewalDialog("Licencia revocada o modificada en tiempo real.");
                });
            });

            if (_safetyTimer == null)
            {
                _safetyTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
                _safetyTimer.Tick += async (s, e) =>
                {
                    if (_isRenewalDialogOpen) return;

                    bool stillValid = await SecurityService.IsLicenseValidOnline();
                    if (!stillValid)
                    {
                        _safetyTimer.Stop();
                        await ShowRenewalDialog("La licencia expiró (verificación automática).");
                    }
                    await CheckUnreadMessages();
                };
            }
            _safetyTimer.Start();
        }

        private async Task CheckUnreadMessages()
        {
            try
            {
                string key = SecurityService.GetLicenseKey();
                if (string.IsNullOrEmpty(key) || key == "OFFLINE-MODE") return;

                var result = await SupabaseService.Client.From<MessageModel>()
                    .Where(x => x.LicenseKey == key && x.IsAdmin == true && x.IsRead == false)
                    .Get();

                UpdateSupportNotification(result.Models.Count);
            }
            catch { }
        }

        // =========================================================
        // SIMULADOR DE CONTENT DIALOG EN WPF
        // =========================================================
        private async Task<bool> ShowCustomDialog(string title, UIElement content, string primaryText, string cancelText = null)
        {
            DialogTitle.Text = title;
            DialogContent.Content = content;
            BtnDialogPrimary.Content = primaryText;

            BtnDialogCancel.Visibility = string.IsNullOrEmpty(cancelText) ? Visibility.Collapsed : Visibility.Visible;
            if (!string.IsNullOrEmpty(cancelText)) BtnDialogCancel.Content = cancelText;

            DialogOverlay.Visibility = Visibility.Visible;
            _dialogTcs = new TaskCompletionSource<bool>();

            bool result = await _dialogTcs.Task;
            DialogOverlay.Visibility = Visibility.Collapsed;
            DialogContent.Content = null;
            return result;
        }

        private void BtnDialogPrimary_Click(object sender, RoutedEventArgs e) => _dialogTcs?.TrySetResult(true);
        private void BtnDialogCancel_Click(object sender, RoutedEventArgs e) => _dialogTcs?.TrySetResult(false);

        private async Task ShowRenewalDialog(string reason)
        {
            if (_isRenewalDialogOpen) return;
            _isRenewalDialogOpen = true;

            var panel = new StackPanel { Margin = new Thickness(0, 10, 0, 10) };
            panel.Children.Add(new TextBlock { Text = reason, Foreground = Brushes.OrangeRed, FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) });

            var txtBox = new TextBox { Width = 400, Padding = new Thickness(5) };
            panel.Children.Add(new TextBlock { Text = "Renovación de Licencia:" });
            panel.Children.Add(txtBox);

            var lblStatus = new TextBlock { Foreground = Brushes.Red, Margin = new Thickness(0, 5, 0, 0) };
            panel.Children.Add(lblStatus);

            while (true)
            {
                bool accepted = await ShowCustomDialog("⚠️ ACCESO RESTRINGIDO", panel, "Validar y Renovar", "Cerrar Aplicación");

                if (!accepted)
                {
                    Application.Current.Shutdown();
                    return;
                }

                lblStatus.Text = "Validando licencia...";
                lblStatus.Foreground = Brushes.Gray;

                if (string.IsNullOrWhiteSpace(txtBox.Text))
                {
                    lblStatus.Text = "Ingresa una licencia válida.";
                    lblStatus.Foreground = Brushes.Red;
                    continue;
                }

                try
                {
                    var result = await SupabaseService.ValidateAndRegisterLicense(txtBox.Text.Trim());
                    if (result.isValid)
                    {
                        SecurityService.UpdateLicenseKey(txtBox.Text.Trim());
                        _isRenewalDialogOpen = false;
                        InitializeSecurityWatchdog();
                        break;
                    }
                    else
                    {
                        lblStatus.Text = result.message ?? "Licencia no válida.";
                        lblStatus.Foreground = Brushes.Red;
                    }
                }
                catch (Exception ex)
                {
                    lblStatus.Text = "Error: " + ex.Message;
                    lblStatus.Foreground = Brushes.Red;
                }
            }
        }

        // =========================================================
        // ACTUALIZACIONES
        // =========================================================
        private async void InitializeUpdateSystem()
        {
            var assemblyVersion = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            string currentVersion = $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}.{assemblyVersion.Revision}";

            var latestUpdate = await SupabaseService.CheckForUpdates();

            if (latestUpdate != null && IsNewerVersion(currentVersion, latestUpdate.Version))
            {
                await ShowUpdateDialog(latestUpdate);
            }

            await SupabaseService.StartUpdateWatchdog((newUpdate) =>
            {
                this.Dispatcher.InvokeAsync(async () =>
                {
                    if (IsNewerVersion(currentVersion, newUpdate.Version)) await ShowUpdateDialog(newUpdate);
                });
            });
        }

        private bool IsNewerVersion(string current, string remote)
        {
            try
            {
                return new Version(remote) > new Version(current);
            }
            catch { return false; }
        }

        private async Task ShowUpdateDialog(UpdateModel update)
        {
            if (_isRenewalDialogOpen) return;

            var panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = $"¡Nueva versión {update.Version} disponible!", Foreground = Brushes.DodgerBlue, FontWeight = FontWeights.Bold, FontSize = 16 });
            panel.Children.Add(new TextBlock { Text = $"Novedades:\n{update.Notes}", FontStyle = FontStyles.Italic, Margin = new Thickness(0, 10, 0, 10), TextWrapping = TextWrapping.Wrap });

            bool proceed = await ShowCustomDialog("ACTUALIZACIÓN DE SISTEMA", panel, "Actualizar Ahora", update.Mandatory ? null : "Después");

            if (proceed)
            {
                try
                {
                    string rutaExeActual = Process.GetCurrentProcess().MainModule.FileName;
                    string rutaUpdater = Path.Combine(Path.GetDirectoryName(rutaExeActual), "OpticaPro.Updater.exe");

                    if (File.Exists(rutaUpdater))
                    {
                        Process.Start(new ProcessStartInfo { FileName = rutaUpdater, UseShellExecute = true });
                    }
                    else
                    {
                        MessageBox.Show("No se encontró el actualizador.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error: " + ex.Message, "Error de ejecución", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                if (update.Mandatory) Application.Current.Shutdown();
            }
            else
            {
                if (update.Mandatory) Application.Current.Shutdown();
            }
        }
    }
}