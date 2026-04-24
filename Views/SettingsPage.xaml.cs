using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using OpticaPro.Services; // Asegúrate de que este namespace coincida con tu proyecto

namespace OpticaProWPF.Views
{
    public partial class SettingsPage : Page
    {
        private bool _isLoaded = false;

        // =========================================================================
        // 1. DEFINIMOS LA VERSIÓN ACTUAL DEL SISTEMA
        // =========================================================================
        private readonly string AppCurrentVersion = "1.6.1.0";

        public SettingsPage()
        {
            InitializeComponent();
            TxtAppVersion.Text = $"Versión {AppCurrentVersion} - © 2026 OpticaPro";
        }

        // Este nombre ahora coincide exactamente con el "Loaded='Page_Loaded'" de tu XAML
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is MainWindow mainWindow)
            {
                // Sincronizar Datos Usuario
                // NOTA: Si SidebarProfileName da error porque no existe en MainWindow.xaml, 
                // puedes comentar temporalmente las siguientes 5 líneas de código.
                /*
                string nombreActual = mainWindow.SidebarProfileName?.Text;
                if (!string.IsNullOrEmpty(nombreActual))
                {
                    BigProfileName.Text = nombreActual.ToUpper();
                }
                */
            }
            _isLoaded = true;
        }

        // Navegación adaptada a WPF
        private void EditAccount_Click(object sender, RoutedEventArgs e) => NavigationService?.Navigate(new AccountPage());
        private void OpenBackup_Click(object sender, RoutedEventArgs e) => NavigationService?.Navigate(new BackupPage());
        private void EditClinic_Click(object sender, RoutedEventArgs e) => NavigationService?.Navigate(new ClinicPage());
        private void EditProfessional_Click(object sender, RoutedEventArgs e) => NavigationService?.Navigate(new ProfessionalPage());
        private void ManageUsers_Click(object sender, RoutedEventArgs e) => NavigationService?.Navigate(new UsersPage());

        private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            // En WPF usamos el cursor de "Cargando" (Reloj de arena)
            Mouse.OverrideCursor = Cursors.Wait;

            try
            {
                var updateInfo = await SupabaseService.CheckForUpdates();

                // Restauramos el cursor a la normalidad
                Mouse.OverrideCursor = null;

                if (updateInfo != null && !string.IsNullOrEmpty(updateInfo.Version))
                {
                    Version currentVersion = new Version(AppCurrentVersion);
                    Version latestVersion = new Version(updateInfo.Version);

                    if (latestVersion > currentVersion)
                    {
                        // Usamos MessageBox nativo de WPF
                        var result = MessageBox.Show(
                            $"Notas de la versión:\n{updateInfo.Notes}\n\n¿Deseas descargarla e instalarla ahora?",
                            $"¡Nueva Versión {updateInfo.Version} Disponible!",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Information);

                        if (result == MessageBoxResult.Yes)
                        {
                            AbrirActualizador();
                        }
                    }
                    else
                    {
                        AbrirActualizador(true);
                    }
                }
                else
                {
                    AbrirActualizador(true);
                }
            }
            catch
            {
                Mouse.OverrideCursor = null;
                AbrirActualizador(true);
            }
        }

        private void ShowUpToDateMessage()
        {
            AbrirActualizador(true);
        }

        // =========================================================================
        // MÉTODO INFALIBLE PARA ENCONTRAR LA RUTA REAL (WPF)
        // =========================================================================
        private void AbrirActualizador(bool esMensajeAlDia = false)
        {
            try
            {
                // 1. Pide a Windows la ruta EXACTA del .exe que está corriendo ahora mismo
                string rutaExeActual = Process.GetCurrentProcess().MainModule.FileName;

                // 2. Extrae solo la carpeta real donde vive
                string carpetaBase = Path.GetDirectoryName(rutaExeActual);

                // 3. Combina la carpeta con el actualizador
                string rutaUpdater = Path.Combine(carpetaBase, "OpticaPro.Updater.exe");

                if (File.Exists(rutaUpdater))
                {
                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        FileName = rutaUpdater,
                        UseShellExecute = true
                    };
                    Process.Start(startInfo);
                }
                else
                {
                    string mensaje = esMensajeAlDia
                        ? $"Tienes la última versión instalada ({AppCurrentVersion}).\n\nSin embargo, falta el archivo actualizador en:\n{rutaUpdater}"
                        : $"No se encontró el actualizador en:\n{rutaUpdater}\n\nAsegúrate de pegarlo ahí.";

                    MessageBox.Show(mensaje, esMensajeAlDia ? "Todo al día" : "Archivo no encontrado", MessageBoxButton.OK, esMensajeAlDia ? MessageBoxImage.Information : MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir el actualizador: " + ex.Message, "Error de ejecución", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}