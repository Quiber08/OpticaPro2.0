using System;
using System.Threading.Tasks;
using System.Linq;
using OpticaProWPF; // <--- Asegúrate de que este sea el namespace de tu proyecto WPF

namespace OpticaPro.Services
{
    public static class WhatsAppService
    {
        public static async Task<bool> SendMessageAsync(string phoneNumber, string message, string filePath = null)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber)) return false;

            // 1. Limpieza del número (Solo dígitos)
            string cleanNumber = new string(phoneNumber.Where(char.IsDigit).ToArray());

            // 2. Ajuste de prefijo (Ecuador: Si es 09... lo cambia a 5939...)
            if (cleanNumber.Length == 10 && cleanNumber.StartsWith("09"))
            {
                cleanNumber = "593" + cleanNumber.Substring(1);
            }

            // --- REDIRECCIÓN AL MÓDULO DE MARKETING INTERNO ---
            // Usamos el acceso estático que definimos en MainWindow
            if (OpticaProWPF.MainWindow.Current != null)
            {
                // En WPF usamos Dispatcher.InvokeAsync en lugar de DispatcherQueue
                await OpticaProWPF.MainWindow.Current.Dispatcher.InvokeAsync(async () =>
                {
                    // Llama a la función puente en MainWindow pasando la ruta del PDF
                    await OpticaProWPF.MainWindow.Current.OpenMarketingAndSend(cleanNumber, message, filePath);
                });
                return true;
            }

            return false;
        }
    }
}