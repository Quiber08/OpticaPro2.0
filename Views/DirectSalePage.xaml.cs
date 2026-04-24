using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Text.RegularExpressions;
using OpticaPro.Models;
using OpticaPro.Services;

namespace OpticaProWPF.Views
{
    public partial class DirectSalePage : Page
    {
        public ObservableCollection<CartItem> CartItems { get; set; } = new ObservableCollection<CartItem>();
        private decimal _totalSale = 0;
        private List<Product> _allProductsCache;

        public DirectSalePage()
        {
            InitializeComponent();
            this.DataContext = this; // Para que funcionen los Bindings de WPF
        }

        // Evita que se escriban letras en la cantidad
        private void nbQuantity_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            AddProductToCart();
        }

        private void txtSearchProduct_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddProductToCart();
            }
        }

        private void AddProductToCart()
        {
            string searchQ = txtSearchProduct.Text.Trim();
            if (string.IsNullOrEmpty(searchQ)) return;

            var product = InventoryRepository.GetProductByCodeOrName(searchQ);

            if (product != null)
            {
                int qty = 1;
                int.TryParse(nbQuantity.Text, out qty);
                if (qty <= 0) qty = 1;

                ProcessProductToCart(product, qty);
            }
            else
            {
                MessageBox.Show("Verifique el código o nombre del producto.", "Producto no encontrado", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ProcessProductToCart(Product product, int qty)
        {
            if (product.Stock < qty)
            {
                MessageBox.Show($"Solo hay {product.Stock} unidades disponibles de {product.Name}.", "Stock insuficiente", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var existingItem = CartItems.FirstOrDefault(i => i.ProductId == product.Id);
            if (existingItem != null)
            {
                if (product.Stock < existingItem.Quantity + qty)
                {
                    MessageBox.Show($"No puedes agregar más, supera el stock disponible ({product.Stock}).", "Stock insuficiente", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                existingItem.Quantity += qty;

                // Forzamos actualización de la vista removiendo e insertando
                var index = CartItems.IndexOf(existingItem);
                CartItems.RemoveAt(index);
                CartItems.Insert(index, existingItem);
            }
            else
            {
                var item = new CartItem
                {
                    ProductId = product.Id,
                    Code = product.Code,
                    Name = product.Name,
                    UnitPrice = product.Price,
                    PurchasePrice = product.PurchasePrice,
                    Quantity = qty
                };
                CartItems.Add(item);
            }

            UpdateTotal();
            txtSearchProduct.Text = "";
            nbQuantity.Text = "1";
            txtSearchProduct.Focus();
        }

        // ==============================================================
        // BUSCADOR AVANZADO (ADAPTADO A WPF CON VENTANA EMERGENTE)
        // ==============================================================
        private void BtnSearchInventory_Click(object sender, RoutedEventArgs e)
        {
            if (_allProductsCache == null)
            {
                _allProductsCache = InventoryRepository.GetAllProducts() ?? new List<Product>();
            }

            var availableProducts = _allProductsCache.Where(p => p.Stock > 0).ToList();

            // En WPF, creamos un Window rápido para simular el ContentDialog avanzado
            Window searchWindow = new Window
            {
                Title = "Buscador de Inventario",
                Width = 500,
                Height = 450,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F4F7FE"))
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(20) };

            TextBox sBox = new TextBox { Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(8), Height = 35 };

            ListBox list = new ListBox
            {
                Height = 280,
                ItemsSource = availableProducts,
                DisplayMemberPath = "Name" // Para simplificar, mostramos el nombre
            };

            sBox.TextChanged += (s, ev) =>
            {
                var q = sBox.Text.ToLower().Trim();
                if (string.IsNullOrEmpty(q)) list.ItemsSource = availableProducts;
                else list.ItemsSource = availableProducts.Where(p =>
                        (p.Name != null && p.Name.ToLower().Contains(q)) ||
                        (p.Code != null && p.Code.ToLower().Contains(q))).ToList();
            };

            Button btnSelect = new Button { Content = "Seleccionar", Height = 40, Margin = new Thickness(0, 15, 0, 0), Background = System.Windows.Media.Brushes.DodgerBlue, Foreground = System.Windows.Media.Brushes.White };
            btnSelect.Click += (s, ev) =>
            {
                if (list.SelectedItem is Product selected)
                {
                    int qty = 1;
                    int.TryParse(nbQuantity.Text, out qty);
                    if (qty <= 0) qty = 1;
                    ProcessProductToCart(selected, qty);
                    searchWindow.Close();
                }
            };

            panel.Children.Add(new TextBlock { Text = "Escriba para buscar:", Margin = new Thickness(0, 0, 0, 5), FontWeight = FontWeights.Bold });
            panel.Children.Add(sBox);
            panel.Children.Add(list);
            panel.Children.Add(btnSelect);

            searchWindow.Content = panel;
            searchWindow.ShowDialog();
        }

        private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string productId)
            {
                var item = CartItems.FirstOrDefault(i => i.ProductId == productId);
                if (item != null)
                {
                    CartItems.Remove(item);
                    UpdateTotal();
                }
            }
        }

        private void UpdateTotal()
        {
            _totalSale = CartItems.Sum(i => i.SubTotal);
            txtTotal.Text = _totalSale.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
        }

        private void SaveSaleToDatabase(string clientName)
        {
            if (_totalSale <= 0) return;

            string formaDePago = (CmbPaymentMethod.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Efectivo";
            string descripcionProductos = string.Join(" | ", CartItems.Select(i => $"{i.Quantity}x {i.Name}"));
            decimal totalCosto = CartItems.Sum(i => i.PurchasePrice * i.Quantity);

            Order directSaleOrder = new Order
            {
                Date = DateTime.Now.ToString("dd/MM/yyyy"),
                DeliveryDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ClientName = string.IsNullOrWhiteSpace(clientName) ? "Consumidor Final" : clientName,
                PatientId = "0",
                FrameModel = descripcionProductos,
                LensType = "Venta de Mostrador",
                Laboratory = "N/A",
                Status = "Entregado",
                TotalAmount = _totalSale,
                Deposit = _totalSale,
                Balance = 0,
                PaymentMethod = formaDePago,
                LabCost = 0,
                FrameCost = totalCosto,
                LensCost = 0
            };

            try
            {
                DatabaseService.GetConnection().Insert(directSaleOrder);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error guardando venta directa en BD: {ex.Message}");
            }
        }

        private void BtnCheckout_Click(object sender, RoutedEventArgs e)
        {
            if (!CartItems.Any())
            {
                MessageBox.Show("Agregue productos al carrito antes de procesar.", "Carrito vacío", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                foreach (var item in CartItems)
                {
                    InventoryRepository.UpdateProductStock(item.ProductId, item.Quantity);
                }

                SaveSaleToDatabase("Consumidor Final");

                MessageBox.Show("La venta directa se ha procesado correctamente y el stock se ha actualizado.", "Venta Exitosa", MessageBoxButton.OK, MessageBoxImage.Information);

                CartItems.Clear();
                UpdateTotal();
                txtSearchProduct.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error al procesar la venta: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCheckoutAndPdf_Click(object sender, RoutedEventArgs e)
        {
            if (!CartItems.Any())
            {
                MessageBox.Show("Agregue productos al carrito antes de procesar.", "Carrito vacío", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Simulación rápida de toma de datos (En una app real haríamos una ventana modal para esto)
            string nombreCliente = "Consumidor Final";

            try
            {
                foreach (var item in CartItems)
                {
                    InventoryRepository.UpdateProductStock(item.ProductId, item.Quantity);
                }

                SaveSaleToDatabase(nombreCliente);

                string docsFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string notasFolder = Path.Combine(docsFolder, "Notas de Venta");
                if (!Directory.Exists(notasFolder)) Directory.CreateDirectory(notasFolder);

                string fileName = $"VentaDirecta_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string filePath = Path.Combine(notasFolder, fileName);

                var printService = new PrintService();
                var itemList = CartItems.Select(i => (i.Name, i.Quantity, i.UnitPrice, i.SubTotal)).ToList();

                printService.GenerateSalesReceipt(filePath, nombreCliente, "N/A", "N/A", "N/A", DateTime.Now.ToString("dd/MM/yyyy"), itemList, _totalSale);

                // Abrimos la carpeta y seleccionamos el PDF generado
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{filePath}\"");

                CartItems.Clear();
                UpdateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ocurrió un error: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}