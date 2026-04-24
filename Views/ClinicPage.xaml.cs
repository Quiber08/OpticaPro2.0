using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace OpticaProWPF.Views
{
    public partial class ClinicPage : Page
    {
        public ClinicPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            SettingsService.Load();
            var s = SettingsService.Current;

            if (s != null)
            {
                TxtName.Text = s.ClinicName ?? "";
                TxtRuc.Text = s.ClinicRuc ?? "";
                TxtAddress.Text = s.ClinicAddress ?? "";
                TxtCity.Text = s.ClinicCity ?? "";
                TxtPhone.Text = s.ClinicPhone ?? "";
                TxtEmail.Text = s.ClinicEmail ?? "";
                TxtSlogan.Text = s.ClinicSlogan ?? "";
            }

            SyncClientNameFromCloud();
            LoadLogoPreview();
        }

        private async void SyncClientNameFromCloud()
        {
            var s = SettingsService.Current;

            if (string.IsNullOrWhiteSpace(s.ClinicName) || s.ClinicName == "Mi Óptica")
            {
                string myLicense = SecurityService.GetLicenseKey();

                if (!string.IsNullOrEmpty(myLicense) && SupabaseService.Client != null)
                {
                    try
                    {
                        var response = await SupabaseService.Client.From<LicenseModel>()
                            .Where(x => x.LicenseKey == myLicense).Get();

                        var licenseInfo = response.Models.FirstOrDefault();

                        if (licenseInfo != null && !string.IsNullOrWhiteSpace(licenseInfo.ClientName))
                        {
                            s.ClinicName = licenseInfo.ClientName;
                            SettingsService.Save();

                            // Asegurar que la UI se actualice en el hilo correcto
                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                TxtName.Text = s.ClinicName;
                            });
                        }
                    }
                    catch
                    {
                        // Ignorar fallo de conexión
                    }
                }
            }
        }

        // =========================================================================
        // SUBCARPETA ORGANIZADA: OpticaProData\Logotipos
        // =========================================================================
        private string GetLogoFolder()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Logotipos");

            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            return folder;
        }

        private void LoadLogoPreview()
        {
            try
            {
                string fileName = SettingsService.Current.ClinicLogoPath;

                if (string.IsNullOrEmpty(fileName))
                {
                    SetDefaultLogo();
                    return;
                }

                string filePath = Path.Combine(GetLogoFolder(), fileName);

                if (File.Exists(filePath))
                {
                    // LECTURA SIN BLOQUEO EN WPF
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(filePath);
                    bmp.EndInit();

                    ImgLogoPreview.Source = bmp;
                }
                else
                {
                    SetDefaultLogo();
                }
            }
            catch
            {
                SetDefaultLogo();
            }
        }

        private void SetDefaultLogo()
        {
            // Usamos Pack URI de WPF para imágenes en los recursos del proyecto
            try
            {
                ImgLogoPreview.Source = new BitmapImage(new Uri("pack://application:,,,/Assets/StoreLogo.png"));
            }
            catch
            {
                // Si no existe la imagen local, dejamos vacío.
                ImgLogoPreview.Source = null;
            }
        }

        // --- SUBIR IMAGEN DESDE WPF ---
        private void BtnUploadLogo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Microsoft.Win32.OpenFileDialog openPicker = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "Seleccionar Logotipo",
                    Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp",
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
                };

                if (openPicker.ShowDialog() == true)
                {
                    string folder = GetLogoFolder();
                    string extension = Path.GetExtension(openPicker.FileName);
                    string newFileName = $"clinic_logo_custom{extension}"; // Sobrescribe siempre el mismo
                    string destPath = Path.Combine(folder, newFileName);

                    // Copiado de archivo a nuestra carpeta local (sobrescribiendo)
                    File.Copy(openPicker.FileName, destPath, true);

                    SettingsService.Current.ClinicLogoPath = newFileName;
                    SettingsService.Save();

                    LoadLogoPreview();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Detalles: {ex.Message}", "Error al subir imagen", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnRemoveLogo_Click(object sender, RoutedEventArgs e)
        {
            SettingsService.Current.ClinicLogoPath = null;
            SettingsService.Save();
            SetDefaultLogo();
        }

        // --- GUARDADO ---
        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var s = SettingsService.Current;

                s.ClinicName = TxtName.Text;
                s.ClinicRuc = TxtRuc.Text;
                s.ClinicAddress = TxtAddress.Text;
                s.ClinicCity = TxtCity.Text;
                s.ClinicPhone = TxtPhone.Text;
                s.ClinicEmail = TxtEmail.Text;
                s.ClinicSlogan = TxtSlogan.Text;

                SettingsService.Save();

                // Intento en segundo plano para no congelar la UI
                _ = System.Threading.Tasks.Task.Run(async () =>
                {
                    try
                    {
                        string currentLicense = SecurityService.GetLicenseKey();
                        if (!string.IsNullOrEmpty(currentLicense))
                        {
                            await SupabaseService.UpdateClientName(currentLicense, s.ClinicName);
                        }
                    }
                    catch { /* Ignorar error de nube si no hay internet */ }
                });

                MessageBox.Show("La información general de la óptica se actualizó correctamente.", "Guardado Exitoso", MessageBoxButton.OK, MessageBoxImage.Information);

                if (this.NavigationService != null && this.NavigationService.CanGoBack)
                {
                    this.NavigationService.GoBack();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudo guardar la configuración: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (this.NavigationService != null && this.NavigationService.CanGoBack)
            {
                this.NavigationService.GoBack();
            }
        }
    }
}