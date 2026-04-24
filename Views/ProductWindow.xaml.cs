using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OpticaProWPF.Views
{
    public partial class ProductWindow : Window
    {
        private Product _productToEdit;

        public ProductWindow(Product product = null)
        {
            InitializeComponent();
            _productToEdit = product;

            LoadData();
        }

        private void LoadData()
        {
            if (_productToEdit != null)
            {
                TitleText.Text = $"Editar: {_productToEdit.Name}";
                TxtCode.Text = _productToEdit.Code;
                TxtName.Text = _productToEdit.Name;
                TxtBrand.Text = _productToEdit.Brand;
                TxtSupplier.Text = _productToEdit.Supplier;

                // Seleccionar categoría
                foreach (ComboBoxItem item in CmbCategory.Items)
                {
                    if (item.Content.ToString() == _productToEdit.Category)
                    {
                        CmbCategory.SelectedItem = item;
                        break;
                    }
                }

                NbCost.Text = _productToEdit.PurchasePrice.ToString("0.00");
                NbPrice.Text = _productToEdit.Price.ToString("0.00");
                NbStock.Text = _productToEdit.Stock.ToString();
            }
            else
            {
                // Valores por defecto para nuevos productos
                NbCost.Text = "0.00";
                NbPrice.Text = "0.00";
                NbStock.Text = "0";
            }
        }

        // ==========================================
        // VALIDACIONES DE ENTRADA (REEMPLAZO NUMBERBOX)
        // ==========================================
        private void DecimalValidation_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Permite números y un solo punto/coma
            Regex regex = new Regex("^[0-9.,]+$");
            e.Handled = !regex.IsMatch(e.Text);
        }

        private void NumberValidation_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Permite solo números enteros
            Regex regex = new Regex("[^0-9]+");
            e.Handled = regex.IsMatch(e.Text);
        }

        // ==========================================
        // GUARDAR / CANCELAR
        // ==========================================
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtCode.Text) || string.IsNullOrWhiteSpace(TxtName.Text))
            {
                MessageBox.Show("El Código (SKU) y el Nombre del producto son obligatorios.", "Atención", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string category = (CmbCategory.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Armazones";
            string supplierStr = string.IsNullOrWhiteSpace(TxtSupplier.Text) ? "No especificado" : TxtSupplier.Text.Trim();

            // Parsing seguro de los campos de texto
            decimal.TryParse(NbCost.Text.Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal cost);
            decimal.TryParse(NbPrice.Text.Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal price);
            int.TryParse(NbStock.Text, out int stock);

            if (_productToEdit == null)
            {
                // MODO NUEVO
                var newP = new Product
                {
                    Code = TxtCode.Text.Trim(),
                    Name = TxtName.Text.Trim(),
                    Brand = TxtBrand.Text.Trim(),
                    Supplier = supplierStr,
                    Category = category,
                    PurchasePrice = cost,
                    Price = price,
                    Stock = stock
                };
                InventoryRepository.AddProduct(newP);
            }
            else
            {
                // MODO EDITAR
                _productToEdit.Code = TxtCode.Text.Trim();
                _productToEdit.Name = TxtName.Text.Trim();
                _productToEdit.Brand = TxtBrand.Text.Trim();
                _productToEdit.Supplier = supplierStr;
                _productToEdit.Category = category;
                _productToEdit.PurchasePrice = cost;
                _productToEdit.Price = price;
                _productToEdit.Stock = stock;
                InventoryRepository.UpdateProduct(_productToEdit);
            }

            this.Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}