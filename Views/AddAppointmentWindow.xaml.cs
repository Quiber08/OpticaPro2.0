using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OpticaProWPF.Views
{
    public partial class AddAppointmentWindow : Window
    {
        private Appointment _appointmentToEdit;
        private bool _isEditing = false;
        private Patient _selectedPatient;
        private List<Patient> _allPatientsCache;

        public AddAppointmentWindow()
        {
            InitializeComponent();
            PopulateTimeSlots();

            // Asignar fecha actual por defecto
            PickDate.SelectedDate = DateTime.Now;
        }

        public AddAppointmentWindow(Patient patient) : this()
        {
            if (patient != null)
            {
                SetSelectedPatient(patient);
            }
        }

        public AddAppointmentWindow(Appointment appointment) : this()
        {
            if (appointment != null)
            {
                _appointmentToEdit = appointment;
                _isEditing = true;
                LoadAppointmentData();
            }
        }

        // ==========================================
        // LÓGICA DE INICIALIZACIÓN
        // ==========================================
        private void PopulateTimeSlots()
        {
            // Llenar el ComboBox con horas cada 15 minutos de 08:00 a 20:00
            for (int h = 8; h <= 20; h++)
            {
                for (int m = 0; m < 60; m += 15)
                {
                    CmbTime.Items.Add($"{h:D2}:{m:D2}");
                }
            }
        }

        private void SetSelectedPatient(Patient patient)
        {
            _selectedPatient = patient;
            if (_selectedPatient != null)
            {
                TxtPatientName.Text = _selectedPatient.FullName;
                TxtPatientName.Foreground = System.Windows.Media.Brushes.Black;

                PatientDetailPanel.Visibility = Visibility.Visible;
                LblPatientPhone.Text = $"📞 Teléfono: {_selectedPatient.Phone ?? "No registrado"}";
                LblPatientCity.Text = $"📍 Ubicación: {_selectedPatient.City ?? "No registrada"}";
            }
        }

        private void LoadAppointmentData()
        {
            if (_appointmentToEdit == null) return;

            this.Title = "Editar Cita Existente - OpticaPro";

            var allPatients = PatientRepository.GetAllPatients();
            var patient = allPatients.FirstOrDefault(p => p.Id == _appointmentToEdit.PatientId);

            if (patient != null)
            {
                SetSelectedPatient(patient);
            }
            else
            {
                TxtPatientName.Text = _appointmentToEdit.PatientName;
                TxtPatientName.Foreground = System.Windows.Media.Brushes.Black;
            }

            if (DateTime.TryParse(_appointmentToEdit.Date, out DateTime dateValue))
            {
                PickDate.SelectedDate = dateValue;
            }

            if (!string.IsNullOrEmpty(_appointmentToEdit.Time))
            {
                CmbTime.SelectedItem = _appointmentToEdit.Time;
            }

            TxtReason.Text = _appointmentToEdit.Reason;
        }

        // ==========================================
        // OVERLAY BUSCADOR DE PACIENTES
        // ==========================================
        private void BtnOpenSearch_Click(object sender, RoutedEventArgs e)
        {
            if (_allPatientsCache == null)
            {
                _allPatientsCache = PatientRepository.GetAllPatients() ?? new List<Patient>();
            }

            PatientSearchResultsList.ItemsSource = _allPatientsCache;
            TxtSearchPatient.Text = "";
            SearchOverlay.Visibility = Visibility.Visible;
            TxtSearchPatient.Focus();
        }

        private void CloseOverlay_Click(object sender, RoutedEventArgs e)
        {
            SearchOverlay.Visibility = Visibility.Collapsed;
        }

        private void TxtSearchPatient_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_allPatientsCache == null) return;

            var query = TxtSearchPatient.Text.ToLower().Trim();

            if (string.IsNullOrWhiteSpace(query))
            {
                PatientSearchResultsList.ItemsSource = _allPatientsCache;
            }
            else
            {
                PatientSearchResultsList.ItemsSource = _allPatientsCache.Where(p =>
                    (p.FullName != null && p.FullName.ToLower().Contains(query)) ||
                    (p.Dni != null && p.Dni.Contains(query))
                ).ToList();
            }
        }

        private void PatientSearchResultsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PatientSearchResultsList.SelectedItem is Patient selected)
            {
                SetSelectedPatient(selected);
                SearchOverlay.Visibility = Visibility.Collapsed;
                PatientSearchResultsList.SelectedItem = null; // Limpiar selección
            }
        }

        // ==========================================
        // GUARDADO Y CANCELACIÓN
        // ==========================================
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            ErrorPanel.Visibility = Visibility.Collapsed;

            if (_selectedPatient == null && !_isEditing)
            {
                ShowError("Debe seleccionar un paciente para continuar.");
                return;
            }

            string patientIdToSave = _selectedPatient?.Id ?? _appointmentToEdit?.PatientId;
            string patientNameToSave = _selectedPatient?.FullName ?? _appointmentToEdit?.PatientName;

            if (string.IsNullOrEmpty(patientIdToSave))
            {
                ShowError("Error identificando al paciente.");
                return;
            }

            if (PickDate.SelectedDate == null)
            {
                ShowError("Por favor, seleccione una fecha válida.");
                return;
            }

            if (CmbTime.SelectedItem == null)
            {
                ShowError("Por favor, seleccione una hora para la cita.");
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtReason.Text))
            {
                ShowError("Es necesario ingresar un motivo para la consulta.");
                return;
            }

            try
            {
                string dateStr = PickDate.SelectedDate.Value.ToString("dd/MM/yyyy");
                string timeStr = CmbTime.SelectedItem.ToString();
                string reason = TxtReason.Text.Trim();

                if (_isEditing && _appointmentToEdit != null)
                {
                    _appointmentToEdit.PatientId = patientIdToSave;
                    _appointmentToEdit.PatientName = patientNameToSave;
                    _appointmentToEdit.Date = dateStr;
                    _appointmentToEdit.Time = timeStr;
                    _appointmentToEdit.Reason = reason;

                    AppointmentRepository.UpdateAppointment(_appointmentToEdit);
                }
                else
                {
                    var newAppt = new Appointment
                    {
                        Id = Guid.NewGuid().ToString(),
                        PatientId = patientIdToSave,
                        PatientName = patientNameToSave,
                        Date = dateStr,
                        Time = timeStr,
                        Reason = reason,
                        Status = "Pendiente"
                    };

                    AppointmentRepository.AddAppointment(newAppt);
                }

                this.Close();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error crítico al guardar: {ex.Message}");
                ShowError("Ocurrió un error interno al intentar guardar la cita.");
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void ShowError(string message)
        {
            TxtErrorMessage.Text = message;
            ErrorPanel.Visibility = Visibility.Visible;
        }
    }
}