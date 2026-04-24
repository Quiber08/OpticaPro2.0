using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using OpticaPro.Services;
using OpticaPro.Models;

namespace OpticaProWPF.Views
{
    public class UserDisplayModel
    {
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public bool IsAdmin { get; set; }
        public string ProfileImagePath { get; set; }
        public BitmapImage ProfileImage { get; set; }
    }

    public partial class LoginWindow : Window
    {
        private UserDisplayModel _selectedUser;
        private TaskCompletionSource<bool> _dialogTcs;

        public LoginWindow()
        {
            InitializeComponent();
            CheckSystemStatus();
            LoadCustomBackground();
        }

        private string GetProfilesFolder()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Profiles");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            return folder;
        }

        // =======================================================
        // GESTIÓN DE FONDO DE PANTALLA (WPF PURO)
        // =======================================================
        private void LoadCustomBackground()
        {
            try
            {
                LoadStretchSetting();
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                string settingsFile = Path.Combine(folder, "bg_setting.txt");

                if (File.Exists(settingsFile))
                {
                    string imageFileName = File.ReadAllText(settingsFile);
                    string imagePath = Path.Combine(folder, imageFileName);

                    if (File.Exists(imagePath))
                    {
                        var bitmapImage = new BitmapImage();
                        bitmapImage.BeginInit();
                        bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                        bitmapImage.UriSource = new Uri(imagePath);
                        bitmapImage.EndInit();
                        BackgroundImage.Source = bitmapImage;
                        return;
                    }
                }

                // Carga la original (Asegúrate de tener esta imagen en Assets con "Acción de compilación: Content")
                string defaultBgPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "login_bg_default.jpg");
                if (File.Exists(defaultBgPath))
                {
                    var bitmapDefault = new BitmapImage();
                    bitmapDefault.BeginInit();
                    bitmapDefault.CacheOption = BitmapCacheOption.OnLoad;
                    bitmapDefault.UriSource = new Uri(defaultBgPath);
                    bitmapDefault.EndInit();
                    BackgroundImage.Source = bitmapDefault;
                }
            }
            catch { }
        }

        private void ChangeBackground_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                OpenFileDialog dlg = new OpenFileDialog
                {
                    Title = "Seleccionar fondo de pantalla",
                    Filter = "Imágenes|*.jpg;*.jpeg;*.png"
                };

                if (dlg.ShowDialog() == true)
                {
                    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string ext = Path.GetExtension(dlg.FileName);
                    string newFileName = "custom_login_bg" + ext;
                    string destPath = Path.Combine(folder, newFileName);

                    File.Copy(dlg.FileName, destPath, true);
                    File.WriteAllText(Path.Combine(folder, "bg_setting.txt"), newFileName);

                    LoadCustomBackground();
                }
            }
            catch (Exception ex)
            {
                ShowError("Error al cargar imagen: " + ex.Message);
            }
        }

        private void RestoreBackground_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                string settingsFile = Path.Combine(folder, "bg_setting.txt");
                string stretchFile = Path.Combine(folder, "bg_stretch.txt");

                if (File.Exists(settingsFile)) File.Delete(settingsFile);
                if (File.Exists(stretchFile)) File.Delete(stretchFile);

                BackgroundImage.Source = null;
                LoadCustomBackground();
            }
            catch { }
        }

        private void ChangeStretch_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag != null)
            {
                string stretchMode = item.Tag.ToString();
                ApplyStretchMode(stretchMode);

                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "bg_stretch.txt"), stretchMode);
            }
        }

        private void ApplyStretchMode(string stretchMode)
        {
            if (Enum.TryParse(stretchMode, out Stretch result))
                BackgroundImage.Stretch = result;
            else
                BackgroundImage.Stretch = Stretch.UniformToFill;
        }

        private void LoadStretchSetting()
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                string file = Path.Combine(folder, "bg_stretch.txt");

                if (File.Exists(file)) ApplyStretchMode(File.ReadAllText(file));
                else ApplyStretchMode("UniformToFill");
            }
            catch { ApplyStretchMode("UniformToFill"); }
        }

        // =======================================================
        // LÓGICA DE INTERFAZ Y LOGIN
        // =======================================================
        private void CheckSystemStatus()
        {
            if (SecurityService.IsAppInitialized()) ShowUserSelection();
            else ShowLicensePanel();
        }

        private void ShowUserSelection()
        {
            PanelLicense.Visibility = Visibility.Collapsed;
            PanelRegister.Visibility = Visibility.Collapsed;
            PanelPassword.Visibility = Visibility.Collapsed;

            UserSelectionList.Visibility = Visibility.Visible;
            LblWelcome.Text = "Iniciar Sesión";
            LblInstruction.Text = "Selecciona tu usuario para acceder.";
            LblError.Text = "";
            LoadUsers();
        }

        private void ShowLicensePanel()
        {
            PanelLicense.Visibility = Visibility.Visible;
            PanelRegister.Visibility = Visibility.Collapsed;
            UserSelectionList.Visibility = Visibility.Collapsed;
            PanelPassword.Visibility = Visibility.Collapsed;

            LblWelcome.Text = "Activación";
            LblInstruction.Text = "Se requiere una licencia válida.";
        }

        private void ShowRegisterPanel()
        {
            PanelRegister.Visibility = Visibility.Visible;
            PanelLicense.Visibility = Visibility.Collapsed;

            LblWelcome.Text = "Registro";
            LblInstruction.Text = "Configura la cuenta administrador.";
        }

        private void ShowPasswordPanel(UserDisplayModel user)
        {
            _selectedUser = user;
            SelectedUserName.Text = user.FullName;

            // En WPF asignamos al ImageSource del ImageBrush definido en el XAML
            SelectedUserPic.ImageSource = user.ProfileImage;

            UserSelectionList.Visibility = Visibility.Collapsed;
            PanelPassword.Visibility = Visibility.Visible;

            LblWelcome.Text = $"Hola, {user.FullName.Split(' ')[0]}";
            LblInstruction.Text = "Ingresa tu contraseña.";
            LblError.Text = "";

            TxtLoginPass.Password = "";
            TxtLoginPass.Focus();
        }

        private void LoadUsers()
        {
            var displayList = new List<UserDisplayModel>();

            var adminModel = new UserDisplayModel
            {
                Username = SecurityService.GetAdminName(),
                FullName = "Administrador",
                Role = "Gerente / Dueño",
                IsAdmin = true,
                ProfileImagePath = SecurityService.CurrentProfileImage
            };
            adminModel.ProfileImage = LoadUserImageSafely(adminModel.ProfileImagePath);
            displayList.Add(adminModel);

            var employees = UserRepository.GetAllUsers();
            if (employees != null)
            {
                foreach (var emp in employees)
                {
                    if (!emp.IsActive) continue;

                    var empModel = new UserDisplayModel
                    {
                        Username = emp.Username,
                        FullName = emp.FullName,
                        Role = emp.Role,
                        IsAdmin = false,
                        ProfileImagePath = emp.ProfileImagePath
                    };
                    empModel.ProfileImage = LoadUserImageSafely(empModel.ProfileImagePath);
                    displayList.Add(empModel);
                }
            }
            UserSelectionList.ItemsSource = displayList;
        }

        private BitmapImage LoadUserImageSafely(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            try
            {
                string photoPath = path.Contains("\\") ? path : Path.Combine(GetProfilesFolder(), path);
                if (File.Exists(photoPath))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(photoPath);
                    bmp.EndInit();
                    return bmp;
                }
            }
            catch { }
            return null;
        }

        private void UserItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is UserDisplayModel user)
            {
                ShowPasswordPanel(user);
            }
        }

        private void BackToUsers_Click(object sender, RoutedEventArgs e) => ShowUserSelection();

        private void TxtLoginPass_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Login_Click(sender, e);
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;
            try
            {
                bool success = _selectedUser.IsAdmin
                    ? SecurityService.Login(SecurityService.GetAdminName(), TxtLoginPass.Password)
                    : SecurityService.Login(_selectedUser.Username, TxtLoginPass.Password);

                if (success) OpenMainWindow();
                else
                {
                    ShowError("Contraseña incorrecta.");
                    TxtLoginPass.Password = "";
                    TxtLoginPass.Focus();
                }
            }
            catch (Exception ex)
            {
                ShowError("Error: " + ex.Message);
            }
        }

        // =======================================================
        // DIÁLOGO PERSONALIZADO (CRISTAL)
        // =======================================================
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

        private async void ForgotPassword_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;

            if (!_selectedUser.IsAdmin)
            {
                var txt = new TextBlock { Text = $"Solo el administrador puede restablecer claves.\nContacta a {SecurityService.GetAdminName()}.", Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap };
                await ShowCustomDialog("Acceso Denegado", txt, "Entendido");
            }
            else
            {
                var txtLicenseVerify = new TextBox { Margin = new Thickness(0, 0, 0, 15), Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), Foreground = Brushes.White, Padding = new Thickness(10) };
                var txtNewPass = new PasswordBox { Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), Foreground = Brushes.White, Padding = new Thickness(10) };

                var panel = new StackPanel();
                panel.Children.Add(new TextBlock { Text = "Ingresa la licencia original para validar.", Foreground = Brushes.LightGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 15) });
                panel.Children.Add(txtLicenseVerify);
                panel.Children.Add(new TextBlock { Text = "Nueva Contraseña", Foreground = Brushes.White, Margin = new Thickness(0, 10, 0, 5) });
                panel.Children.Add(txtNewPass);

                bool result = await ShowCustomDialog("Restablecer Admin", panel, "Cambiar", "Cancelar");

                if (result)
                {
                    if (SecurityService.VerifyMasterLicense(txtLicenseVerify.Text))
                    {
                        if (!string.IsNullOrWhiteSpace(txtNewPass.Password))
                        {
                            SecurityService.UpdateAdminPassword(txtNewPass.Password);
                            await ShowCustomDialog("Éxito", new TextBlock { Text = "Clave actualizada.", Foreground = Brushes.White }, "Ok");
                        }
                    }
                    else ShowError("Licencia incorrecta.");
                }
            }
        }

        // =======================================================
        // REGISTRO Y LICENCIA
        // =======================================================
        private async void ValidateLicense_Click(object sender, RoutedEventArgs e)
        {
            TxtLicense.IsEnabled = false;
            LblError.Text = "Validando...";
            LblError.Foreground = Brushes.White;

            try
            {
                var result = await SupabaseService.ValidateAndRegisterLicense(TxtLicense.Text);
                if (result.isValid)
                {
                    LblError.Text = "";
                    ShowRegisterPanel();
                    if (!string.IsNullOrEmpty(result.clientName)) TxtBusinessName.Text = result.clientName;
                }
                else ShowError(result.message);
            }
            catch (Exception ex) { ShowError("Error: " + ex.Message); }
            finally { TxtLicense.IsEnabled = true; }
        }

        private async void Register_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtRegUser.Text) || string.IsNullOrWhiteSpace(TxtRegPass.Password))
            {
                ShowError("Campos obligatorios vacíos.");
                return;
            }

            try
            {
                await SupabaseService.UpdateClientName(TxtLicense.Text, TxtBusinessName.Text);
                SecurityService.RegisterAdmin(TxtLicense.Text, TxtRegUser.Text, TxtRegPass.Password);
                OpenMainWindow();
            }
            catch { ShowError("Error al registrar."); }
        }

        private void OpenMainWindow()
        {
            MainWindow mainWindow = new MainWindow();
            App.m_window = mainWindow;
            mainWindow.Show(); // En WPF usamos Show()
            this.Close();
        }

        private void ShowError(string message)
        {
            LblError.Foreground = new SolidColorBrush(Color.FromRgb(255, 91, 91));
            LblError.Text = message;
        }
    }
}