using OpticaPro.Services;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace OpticaProWPF.Views
{
    public partial class BackupPage : Page
    {
        public BackupPage()
        {
            InitializeComponent();
            Log("Sistema de copias de seguridad inicializado y listo.");
        }

        private void Log(string message)
        {
            // Agregamos el texto al inicio de la consola
            TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {message}\n" + TxtLog.Text;
        }

        // ========================================================
        // 1. GENERAR RESPALDO FISICO DE LA BASE DE DATOS (WPF)
        // ========================================================
        private void BtnBackup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                BtnBackup.IsEnabled = false;
                Log("Preparando copia de seguridad de la base de datos completa...");

                // Cuadro de diálogo nativo de WPF para guardar archivos
                Microsoft.Win32.SaveFileDialog saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Title = "Guardar Copia de Seguridad",
                    Filter = "Base de Datos OpticaPro (*.bak)|*.bak|Archivos de Base de Datos (*.db3)|*.db3",
                    FileName = $"Respaldo_Optica_{DateTime.Now:yyyy_MM_dd}.bak",
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    string destinationPath = saveFileDialog.FileName;

                    // 1. Cerramos temporalmente la conexión de SQLite de forma segura
                    DatabaseService.CloseConnection();

                    // 2. Copiamos el archivo físico original usando System.IO (Rápido e infalible)
                    File.Copy(DatabaseService.DbPath, destinationPath, overwrite: true);

                    Log($"¡Respaldo guardado exitosamente en: {Path.GetFileName(destinationPath)}!");
                    MessageBox.Show("Copia de seguridad completa (Pacientes, Citas, Órdenes, etc.) creada correctamente.", "Respaldo Exitoso", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    Log("Operación de respaldo cancelada por el usuario.");
                }
            }
            catch (Exception ex)
            {
                Log($"ERROR AL RESPALDAR: {ex.Message}");
                MessageBox.Show($"Ocurrió un error al intentar crear el respaldo:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 3. Volvemos a inicializar la base de datos siempre, pase lo que pase
                DatabaseService.Initialize();
                BtnBackup.IsEnabled = true;
            }
        }

        // ========================================================
        // 2. RESTAURAR BASE DE DATOS FISICA (WPF)
        // ========================================================
        private void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Advertencia inicial obligatoria
                var result = MessageBox.Show(
                    "Al restaurar este archivo, se borrarán ABSOLUTAMENTE TODOS los datos actuales (Pacientes, Citas, Órdenes, Usuarios) y tu sistema volverá al estado en que estaba el día del respaldo.\n\n¿Estás completamente seguro de continuar?",
                    "⚠️ ADVERTENCIA DE SOBRESCRITURA",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                {
                    Log("Operación de restauración abortada por el usuario.");
                    return;
                }

                // Cuadro de diálogo nativo de WPF para abrir archivos
                Microsoft.Win32.OpenFileDialog openFileDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Title = "Seleccionar Archivo de Respaldo",
                    Filter = "Archivos de Respaldo (*.bak;*.db3)|*.bak;*.db3",
                    InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    string backupFilePath = openFileDialog.FileName;

                    BtnRestore.IsEnabled = false;
                    Log("Iniciando restauración crítica de la base de datos...");

                    // 1. Cerrar conexión para permitir reemplazo de forma segura
                    DatabaseService.CloseConnection();

                    // 2. Reemplazar el archivo actual de la base de datos con el respaldo
                    File.Copy(backupFilePath, DatabaseService.DbPath, overwrite: true);

                    Log("Restauración completada en el disco.");

                    MessageBox.Show("Los datos han sido restaurados correctamente.\nSe recomienda reiniciar la aplicación para que todos los módulos se refresquen correctamente.", "Restauración Completa", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    Log("Selección de archivo cancelada.");
                }
            }
            catch (Exception ex)
            {
                Log($"ERROR RESTAURANDO: {ex.Message}");
                MessageBox.Show($"Hubo un fallo al restaurar. Asegúrate de que el archivo seleccionado es un respaldo válido.\nDetalles: {ex.Message}", "Error Crítico", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // 3. Reconectar la base de datos siempre
                DatabaseService.Initialize();
                BtnRestore.IsEnabled = true;
                Log("Sistema reconectado a la base de datos.");
            }
        }
    }
}