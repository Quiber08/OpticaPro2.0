using System;
using System.Windows.Media; // <--- Espacio de nombres correcto para WPF
using System.Globalization;

namespace OpticaPro.Models
{
    public class OrderDisplayItem
    {
        public Patient PatientOwner { get; set; }
        public Order OrderData { get; set; } // Puede ser null

        public string PatientName => PatientOwner?.FullName ?? "Desconocido";

        // --- CORRECCIÓN ANTI-CRASH: Manejo seguro de nulos ---
        public string Date => OrderData?.Date ?? "---";

        public string DeliveryDate => OrderData?.DeliveryDate ?? "---";

        public string Frame => OrderData?.FrameModel ?? "Ficha Médica / Informe";

        public string Status => OrderData?.Status ?? "Expediente";

        // NUEVO: Exponer la Forma de Pago a la interfaz
        public string PaymentMethod => OrderData?.PaymentMethod ?? "No especificada";

        public decimal Balance => OrderData?.Balance ?? 0;

        public string FormattedBalance => (OrderData?.Balance ?? 0).ToString("C2", CultureInfo.GetCultureInfo("en-US"));

        public SolidColorBrush StatusColorBrush
        {
            get
            {
                if (OrderData == null)
                {
                    // Colors ahora se toma de System.Windows.Media
                    return new SolidColorBrush(Colors.CornflowerBlue);
                }

                return Status == "Entregado"
                    ? new SolidColorBrush(Colors.Green)
                    : new SolidColorBrush(Colors.DarkOrange);
            }
        }
    }
}