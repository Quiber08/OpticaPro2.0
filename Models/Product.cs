using System;
using System.Windows.Media; // <--- Correcto para WPF (SolidColorBrush y Colors)
using System.Globalization;
using SQLite;

namespace OpticaPro.Models
{
    public class Product
    {
        [SQLite.PrimaryKey] // Usamos el prefijo para evitar confusos
        public string Id { get; set; } = Guid.NewGuid().ToString();

        public string Name { get; set; }
        public string Code { get; set; }
        public string Brand { get; set; }
        public string Category { get; set; }

        public string Supplier { get; set; }

        public decimal Price { get; set; }
        public decimal PurchasePrice { get; set; }

        public int Stock { get; set; }

        // PROPIEDADES CALCULADAS (NO GUARDAR EN BASE DE DATOS)

        [SQLite.Ignore]
        public string FormattedPrice => Price.ToString("C2", CultureInfo.GetCultureInfo("en-US"));

        [SQLite.Ignore]
        public string StockStatus => Stock <= 5 ? "Stock Bajo" : "En Stock";

        [SQLite.Ignore]
        public SolidColorBrush StockColor
        {
            get
            {
                // Colors ahora se toma de System.Windows.Media
                if (Stock == 0) return new SolidColorBrush(Colors.Red);
                if (Stock <= 5) return new SolidColorBrush(Colors.Orange);
                return new SolidColorBrush(Colors.Green);
            }
        }
    }
}