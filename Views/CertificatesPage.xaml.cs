using System;
using System.Linq;
using System.Globalization;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using OpticaPro.Models;
using OpticaPro.Services;

namespace OpticaProWPF.Views
{
    public partial class CertificatesPage : Page
    {
        public ObservableCollection<Patient> PatientsListSource { get; set; } = new ObservableCollection<Patient>();

        public CertificatesPage()
        {
            InitializeComponent();
            PickDate.SelectedDate = DateTime.Now;
            LoadPatients();
        }

        private void LoadPatients()
        {
            PatientsListSource.Clear();
            var all = PatientRepository.GetAllPatients();
            if (all != null)
            {
                foreach (var p in all.OrderBy(x => x.FullName))
                {
                    PatientsListSource.Add(p);
                }
            }
            PatientsList.ItemsSource = PatientsListSource;
        }

        // Reemplazo del AutoSuggestBox de WinUI por un TextBox estándar de WPF
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var query = SearchBox.Text.ToLower();
            var all = PatientRepository.GetAllPatients();

            if (all == null) return;

            var filtered = all.Where(p =>
                (p.FullName != null && p.FullName.ToLower().Contains(query)) ||
                (p.Dni != null && p.Dni.Contains(query))
            );

            PatientsListSource.Clear();
            foreach (var p in filtered)
            {
                PatientsListSource.Add(p);
            }
        }

