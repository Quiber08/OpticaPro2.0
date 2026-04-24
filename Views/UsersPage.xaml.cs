using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace OpticaProWPF.Views
{
    // ==========================================
    // CONVERTIDOR DE IMAGEN WPF (Debe estar en este namespace)
    // ==========================================
    public class ImagePathConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is string path && !string.IsNullOrEmpty(path))
            {
                try
                {
                    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Profiles");
                    string fullPath = Path.Combine(folder, path);

                    if (File.Exists(fullPath))
                    {
                        BitmapImage bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad; // Permite liberar el archivo
                        bmp.UriSource = new Uri(fullPath);
                        bmp.EndInit();
                        return bmp;
                    }
                }
                catch { }
            }
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => throw new NotImplementedException();
    }


    // ==========================================
    // CLASE PRINCIPAL
    // ==========================================
    public partial class UsersPage : Page
    {
        private ObservableCollection<AppUser> _usersList = new ObservableCollection<AppUser>();
        private string _tempSelectedImagePath = null;

        public UsersPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadUsers();
        }

        // Crea/Obtiene el directorio local de perfiles
        public static string GetProfilesFolder()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Profiles");
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            return folder;
        }

        private void LoadUsers()
        {
            _usersList.Clear();
            var users = UserRepository.GetAllUsers();

            if (users != null)
            {
                foreach (var user in users.OrderBy(u => u.Role).ThenBy(u => u.FullName))
                {
                    _usersList.Add(user);
                }
            }

            FilterUsers(SearchBox.Text);
        }

        private void FilterUsers(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                UserGridView.ItemsSource = _usersList;
                EmptyStatePanel.Visibility = _usersList.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                var filtered = _usersList.Where(u =>
                    (u.FullName != null && u.FullName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (u.Username != null && u.Username.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) ||
                    (u.Role != null && u.Role.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                ).ToList();

                UserGridView.ItemsSource = filtered;
                EmptyStatePanel.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterUsers(SearchBox.Text);
        }

        private void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Módulo para Agregar/Editar Usuarios en construcción.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is AppUser user)
            {
                MessageBox.Show($"Módulo para Editar a '{user.FullName}' en construcción.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is AppUser user)
            {
                if (user.Username == SecurityService.CurrentUserName)
                {
                    MessageBox.Show("No puedes eliminar tu propia cuenta mientras estás en la sesión activa.", "Acción Denegada", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var result = MessageBox.Show(
                    $"¿Estás seguro de que deseas eliminar permanentemente a {user.FullName} ({user.Role})?\nEsta acción es irreversible.",
                    "Eliminar Usuario",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Error);

                if (result == MessageBoxResult.Yes)
                {
                    UserRepository.DeleteUser(user.Id);
                    LoadUsers();
                }
            }
        }

        private void ResetPass_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Módulo de Reset de Clave en construcción para WPF.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private string PickImageWPF()
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog
            {
                DefaultExt = ".jpg",
                Filter = "Imágenes|*.jpg;*.jpeg;*.png"
            };

            if (dlg.ShowDialog() == true)
            {
                return dlg.FileName;
            }
            return null;
        }
    }
}