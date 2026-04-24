using SQLite;
using System.Collections.Generic;
using System.Windows.Media; // <--- Correcto para WPF

namespace OpticaPro.Models
{
    public class Patient
    {
        [SQLite.PrimaryKey] // Usamos el nombre completo para evitar errores
        public string Id { get; set; }

        public string FullName { get; set; }
        public string Initials { get; set; }
        public string Dni { get; set; }
        public int Age { get; set; }

        public string DateOfBirth { get; set; }
        public string Occupation { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string LastVisit { get; set; }

        public string Status { get; set; }
        public string VisualHistory { get; set; }

        // Listas ignoradas por la Base de Datos
        [SQLite.Ignore]
        public List<ClinicalExam> ExamHistory { get; set; } = new List<ClinicalExam>();

        [SQLite.Ignore]
        public List<Order> OrderHistory { get; set; } = new List<Order>();

        // ==============================================================================
        // PROPIEDADES VISUALES (WPF Compatible)
        // ==============================================================================

        [SQLite.Ignore]
        public SolidColorBrush StatusBackgroundBrush
        {
            get
            {
                if (Status == "Deuda")
                    return new SolidColorBrush(Color.FromRgb(253, 236, 236)); // Rojo suave
                return new SolidColorBrush(Color.FromRgb(237, 247, 237));     // Verde suave
            }
        }

        [SQLite.Ignore]
        public SolidColorBrush StatusTextBrush
        {
            get
            {
                if (Status == "Deuda")
                    return new SolidColorBrush(Color.FromRgb(198, 40, 40));   // Rojo fuerte
                return new SolidColorBrush(Color.FromRgb(30, 70, 32));        // Verde fuerte
            }
        }
    }
}