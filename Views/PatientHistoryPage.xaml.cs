using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OpticaProWPF.Views
{
    public partial class PatientHistoryPage : Page, INotifyPropertyChanged
    {
        private Patient _currentPatient;

        // Listas originales sin filtrar
        private List<Appointment> _allAppointments;
        private List<ClinicalExam> _allExams;
        private List<Order> _allOrders;

        // Listas filtradas para mostrar en la UI
        private ObservableCollection<Appointment> _filteredAppointments = new ObservableCollection<Appointment>();
        private ObservableCollection<ClinicalExam> _filteredExams = new ObservableCollection<ClinicalExam>();
        private ObservableCollection<Order> _filteredOrders = new ObservableCollection<Order>();

        public event PropertyChangedEventHandler PropertyChanged;

        public Patient CurrentPatient
        {
            get => _currentPatient;
            set { _currentPatient = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Appointment> FilteredAppointments
        {
            get => _filteredAppointments;
            set { _filteredAppointments = value; OnPropertyChanged(); }
        }

        public ObservableCollection<ClinicalExam> FilteredExams
        {
            get => _filteredExams;
            set { _filteredExams = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Order> FilteredOrders
        {
            get => _filteredOrders;
            set { _filteredOrders = value; OnPropertyChanged(); }
        }

        public Visibility AppointmentsEmptyVisibility => _filteredAppointments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        public Visibility ExamsEmptyVisibility => _filteredExams.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        public Visibility OrdersEmptyVisibility => _filteredOrders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        public PatientHistoryPage(Patient patient)
        {
            InitializeComponent();
            this.DataContext = this;
            CurrentPatient = patient;

            RefreshAppointmentsList();
            RefreshExamsList();
            RefreshOrdersList();
        }

        // --- MÉTODOS DE ACTUALIZACIÓN DE DATOS ---

        private void RefreshAppointmentsList()
        {
            try
            {
                if (CurrentPatient != null)
                {
                    _allAppointments = AppointmentRepository.GetByPatient(CurrentPatient.Id) ?? new List<Appointment>();
                    FilterAppointments();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar citas: {ex.Message}");
            }
        }

        private void RefreshExamsList()
        {
            if (CurrentPatient != null)
            {
                _allExams = PatientRepository.GetExamsByPatientId(CurrentPatient.Id);

                if ((_allExams == null || _allExams.Count == 0) && CurrentPatient.ExamHistory != null)
                {
                    _allExams = new List<ClinicalExam>(CurrentPatient.ExamHistory);
                }
                else if (_allExams == null)
                {
                    _allExams = new List<ClinicalExam>();
                }

                CurrentPatient.ExamHistory = _allExams;
                FilterExams();
            }
        }

        private void RefreshOrdersList()
        {
            if (CurrentPatient != null)
            {
                _allOrders = PatientRepository.GetOrdersByPatientId(CurrentPatient.Id);

                if ((_allOrders == null || _allOrders.Count == 0) && CurrentPatient.OrderHistory != null)
                {
                    _allOrders = new List<Order>(CurrentPatient.OrderHistory);
                }
                else if (_allOrders == null)
                {
                    _allOrders = new List<Order>();
                }

                CurrentPatient.OrderHistory = _allOrders;
                FilterOrders();
            }
        }

        // --- LÓGICA DE FILTRADO ---
        // SOLUCIÓN: Usamos el parámetro del evento para obtener el texto, en lugar de llamar al nombre del control

        private void SearchAppointmentsBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = (sender as TextBox)?.Text?.ToLower() ?? "";
            FilterAppointments(query);
        }

        private void FilterAppointments(string query = "")
        {
            if (_allAppointments == null) return;

            var filtered = string.IsNullOrWhiteSpace(query)
                ? _allAppointments
                : _allAppointments.Where(a =>
                    (a.Date?.ToLower().Contains(query) ?? false) ||
                    (a.Reason?.ToLower().Contains(query) ?? false) ||
                    (a.Status?.ToLower().Contains(query) ?? false));

            FilteredAppointments = new ObservableCollection<Appointment>(filtered);
            OnPropertyChanged(nameof(AppointmentsEmptyVisibility));
        }

        private void SearchExamsBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = (sender as TextBox)?.Text?.ToLower() ?? "";
            FilterExams(query);
        }

        private void FilterExams(string query = "")
        {
            if (_allExams == null) return;

            var filtered = string.IsNullOrWhiteSpace(query)
                ? _allExams
                : _allExams.Where(ex =>
                    (ex.Date?.ToLower().Contains(query) ?? false) ||
                    (ex.DiagnosticoResumen?.ToLower().Contains(query) ?? false));

            FilteredExams = new ObservableCollection<ClinicalExam>(filtered);
            OnPropertyChanged(nameof(ExamsEmptyVisibility));
        }

        private void SearchOrdersBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string query = (sender as TextBox)?.Text?.ToLower() ?? "";
            FilterOrders(query);
        }

        private void FilterOrders(string query = "")
        {
            if (_allOrders == null) return;

            var filtered = string.IsNullOrWhiteSpace(query)
                ? _allOrders
                : _allOrders.Where(o =>
                    (o.FrameModel?.ToLower().Contains(query) ?? false) ||
                    (o.LensType?.ToLower().Contains(query) ?? false) ||
                    (o.Date?.ToLower().Contains(query) ?? false) ||
                    (o.Status?.ToLower().Contains(query) ?? false));

            FilteredOrders = new ObservableCollection<Order>(filtered);
            OnPropertyChanged(nameof(OrdersEmptyVisibility));
        }

        // --- EVENTOS DE ELIMINACIÓN CON DIÁLOGOS NATIVOS DE WPF ---

        private void DeleteAppointment_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Appointment appointment)
            {
                var result = MessageBox.Show($"¿Está seguro que desea eliminar la cita del {appointment.Date}?", "Confirmar Eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    AppointmentRepository.DeleteAppointment(appointment);
                    RefreshAppointmentsList();
                }
            }
        }

        private void DeleteExam_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is ClinicalExam exam)
            {
                var result = MessageBox.Show($"¿Está seguro que desea eliminar el examen clínico del {exam.Date}?", "Confirmar Eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    PatientRepository.DeleteClinicalExam(exam);
                    RefreshExamsList();
                }
            }
        }

        private void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Order order)
            {
                var result = MessageBox.Show($"¿Está seguro que desea eliminar el pedido de: {order.FrameModel}?", "Confirmar Eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    PatientRepository.DeleteOrder(order);
                    RefreshOrdersList();
                }
            }
        }

        // --- EVENTOS DE NAVEGACIÓN Y ACCIONES RÁPIDAS ---

        private void NewAppointment_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("El módulo de Citas está en proceso de adaptación a WPF.", "Módulo en construcción", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void NewExam_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("El módulo de Nuevo Examen Clínico está en proceso de adaptación a WPF.", "Módulo en construcción", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void EditExam_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is ClinicalExam exam)
            {
                MessageBox.Show("El módulo de Edición de Exámenes está en proceso de adaptación a WPF.", "Módulo en construcción", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void NewOrder_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("El módulo de Nuevo Pedido está en proceso de adaptación a WPF.", "Módulo en construcción", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ViewPayments_Click(object sender, RoutedEventArgs e)
        {
            decimal deuda = 0;
            if (_allOrders != null)
            {
                foreach (var o in _allOrders)
                {
                    if (o.Balance > 0) deuda += o.Balance;
                }
            }

            MessageBox.Show($"El saldo total pendiente a pagar de este paciente es de:\n\n{deuda:C2}", "Estado de Cuenta Consolidado", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (this.NavigationService != null)
            {
                MessageBox.Show("El formulario de Edición de Paciente está en proceso de adaptación a WPF.", "Módulo en construcción", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (this.NavigationService != null && this.NavigationService.CanGoBack)
            {
                this.NavigationService.GoBack();
            }
        }

        private void Page_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Back_Click(null, null);
                e.Handled = true;
            }
        }

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}