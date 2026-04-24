using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OpticaPro.Services;
using OpticaProWPF.Views;

namespace OpticaProWPF
{
    public partial class App : Application
    {
        // =========================================================================
        // VARIABLES GLOBALES (Solucionan los errores CS0117)
        // =========================================================================
        public static Window m_window { get; set; }
        public static MarketingWindow MarketingWindowInstance { get; set; }

        public App()
        {
            // En WPF, el manejo de excepciones no controladas se hace aquí
            this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        }

        private void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            ShowFatalError("ERROR NO CONTROLADO", e.Exception);
        }

        // En WPF usamos OnStartup en lugar de OnLaunched
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                // 1. INICIALIZAR BASE DE DATOS
                DatabaseService.Initialize();

                // 2. INICIALIZAR CONFIGURACIÓN
                SettingsService.Initialize();

                // 3. INICIALIZAR NUBE
                try
                {
                    await SupabaseService.InitializeAsync();
                }
                catch { }

                // 4. ABRIR LOGIN
                var loginWindow = new LoginWindow();

                // Asignamos ambas variables para asegurar compatibilidad
                this.MainWindow = loginWindow;
                m_window = loginWindow;

                loginWindow.Show();
            }
            catch (Exception ex)
            {
                ShowFatalError("NO SE PUDO INICIAR EL SISTEMA", ex);
            }
        }

        // Método para construir una pantalla de error dinámica en WPF
        private void ShowFatalError(string title, Exception ex)
        {
            Window errorWindow = new Window
            {
                Title = "Error Fatal - OpticaPro",
                Width = 600,
                Height = 400,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };

            var grid = new Grid
            {
                Background = new SolidColorBrush(Colors.DarkRed),
                Margin = new Thickness(0)
            };

            var border = new Border { Padding = new Thickness(20) };

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

            var titleBlock = new TextBlock
            {
                Text = title,
                FontSize = 28,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 20)
            };

            var msgBlock = new TextBlock
            {
                Text = $"Error: {ex.Message}\n\nUbicación BD: {DatabaseService.DbPath}",
                FontSize = 16,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap
            };

            var helpBlock = new TextBlock
            {
                Text = "\nPosible solución: Revise los permisos de escritura en la carpeta o instale los componentes necesarios.",
                FontSize = 14,
                Foreground = Brushes.Yellow,
                Margin = new Thickness(0, 20, 0, 0)
            };

            stack.Children.Add(titleBlock);
            stack.Children.Add(msgBlock);
            stack.Children.Add(helpBlock);

            border.Child = stack;
            grid.Children.Add(border);

            errorWindow.Content = grid;

            if (this.MainWindow != null && this.MainWindow != errorWindow)
            {
                this.MainWindow.Close();
            }

            this.MainWindow = errorWindow;
            m_window = errorWindow; // Mantenemos la compatibilidad

            errorWindow.Show();
        }
    }
}