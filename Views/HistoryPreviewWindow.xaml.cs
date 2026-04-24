using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OpticaProWPF.Views
{
    public partial class HistoryPreviewWindow : Window
    {
        private Patient _patient;

        // --- PALETA DE COLORES PROFESIONAL (WPF) ---
        private readonly SolidColorBrush _primaryColor = new SolidColorBrush(Color.FromRgb(15, 23, 42)); // Azul oscuro muy elegante
        private readonly SolidColorBrush _headerBgColor = new SolidColorBrush(Color.FromRgb(241, 245, 249)); // Gris muy claro
        private readonly SolidColorBrush _sectionBgColor = new SolidColorBrush(Color.FromRgb(248, 250, 252)); // Blanco grisaceo
        private readonly SolidColorBrush _borderColor = new SolidColorBrush(Color.FromRgb(226, 232, 240)); // Gris borde
        private readonly SolidColorBrush _labelColor = new SolidColorBrush(Color.FromRgb(100, 116, 139)); // Slate
        private readonly SolidColorBrush _valueColor = new SolidColorBrush(Color.FromRgb(15, 23, 42)); // Slate oscuro

        public HistoryPreviewWindow(Patient patient)
        {
            InitializeComponent();
            _patient = patient;
            LoadData();
        }

        private void LoadData()
        {
            if (_patient == null) return;

            // 1. Cabecera Clínica
            var s = SettingsService.Current;
            if (s != null)
            {
                RunClinicName.Text = !string.IsNullOrEmpty(s.ClinicName) ? s.ClinicName.ToUpper() : "ÓPTICA PRO";
                RunClinicAddress.Text = s.ClinicAddress ?? "";
                RunClinicPhone.Text = s.ClinicPhone ?? "";
            }
            RunDate.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

            // 2. Datos Paciente
            RunPatientName.Text = _patient.FullName?.ToUpper() ?? "";
            RunPatientAge.Text = $"{_patient.Age} años";
            RunPatientDni.Text = _patient.Dni ?? "";
            RunPatientPhone.Text = _patient.Phone ?? "";

            // 3. Cargar Historial Médico
            var exams = PatientRepository.GetExamsByPatientId(_patient.Id);
            PanelExams.Children.Clear();

            if (exams != null && exams.Count > 0)
            {
                foreach (var exam in exams.OrderByDescending(e => e.Date))
                {
                    PanelExams.Children.Add(CreateExamCard(exam));
                }
            }
            else
            {
                PanelExams.Children.Add(CreateEmptyMessage("No hay registros clínicos disponibles."));
            }

            // 4. Cargar Historial Pedidos
            var orders = PatientRepository.GetOrdersByPatientId(_patient.Id);
            PanelOrders.Children.Clear();

            if (orders != null && orders.Count > 0)
            {
                foreach (var order in orders.OrderByDescending(o => o.Date))
                {
                    PanelOrders.Children.Add(CreateOrderCard(order));
                }
            }
            else
            {
                PanelOrders.Children.Add(CreateEmptyMessage("No hay pedidos registrados."));
            }
        }

        // ==============================================
        // GENERADORES DINÁMICOS DE UI (WPF)
        // ==============================================

        private Border CreateExamCard(ClinicalExam exam)
        {
            var cardBorder = new Border
            {
                BorderBrush = _borderColor,
                BorderThickness = new Thickness(1, 1, 1, 1), // Corregido WPF
                CornerRadius = new CornerRadius(8),
                Background = Brushes.White,
                Margin = new Thickness(0, 0, 0, 20)
            };

            var mainStack = new StackPanel();

            var titleBorder = new Border
            {
                Background = _headerBgColor,
                Padding = new Thickness(15, 10, 15, 10),
                CornerRadius = new CornerRadius(8, 8, 0, 0),
                BorderBrush = _borderColor,
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            titleBorder.Child = new TextBlock
            {
                Text = $"📅 CONSULTA DEL: {exam.Date}",
                FontSize = 14,
                FontWeight = FontWeights.Black,
                Foreground = _primaryColor
            };
            mainStack.Children.Add(titleBorder);

            var contentStack = new StackPanel { Margin = new Thickness(20, 20, 20, 20) }; // Corregido WPF

            // --- 2. ANAMNESIS ---
            var anamnesisStack = new StackPanel();
            bool hasAnamnesis = false;

            if (!string.IsNullOrEmpty(exam.MotivoConsulta)) { anamnesisStack.Children.Add(CreateFieldRow("Motivo", exam.MotivoConsulta)); hasAnamnesis = true; }
            if (!string.IsNullOrEmpty(exam.HistoriaEnfermedad)) { anamnesisStack.Children.Add(CreateFieldRow("Historia", exam.HistoriaEnfermedad)); hasAnamnesis = true; }
            if (!string.IsNullOrEmpty(exam.MedicacionActual)) { anamnesisStack.Children.Add(CreateFieldRow("Medicación", exam.MedicacionActual)); hasAnamnesis = true; }

            string ant = "";
            if (!string.IsNullOrEmpty(exam.AntecedentesSistemicos)) ant += $"Sistémicos: {exam.AntecedentesSistemicos}. ";
            if (!string.IsNullOrEmpty(exam.AntecedentesOculares)) ant += $"Oculares: {exam.AntecedentesOculares}.";
            if (!string.IsNullOrEmpty(ant)) { anamnesisStack.Children.Add(CreateFieldRow("Antecedentes", ant)); hasAnamnesis = true; }

            if (hasAnamnesis)
            {
                contentStack.Children.Add(CreateSectionTitle("DATOS CLÍNICOS"));
                contentStack.Children.Add(CreateSectionBox(anamnesisStack));
            }

            // --- 3. REFRACTIVO ---
            var refracStack = new StackPanel();

            if (!AreAllEmpty(exam.LensoSphOD, exam.LensoSphOI))
            {
                refracStack.Children.Add(CreateSubTitle("LENSOMETRÍA (Uso Anterior)"));
                refracStack.Children.Add(CreateRefractionTable(
                    exam.LensoSphOD, exam.LensoCylOD, exam.LensoAxisOD, exam.LensoAddOD,
                    exam.LensoSphOI, exam.LensoCylOI, exam.LensoAxisOI, exam.LensoAddOI
                ));
            }

            refracStack.Children.Add(CreateSubTitle("REFRACCIÓN ACTUAL (RX FINAL)"));
            refracStack.Children.Add(CreateRefractionTable(
                exam.SphereOD, exam.CylOD, exam.AxisOD, exam.AddOD,
                exam.SphereOI, exam.CylOI, exam.AxisOI, exam.AddOI,
                exam.AvOD, exam.AvOI
            ));

            string extras = "";
            if (!string.IsNullOrEmpty(exam.Dip)) extras += $"DIP: {exam.Dip} mm. ";
            if (!string.IsNullOrEmpty(exam.K1OD)) extras += $" | Queratometría: {exam.K1OD}/{exam.K2OD}x{exam.KAxisOD}";

            if (!string.IsNullOrEmpty(extras))
            {
                var extraRow = CreateFieldRow("Adicionales", extras);
                extraRow.Margin = new Thickness(0, 10, 0, 0);
                refracStack.Children.Add(extraRow);
            }

            contentStack.Children.Add(CreateSectionTitle("ESTADO REFRACTIVO"));
            contentStack.Children.Add(CreateSectionBox(refracStack));

            // --- 4. SALUD, MOTILIDAD Y DIAGNÓSTICO ---
            var dxStack = new StackPanel();

            // Salud Ocular
            string salud = "";
            if (exam.ParpadosOD == "Alterado" || exam.ParpadosOI == "Alterado") salud += "Párpados Alterados. ";
            if (exam.PterigionOD == "Presente" || exam.PterigionOI == "Presente") salud += "Pterigión. ";
            if (exam.CorneaOD == "Opacidad" || exam.CorneaOI == "Opacidad") salud += "Opacidad Corneal. ";
            if (exam.CatarataOD == "Presente" || exam.CatarataOI == "Presente") salud += "Catarata. ";
            if (exam.GlaucomaOD == "Sospecha" || exam.GlaucomaOI == "Sospecha") salud += "Sospecha Glaucoma. ";
            if (!string.IsNullOrEmpty(exam.FondoRetina)) salud += $"Fondo de Ojo: {exam.FondoRetina}";

            if (!string.IsNullOrEmpty(salud)) dxStack.Children.Add(CreateFieldRow("Salud Ocular", salud));

            // Motilidad
            string motilidad = "";
            if (exam.MotilidadVersiones == "Alterado") motilidad += "Versiones y Ducciones Alteradas. ";
            if (!string.IsNullOrEmpty(exam.CoverTestLejos)) motilidad += $"CT Lejos: {exam.CoverTestLejos}. ";
            if (!string.IsNullOrEmpty(exam.CoverTestCerca)) motilidad += $"CT Cerca: {exam.CoverTestCerca}. ";
            if (!string.IsNullOrEmpty(exam.PPC)) motilidad += $"PPC: {exam.PPC}. ";
            if (!string.IsNullOrEmpty(exam.MotilidadObs)) motilidad += $"Obs: {exam.MotilidadObs}.";

            if (!string.IsNullOrEmpty(motilidad)) dxStack.Children.Add(CreateFieldRow("Motilidad", motilidad));

            // Diagnóstico
            if (!string.IsNullOrEmpty(exam.DiagnosticoResumen)) dxStack.Children.Add(CreateFieldRow("Diagnóstico", exam.DiagnosticoResumen));
            if (!string.IsNullOrEmpty(exam.PatologiaBinocular)) dxStack.Children.Add(CreateFieldRow("Patología", exam.PatologiaBinocular));
            if (!string.IsNullOrEmpty(exam.Observaciones)) dxStack.Children.Add(CreateFieldRow("Observaciones", exam.Observaciones));
            if (!string.IsNullOrEmpty(exam.SugerenciaDiseno)) dxStack.Children.Add(CreateFieldRow("Sugerencia", $"{exam.SugerenciaDiseno} {exam.SugerenciaMaterial}"));

            if (dxStack.Children.Count > 0)
            {
                contentStack.Children.Add(CreateSectionTitle("DIAGNÓSTICO Y PLAN"));
                contentStack.Children.Add(CreateSectionBox(dxStack));
            }

            mainStack.Children.Add(contentStack);
            cardBorder.Child = mainStack;
            return cardBorder;
        }

        private Border CreateOrderCard(Order order)
        {
            var card = new Border
            {
                BorderBrush = _borderColor,
                BorderThickness = new Thickness(1, 1, 1, 1), // Corregido WPF
                CornerRadius = new CornerRadius(8),
                Background = Brushes.White,
                Margin = new Thickness(0, 0, 0, 15),
                Padding = new Thickness(20, 20, 20, 20) // Corregido WPF
            };

            var stack = new StackPanel();

            stack.Children.Add(new TextBlock { Text = $"👓 PEDIDO REGISTRADO: {order.Date}", FontWeight = FontWeights.Black, Foreground = _primaryColor, Margin = new Thickness(0, 0, 0, 10) });
            stack.Children.Add(new Border { Height = 1, Background = _borderColor, Margin = new Thickness(0, 0, 0, 10) });

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var s1 = new StackPanel();
            s1.Children.Add(CreateFieldRow("Montura", order.FrameModel));
            s1.Children.Add(CreateFieldRow("Lentes", order.LensType));

            var s2 = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right };
            s2.Children.Add(new TextBlock { Text = $"Total: {order.TotalAmount:C2}", FontWeight = FontWeights.Black, FontSize = 16, Foreground = _valueColor, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 5) });

            var statusBorder = new Border { Background = _headerBgColor, CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 4, 8, 4), HorizontalAlignment = HorizontalAlignment.Right };
            statusBorder.Child = new TextBlock { Text = string.IsNullOrEmpty(order.Status) ? "REGISTRADO" : order.Status.ToUpper(), Foreground = _primaryColor, FontSize = 11, FontWeight = FontWeights.Bold };
            s2.Children.Add(statusBorder);

            grid.Children.Add(s1);
            Grid.SetColumn(s2, 1);
            grid.Children.Add(s2);

            stack.Children.Add(grid);
            card.Child = stack;
            return card;
        }

        // ==============================================
        // AUXILIARES
        // ==============================================

        private Border CreateSectionBox(UIElement content)
        {
            return new Border
            {
                Background = _sectionBgColor,
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(15, 15, 15, 15), // Corregido WPF
                Margin = new Thickness(0, 0, 0, 20),
                Child = content
            };
        }

        private TextBlock CreateSectionTitle(string title)
        {
            return new TextBlock
            {
                Text = title,
                FontSize = 11,
                FontWeight = FontWeights.Black,
                Foreground = _primaryColor,
                Margin = new Thickness(0, 0, 0, 8)
            };
        }

        private TextBlock CreateSubTitle(string title)
        {
            return new TextBlock
            {
                Text = title,
                FontSize = 12,
                FontStyle = FontStyles.Italic,
                FontWeight = FontWeights.SemiBold,
                Foreground = _labelColor,
                Margin = new Thickness(0, 0, 0, 8)
            };
        }

        private StackPanel CreateFieldRow(string label, string value)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            p.Children.Add(new TextBlock { Text = $"{label}:", FontWeight = FontWeights.Bold, Foreground = _labelColor, FontSize = 13, Margin = new Thickness(0, 0, 6, 0) });
            p.Children.Add(new TextBlock { Text = value, Foreground = _valueColor, FontSize = 13, TextWrapping = TextWrapping.Wrap });
            return p;
        }

        // ==============================================
        // SOLUCIÓN AL GRID QUE NO ACEPTA BORDES EN WPF
        // ==============================================
        private Border CreateRefractionTable(
            string sphOD, string cylOD, string axOD, string addOD,
            string sphOI, string cylOI, string axOI, string addOI,
            string avOD = null, string avOI = null)
        {
            // 1. En WPF el Grid no tiene BorderBrush ni CornerRadius.
            // Por lo tanto, envolvemos el Grid dentro de un Border.
            var containerBorder = new Border
            {
                BorderBrush = _borderColor,
                BorderThickness = new Thickness(1, 1, 1, 1),
                CornerRadius = new CornerRadius(6),
                Background = Brushes.White,
                Margin = new Thickness(0, 0, 0, 15)
            };

            var grid = new Grid();

            for (int i = 0; i < 6; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var headerBg = new Border { Background = _sectionBgColor, BorderBrush = _borderColor, BorderThickness = new Thickness(0, 0, 0, 1) };
            Grid.SetColumnSpan(headerBg, 6);
            grid.Children.Add(headerBg);

            AddCell(grid, "OJO", 0, 0, true);
            AddCell(grid, "ESF", 0, 1, true);
            AddCell(grid, "CIL", 0, 2, true);
            AddCell(grid, "EJE", 0, 3, true);
            AddCell(grid, "ADD", 0, 4, true);
            AddCell(grid, "AV", 0, 5, true);

            AddCell(grid, "OD", 1, 0, true, true);
            AddCell(grid, sphOD, 1, 1);
            AddCell(grid, cylOD, 1, 2);
            AddCell(grid, axOD, 1, 3);
            AddCell(grid, addOD, 1, 4);
            AddCell(grid, avOD, 1, 5);

            AddCell(grid, "OI", 2, 0, true, true);
            AddCell(grid, sphOI, 2, 1);
            AddCell(grid, cylOI, 2, 2);
            AddCell(grid, axOI, 2, 3);
            AddCell(grid, addOI, 2, 4);
            AddCell(grid, avOI, 2, 5);

            // Asignamos el grid dentro del borde
            containerBorder.Child = grid;
            return containerBorder;
        }

        private void AddCell(Grid g, string text, int row, int col, bool isHeader = false, bool isBlue = false)
        {
            var tb = new TextBlock
            {
                Text = string.IsNullOrEmpty(text) ? "-" : text,
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = isBlue ? _primaryColor : (isHeader ? _labelColor : _valueColor),
                FontWeight = (isHeader || isBlue) ? FontWeights.Black : FontWeights.SemiBold,
                Margin = new Thickness(10, 10, 10, 10) // Corregido WPF
            };
            Grid.SetRow(tb, row);
            Grid.SetColumn(tb, col);
            g.Children.Add(tb);
        }

        private TextBlock CreateEmptyMessage(string msg)
        {
            return new TextBlock
            {
                Text = msg,
                FontStyle = FontStyles.Italic,
                Foreground = _labelColor,
                Margin = new Thickness(0, 15, 0, 15),
                HorizontalAlignment = HorizontalAlignment.Center
            };
        }

        private bool AreAllEmpty(params string[] values) => values.All(string.IsNullOrEmpty);

        // ==============================================
        // GUARDAR / IMPRIMIR (NATIVO WPF)
        // ==============================================

        private void Print_Click(object sender, RoutedEventArgs e)
        {
            if (_patient == null) return;

            Microsoft.Win32.SaveFileDialog savePicker = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Documento PDF (*.pdf)|*.pdf",
                Title = "Guardar Historia Clínica",
                FileName = $"Historial_{_patient.FullName.Replace(" ", "_")}.pdf",
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
            };

            if (savePicker.ShowDialog() == true)
            {
                try
                {
                    var exams = PatientRepository.GetExamsByPatientId(_patient.Id);
                    var orders = PatientRepository.GetOrdersByPatientId(_patient.Id);

                    var printService = new PrintService();
                    printService.GenerateHistory(_patient, exams, orders, savePicker.FileName);

                    MessageBox.Show("El historial clínico en PDF fue generado correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Abrir el PDF automáticamente
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = savePicker.FileName,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"No se pudo crear el PDF: {ex.Message}", "Error al exportar", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}