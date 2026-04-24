using OpticaPro.Services;
using System;
using System.Windows;
using System.Windows.Controls;

namespace OpticaProWPF.Views
{
    public partial class ProfessionalPage : Page
    {
        public ProfessionalPage()
        {
            InitializeComponent();
        }

        // Reemplazo del OnNavigatedTo de WinUI
        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                // Cargar desde SQLite
                SettingsService.Load();
                var s = SettingsService.Current;

                if (s != null)
                {
                    TxtName.Text = s.DoctorName ?? "";
                    TxtSpecialty.Text = s.DoctorSpecialty ?? "";
                    TxtLicense.Text = s.DoctorLicense ?? "";
                }
            }
            catch (Exception ex)
            {
                // Si falla la carga, mostramos un aviso en consola
                System.Diagnostics.Debug.WriteLine("Error cargando profesional: " + ex.Message);
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. Asegurar que haya una instancia cargada
                if (SettingsService.Current == null)
                {
                    SettingsService.Load();
                }

                // 2. Actualizar objeto en memoria
                var s = SettingsService.Current;
                s.DoctorName = TxtName.Text;
                s.DoctorSpecialty = TxtSpecialty.Text;
                s.DoctorLicense = TxtLicense.Text;

                // 3. Guardar en SQLite (Persistencia Real)
                SettingsService.Save();

                // 4. Confirmación Visual nativa WPF
                MessageBox.Show("Los datos del profesional se han actualizado correctamente en el sistema.", "Guardado Exitoso", MessageBoxButton.OK, MessageBoxImage.Information);

                GoBackSafe();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hubo un problema crítico al guardar: {ex.Message}", "Error de Sistema", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            GoBackSafe();
        }

        private void GoBackSafe()
        {
            if (this.NavigationService != null && this.NavigationService.CanGoBack)
            {
                this.NavigationService.GoBack();
            }
            else if (this.NavigationService != null)
            {
                // Si no hay historial, vamos a SettingsPage por defecto
                this.NavigationService.Navigate(new SettingsPage());
            }
        }
    }
}