using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32; // Para SaveFileDialog en WPF
using OpticaPro.Models;
using OpticaPro.Services;

namespace OpticaProWPF.Views
{
    public partial class CertificatePreviewWindow : Window
    {
        private CertificateData _currentData;

        public CertificatePreviewWindow()
        {
            InitializeComponent();
        }

        public void LoadData(CertificateData data)
        {
            if (data == null) return;

            _currentData = data;

            // 1. CARGAMOS EL LOGOTIPO SI EXISTE
            LoadClinicLogo();

            // 2. CARGAMOS LOS DATOS DE TEXTO
            RunClinicName.Text = !string.IsNullOrEmpty(data.ClinicName) ? data.ClinicName : "OPTICA";
            RunClinicAddress.Text = data.ClinicAddress;
            RunClinicPhone.Text = "Telf: " + data.ClinicPhone;
            RunClinicRuc.Text = "RUC: " + data.ClinicRuc;

            RunPatientName.Text = data.PatientName?.ToUpper();
            RunPatientAge.Text = data.PatientAge;
            RunHistory.Text = data.PatientHistory;
            RunDate.Text = data.Date;

            TxtSphOD.Text = data.SphereOD; TxtCylOD.Text = data.CylOD; TxtAxisOD.Text = data.AxisOD; TxtAddOD.Text = data.AddOD; TxtAvOD.Text = data.AvOD;
            TxtSphOI.Text = data.SphereOI; TxtCylOI.Text = data.CylOI; TxtAxisOI.Text = data.AxisOI; TxtAddOI.Text = data.AddOI; TxtAvOI.Text = data.AvOI;

            if (!string.IsNullOrWhiteSpace(data.Dip))
            {
                TxtDipVisual.Text = $"Distancia Pupilar (D.P.): {data.Dip}";
                TxtDipVisual.Visibility = Visibility.Visible;
            }

            if (!string.IsNullOrWhiteSpace(data.MotivoConsulta))
            {
                PanelMotivo.Visibility = Visibility.Visible;
                RunMotivo.Text = data.MotivoConsulta;
            }

            if (!string.IsNullOrWhiteSpace(data.Queratometria))
            {
                PanelQueratometria.Visibility = Visibility.Visible;
                RunQueratometria.Text = data.Queratometria;
            }

            if (!string.IsNullOrWhiteSpace(data.SaludOcular))
            {
                PanelSalud.Visibility = Visibility.Visible;
                RunSalud.Text = data.SaludOcular;
            }

            if (!string.IsNullOrWhiteSpace(data.MotilidadOcular))
            {
                PanelMotilidad.Visibility = Visibility.Visible;
                RunMotilidad.Text = data.MotilidadOcular;
            }

            TxtDiag.Text = data.Diagnosis;
            TxtRec.Text = data.Recommendation;

            RunDoctorName.Text = data.DoctorName;
            RunDoctorSpecialty.Text = data.DoctorSpecialty;
            RunDoctorLicense.Text = "Reg: " + data.DoctorLicense;
        }

        // =======================================================
        // MÉTODO PARA CARGAR EL LOGO DE LA CLÍNICA EN WPF
        // =======================================================
        private void LoadClinicLogo()
        {
            try
            {
                string fileName = SettingsService.Current?.ClinicLogoPath;

                if (!string.IsNullOrEmpty(fileName))
                {
                    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Logotipos");
                    string filePath = Path.Combine(folder, fileName);

                    if (File.Exists(filePath))
                    {
                        var bitmapImage = new BitmapImage();
                        bitmapImage.BeginInit();
                        bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                        bitmapImage.UriSource = new Uri(filePath);
                        bitmapImage.EndInit();

                        ImgClinicLogo.Source = bitmapImage;
                        ImgClinicLogo.Visibility = Visibility.Visible;
                    }
                }
            }
            catch
            {
                // Si hay un error, el logo simplemente se queda oculto
            }
        }

        private void SavePdf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentData == null)
                {
                    MessageBox.Show("No hay datos cargados para generar el certificado.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // USO DEL NATIVO DE WPF PARA GUARDAR ARCHIVOS
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "Documento PDF (*.pdf)|*.pdf",
                    Title = "Guardar Certificado PDF",
                    FileName = $"Certificado_{_currentData.PatientName.Replace(" ", "_")}.pdf",
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    // Le decimos a PrintService cuál es el nombre del logo
                    _currentData.ClinicLogoPath = SettingsService.Current?.ClinicLogoPath;

                    var printService = new PrintService();
                    printService.GenerateCertificate(_currentData, saveFileDialog.FileName);

                    // Abrir el PDF automáticamente
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = saveFileDialog.FileName,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al guardar el PDF:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}