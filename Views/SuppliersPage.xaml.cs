using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Linq;
using System.Threading.Tasks; // <-- IMPORTANTE: Añadido para poder usar Task (async/await)
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

namespace OpticaProWPF.Views
{
    public partial class SuppliersPage : Page
    {
        public SuppliersPage()
        {
            InitializeComponent();
        }

        // 1. CORRECCIÓN: Evento Loaded ahora es async
        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        // 2. CORRECCIÓN: Carga de datos asíncrona para no congelar la app
        private async Task LoadDataAsync()
        {
            try
            {
                // Task.Run mueve la consulta a la base de datos a un hilo secundario
                var suppliers = await Task.Run(() =>
                    DatabaseService.GetConnection().Table<Laboratory>().OrderBy(x => x.Name).ToList()
                );

                SuppliersList.ItemsSource = suppliers;

                if (suppliers.Count == 0)
                {
                    SuppliersList.Visibility = Visibility.Collapsed;
                    EmptyState.Visibility = Visibility.Visible;
                }
                else
                {
                    SuppliersList.Visibility = Visibility.Visible;
                    EmptyState.Visibility = Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar proveedores: {ex.Message}");
            }
        }

        // --- BOTONES PRINCIPALES QUE LLAMAN A LAS VENTANAS DINÁMICAS ---

        // 3. CORRECCIÓN: Hacemos los botones async para poder esperar (await) a que se recarguen los datos
        private async void AddSupplier_Click(object sender, RoutedEventArgs e)
        {
            await OpenDynamicSupplierForm(null);
        }

        private async void EditSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                // Aquí también podríamos usar async, pero como es un solo registro es muy rápido
                var supplier = DatabaseService.GetConnection().Table<Laboratory>().FirstOrDefault(s => s.Id == id);
                if (supplier != null)
                {
                    await OpenDynamicSupplierForm(supplier);
                }
            }
        }

        private async void DeleteSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                var supplier = DatabaseService.GetConnection().Table<Laboratory>().FirstOrDefault(s => s.Id == id);
                if (supplier == null) return;

