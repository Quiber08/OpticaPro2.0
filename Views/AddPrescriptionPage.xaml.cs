using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OpticaProWPF.Views
{
    public partial class AddPrescriptionPage : Page
    {
        public AddPrescriptionPage()
        {
            InitializeComponent();
        }

        // --- BOTÓN: GENERAR CERTIFICADO VISUAL ---
        private void PrintCertificate_Click(object sender, RoutedEventArgs e)
        {
            string paciente = string.IsNullOrWhiteSpace(TxtPatientName.Text) ? "Paciente No Registrado" : TxtPatientName.Text;
            string fecha = DateTime.Now.ToString("dd/MM/yyyy");

            // 1. Construir el diseño visual del certificado (WPF UI Tree)
            StackPanel certPanel = new StackPanel { Margin = new Thickness(20) };

            // Encabezado
            StackPanel header = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 20) };
            header.Children.Add(new TextBlock { Text = "\uE719", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 40, Foreground = Brushes.DarkBlue, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) });
            header.Children.Add(new TextBlock { Text = "OPTICA PRO", FontSize = 24, FontWeight = FontWeights.Black, HorizontalAlignment = HorizontalAlignment.Center });
            header.Children.Add(new TextBlock { Text = "Certificado Visual Oficial", FontSize = 16, Foreground = Brushes.Gray, HorizontalAlignment = HorizontalAlignment.Center });
            certPanel.Children.Add(header);

            // Separador
            Border separator = new Border { Height = 1, Background = Brushes.LightGray, Margin = new Thickness(0, 0, 0, 20) };
            certPanel.Children.Add(separator);

            // Datos
            certPanel.Children.Add(new TextBlock { Text = $"PACIENTE: {paciente.ToUpper()}", FontWeight = FontWeights.Bold, FontSize = 14, Margin = new Thickness(0, 0, 0, 5) });
            certPanel.Children.Add(new TextBlock { Text = $"FECHA: {fecha}", FontSize = 14, Margin = new Thickness(0, 0, 0, 20) });

            // Tabla de Medidas (Grid WPF)
            Grid grid = new Grid { Margin = new Thickness(0, 0, 0, 20) };
            for (int i = 0; i < 5; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int i = 0; i < 3; i++) grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Bordes de la tabla
            Border tableBorder = new Border { BorderBrush = Brushes.Black, BorderThickness = new Thickness(1) };

            // Cabeceras
            AddCell(grid, "OJO", 0, 0, true);
            AddCell(grid, "SPH", 0, 1, true);
            AddCell(grid, "CYL", 0, 2, true);
            AddCell(grid, "EJE", 0, 3, true);
            AddCell(grid, "A.V.", 0, 4, true);

            // OD
            AddCell(grid, "OD", 1, 0, true, Brushes.DarkBlue);
            AddCell(grid, TxtOdSph.Text, 1, 1);
            AddCell(grid, TxtOdCyl.Text, 1, 2);
            AddCell(grid, TxtOdAxis.Text, 1, 3);
            AddCell(grid, TxtOdAv.Text, 1, 4);

            // OI
            AddCell(grid, "OI", 2, 0, true, Brushes.DarkBlue);
            AddCell(grid, TxtOiSph.Text, 2, 1);
            AddCell(grid, TxtOiCyl.Text, 2, 2);
            AddCell(grid, TxtOiAxis.Text, 2, 3);
            AddCell(grid, TxtOiAv.Text, 2, 4);

            tableBorder.Child = grid;
            certPanel.Children.Add(tableBorder);

            // Adición y DIP
            if (!string.IsNullOrWhiteSpace(TxtAdd.Text) || !string.IsNullOrWhiteSpace(TxtDip.Text))
            {
                certPanel.Children.Add(new TextBlock { Text = $"ADICIÓN (ADD): {TxtAdd.Text}   |   DIP: {TxtDip.Text} mm", FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 15) });
            }

            // Notas
            if (!string.IsNullOrWhiteSpace(TxtNotes.Text))
            {
                certPanel.Children.Add(new TextBlock { Text = "Observaciones:", FontWeight = FontWeights.Bold });
                certPanel.Children.Add(new TextBlock { Text = TxtNotes.Text, FontStyle = FontStyles.Italic, Foreground = Brushes.DarkSlateGray, TextWrapping = TextWrapping.Wrap });
            }

            // Firma
            StackPanel signature = new StackPanel { Margin = new Thickness(0, 60, 0, 0), HorizontalAlignment = HorizontalAlignment.Center };
            signature.Children.Add(new TextBlock { Text = "___________________________________", HorizontalAlignment = HorizontalAlignment.Center });
            signature.Children.Add(new TextBlock { Text = "Firma del Profesional / Sello", HorizontalAlignment = HorizontalAlignment.Center, Foreground = Brushes.Gray, Margin = new Thickness(0, 5, 0, 0) });
            certPanel.Children.Add(signature);

            // 2. Crear la ventana de previsualización (Simulando un Dialog de WPF)
            Window previewWindow = new Window
            {
                Title = "Vista Previa de Impresión",
                Width = 600,
                Height = 700,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F8FAFC")),
                ResizeMode = ResizeMode.NoResize
            };

            // Botón de imprimir (Simulado)
            Button btnPrint = new Button
            {
                Content = "Mandar a Imprimir",
                Background = Brushes.DarkBlue,
                Foreground = Brushes.White,
                Padding = new Thickness(20, 10, 20, 10),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 20, 0, 20),
                Cursor = Cursors.Hand
            };
            btnPrint.Click += (s, ev) =>
            {
                MessageBox.Show("Módulo de conexión con impresora en construcción.", "Impresión", MessageBoxButton.OK, MessageBoxImage.Information);
                previewWindow.Close();
            };

            // Estructura de la ventana modal
            Border paperSheet = new Border
            {
                Background = Brushes.White,
                Margin = new Thickness(20),
                Padding = new Thickness(20),
                Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 20, ShadowDepth = 5, Opacity = 0.2 }
            };
            paperSheet.Child = certPanel;

            StackPanel modalLayout = new StackPanel();
            modalLayout.Children.Add(paperSheet);
            modalLayout.Children.Add(btnPrint);

            previewWindow.Content = new ScrollViewer { Content = modalLayout, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

            // Mostrar ventana como un diálogo bloqueante
            previewWindow.ShowDialog();
        }

        private void AddCell(Grid g, string text, int row, int col, bool bold = false, Brush color = null)
        {
            Border cellBorder = new Border
            {
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(0.5),
                Padding = new Thickness(10)
            };

            TextBlock tb = new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(text) ? "-" : text,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            if (bold) tb.FontWeight = FontWeights.Bold;
            if (color != null) tb.Foreground = color;

            cellBorder.Child = tb;
            Grid.SetRow(cellBorder, row);
            Grid.SetColumn(cellBorder, col);
            g.Children.Add(cellBorder);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("La receta oftalmológica se ha guardado correctamente en el historial del paciente.", "Guardado Exitoso", MessageBoxButton.OK, MessageBoxImage.Information);

            if (this.NavigationService != null && this.NavigationService.CanGoBack)
            {
                this.NavigationService.GoBack();
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (this.NavigationService != null && this.NavigationService.CanGoBack)
            {
                this.NavigationService.GoBack();
            }
        }
    }
}