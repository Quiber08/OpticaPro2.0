using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OpticaProWPF.Views
{
    public partial class PrescriptionsPage : Page
    {
        private List<Patient> _allPatients = new List<Patient>();
        private static bool _isTransferWatchdogStarted = false;

        public PrescriptionsPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                string currentBranch = GetSetting("MyBranch");
                string currentLicense = GetSetting("MyLicense");

                if (!string.IsNullOrEmpty(currentBranch))
                {
                    TxtCurrentBranch.Text = $"Sucursal Actual: {currentBranch}";

                    if (!_isTransferWatchdogStarted && !string.IsNullOrEmpty(currentLicense))
                    {
                        _ = TransferService.StartTransferWatchdog(currentLicense, currentBranch, OnNewPrescriptionReceived);
                        _isTransferWatchdogStarted = true;
                    }
                }

                LoadPatients();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al abrir la página: {ex.Message}");
            }
        }

        // ====================================================================
        // LÓGICA DE LA VENTANA DE TRANSFERENCIA (WPF DINÁMICO)
        // ====================================================================
        private async Task ProcessTransferDialogAsync(PrescriptionTransferModel newTransfer)
        {
            string rxInfo = $"Paciente: {newTransfer.PatientName}\n" +
                            $"DNI: {newTransfer.PatientDni}\n" +
                            $"Teléfono: {newTransfer.PatPhone}\n\n" +
                            $"OD: Esf {newTransfer.ExamSphereOd} | Cil {newTransfer.ExamCylOd} | Eje {newTransfer.ExamAxisOd}\n" +
                            $"OI: Esf {newTransfer.ExamSphereOi} | Cil {newTransfer.ExamCylOi} | Eje {newTransfer.ExamAxisOi}\n\n" +
                            $"Motivo: {newTransfer.ExamMotivoConsulta}\n" +
                            $"Obs: {newTransfer.ExamObservaciones}";

            // Crear un Window (Dialog) personalizado en WPF
            int userChoice = 0; // 0=Close, 1=View PDF, 2=Save

            Window dialog = new Window
            {
                Title = $"📩 Receta Entrante de '{newTransfer.FromBranch}'",
                Width = 450,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = new SolidColorBrush(Color.FromRgb(248, 250, 252))
            };

            // Solucionado: Se cambió StackPanel por Border para poder usar Padding
            Border mainBorder = new Border { Padding = new Thickness(25) };
            StackPanel panel = new StackPanel();

            panel.Children.Add(new TextBlock { Text = "¿Qué deseas hacer con esta receta?", FontWeight = FontWeights.Black, FontSize = 16, Margin = new Thickness(0, 0, 0, 15) });
            panel.Children.Add(new TextBlock { Text = rxInfo, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 25), Foreground = Brushes.DarkSlateGray });

            StackPanel btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };

            Button btnClose = new Button { Content = "Ignorar", Padding = new Thickness(15, 8, 15, 8), Margin = new Thickness(0, 0, 10, 0) };
            btnClose.Click += (s, e) => { userChoice = 0; dialog.Close(); };

            Button btnSave = new Button { Content = "Guardar", Padding = new Thickness(15, 8, 15, 8), Background = Brushes.SlateGray, Foreground = Brushes.White, Margin = new Thickness(0, 0, 10, 0) };
            btnSave.Click += (s, e) => { userChoice = 2; dialog.Close(); };

            Button btnPdf = new Button { Content = "Ver PDF y Guardar", Padding = new Thickness(15, 8, 15, 8), Background = new SolidColorBrush(Color.FromRgb(67, 24, 255)), Foreground = Brushes.White, FontWeight = FontWeights.Bold };
            btnPdf.Click += (s, e) => { userChoice = 1; dialog.Close(); };

            btnPanel.Children.Add(btnClose);
            btnPanel.Children.Add(btnSave);
            btnPanel.Children.Add(btnPdf);
            panel.Children.Add(btnPanel);

            mainBorder.Child = panel;
            dialog.Content = mainBorder;
            dialog.ShowDialog(); // Pausa la ejecución hasta que se cierre

            if (userChoice == 1) // VER PDF
            {
                ShowLoadingDialog("Generando vista previa...");
                var processResult = await TransferService.ProcessSingleTransferAsync(newTransfer);
                HideLoadingDialog();

                if (processResult.IsSuccess && !string.IsNullOrEmpty(processResult.PatientId))
                {
                    LoadPatients();
                    var patientToShow = _allPatients.FirstOrDefault(p => p.Id == processResult.PatientId);

                    if (patientToShow != null)
                    {
                        var historyWindow = new HistoryPreviewWindow(patientToShow);
                        historyWindow.ShowDialog();
                    }
                }
            }
            else if (userChoice == 2) // GUARDAR SILENCIOSO
            {
                ShowLoadingDialog("Guardando receta...");
                var processResult = await TransferService.ProcessSingleTransferAsync(newTransfer);
                HideLoadingDialog();

                if (processResult.IsSuccess)
                {
                    LoadPatients();
                    MessageBox.Show($"La receta de {newTransfer.PatientName} ha sido guardada independientemente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Hubo un problema interno al intentar guardar la receta.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnNewPrescriptionReceived(PrescriptionTransferModel newTransfer)
        {
            Application.Current.Dispatcher.Invoke(async () =>
            {
                await ProcessTransferDialogAsync(newTransfer);
            });
        }

        // ====================================================================
        // CARGA DE LISTAS Y BÚSQUEDA
        // ====================================================================
        private void LoadPatients()
        {
            try
            {
                _allPatients.Clear();
                var patients = PatientRepository.GetAllPatients();

                if (patients != null)
                {
                    _allPatients = patients.OrderByDescending(p => p.Id).ToList();
                }

                UpdateList(_allPatients);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"No se pudieron cargar los pacientes: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateList(List<Patient> list)
        {
            if (PrescriptionsList == null) return;

            PrescriptionsList.ItemsSource = list;
            if (EmptyState != null)
                EmptyState.Visibility = (list == null || list.Count == 0) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_allPatients == null) return;
            var query = SearchBox.Text.ToLower().Trim();

            if (string.IsNullOrEmpty(query)) UpdateList(_allPatients);
            else
            {
                var filtered = _allPatients.Where(p =>
                    (p.FullName != null && p.FullName.ToLower().Contains(query)) ||
                    (p.Dni != null && p.Dni.ToLower().Contains(query))
                ).ToList();

                UpdateList(filtered);
            }
        }

        private void OpenReport_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Patient selectedPatient)
            {
                var historyWindow = new HistoryPreviewWindow(selectedPatient);
                historyWindow.ShowDialog();
            }
        }

        // ====================================================================
        // SISTEMA SEGURO DE GUARDADO LOCAL
        // ====================================================================
        private string GetSetting(string key)
        {
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), $"OpticaPro_{key}.txt");
                if (File.Exists(path)) return File.ReadAllText(path);
                return "";
            }
            catch { return ""; }
        }

        private void SaveSetting(string key, string value)
        {
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), $"OpticaPro_{key}.txt");
                File.WriteAllText(path, value);
            }
            catch { }
        }

        // ====================================================================
        // CONFIGURACIÓN DE SUCURSAL
        // ====================================================================
        private async void BtnConfigureBranch_Click(object sender, RoutedEventArgs e)
        {
            string currentLicense = GetSetting("MyLicense");
            string currentBranch = GetSetting("MyBranch");

            Window dialog = new Window
            {
                Title = "Configurar Sucursal",
                Width = 400,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = Brushes.White
            };

            // Solucionado: Se cambió StackPanel por Border para usar Padding
            Border mainBorder = new Border { Padding = new Thickness(30) };
            StackPanel panel = new StackPanel();

            TextBox tbLicense = new TextBox { Text = currentLicense, Margin = new Thickness(0, 0, 0, 15), Padding = new Thickness(10) };
            panel.Children.Add(new TextBlock { Text = "Clave de Licencia", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) });
            panel.Children.Add(tbLicense);

            TextBox tbBranch = new TextBox { Text = currentBranch, Margin = new Thickness(0, 0, 0, 25), Padding = new Thickness(10) };
            panel.Children.Add(new TextBlock { Text = "Nombre de ESTA Sucursal (Ej: Matriz)", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 5) });
            panel.Children.Add(tbBranch);

            Button btnSave = new Button { Content = "Guardar", Background = new SolidColorBrush(Color.FromRgb(67, 24, 255)), Foreground = Brushes.White, Padding = new Thickness(10) };

            bool saved = false;
            btnSave.Click += (s, ev) =>
            {
                currentLicense = tbLicense.Text.Trim();
                currentBranch = tbBranch.Text.Trim();
                saved = true;
                dialog.Close();
            };

            panel.Children.Add(btnSave);
            mainBorder.Child = panel;
            dialog.Content = mainBorder;
            dialog.ShowDialog();

            if (saved)
            {
                if (string.IsNullOrEmpty(currentLicense) || string.IsNullOrEmpty(currentBranch))
                {
                    MessageBox.Show("Debes llenar ambos campos.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                SaveSetting("MyLicense", currentLicense);
                SaveSetting("MyBranch", currentBranch);

                TxtCurrentBranch.Text = $"Sucursal Actual: {currentBranch}";
                ShowLoadingDialog("Verificando y guardando en la nube...");

                try
                {
                    var client = SupabaseService.Client;
                    string hwId = SecurityService.GetMachineId();

                    var parameters = new Dictionary<string, object>
                    {
                        { "p_license_key", currentLicense },
                        { "p_hw_id", hwId },
                        { "p_new_branch", currentBranch }
                    };

                    await client.Rpc("update_branch_name", parameters);

                    HideLoadingDialog();
                    MessageBox.Show($"Tu sucursal '{currentBranch}' ha sido registrada.", "Configuración Guardada", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadPatients();
                }
                catch (Exception ex)
                {
                    HideLoadingDialog();
                    MessageBox.Show($"Se guardó en la PC, pero falló la conexión con la nube: {ex.Message}", "Error de Conexión", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        // ====================================================================
        // TRANSFERENCIA DE RECETAS
        // ====================================================================
        private async void BtnSendToBranch_Click(object sender, RoutedEventArgs e)
        {
            string myLicense = GetSetting("MyLicense");
            string myBranch = GetSetting("MyBranch");

            if (string.IsNullOrEmpty(myLicense) || string.IsNullOrEmpty(myBranch))
            {
                MessageBox.Show("Primero debes configurar tu sucursal. Haz clic en el botón 'Configurar Sucursal'.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (sender is Button btn && btn.Tag is Patient selectedPatient)
            {
                var examList = PatientRepository.GetExamsByPatientId(selectedPatient.Id);
                var latestExam = examList?.LastOrDefault();

                if (latestExam == null)
                {
                    MessageBox.Show("Este paciente no tiene una receta registrada para enviar.", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string targetBranch = await PromptForBranchAsync(myBranch);

                if (string.IsNullOrEmpty(targetBranch)) return;

                ShowLoadingDialog("Enviando a la nube...");
                var result = await TransferService.SendPrescriptionAsync(selectedPatient, latestExam, myLicense, myBranch, targetBranch);
                HideLoadingDialog();

                if (result.IsSuccess)
                {
                    MessageBox.Show($"La receta se envió correctamente a la sucursal {targetBranch}.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show($"No se pudo enviar. Detalle: {result.ErrorMessage}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async Task<string> PromptForBranchAsync(string currentBranch)
        {
            List<string> sucursalesDisponibles = new List<string>();

            try
            {
                string myLicense = GetSetting("MyLicense");
                var client = SupabaseService.Client;
                var response = await client.From<ActivationModel>().Where(x => x.LicenseKey == myLicense).Get();

                sucursalesDisponibles = response.Models
                    .Where(m => !string.IsNullOrWhiteSpace(m.BranchName) && m.BranchName.Trim() != currentBranch)
                    .Select(m => m.BranchName.Trim())
                    .Distinct()
                    .ToList();
            }
            catch { }

            string selectedBranch = null;

            Window dialog = new Window
            {
                Title = "Enviar Receta",
                Width = 400,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = Brushes.White
            };

            // Solucionado: Se cambió StackPanel por Border para usar Padding
            Border mainBorder = new Border { Padding = new Thickness(30) };
            StackPanel panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "¿A qué sucursal deseas enviar esta receta?", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 10) });

            ComboBox cbBranch = new ComboBox { IsEditable = true, ItemsSource = sucursalesDisponibles, Margin = new Thickness(0, 0, 0, 20), Padding = new Thickness(5) };
            panel.Children.Add(cbBranch);

            Button btnSend = new Button { Content = "Enviar", Background = new SolidColorBrush(Color.FromRgb(67, 24, 255)), Foreground = Brushes.White, Padding = new Thickness(10) };
            btnSend.Click += (s, e) => { selectedBranch = cbBranch.Text; dialog.Close(); };
            panel.Children.Add(btnSend);

            mainBorder.Child = panel;
            dialog.Content = mainBorder;
            dialog.ShowDialog();

            return selectedBranch;
        }

        private async void BtnSyncTransfers_Click(object sender, RoutedEventArgs e)
        {
            string myLicense = GetSetting("MyLicense");
            string myBranch = GetSetting("MyBranch");

            if (string.IsNullOrEmpty(myLicense) || string.IsNullOrEmpty(myBranch))
            {
                MessageBox.Show("Primero debes configurar tu sucursal.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ShowLoadingDialog("Buscando nuevas recetas pendientes...");
            var pendingTransfers = await TransferService.GetPendingTransfersAsync(myLicense, myBranch);
            HideLoadingDialog();

            if (pendingTransfers != null && pendingTransfers.Count > 0)
            {
                foreach (var transfer in pendingTransfers)
                {
                    await ProcessTransferDialogAsync(transfer);
                }
                MessageBox.Show("Has revisado todas las recetas pendientes.", "Sincronización Terminada", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("No hay recetas nuevas pendientes en la nube.", "Sincronización", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ====================================================================
        // OVERLAY DE CARGA (WPF NATIVO XAML)
        // ====================================================================
        private void ShowLoadingDialog(string message)
        {
            TxtLoadingMsg.Text = message;
            LoadingOverlay.Visibility = Visibility.Visible;
        }

        private void HideLoadingDialog()
        {
            LoadingOverlay.Visibility = Visibility.Collapsed;
        }
    }
}