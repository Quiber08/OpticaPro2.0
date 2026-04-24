using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OpticaProWPF.Views
{
    public partial class AppointmentsPage : Page
    {
        public ObservableCollection<Appointment> AllAppointments { get; set; } = new ObservableCollection<Appointment>();
        public ObservableCollection<Appointment> PendingAppointments { get; set; } = new ObservableCollection<Appointment>();
        public ObservableCollection<Appointment> CompletedAppointments { get; set; } = new ObservableCollection<Appointment>();
        public ObservableCollection<Appointment> CanceledAppointments { get; set; } = new ObservableCollection<Appointment>();

        private List<Appointment> _masterList = new List<Appointment>();

        public AppointmentsPage()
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
                var data = AppointmentRepository.GetAllAppointments() ?? new List<Appointment>();

                _masterList = data
                    .OrderByDescending(a => ParseDate(a.Date))
                    .ThenBy(a => a.Time)
                    .ToList();

                ApplyFilters();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando citas: {ex.Message}");
            }
        }

        private void ApplyFilters()
        {
            string query = SearchBox.Text?.ToLower() ?? "";
            DateTime? filterDate = FilterDate.SelectedDate;

            var filtered = _masterList.Where(a =>
            {
                bool matchesText = string.IsNullOrEmpty(query) ||
                                   (a.PatientName != null && a.PatientName.ToLower().Contains(query)) ||
                                   (a.Reason != null && a.Reason.ToLower().Contains(query));

                bool matchesDate = true;
                if (filterDate.HasValue)
                {
                    string targetDate = filterDate.Value.ToString("dd/MM/yyyy");
                    matchesDate = a.Date == targetDate;
                }

                return matchesText && matchesDate;
            }).ToList();

            AllAppointments.Clear();
            PendingAppointments.Clear();
            CompletedAppointments.Clear();
            CanceledAppointments.Clear();

            foreach (var appt in filtered)
            {
                SetVisualProperties(appt);

                AllAppointments.Add(appt);

                string status = appt.Status?.ToLower() ?? "";
                if (status.Contains("pendiente"))
                {
                    PendingAppointments.Add(appt);
                }
                else if (status.Contains("completada") || status.Contains("finalizada"))
                {
                    CompletedAppointments.Add(appt);
                }
                else if (status.Contains("cancelada") || status.Contains("anulada"))
                {
                    CanceledAppointments.Add(appt);
                }
            }

            ListAll.ItemsSource = AllAppointments;
            ListPending.ItemsSource = PendingAppointments;
            ListCompleted.ItemsSource = CompletedAppointments;
            ListCanceled.ItemsSource = CanceledAppointments;

            UpdateUIStats();
            UpdateEmptyStates();
        }

        private void UpdateUIStats()
        {
            TxtStatsTotal.Text = AllAppointments.Count.ToString();
            TxtStatsPending.Text = PendingAppointments.Count.ToString();

            string todayStr = DateTime.Now.ToString("dd/MM/yyyy");
            int todayCount = AllAppointments.Count(a => a.Date == todayStr);
            TxtStatsToday.Text = todayCount.ToString();
        }

        private void UpdateEmptyStates()
        {
            EmptyAll.Visibility = AllAppointments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyPending.Visibility = PendingAppointments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyCompleted.Visibility = CompletedAppointments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            EmptyCanceled.Visibility = CanceledAppointments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SetVisualProperties(Appointment appt)
        {
            string status = appt.Status?.ToLower() ?? "";

            if (status.Contains("pendiente"))
            {
                appt.StatusColorBrush = new SolidColorBrush(Color.FromRgb(245, 158, 11)); // Warning
                appt.StatusBackgroundBrush = new SolidColorBrush(Color.FromRgb(254, 243, 199));
                appt.StatusTextBrush = new SolidColorBrush(Color.FromRgb(217, 119, 6));
            }
            else if (status.Contains("completada"))
            {
                appt.StatusColorBrush = new SolidColorBrush(Color.FromRgb(16, 185, 129)); // Success
                appt.StatusBackgroundBrush = new SolidColorBrush(Color.FromRgb(209, 250, 229));
                appt.StatusTextBrush = new SolidColorBrush(Color.FromRgb(4, 120, 87));
            }
            else if (status.Contains("cancelada"))
            {
                appt.StatusColorBrush = new SolidColorBrush(Color.FromRgb(239, 68, 68)); // Danger
                appt.StatusBackgroundBrush = new SolidColorBrush(Color.FromRgb(254, 226, 226));
                appt.StatusTextBrush = new SolidColorBrush(Color.FromRgb(185, 28, 28));
            }
            else
            {
                appt.StatusColorBrush = new SolidColorBrush(Color.FromRgb(148, 163, 184)); // Gray
                appt.StatusBackgroundBrush = new SolidColorBrush(Color.FromRgb(241, 245, 249));
                appt.StatusTextBrush = new SolidColorBrush(Color.FromRgb(71, 85, 105));
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();

        private void FilterDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private void BtnClearFilter_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            FilterDate.SelectedDate = null;
            ApplyFilters();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => LoadData();

        // ==========================================
        // TRUCO WPF: Abrir ContextMenu con Clic Izquierdo
        // ==========================================
        private void BtnOptions_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.ContextMenu != null)
            {
                btn.ContextMenu.DataContext = btn.Tag; // Pasamos el Appointment al ContextMenu
                btn.ContextMenu.PlacementTarget = btn;
                btn.ContextMenu.IsOpen = true;
            }
        }

        // ==========================================
        // ACCIONES DE CITA
        // ==========================================
        private void BtnNew_Click(object sender, RoutedEventArgs e)
        {
            var window = new AddAppointmentWindow();
            window.ShowDialog();
            LoadData();
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag is Appointment appt)
            {
                var window = new AddAppointmentWindow(appt);
                window.ShowDialog();
                LoadData();
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag is Appointment appt)
            {
                var result = MessageBox.Show(
                    $"¿Confirma que desea eliminar permanentemente la cita de {appt.PatientName}?",
                    "Eliminar Cita",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    AppointmentRepository.DeleteAppointment(appt);
                    LoadData();
                }
            }
        }

        private void BtnComplete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag is Appointment appt)
            {
                UpdateStatus(appt, "Completada");
            }
        }

        private void BtnCancelStatus_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag is Appointment appt)
            {
                var result = MessageBox.Show(
                    "La cita quedará registrada en el sistema como cancelada. ¿Desea continuar?",
                    "Cancelar Cita",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    UpdateStatus(appt, "Cancelada");
                }
            }
        }

        private void UpdateStatus(Appointment appt, string newStatus)
        {
            appt.Status = newStatus;
            AppointmentRepository.UpdateAppointment(appt);
            LoadData();
        }

        private DateTime ParseDate(string dateStr)
        {
            if (DateTime.TryParseExact(dateStr, "dd/MM/yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out DateTime result))
            {
                return result;
            }
            return DateTime.MinValue;
        }
    }
}