        private void PatientsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PatientsList.SelectedItem is Patient p)
            {
                TxtPatientName.Text = p.FullName ?? "";
                TxtAge.Text = p.Age > 0 ? $"{p.Age} años" : "";
                TxtHistory.Text = !string.IsNullOrEmpty(p.VisualHistory) ? p.VisualHistory : "Ninguno";

                ClearExamFields();

                var exams = PatientRepository.GetExamsByPatientId(p.Id);
                if ((exams == null || exams.Count == 0) && !string.IsNullOrEmpty(p.Dni))
                {
                    exams = PatientRepository.GetExamsByPatientId(p.Dni);
                }

                if (exams != null && exams.Count > 0)
                {
                    CmbExams.ItemsSource = exams;
                    CmbExams.SelectedIndex = 0;

                    // Mostrar barra verde de éxito
                    InfoAutoFill.Visibility = Visibility.Visible;
                }
                else
                {
                    CmbExams.ItemsSource = null;
                    InfoAutoFill.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void CmbExams_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbExams.SelectedItem is ClinicalExam exam)
            {
                // Refracción Principal
                TxtSphereOd.Text = exam.SphereOD ?? ""; TxtSphereOi.Text = exam.SphereOI ?? "";
                TxtCylOd.Text = exam.CylOD ?? ""; TxtCylOi.Text = exam.CylOI ?? "";
                TxtAxisOd.Text = exam.AxisOD ?? ""; TxtAxisOi.Text = exam.AxisOI ?? "";
                TxtAddOd.Text = exam.AddOD ?? ""; TxtAddOi.Text = exam.AddOI ?? "";
                TxtAvOd.Text = exam.AvOD ?? ""; TxtAvOi.Text = exam.AvOI ?? "";
                TxtDip.Text = exam.Dip ?? "";

                // Diagnóstico y Antecedentes
                TxtDiagnostico.Text = exam.DiagnosticoResumen ?? "";
                TxtRecomendacion.Text = exam.Observaciones ?? "";

                var partesAntecedentes = new List<string>();
                if (!string.IsNullOrEmpty(exam.AntecedentesSistemicos)) partesAntecedentes.Add($"Sistémicos: {exam.AntecedentesSistemicos}");
                if (!string.IsNullOrEmpty(exam.AntecedentesOculares)) partesAntecedentes.Add($"Oculares: {exam.AntecedentesOculares}");
                if (partesAntecedentes.Count > 0) TxtHistory.Text = string.Join(" | ", partesAntecedentes);

                // --- GENERACIÓN DE RESÚMENES OPCIONALES ---

                // 1. Motivo
                TxtMotivo.Text = $"{exam.MotivoConsulta}. {exam.HistoriaEnfermedad}".Trim();

                // 2. Queratometría
                string kOd = (!string.IsNullOrEmpty(exam.K1OD) || !string.IsNullOrEmpty(exam.K2OD)) ? $"OD: K1 {exam.K1OD} / K2 {exam.K2OD} a {exam.KAxisOD}°" : "";
                string kOi = (!string.IsNullOrEmpty(exam.K1OI) || !string.IsNullOrEmpty(exam.K2OI)) ? $"OI: K1 {exam.K1OI} / K2 {exam.K2OI} a {exam.KAxisOI}°" : "";
                TxtQueratometria.Text = string.Join("  |  ", new[] { kOd, kOi }.Where(x => !string.IsNullOrEmpty(x)));

                // 3. Salud Ocular
                var salud = new List<string>();
                if (!string.IsNullOrEmpty(exam.CorneaOD) || !string.IsNullOrEmpty(exam.CatarataOD))
                    salud.Add($"Segmento Anterior: Córnea (OD: {exam.CorneaOD}, OI: {exam.CorneaOI}). Cristalino (OD: {exam.CatarataOD}, OI: {exam.CatarataOI}).");
                if (!string.IsNullOrEmpty(exam.FondoRetina) || !string.IsNullOrEmpty(exam.FondoMacula))
                    salud.Add($"Fondo de Ojo: Retina ({exam.FondoRetina}). Mácula ({exam.FondoMacula}).");
                TxtSaludOcular.Text = string.Join("\n", salud);

                // 4. Motilidad
                var motilidad = new List<string>();
                if (!string.IsNullOrEmpty(exam.MotilidadVersiones)) motilidad.Add($"Versiones: {exam.MotilidadVersiones}");
                if (!string.IsNullOrEmpty(exam.CoverTestLejos)) motilidad.Add($"CT Lejos: {exam.CoverTestLejos}");
                if (!string.IsNullOrEmpty(exam.PPC)) motilidad.Add($"PPC: {exam.PPC}");
                TxtMotilidad.Text = string.Join(". ", motilidad);
            }
        }

        private void ChkOpciones_Changed(object sender, RoutedEventArgs e)
        {
            if (TxtMotivo == null) return; // Protección de inicio
            TxtMotivo.Visibility = ChkMotivo.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            TxtQueratometria.Visibility = ChkQueratometria.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            TxtSaludOcular.Visibility = ChkSaludOcular.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            TxtMotilidad.Visibility = ChkMotilidad.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ClearExamFields()
        {
            TxtSphereOd.Text = ""; TxtSphereOi.Text = "";
            TxtCylOd.Text = ""; TxtCylOi.Text = "";
            TxtAxisOd.Text = ""; TxtAxisOi.Text = "";
            TxtAddOd.Text = ""; TxtAddOi.Text = "";
            TxtAvOd.Text = ""; TxtAvOi.Text = "";
            TxtDip.Text = "";
            TxtDiagnostico.Text = ""; TxtRecomendacion.Text = "";
            TxtMotivo.Text = ""; TxtQueratometria.Text = ""; TxtSaludOcular.Text = ""; TxtMotilidad.Text = "";
            ChkMotivo.IsChecked = false; ChkQueratometria.IsChecked = false; ChkSaludOcular.IsChecked = false; ChkMotilidad.IsChecked = false;
        }

        private void SaveOnly_Click(object sender, RoutedEventArgs e)
        {
            // En lugar de guardar, dejé este botón como "Limpiar Formulario" porque ya se guarda al generar PDF.
            PatientsList.SelectedItem = null;
            TxtPatientName.Text = "";
            TxtAge.Text = "";
            TxtHistory.Text = "";
            CmbExams.ItemsSource = null;
            InfoAutoFill.Visibility = Visibility.Collapsed;
            ClearExamFields();
        }

        private void Preview_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtPatientName.Text))
            {
                MessageBox.Show("Por favor, selecciona un paciente primero.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var s = SettingsService.Current;

            var data = new CertificateData
            {
                PatientName = TxtPatientName.Text,
                PatientAge = TxtAge.Text,
                PatientHistory = TxtHistory.Text,
                Date = PickDate.SelectedDate.HasValue ? PickDate.SelectedDate.Value.ToString("dd 'de' MMMM 'de' yyyy", new CultureInfo("es-ES")) : DateTime.Now.ToString("dd/MM/yyyy"),

                ClinicName = s?.ClinicName ?? "Óptica Pro",
                ClinicAddress = s?.ClinicAddress ?? "",
                ClinicPhone = s?.ClinicPhone ?? "",
                ClinicRuc = s?.ClinicRuc ?? "",

                DoctorName = s?.DoctorName ?? "Dr. Especialista",
                DoctorSpecialty = s?.DoctorSpecialty ?? "Optometría",
                DoctorLicense = s?.DoctorLicense ?? "",

                SphereOD = TxtSphereOd.Text,
                CylOD = TxtCylOd.Text,
                AxisOD = TxtAxisOd.Text,
                AddOD = TxtAddOd.Text,
                AvOD = TxtAvOd.Text,
                SphereOI = TxtSphereOi.Text,
                CylOI = TxtCylOi.Text,
                AxisOI = TxtAxisOi.Text,
                AddOI = TxtAddOi.Text,
                AvOI = TxtAvOi.Text,
                Dip = TxtDip.Text,

                MotivoConsulta = ChkMotivo.IsChecked == true ? TxtMotivo.Text : null,
                Queratometria = ChkQueratometria.IsChecked == true ? TxtQueratometria.Text : null,
                SaludOcular = ChkSaludOcular.IsChecked == true ? TxtSaludOcular.Text : null,
                MotilidadOcular = ChkMotilidad.IsChecked == true ? TxtMotilidad.Text : null,

                Diagnosis = TxtDiagnostico.Text,
                Recommendation = TxtRecomendacion.Text
            };

            // Llamamos a la ventana que creamos en el paso anterior
            var previewWindow = new CertificatePreviewWindow();
            previewWindow.Owner = Window.GetWindow(this); // Asegura que quede por encima de la principal
            previewWindow.LoadData(data);
            previewWindow.ShowDialog();
        }
    }
}