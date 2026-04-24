using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace OpticaProWPF.Views
{
    // ==========================================
    // MODELO OBSERVABLE PARA EL DATAGRID WPF
    // ==========================================
    public class BulkProduct
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string Brand { get; set; } = "";
        public string Supplier { get; set; } = "";
        public string Category { get; set; } = "Armazones"; // Valor por defecto visual
        public string Cost { get; set; } = "";
        public string Price { get; set; } = "";
        public string Stock { get; set; } = "";
    }

    // ==========================================
    // CLASE DE LA VENTANA
    // ==========================================
    public partial class BulkInventoryWindow : Window
    {
        // Propiedad visible para el DataGrid
        public ObservableCollection<BulkProduct> ProductsList { get; set; } = new ObservableCollection<BulkProduct>();

        // Propiedad visible para el ComboBox dentro del DataGrid
        public ObservableCollection<string> Categories { get; set; } = new ObservableCollection<string>
        {
            "Armazones", "Lunas", "Lentes de Contacto", "Gafas", "Estuches", "Pañuelos", "Líquidos limpieza armazón", "Líquidos lente contacto", "Accesorios"
        };

        public BulkInventoryWindow()
        {
            InitializeComponent();

            // Vincular el contexto de datos (Crucial en WPF para que funcionen las tablas y combos)
            this.DataContext = this;

            // Agregamos 5 filas vacías por defecto
            for (int i = 0; i < 5; i++)
            {
                ProductsList.Add(new BulkProduct());
            }
        }

        private void AddRow_Click(object sender, RoutedEventArgs e)
        {
            ProductsList.Add(new BulkProduct());
        }

        private void RemoveRow_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is BulkProduct item)
            {
                ProductsList.Remove(item);
            }
        }

        private void SaveAll_Click(object sender, RoutedEventArgs e)
        {
            int guardados = 0;

            foreach (var item in ProductsList)
            {
                // Solo procesamos las filas que tengan Código y Nombre
                if (!string.IsNullOrWhiteSpace(item.Name) && !string.IsNullOrWhiteSpace(item.Code))
                {
                    decimal.TryParse(item.Price, out decimal price);
                    decimal.TryParse(item.Cost, out decimal cost);
                    int.TryParse(item.Stock, out int stock);

                    // Si no escriben marca o proveedor, guardamos valores por defecto
                    string marcaFinal = string.IsNullOrWhiteSpace(item.Brand) ? "Genérico" : item.Brand.Trim();
                    string proveedorFinal = string.IsNullOrWhiteSpace(item.Supplier) ? "No especificado" : item.Supplier.Trim();
                    string categoriaFinal = string.IsNullOrWhiteSpace(item.Category) ? "Armazones" : item.Category;

                    var newProduct = new Product
                    {
                        Code = item.Code.Trim(),
                        Name = item.Name.Trim(),
                        Category = categoriaFinal,
                        Brand = marcaFinal,
                        Supplier = proveedorFinal,
                        Price = price,
                        PurchasePrice = cost,
                        Stock = stock
                    };

                    InventoryRepository.AddProduct(newProduct);
                    guardados++;
                }
            }

            if (guardados > 0)
            {
                MessageBox.Show($"Se han ingresado {guardados} productos exitosamente al inventario de la óptica.", "Proceso Completado", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            else
            {
                MessageBox.Show("No se encontró ningún producto válido para guardar.\nAsegúrate de llenar al menos el Código y el Nombre.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}