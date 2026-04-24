using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OpticaProWPF.Views
{
    public partial class PatientsPage : Page
    {
        public ObservableCollection<Patient> FilteredPatients { get; set; } = new ObservableCollection<Patient>();

        public PatientsPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshData();
        }

        private void RefreshData()
        {
            try
            {
                FilteredPatients.Clear();
                var listaGlobal = PatientRepository.GetAllPatients();

                if (listaGlobal != null)
                {
                    foreach (var p in listaGlobal.OrderBy(x => x.FullName))
                    {
                        FilteredPatients.Add(p);
                    }
                }
                UpdateUIState();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error cargando pacientes: {ex.Message}");
            }
        }

        private void UpdateUIState()
        {
            PatientsList.ItemsSource = FilteredPatients;
            TxtTotalPatients.Text = FilteredPatients.Count.ToString();

            bool isEmpty = FilteredPatients.Count == 0;
            EmptyState.Visibility = isEmpty ? Visibility.Visible : Visibility.Collapsed;
            PatientsList.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                var query = SearchBox.Text.ToLower().Trim();
                var all = PatientRepository.GetAllPatients();
                FilteredPatients.Clear();

                if (string.IsNullOrEmpty(query))
                {
                    foreach (var p in all.OrderBy(x => x.FullName)) FilteredPatients.Add(p);
                }
                else
                {
                    var res = all.Where(p =>
                        (p.FullName?.ToLower().Contains(query) ?? false) ||
                        (p.Dni?.Contains(query) ?? false) ||
                        (p.Email?.ToLower().Contains(query) ?? false))
                        .OrderBy(x => x.FullName);

                    foreach (var p in res) FilteredPatients.Add(p);
                }
                UpdateUIState();
            }
            catch { }
        }

        private void AddPatient_Click(object sender, RoutedEventArgs e)
        {
            if (NavigationService != null)
            {
                NavigationService.Navigate(new AddPatientPage());
            }
        }

        private void PatientCard_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.DataContext is Patient p)
            {
                if (NavigationService != null)
                {
                    NavigationService.Navigate(new PatientHistoryPage(p));
                }
            }
        }

        private void ViewHistory_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.DataContext is Patient p)
            {
                if (NavigationService != null)
                {
                    NavigationService.Navigate(new PatientHistoryPage(p));
                }
            }
        }

        private void EditPatient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.DataContext is Patient p)
            {
                if (NavigationService != null)
                {
                    NavigationService.Navigate(new AddPatientPage(p));
                }
            }
        }

        private void DeletePatient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem && menuItem.DataContext is Patient p)
            {
                if (SecurityService.CurrentUserRole != "Admin")
                {
                    MessageBox.Show("Esta acción requiere privilegios de Administrador. \nContacta al gerente.", "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var result = MessageBox.Show(
                    $"¿Está seguro de que desea eliminar a {p.FullName} permanentemente?\nEsta acción no se puede deshacer.",
                    "Eliminar Paciente",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    PatientRepository.DeletePatient(p);
                    RefreshData();
                }
            }
        }
    }
}