                var result = MessageBox.Show(
                    $"¿Estás seguro de que deseas eliminar permanentemente a '{supplier.Name}'?\n\nAsegúrate de que este proveedor no esté asignado a órdenes activas.",
                    "Eliminar Registro",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        DatabaseService.GetConnection().Delete<Laboratory>(id);
                        await LoadDataAsync(); // <-- Esperamos la recarga de datos
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error al eliminar: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void ManageCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                var supplier = DatabaseService.GetConnection().Table<Laboratory>().FirstOrDefault(s => s.Id == id);
                if (supplier != null)
                {
                    OpenDynamicCatalogWindow(supplier);
                }
            }
        }

        // =========================================================
        // GENERACIÓN DE VENTANAS EN CÓDIGO (SIN ARCHIVOS EXTERNOS)
        // =========================================================

        // 4. CORRECCIÓN: Convertimos esto en un Task para poder hacer await al recargar
        private async Task OpenDynamicSupplierForm(Laboratory supplier)
        {
            // Creamos la ventana de la nada
            Window window = new Window
            {
                Title = supplier == null ? "Nuevo Proveedor / Laboratorio" : "Editar Proveedor",
                Width = 400,
                Height = 350,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F4F7FE")),
                ResizeMode = ResizeMode.NoResize
            };

            // Contenedor principal
            StackPanel stack = new StackPanel { Margin = new Thickness(20) };

            stack.Children.Add(new TextBlock { Text = "Datos del Proveedor", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2B3674")), Margin = new Thickness(0, 0, 0, 20) });

            // Campo Nombre
            stack.Children.Add(new TextBlock { Text = "Nombre de la Empresa o Laboratorio *", FontWeight = FontWeights.SemiBold, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
            TextBox txtName = new TextBox { Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 15), Text = supplier?.Name };
            stack.Children.Add(txtName);

            // Campo Contacto genérico
            stack.Children.Add(new TextBlock { Text = "Información de Contacto (Teléfono/Email)", FontWeight = FontWeights.SemiBold, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 5) });
            TextBox txtContact = new TextBox { Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 20) };

            try { txtContact.Text = supplier?.GetType().GetProperty("Phone")?.GetValue(supplier, null)?.ToString(); } catch { }
            stack.Children.Add(txtContact);

            // Panel de Botones
            StackPanel btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };

            Button btnCancel = new Button { Content = "Cancelar", Padding = new Thickness(15, 10, 15, 10), Margin = new Thickness(0, 0, 10, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
            btnCancel.Click += (s, ev) => window.Close();

            Button btnSave = new Button { Content = "Guardar Proveedor", Padding = new Thickness(25, 10, 25, 10), Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4318FF")), Foreground = Brushes.White, Cursor = Cursors.Hand, BorderThickness = new Thickness(0) };
            btnSave.Click += (s, ev) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text))
                {
                    MessageBox.Show("El nombre de la empresa es obligatorio.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                try
                {
                    if (supplier == null)
                    {
                        var newLab = new Laboratory { Name = txtName.Text };
                        var phoneProp = newLab.GetType().GetProperty("Phone");
                        if (phoneProp != null) phoneProp.SetValue(newLab, txtContact.Text);

                        DatabaseService.GetConnection().Insert(newLab);
                    }
                    else
                    {
                        supplier.Name = txtName.Text;
                        var phoneProp = supplier.GetType().GetProperty("Phone");
                        if (phoneProp != null) phoneProp.SetValue(supplier, txtContact.Text);

                        DatabaseService.GetConnection().Update(supplier);
                    }

                    // 5. CORRECCIÓN: Al establecer DialogResult = true, la ventana se cierra automáticamente.
                    // Hemos eliminado el window.Close(); que estaba aquí abajo causando errores.
                    window.DialogResult = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar en la base de datos: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            btnPanel.Children.Add(btnCancel);
            btnPanel.Children.Add(btnSave);
            stack.Children.Add(btnPanel);

            window.Content = stack;

            // Mostrar el diálogo bloqueante. Cuando se cierre, comprobamos si se guardó algo
            if (window.ShowDialog() == true)
            {
                await LoadDataAsync();
            }
        }

        private void OpenDynamicCatalogWindow(Laboratory supplier)
        {
            Window window = new Window
            {
                Title = "Catálogo de " + supplier.Name,
                Width = 600,
                Height = 500,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F4F7FE"))
            };

            Grid grid = new Grid { Margin = new Thickness(20) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            TextBlock title = new TextBlock { Text = "Catálogo de Costos", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2B3674")), Margin = new Thickness(0, 0, 0, 5) };
            Grid.SetRow(title, 0);
            grid.Children.Add(title);

            TextBlock subtitle = new TextBlock { Text = "Gestiona los precios de servicios y lentes de " + supplier.Name, Foreground = Brushes.Gray, Margin = new Thickness(0, 0, 0, 20) };
            Grid.SetRow(subtitle, 1);
            grid.Children.Add(subtitle);

            Border border = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(10), Padding = new Thickness(10) };
            Grid.SetRow(border, 2);

            DataGrid dataGrid = new DataGrid
            {
                AutoGenerateColumns = true,
                Background = Brushes.White,
                BorderThickness = new Thickness(0),
                RowBackground = Brushes.White,
                AlternatingRowBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F9FAFC"))
            };
            border.Child = dataGrid;
            grid.Children.Add(border);

            Button btnClose = new Button
            {
                Content = "Cerrar Ventana",
                Padding = new Thickness(20, 10, 20, 10),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E9EDF7")),
                Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2B3674")),
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0),
                Cursor = Cursors.Hand,
                BorderThickness = new Thickness(0)
            };
            btnClose.Click += (s, ev) => window.Close();
            Grid.SetRow(btnClose, 3);
            grid.Children.Add(btnClose);

            window.Content = grid;
            window.ShowDialog();
        }
    }
}