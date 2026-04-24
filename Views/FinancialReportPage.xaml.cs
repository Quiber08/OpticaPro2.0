using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace OpticaProWPF.Views
{
    public partial class FinancialReportPage : Page
    {
        // Ahora usamos EXCLUSIVAMENTE la clase ReportRow que viene de OpticaPro.Services
        private List<ReportRow> _currentReportData = new List<ReportRow>();
        private decimal _currentIngresos = 0;
        private decimal _currentGastos = 0;
        private decimal _currentUtilidad = 0;

        public FinancialReportPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (PickerFecha != null)
            {
                PickerFecha.SelectedDate = DateTime.Now;
            }
            CalcularReporte();
        }

        private void CmbPeriodo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (this.IsLoaded) CalcularReporte();
        }

        private void PickerFecha_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            if (this.IsLoaded) CalcularReporte();
        }

        private void Generate_Click(object sender, RoutedEventArgs e) => CalcularReporte();

        private void PrintPdf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CalcularReporte();

                if (!_currentReportData.Any())
                {
                    MessageBox.Show("No hay datos en el periodo seleccionado para generar el reporte.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = "Documento PDF (*.pdf)|*.pdf",
                    Title = "Guardar Reporte Financiero",
                    FileName = $"Reporte_Financiero_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    var printService = new PrintService();
                    string periodoNombre = (CmbPeriodo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Reporte";

                    DateTime fechaReporte = PickerFecha.SelectedDate ?? DateTime.Now;

                    printService.GenerateFinancialReport(
                        saveFileDialog.FileName,
                        periodoNombre,
                        fechaReporte,
                        _currentReportData,
                        _currentIngresos,
                        _currentGastos,
                        _currentUtilidad
                    );

                    MessageBox.Show("Reporte guardado exitosamente.", "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);

                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = saveFileDialog.FileName,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error al generar el PDF:\n{ex.Message}", "Error Crítico", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalcularReporte()
        {
            try
            {
                if (PickerFecha == null || CmbPeriodo == null) return;
                if (PickerFecha.SelectedDate == null) return;

                DateTime fechaBase = PickerFecha.SelectedDate.Value;
                string tipoPeriodo = (CmbPeriodo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Diario";

                var todosLosPedidos = PatientRepository.GetAllOrders() ?? new List<Order>();
                List<ReportRow> movimientos = new List<ReportRow>();

                foreach (var orden in todosLosPedidos)
                {
                    if (DateTime.TryParseExact(orden.Date, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fechaOrden))
                    {
                        bool incluir = false;
                        switch (tipoPeriodo)
                        {
                            case "Diario":
                                incluir = (fechaOrden.Date == fechaBase.Date);
                                break;
                            case "Semanal":
                                var cal = CultureInfo.CurrentCulture.Calendar;
                                var day = cal.GetDayOfWeek(fechaBase);
                                int diff = day - DayOfWeek.Monday;
                                if (diff < 0) diff += 7;
                                DateTime inicioSemana = fechaBase.AddDays(-diff).Date;
                                DateTime finSemana = inicioSemana.AddDays(7).Date;
                                incluir = (fechaOrden >= inicioSemana && fechaOrden < finSemana);
                                break;
                            case "Mensual":
                                incluir = (fechaOrden.Month == fechaBase.Month && fechaOrden.Year == fechaBase.Year);
                                break;
                            case "Anual":
                                incluir = (fechaOrden.Year == fechaBase.Year);
                                break;
                        }

                        if (incluir)
                        {
                            string nombreCliente = !string.IsNullOrEmpty(orden.ClientName) ? orden.ClientName : "Cliente General";
                            string frameInfo = !string.IsNullOrEmpty(orden.FrameModel) && orden.FrameModel != "Armazón Propio del Cliente" ? orden.FrameModel : "Montura Propia";
                            string lensInfo = !string.IsNullOrEmpty(orden.LensType) ? orden.LensType : "Servicio Óptico";
                            string labInfo = !string.IsNullOrEmpty(orden.Laboratory) ? orden.Laboratory : "Taller/Externo";
                            string metodoPago = !string.IsNullOrEmpty(orden.PaymentMethod) ? orden.PaymentMethod : "Efectivo";

                            if (orden.Deposit > 0)
                            {
                                string detalleIngreso = orden.PatientId == "0" ? $"{nombreCliente} (Compró: {frameInfo})" : $"{nombreCliente}";

                                movimientos.Add(new ReportRow
                                {
                                    Fecha = orden.Date,
                                    Detalle = detalleIngreso,
                                    Tipo = $"Ingreso ({metodoPago})",
                                    Ingreso = orden.Deposit,
                                    Gasto = 0
                                });
                            }

                            if (orden.LabCost > 0)
                            {
                                movimientos.Add(new ReportRow
                                {
                                    Fecha = orden.Date,
                                    Detalle = $"Lab: {labInfo} (Para: {nombreCliente})",
                                    Tipo = $"Trabajo: {lensInfo}",
                                    Ingreso = 0,
                                    Gasto = orden.LabCost
                                });
                            }

                            if (orden.FrameCost > 0)
                            {
                                string tipoGastoFrame = orden.PatientId == "0" ? "Costo (Venta Rápida)" : $"Stock (Para: {nombreCliente})";
                                string detalleGastoFrame = orden.PatientId == "0" ? $"Costo de: {frameInfo}" : $"Armazón: {frameInfo}";

                                movimientos.Add(new ReportRow
                                {
                                    Fecha = orden.Date,
                                    Detalle = detalleGastoFrame,
                                    Tipo = tipoGastoFrame,
                                    Ingreso = 0,
                                    Gasto = orden.FrameCost
                                });
                            }

                            if (orden.LensCost > 0)
                            {
                                movimientos.Add(new ReportRow
                                {
                                    Fecha = orden.Date,
                                    Detalle = $"Cristales: {lensInfo}",
                                    Tipo = $"Costo Base (Para: {nombreCliente})",
                                    Ingreso = 0,
                                    Gasto = orden.LensCost
                                });
                            }
                        }
                    }
                }

                _currentReportData = movimientos.OrderByDescending(x => DateTime.ParseExact(x.Fecha, "dd/MM/yyyy", CultureInfo.InvariantCulture)).ToList();
                _currentIngresos = _currentReportData.Sum(x => x.Ingreso);
                _currentGastos = _currentReportData.Sum(x => x.Gasto);
                _currentUtilidad = _currentIngresos - _currentGastos;

                // Actualizar UI - Para que el DataGrid muestre los datos, podemos usar una clase anónima temporal o asegurarnos 
                // de que el ReportRow del servicio tenga las propiedades de formato (IngresoDisplay, etc).
                // Como no estoy 100% seguro de las propiedades del ReportRow de tu servicio, lo mapeo de forma segura para la vista:
                var uiData = _currentReportData.Select(r => new
                {
                    Fecha = r.Fecha,
                    Detalle = r.Detalle,
                    Tipo = r.Tipo,
                    IngresoDisplay = r.Ingreso > 0 ? r.Ingreso.ToString("C2", CultureInfo.GetCultureInfo("en-US")) : "-",
                    GastoDisplay = r.Gasto > 0 ? r.Gasto.ToString("C2", CultureInfo.GetCultureInfo("en-US")) : "-",
                    NetoDisplay = (r.Ingreso - r.Gasto).ToString("C2", CultureInfo.GetCultureInfo("en-US"))
                }).ToList();

                ReportList.ItemsSource = uiData;
                var usCulture = CultureInfo.GetCultureInfo("en-US");

                TxtIngresos.Text = _currentIngresos.ToString("C2", usCulture);
                TxtGastos.Text = _currentGastos.ToString("C2", usCulture);
                TxtUtilidad.Text = _currentUtilidad.ToString("C2", usCulture);

                if (_currentUtilidad >= 0)
                    TxtUtilidad.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4318FF"));
                else
                    TxtUtilidad.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF4444"));

                if (_currentReportData.Count == 0)
                {
                    ReportList.Visibility = Visibility.Collapsed;
                    EmptyReportState.Visibility = Visibility.Visible;
                }
                else
                {
                    ReportList.Visibility = Visibility.Visible;
                    EmptyReportState.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al calcular reporte: {ex.Message}");
            }
        }
    }
}