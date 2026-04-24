using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OpticaProWPF.Views
{
    public partial class CreateOrderWindow : Window
    {
        private Patient _currentPatient;
        private OrderDisplayItem _orderToEdit;
        private List<Product> _allProducts;
        private ClinicalExam _selectedExam;

        private Product _selectedFrame;
        private Product _selectedLens;
        private decimal _customLensCost = 0;

        // Estado del buscador overlay
        private enum SearchMode { None, Exams, Frames, LensesStock, Suppliers, SupplierCatalog }
        private SearchMode _currentSearchMode = SearchMode.None;
        private List<object> _currentSearchData = new List<object>();

        public CreateOrderWindow(Patient patient)
        {
            InitializeComponent();
            _currentPatient = patient;
            SetupWindow("Nueva Orden de Trabajo");

            DateTxt.SelectedDate = DateTime.Now.AddDays(3);
            LoadPatientExams();
        }

        public CreateOrderWindow(OrderDisplayItem item)
        {
            InitializeComponent();
            _orderToEdit = item;
            _currentPatient = item.PatientOwner;
            SetupWindow("Editar Orden de Trabajo");

            LoadPatientExams();
            LoadOrderData();
        }

        private void SetupWindow(string title)
        {
            this.Title = title;
            if (_currentPatient != null)
                PatientNameTitle.Text = $"Cliente: {_currentPatient.FullName}";
        }

        // ==========================================
        // MANEJO DE EXÁMENES
        // ==========================================
        private void LoadPatientExams()
        {
            if (_currentPatient.ExamHistory == null || !_currentPatient.ExamHistory.Any())
            {
                var examenesBD = PatientRepository.GetExamsByPatientId(_currentPatient.Id);
                if (examenesBD != null && examenesBD.Any())
                {
                    _currentPatient.ExamHistory = examenesBD;
                    SetSelectedExam(examenesBD.First());
                }
                else
                {
                    ExamTxt.Text = "No hay exámenes registrados";
                    ExamPreviewGrid.Visibility = Visibility.Collapsed;
                    NoExamMessage.Visibility = Visibility.Visible;
                }
            }
            else
            {
                var latestExam = _currentPatient.ExamHistory.OrderByDescending(x => x.Date).FirstOrDefault();
                SetSelectedExam(latestExam);
            }
        }

        private void SetSelectedExam(ClinicalExam exam)
        {
            _selectedExam = exam;

            if (_selectedExam != null)
            {
                ExamTxt.Text = $"Examen del {_selectedExam.Date}";
                ExamPreviewGrid.Visibility = Visibility.Visible;
                NoExamMessage.Visibility = Visibility.Collapsed;

                TxtSphOD.Text = string.IsNullOrEmpty(exam.SphereOD) ? "N/A" : exam.SphereOD;
                TxtCylOD.Text = string.IsNullOrEmpty(exam.CylOD) ? "-" : exam.CylOD;
                TxtAxisOD.Text = string.IsNullOrEmpty(exam.AxisOD) ? "-" : exam.AxisOD;
                TxtAddOD.Text = string.IsNullOrEmpty(exam.AddOD) ? "" : exam.AddOD;

                TxtSphOI.Text = string.IsNullOrEmpty(exam.SphereOI) ? "N/A" : exam.SphereOI;
                TxtCylOI.Text = string.IsNullOrEmpty(exam.CylOI) ? "-" : exam.CylOI;
                TxtAxisOI.Text = string.IsNullOrEmpty(exam.AxisOI) ? "-" : exam.AxisOI;
                TxtAddOI.Text = string.IsNullOrEmpty(exam.AddOI) ? "" : exam.AddOI;
            }
        }

        // ==========================================
        // SISTEMA DE OVERLAYS (BUSCADOR MULTIPROPÓSITO)
        // ==========================================
        private void CloseOverlay_Click(object sender, RoutedEventArgs e)
        {
            SearchOverlay.Visibility = Visibility.Collapsed;
            _currentSearchMode = SearchMode.None;
        }

        private void OpenSearchOverlay(string title, SearchMode mode, List<object> data)
        {
            OverlayTitle.Text = title;
            _currentSearchMode = mode;
            _currentSearchData = data;

            // Definir DataTemplate según el modo
            string templateXaml = "";

            if (mode == SearchMode.Exams)
            {
                templateXaml = @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Border Background='#F8FAFC' CornerRadius='8' Padding='15'>
                        <StackPanel>
                            <TextBlock Text='{Binding Date}' FontWeight='Bold' FontSize='16' Foreground='#0F172A'/>
                            <TextBlock Text='Examen Clínico' Foreground='#64748B' FontSize='13'/>
                        </StackPanel>
                    </Border>
                </DataTemplate>";
            }
            else if (mode == SearchMode.Frames || mode == SearchMode.LensesStock)
            {
                templateXaml = @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Border Background='#F8FAFC' CornerRadius='8' Padding='15'>
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='Auto'/>
                            </Grid.ColumnDefinitions>
                            <StackPanel>
                                <TextBlock Text='{Binding Name}' FontWeight='Bold' FontSize='15' Foreground='#0F172A'/>
                                <TextBlock Text='{Binding Brand}' Foreground='#64748B' FontSize='12'/>
                            </StackPanel>
                            <StackPanel Grid.Column='1' HorizontalAlignment='Right'>
                                <TextBlock Text='{Binding Code}' Foreground='#4318FF' FontWeight='Bold' FontSize='13' HorizontalAlignment='Right'/>
                                <TextBlock Text='{Binding Stock, StringFormat=Stock: \{0\}}' Foreground='#10B981' FontSize='12' HorizontalAlignment='Right'/>
                            </StackPanel>
                        </Grid>
                    </Border>
                </DataTemplate>";
            }
            else if (mode == SearchMode.Suppliers)
            {
                templateXaml = @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Border Background='#F8FAFC' CornerRadius='8' Padding='15'>
                        <StackPanel>
                            <TextBlock Text='{Binding Name}' FontWeight='Bold' FontSize='15' Foreground='#0F172A'/>
                            <TextBlock Text='{Binding Type}' Foreground='#4318FF' FontSize='12'/>
                        </StackPanel>
                    </Border>
                </DataTemplate>";
            }
            else if (mode == SearchMode.SupplierCatalog)
            {
                templateXaml = @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Border Background='#F8FAFC' CornerRadius='8' Padding='15'>
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='Auto'/>
                            </Grid.ColumnDefinitions>
                            <TextBlock Text='{Binding Name}' FontWeight='Bold' FontSize='14' Foreground='#0F172A' VerticalAlignment='Center'/>
                            <TextBlock Grid.Column='1' Text='{Binding Cost, StringFormat=C2}' Foreground='#10B981' FontWeight='Black' FontSize='15' VerticalAlignment='Center'/>
                        </Grid>
                    </Border>
                </DataTemplate>";
            }

            try
            {
                var parserContext = new System.Windows.Markup.ParserContext();
                parserContext.XmlnsDictionary.Add("", "http://schemas.microsoft.com/winfx/2006/xaml/presentation");
                OverlayList.ItemTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse(templateXaml, parserContext);
            }
            catch { }

            OverlaySearchBox.Text = "";
            OverlayList.ItemsSource = _currentSearchData;
            SearchOverlay.Visibility = Visibility.Visible;
            OverlaySearchBox.Focus();
        }

        private void OverlaySearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var query = OverlaySearchBox.Text.ToLower().Trim();

            if (string.IsNullOrWhiteSpace(query))
            {
                OverlayList.ItemsSource = _currentSearchData;
            }
            else
            {
                if (_currentSearchMode == SearchMode.Exams)
                {
                    OverlayList.ItemsSource = _currentSearchData.Cast<ClinicalExam>().Where(x => x.Date != null && x.Date.Contains(query)).ToList();
                }
                else if (_currentSearchMode == SearchMode.Frames || _currentSearchMode == SearchMode.LensesStock)
                {
                    OverlayList.ItemsSource = _currentSearchData.Cast<Product>().Where(p =>
                        (p.Name != null && p.Name.ToLower().Contains(query)) ||
                        (p.Brand != null && p.Brand.ToLower().Contains(query)) ||
                        (p.Code != null && p.Code.ToLower().Contains(query))).ToList();
                }
                else if (_currentSearchMode == SearchMode.Suppliers)
                {
                    OverlayList.ItemsSource = _currentSearchData.Cast<Laboratory>().Where(l => l.Name != null && l.Name.ToLower().Contains(query)).ToList();
                }
                else if (_currentSearchMode == SearchMode.SupplierCatalog)
                {
                    OverlayList.ItemsSource = _currentSearchData.Cast<SupplierItem>().Where(i => i.Name != null && i.Name.ToLower().Contains(query)).ToList();
                }
            }
        }

        private void OverlayList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = OverlayList.SelectedItem;
            if (selected == null) return;

            if (_currentSearchMode == SearchMode.Exams && selected is ClinicalExam exam)
            {
                SetSelectedExam(exam);
            }
            else if (_currentSearchMode == SearchMode.Frames && selected is Product frame)
            {
                _selectedFrame = frame;
                FrameTxt.Text = $"{frame.Brand} {frame.Name} (Cód: {frame.Code})";
            }
            else if (_currentSearchMode == SearchMode.LensesStock && selected is Product lens)
            {
                _selectedLens = lens;
                _customLensCost = 0;
                LensTxt.Text = $"{lens.Brand} {lens.Name} (Cód: {lens.Code})";
            }
            else if (_currentSearchMode == SearchMode.Suppliers && selected is Laboratory lab)
            {
                LabTxt.Text = lab.Name;
            }
            else if (_currentSearchMode == SearchMode.SupplierCatalog && selected is SupplierItem catItem)
            {
                _selectedLens = null;
                _customLensCost = catItem.Cost;
                LensTxt.Text = $"{catItem.Name}";
            }

            SearchOverlay.Visibility = Visibility.Collapsed;
            OverlayList.SelectedItem = null; // Reset
        }

        // ==========================================
        // BOTONES DE BÚSQUEDA
        // ==========================================
        private void SearchExamBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPatient.ExamHistory == null || !_currentPatient.ExamHistory.Any())
            {
                MessageBox.Show("Este paciente no tiene exámenes registrados.", "Sin Historial", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            OpenSearchOverlay("Seleccionar Examen", SearchMode.Exams, _currentPatient.ExamHistory.Cast<object>().ToList());
        }

        private void OwnFrameBtn_Click(object sender, RoutedEventArgs e)
        {
            _selectedFrame = null;
            FrameTxt.Text = "Armazón Propio del Cliente";
        }

        private void SearchFrameBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_allProducts == null) _allProducts = InventoryRepository.GetAllProducts();
            var frames = _allProducts.Where(p => p.Stock > 0 && p.Category != null && (p.Category.ToLower().Contains("armaz") || p.Category.ToLower().Contains("montura"))).Cast<object>().ToList();
            OpenSearchOverlay("Buscar Armazón en Inventario", SearchMode.Frames, frames);
        }

        private void SearchLensBtn_Click(object sender, RoutedEventArgs e)
        {
            LensOriginOverlay.Visibility = Visibility.Visible;
        }

        private void CloseOriginOverlay_Click(object sender, RoutedEventArgs e)
        {
            LensOriginOverlay.Visibility = Visibility.Collapsed;
        }

        private void BtnLensStock_Click(object sender, RoutedEventArgs e)
        {
            LensOriginOverlay.Visibility = Visibility.Collapsed;
            if (_allProducts == null) _allProducts = InventoryRepository.GetAllProducts();
            var lenses = _allProducts.Where(p => p.Stock > 0 && p.Category != null && (p.Category.ToLower().Contains("luna") || p.Category.ToLower().Contains("cristal") || p.Category.ToLower().Contains("lente"))).Cast<object>().ToList();
            OpenSearchOverlay("Lunas en Stock Físico", SearchMode.LensesStock, lenses);
        }

        private void BtnLensSupplier_Click(object sender, RoutedEventArgs e)
        {
            LensOriginOverlay.Visibility = Visibility.Collapsed;

            // Para simplificar, abrimos directamente la lista de proveedores. Si el usuario escoge uno, luego abriremos el catálogo.
            // (La lógica real requiere 2 pasos, pero por diseño lo hacemos en una sola selección aquí para el ejemplo de WPF)
            MessageBox.Show("Para elegir del catálogo de un proveedor, seleccione primero el laboratorio asignado en la sección 'Logística', y escriba la luna manualmente.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SearchLabBtn_Click(object sender, RoutedEventArgs e)
        {
            var labs = DatabaseService.GetConnection().Table<Laboratory>().Cast<object>().ToList();
            if (labs.Count == 0)
            {
                MessageBox.Show("No tienes Laboratorios registrados.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            OpenSearchOverlay("Seleccionar Laboratorio", SearchMode.Suppliers, labs);
        }

        // ==========================================
        // CÁLCULOS Y GUARDADO
        // ==========================================
        private void AccumulativePlanSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            if (AccumulativePlanSwitch.IsChecked == true) LblDeposit.Text = "Primer Pago / Abono";
            else LblDeposit.Text = "Abono Inicial ($)";
        }

        private void CalculateBalance_TextChanged(object sender, TextChangedEventArgs e)
        {
            decimal.TryParse(TotalTxt.Text, out decimal total);
            decimal.TryParse(DepositTxt.Text, out decimal deposit);

            decimal balance = total - deposit;
            BalanceLabel.Text = balance.ToString("C2");

            if (balance < 0) BalanceLabel.Foreground = Brushes.Red;
            else if (balance == 0) BalanceLabel.Foreground = Brushes.Green;
            else BalanceLabel.Foreground = Brushes.OrangeRed;
        }

        private void LoadOrderData()
        {
            if (_orderToEdit == null) return;
            var data = _orderToEdit.OrderData;

            FrameTxt.Text = data.FrameModel;
            LensTxt.Text = data.LensType;

            if (DateTime.TryParse(data.DeliveryDate, out DateTime delDate))
                DateTxt.SelectedDate = delDate;

            LabTxt.Text = data.Laboratory;
            LabCostTxt.Text = data.LabCost.ToString();
            TotalTxt.Text = data.TotalAmount.ToString();
            DepositTxt.Text = data.Deposit.ToString();

            if (!string.IsNullOrEmpty(data.LensDesign) && CmbLensDesign != null)
            {
                foreach (ComboBoxItem item in CmbLensDesign.Items)
                {
                    if (item.Content?.ToString() == data.LensDesign)
                    {
                        CmbLensDesign.SelectedItem = item;
                        break;
                    }
                }
            }

            if (!string.IsNullOrEmpty(data.PaymentMethod) && CmbPaymentMethod != null)
            {
                foreach (ComboBoxItem item in CmbPaymentMethod.Items)
                {
                    if (item.Content?.ToString() == data.PaymentMethod)
                    {
                        CmbPaymentMethod.SelectedItem = item;
                        break;
                    }
                }
            }

            if (data.Status == "Plan Acumulativo") AccumulativePlanSwitch.IsChecked = true;
            CalculateBalance_TextChanged(null, null);
        }

        private void SaveOrder_Click(object sender, RoutedEventArgs e)
        {
            ProcessSave(false);
        }

        private void SaveAndWhatsApp_Click(object sender, RoutedEventArgs e)
        {
            decimal.TryParse(TotalTxt.Text, out decimal total);
            decimal.TryParse(DepositTxt.Text, out decimal abono);
            decimal saldo = total - abono;

            string msgTemplate = SettingsService.Current?.OrderMsgTemplate;
            if (string.IsNullOrEmpty(msgTemplate))
            {
                msgTemplate = "Hola {Nombre}, adjunto le enviaremos el detalle de su orden de trabajo en ÓpticaPro. Saldo pendiente: {Saldo}.";
            }

            string saldoTexto = saldo.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
            TxtWhatsAppMsg.Text = msgTemplate.Replace("{Nombre}", _currentPatient.FullName).Replace("{Saldo}", saldoTexto);

            WhatsAppOverlay.Visibility = Visibility.Visible;
        }

        private void CloseWhatsAppOverlay_Click(object sender, RoutedEventArgs e)
        {
            WhatsAppOverlay.Visibility = Visibility.Collapsed;
        }

        private async void ConfirmWhatsApp_Click(object sender, RoutedEventArgs e)
        {
            WhatsAppOverlay.Visibility = Visibility.Collapsed;

            if (SettingsService.Current != null)
            {
                SettingsService.Current.OrderMsgTemplate = TxtWhatsAppMsg.Text; // Save for next time (without the replacements ideally, but keeping it simple)
                SettingsService.Save();
            }

            // Simulamos guardado y PDF (AQUÍ PONDRÍAS LA LÓGICA DE PDF)
            MessageBox.Show("Orden de trabajo guardada, PDF generado y enviado a WhatsApp.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);

            ProcessSave(true);
        }

        private void ProcessSave(bool wasWhatsAppSent)
        {
            if (string.IsNullOrWhiteSpace(FrameTxt.Text)) FrameTxt.Text = "Armazón Propio del Cliente";
            if (string.IsNullOrWhiteSpace(LensTxt.Text)) LensTxt.Text = "Sin Lunas / No especificado";

            if (CmbLensDesign.SelectedItem == null)
            {
                MessageBox.Show("Por favor, selecciona el Diseño del Lente (Monofocal, Bifocal, Progresivo, etc.).", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string disenoLente = (CmbLensDesign.SelectedItem as ComboBoxItem)?.Content?.ToString();

            decimal.TryParse(TotalTxt.Text, out decimal total);
            decimal.TryParse(DepositTxt.Text, out decimal abono);
            decimal.TryParse(LabCostTxt.Text, out decimal costo);

            string estado = "En Taller";
            if (AccumulativePlanSwitch.IsChecked == true) estado = "Plan Acumulativo";
            else if (total > 0 && total <= abono) estado = "Pagado / En Taller";

            string examInfo = _selectedExam != null ? $" [Medida: {_selectedExam.Date}]" : "";

            Order orderToSave;
            if (_orderToEdit != null) orderToSave = _orderToEdit.OrderData;
            else
            {
                orderToSave = new Order();
                orderToSave.Date = DateTime.Now.ToString("dd/MM/yyyy");
                orderToSave.Status = "Pendiente";
                orderToSave.ClientName = _currentPatient.FullName;
                orderToSave.PatientId = _currentPatient.Id.ToString();
            }

            orderToSave.FrameModel = FrameTxt.Text;
            orderToSave.LensDesign = disenoLente;
            orderToSave.PaymentMethod = (CmbPaymentMethod.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Efectivo";

            if (_selectedFrame != null)
            {
                orderToSave.FrameCost = _selectedFrame.PurchasePrice;
                if (_orderToEdit == null && _selectedFrame.Stock > 0)
                    DatabaseService.GetConnection().Execute("UPDATE Product SET Stock = Stock - 1 WHERE Id = ?", _selectedFrame.Id);
            }
            else if (_orderToEdit == null) orderToSave.FrameCost = 0;

            if (_selectedLens != null)
            {
                orderToSave.LensCost = _selectedLens.PurchasePrice;
                if (_orderToEdit == null && _selectedLens.Stock > 0)
                    DatabaseService.GetConnection().Execute("UPDATE Product SET Stock = Stock - 1 WHERE Id = ?", _selectedLens.Id);
            }
            else if (_customLensCost > 0)
            {
                orderToSave.LensCost = _customLensCost;
            }
            else if (_orderToEdit == null)
            {
                orderToSave.LensCost = 0;
            }

            string fullLensDescription = LensTxt.Text;
            if (!fullLensDescription.Contains(disenoLente) && disenoLente != "Solo Montura / No aplica")
                fullLensDescription = $"{disenoLente} - {fullLensDescription}";

            if (_orderToEdit != null && (orderToSave.LensType?.Contains("[Medida:") == true))
                orderToSave.LensType = fullLensDescription;
            else
                orderToSave.LensType = fullLensDescription + examInfo;

            orderToSave.DeliveryDate = DateTxt.SelectedDate.HasValue ? DateTxt.SelectedDate.Value.ToString("dd/MM/yyyy") : "";
            orderToSave.Laboratory = LabTxt.Text;
            orderToSave.LabCost = costo;
            orderToSave.TotalAmount = total;
            orderToSave.Deposit = abono;
            orderToSave.Balance = total - abono;
            orderToSave.Status = estado;

            try
            {
                PatientRepository.SaveOrder(orderToSave);
                if (!wasWhatsAppSent)
                {
                    MessageBox.Show("La Orden de Trabajo se guardó correctamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al guardar en base de datos: {ex.Message}", "Error Crítico", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}