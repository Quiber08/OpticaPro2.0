using OpticaPro.Services;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace OpticaProWPF.Views
{
    public partial class AccountPage : Page
    {
        private string _tempImagePath = null;

        public AccountPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                // Cargar Nombre desde el SecurityService global
                TxtUserNameInput.Text = SecurityService.CurrentUserName ?? "";

                // Cargar Foto
                UpdateProfilePicDisplay(SecurityService.CurrentProfileImage, SecurityService.CurrentUserName);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando perfil: {ex.Message}");
            }
        }

        // =========================================================================
        // SUBCARPETA ORGANIZADA: OpticaProData\Profiles
        // =========================================================================
        private string GetProfilesFolder()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Profiles");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            return folder;
        }

        // --- CAMBIO DE FOTO (WPF Nativo) ---
        private void BtnChangePhoto_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Microsoft.Win32.OpenFileDialog openPicker = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "Selecciona tu foto de perfil",
                    Filter = "Imágenes|*.jpg;*.jpeg;*.png",
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
                };

                if (openPicker.ShowDialog() == true)
                {
                    string folder = GetProfilesFolder();
                    string extension = Path.GetExtension(openPicker.FileName);
                    string newFileName = $"admin_profile_{DateTime.Now.Ticks}{extension}";
                    string destPath = Path.Combine(folder, newFileName);

                    // Copiado de archivo a nuestra carpeta segura local
                    File.Copy(openPicker.FileName, destPath, true);

                    _tempImagePath = destPath; // Guardamos la ruta temporal completa

                    // Actualizamos vista previa
                    UpdateProfilePicDisplay(_tempImagePath, TxtUserNameInput.Text);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo cargar la foto: " + ex.Message, "Error de Imagen", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- LECTURA INFALIBLE PARA EVITAR BLOQUEOS EN WPF ---
        private void UpdateProfilePicDisplay(string path, string name)
        {
            ProfilePicPreviewBrush.ImageSource = null;

            if (!string.IsNullOrEmpty(path))
            {
                string fullPath = path;

                // Si es solo el nombre del archivo (como está guardado en DB), construimos la ruta completa
                if (!Path.IsPathRooted(path))
                {
                    fullPath = Path.Combine(GetProfilesFolder(), path);
                }

                if (File.Exists(fullPath))
                {
                    try
                    {
                        BitmapImage bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad; // Crucial en WPF para soltar el archivo
                        bmp.UriSource = new Uri(fullPath);
                        bmp.EndInit();

                        ProfilePicPreviewBrush.ImageSource = bmp;
                        TxtInitialsPreview.Visibility = Visibility.Collapsed; // Ocultamos las iniciales si hay foto
                        return; // Salimos de la función con éxito
                    }
                    catch { }
                }
            }

            // Si no hay foto válida, mostramos las iniciales
            TxtInitialsPreview.Visibility = Visibility.Visible;
            if (!string.IsNullOrEmpty(name))
            {
                var parts = name.Trim().Split(' ');
                string initials = parts[0].Substring(0, 1).ToUpper();
                if (parts.Length > 1) initials += parts[1].Substring(0, 1).ToUpper();
                TxtInitialsPreview.Text = initials;
            }
            else
            {
                TxtInitialsPreview.Text = "U"; // Default
            }
        }

        // --- GUARDAR PERFIL (NOMBRE Y FOTO) ---
        private void BtnSaveProfile_Click(object sender, RoutedEventArgs e)
        {
            string newName = TxtUserNameInput.Text.Trim();
            if (string.IsNullOrEmpty(newName))
            {
                MessageBox.Show("El nombre no puede estar vacío.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Usamos la nueva foto si eligió una (solo guardamos el nombre del archivo), o mantenemos la actual
            string finalImage = SecurityService.CurrentProfileImage;

            if (_tempImagePath != null)
            {
                finalImage = Path.GetFileName(_tempImagePath);
            }

            try
            {
                // Guardar y notificar a MainWindow (o a la DB a través de tu servicio)
                SecurityService.UpdateProfile(newName, finalImage);

                MessageBox.Show("Tu nombre y foto se han guardado correctamente.", "Perfil Actualizado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error al guardar: {ex.Message}", "Error Crítico", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // --- CAMBIAR CONTRASEÑA ---
        private void BtnChangePass_Click(object sender, RoutedEventArgs e)
        {
            string current = PbCurrent.Password;
            string newP = PbNew.Password;
            string confirm = PbConfirm.Password;

            if (string.IsNullOrEmpty(current))
            {
                MessageBox.Show("Debes ingresar tu contraseña actual para autorizar el cambio.", "Seguridad", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(newP))
            {
                MessageBox.Show("La nueva contraseña no puede estar vacía.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (newP != confirm)
            {
                MessageBox.Show("Las nuevas contraseñas no coinciden.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool success = SecurityService.ChangePassword(current, newP);

            if (success)
            {
                PbCurrent.Password = "";
                PbNew.Password = "";
                PbConfirm.Password = "";
                MessageBox.Show("Tu contraseña ha sido actualizada y está protegida.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("La contraseña actual que ingresaste es incorrecta.", "Autenticación Fallida", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}