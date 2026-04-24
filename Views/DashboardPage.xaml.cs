using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using OpticaPro.Models;
using OpticaPro.Services;

namespace OpticaProWPF.Views
{
    public partial class DashboardPage : Page
    {
        private DispatcherTimer _liveTimer;

        public DashboardPage()
        {
            InitializeComponent();
            InitializeDashboard();
        }

        private async void InitializeDashboard()
        {
            SetupLiveClock();
            SetGreeting();

            // Cargar datos reales de SQLite
            await LoadDashboardDataAsync();
        }

        #region Reloj en Vivo (Adaptado a WPF)
        private void SetupLiveClock()
        {
            UpdateDateTime();

            _liveTimer = new DispatcherTimer();
            _liveTimer.Interval = TimeSpan.FromSeconds(1);
            _liveTimer.Tick += (s, e) => UpdateDateTime();
            _liveTimer.Start();
        }

        private void UpdateDateTime()
        {
            txtLiveTime.Text = DateTime.Now.ToString("hh:mm tt");
            txtLiveDate.Text = DateTime.Now.ToString("dddd, dd 'de' MMMM yyyy", new CultureInfo("es-ES"));
        }

        private void SetGreeting()
        {
            int hour = DateTime.Now.Hour;
            string greeting = "Buenas noches";

            if (hour >= 5 && hour < 12) greeting = "Buenos días";
            else if (hour >= 12 && hour < 19) greeting = "Buenas tardes";

            txtGreeting.Text = $"¡{greeting}, Especialista!";
        }
        #endregion

        #region Carga de Datos REAL desde SQLite
        private async Task LoadDashboardDataAsync()
        {
            try
            {
                // Pequeña pausa para permitir que la UI termine de dibujar
                await Task.Delay(50);

                var allPatients = PatientRepository.GetAllPatients() ?? new List<Patient>();
                var allOrders = PatientRepository.GetAllOrders() ?? new List<Order>();
                var allAppointments = AppointmentRepository.GetAllAppointments() ?? new List<Appointment>();
                var allProducts = InventoryRepository.GetAllProducts() ?? new List<Product>();

                string todayStr = DateTime.Now.ToString("dd/MM/yyyy");
                string todayAlt = DateTime.Now.ToString("yyyy-MM-dd");
                DateTime todayDate = DateTime.Today;

                // 1. ACTUALIZAR KPIs
                lblTotalPatients.Text = allPatients.Count.ToString();

                var citasHoy = allAppointments.Where(a =>
                {
                    if (string.IsNullOrWhiteSpace(a.Date)) return false;
                    if (DateTime.TryParse(a.Date, out DateTime parsedDate)) return parsedDate.Date == todayDate;
                    return a.Date.Contains(todayStr) || a.Date.Contains(todayAlt);
                }).ToList();

                lblTodayAppointments.Text = citasHoy.Count.ToString();
                lblPendingAppointments.Text = $"{citasHoy.Count} pendientes de atención";

                int pendingOrders = allOrders.Count(o => o.Status != "Entregado");
                lblPendingOrders.Text = pendingOrders.ToString();

                int lowStock = allProducts.Count(p => p.Stock <= 5);
                lblLowStock.Text = lowStock.ToString();

                // 2. LISTA DE AGENDA (Citas de Hoy)
                if (citasHoy.Any())
                {
                    var displayAppointments = citasHoy.Select(a => new
                    {
                        Id = a.Id,
                        TimeFormated = string.IsNullOrEmpty(a.Time) ? "Sin hora" : a.Time,
                        PatientName = string.IsNullOrEmpty(a.PatientName) ? "Paciente Cita" : a.PatientName,
                        Reason = string.IsNullOrEmpty(a.Reason) ? "Control general" : a.Reason
                    }).ToList();

                    lvUpcomingAppointments.ItemsSource = displayAppointments;
                    lvUpcomingAppointments.Visibility = Visibility.Visible;
                    pnlNoAppointments.Visibility = Visibility.Collapsed;
                }
                else
                {
                    lvUpcomingAppointments.Visibility = Visibility.Collapsed;
                    pnlNoAppointments.Visibility = Visibility.Visible;
                }

                // 3. ÓRDENES RECIENTES
                var recentOrders = allOrders.OrderByDescending(o => o.Id).Take(5).ToList();
                var displayOrders = recentOrders.Select(o =>
                {
                    var pacienteRelacionado = allPatients.FirstOrDefault(p => p.Id == o.PatientId);
                    string nombrePaciente = pacienteRelacionado != null ? pacienteRelacionado.FullName : "Paciente Desconocido";

                    return new
                    {
                        OrderId = $"ORD-{o.Id:D3}",
                        PatientName = nombrePaciente,
                        Status = string.IsNullOrEmpty(o.Status) ? "Pendiente" : o.Status,
                        TotalAmount = o.Deposit.ToString("C2", CultureInfo.GetCultureInfo("en-US"))
                    };
                }).ToList();

                lvRecentOrders.ItemsSource = displayOrders;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error al cargar la base de datos:\n{ex.Message}", "Aviso del Sistema", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        #region Eventos de Botones de Navegación (WPF)

        private void BtnNewPatient_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Módulo de 'Nuevo Paciente' en migración a V2.0", "En Construcción", MessageBoxButton.OK, MessageBoxImage.Information);
            // Cuando la tengas lista:
            // this.NavigationService.Navigate(new AddPatientPage());
        }

        private void BtnNewAppointment_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Módulo de 'Citas' en migración a V2.0", "En Construcción", MessageBoxButton.OK, MessageBoxImage.Information);
            // this.NavigationService.Navigate(new AppointmentsPage());
        }

        private void BtnNewOrder_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Módulo de 'Órdenes' en migración a V2.0", "En Construcción", MessageBoxButton.OK, MessageBoxImage.Information);
            // this.NavigationService.Navigate(new OrdersPage());
        }

        private void BtnOpenInventory_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Módulo de 'Inventario' en migración a V2.0", "En Construcción", MessageBoxButton.OK, MessageBoxImage.Information);
            // this.NavigationService.Navigate(new InventoryPage());
        }

        private void BtnViewAllOrders_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Módulo de 'Órdenes' en migración a V2.0", "En Construcción", MessageBoxButton.OK, MessageBoxImage.Information);
            // this.NavigationService.Navigate(new OrdersPage());
        }

        private void BtnAttendPatient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag != null)
            {
                string appointmentId = btn.Tag.ToString();
                MessageBox.Show($"Iniciar atención clínica para la cita ID: {appointmentId}\n\nMódulo en migración.", "En Construcción", MessageBoxButton.OK, MessageBoxImage.Information);
                // this.NavigationService.Navigate(new ClinicalExamPage(appointmentId));
            }
        }
        #endregion
    }
}