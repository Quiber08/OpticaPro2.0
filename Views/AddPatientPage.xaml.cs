using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OpticaProWPF.Views
{
    public partial class AddPatientPage : Page
    {
        private Patient _existingPatient;
        private bool _isEditingMode = false;

        // ==========================================
        // CONSTRUCTOR ADAPTADO PARA WPF
        // ==========================================
        public AddPatientPage(Patient patientToEdit = null)
        {
            InitializeComponent();

            if (patientToEdit != null)
            {
                _existingPatient = patientToEdit;
                _isEditingMode = true;
            }
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (_isEditingMode)
            {
                LoadPatientData();
                PageTitle.Text = "Editar Paciente";
                PageSubtitle.Text = $"Modificando expediente de {_existingPatient.FullName}";
                BtnSave.Content = "Guardar Cambios";
            }
            else
            {
                PageTitle.Text = "Registrar Nuevo Paciente";
                PageSubtitle.Text = "Complete la información clínica y personal requerida.";
                BtnSave.Content = "Guardar Paciente";
            }
        }

        private void LoadPatientData()
        {
            if (_existingPatient == null) return;

            TxtFullName.Text = _existingPatient.FullName ?? "";
            TxtDni.Text = _existingPatient.Dni ?? "";
            TxtPhone.Text = _existingPatient.Phone ?? "";
            TxtEmail.Text = _existingPatient.Email ?? "";
            TxtAddress.Text = _existingPatient.Address ?? "";
            TxtOccupation.Text = _existingPatient.Occupation ?? "";
            TxtCity.Text = _existingPatient.City ?? "";
            TxtAge.Text = _existingPatient.Age.ToString();

            // Cargar la Fecha de Nacimiento en DatePicker de WPF
            if (!string.IsNullOrEmpty(_existingPatient.DateOfBirth) && DateTime.TryParse(_existingPatient.DateOfBirth, out DateTime dob))
            {
                DpDateOfBirth.SelectedDate = dob;
            }
        }

        // ==========================================
        // CÁLCULO DE EDAD AUTOMÁTICO
        // ==========================================
        private void DpDateOfBirth_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DpDateOfBirth.SelectedDate.HasValue)
            {
                var birthDate = DpDateOfBirth.SelectedDate.Value.Date;
                var today = DateTime.Today;

                var age = today.Year - birthDate.Year;

                if (birthDate.Date > today.AddYears(-age))
                {
                    age--;
                }

                TxtAge.Text = age >= 0 ? age.ToString() : "0";
            }
        }

        // ==========================================
        // VALIDACIÓN ESTRICTA DE NÚMEROS (WPF)
        // ==========================================
        private void TxtNumeric_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Solo permite números usando Expresiones Regulares
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }

        // ==========================================
        // GUARDADO Y VALIDACIÓN
        // ==========================================
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            AlertPanel.Visibility = Visibility.Collapsed;

            if (!ValidateForm())
            {
                return;
            }

            try
            {
                SavePatientToDatabase();
            }
            catch (Exception ex)
            {
                ShowError($"Error crítico al guardar: {ex.Message}");
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(TxtFullName.Text))
            {
                ShowError("El nombre del paciente es obligatorio.");
                TxtFullName.Focus();
                return false;
            }

            if (TxtFullName.Text.Trim().Length < 3)
            {
                ShowError("El nombre es demasiado corto. Ingrese nombre y apellido.");
                TxtFullName.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(TxtDni.Text))
            {
                ShowError("La Cédula o DNI es obligatoria.");
                TxtDni.Focus();
                return false;
            }

            if (TxtDni.Text.Trim().Length != 10)
            {
                ShowError("La Cédula debe tener exactamente 10 dígitos.");
                TxtDni.Focus();
                return false;
            }

            if (string.IsNullOrWhiteSpace(TxtPhone.Text))
            {
                ShowError("El teléfono es obligatorio.");
                TxtPhone.Focus();
                return false;
            }

            if (TxtPhone.Text.Trim().Length != 10)
            {
                ShowError("El teléfono debe tener 10 dígitos.");
                TxtPhone.Focus();
                return false;
            }

            if (!string.IsNullOrWhiteSpace(TxtEmail.Text))
            {
                string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
                if (!Regex.IsMatch(TxtEmail.Text, emailPattern))
                {
                    ShowError("El formato del correo electrónico no es válido.");
                    TxtEmail.Focus();
                    return false;
                }
            }

            return true;
        }

        private async void SavePatientToDatabase()
        {
            string fullName = TxtFullName.Text.Trim();
            string dni = TxtDni.Text.Trim();
            string phone = TxtPhone.Text.Trim();
            string email = TxtEmail.Text.Trim();
            string address = TxtAddress.Text.Trim();
            string occupation = TxtOccupation.Text.Trim();
            string city = TxtCity.Text.Trim();

            // Parsing seguro para TxtAge (reemplazo de NumberBox)
            int ageInt = 0;
            int.TryParse(TxtAge.Text, out ageInt);

            string dob = DpDateOfBirth.SelectedDate.HasValue ? DpDateOfBirth.SelectedDate.Value.ToString("dd/MM/yyyy") : "";

            if (_isEditingMode && _existingPatient != null)
            {
                _existingPatient.FullName = fullName;
                _existingPatient.Dni = dni;
                _existingPatient.Phone = phone;
                _existingPatient.Email = email;
                _existingPatient.Address = address;
                _existingPatient.Occupation = occupation;
                _existingPatient.City = city;
                _existingPatient.Age = ageInt;
                _existingPatient.DateOfBirth = dob;

                PatientRepository.UpdatePatient(_existingPatient);

                ShowSuccess("Paciente actualizado correctamente.");
            }
            else
            {
                var newPatient = new Patient
                {
                    Id = Guid.NewGuid().ToString(),
                    FullName = fullName,
                    Dni = dni,
                    Phone = phone,
                    Email = email,
                    Address = address,
                    Occupation = occupation,
                    City = city,
                    Age = ageInt,
                    DateOfBirth = dob
                };

                PatientRepository.AddPatient(newPatient);

                ShowSuccess("Paciente registrado exitosamente.");
            }
        }

        // ==========================================
        // SISTEMA DE ALERTAS EN PANTALLA (WPF)
        // ==========================================
        private void ShowError(string message)
        {
            AlertPanel.Background = new SolidColorBrush(Color.FromRgb(254, 242, 242)); // Rojo muy claro
            AlertPanel.BorderBrush = new SolidColorBrush(Color.FromRgb(254, 202, 202));
            AlertIcon.Text = "\uEA39"; // Icono de error
            AlertIcon.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
            AlertText.Text = message;
            AlertText.Foreground = new SolidColorBrush(Color.FromRgb(153, 27, 27));

            AlertPanel.Visibility = Visibility.Visible;
        }

        private async void ShowSuccess(string message)
        {
            AlertPanel.Background = new SolidColorBrush(Color.FromRgb(240, 253, 244)); // Verde muy claro
            AlertPanel.BorderBrush = new SolidColorBrush(Color.FromRgb(167, 243, 208));
            AlertIcon.Text = "\uE8FB"; // Icono de check
            AlertIcon.Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129));
            AlertText.Text = message;
            AlertText.Foreground = new SolidColorBrush(Color.FromRgb(6, 95, 70));

            AlertPanel.Visibility = Visibility.Visible;

            await Task.Delay(1500); // Esperar 1.5s antes de regresar
            GoBack();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            GoBack();
        }

        private void GoBack()
        {
            if (this.NavigationService != null && this.NavigationService.CanGoBack)
            {
                this.NavigationService.GoBack();
            }
        }
    }
}