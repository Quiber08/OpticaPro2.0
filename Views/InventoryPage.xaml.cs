using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OpticaProWPF.Views
{
    public partial class InventoryPage : Page
    {
        private List<Product> _allProducts;

        public InventoryPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        private void LoadData()
        {
            try
            {
                _allProducts = InventoryRepository.GetAllProducts() ?? new List<Product>();
                ApplyFilters();
                UpdateKPIs();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error al cargar inventario: {ex.Message}", "Error de BD", MessageBoxButton.OK, MessageBoxImage.Error);
                _allProducts = new List<Product>();
            }
        }

        private void UpdateKPIs()
        {
            if (_allProducts == null) return;

            TxtTotalItems.Text = _allProducts.Count.ToString();
            TxtLowStock.Text = _allProducts.Count(p => p.Stock <= 5).ToString();

            decimal totalInvestment = _allProducts.Sum(p => p.PurchasePrice * p.Stock);
            TxtTotalInvestment.Text = totalInvestment.ToString("C2", new System.Globalization.CultureInfo("en-US"));
        }

        private void ApplyFilters()
        {
            if (_allProducts == null) return;

            var query = SearchBox.Text?.ToLower() ?? "";
            var category = (CmbCategoryFilter.SelectedItem as ComboBoxItem)?.Content?.ToString();

            var filtered = _allProducts.Where(p =>
            {
                var pName = p.Name?.ToLower() ?? "";
                var pCode = p.Code?.ToLower() ?? "";
                var pBrand = p.Brand?.ToLower() ?? "";

                bool matchesSearch = pName.Contains(query) || pCode.Contains(query) || pBrand.Contains(query);
                bool matchesCategory = category == null || category == "Todas las Categorías" || p.Category == category;

                return matchesSearch && matchesCategory;
            }).OrderBy(p => p.Name).ToList();

            InventoryList.ItemsSource = filtered;

            if (filtered.Count == 0)
            {
                InventoryList.Visibility = Visibility.Collapsed;
                EmptyState.Visibility = Visibility.Visible;
            }
            else
            {
                InventoryList.Visibility = Visibility.Visible;
                EmptyState.Visibility = Visibility.Collapsed;
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void CmbCategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (this.IsLoaded) ApplyFilters();
        }

        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProductWindow(null);
            window.ShowDialog();
            LoadData();
        }

        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn?.Tag is Product product)
            {
                var window = new ProductWindow(product);
                window.ShowDialog();
                LoadData();
            }
        }

        private void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var product = btn?.Tag as Product;

            if (product != null)
            {
                if (SecurityService.CurrentUserRole != "Admin")
                {
                    MessageBox.Show("No tienes permisos suficientes para eliminar productos. Contacta al administrador.", "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var result = MessageBox.Show(
                    $"¿Estás seguro de que deseas eliminar permanentemente el producto '{product.Name}'?\n\nEsta acción no se puede deshacer.",
                    "Eliminar Producto",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    InventoryRepository.DeleteProduct(product);
                    LoadData();
                }
            }
        }

        private void BulkAdd_Click(object sender, RoutedEventArgs e)
        {
            var bulkWindow = new BulkInventoryWindow();
            bulkWindow.ShowDialog();
            LoadData();
        }
    }
}