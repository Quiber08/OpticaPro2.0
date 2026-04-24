using OpticaPro.Models;
using OpticaPro.Services;
using Supabase.Realtime;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OpticaProWPF.Views
{
    // ==========================================
    // CLASE DEL MENSAJE DEL CHAT PARA WPF
    // ==========================================
    public class ChatMessage
    {
        public string Message { get; set; }
        public string Time { get; set; }
        public bool IsMe { get; set; }

        public HorizontalAlignment HorizontalAlign => IsMe ? HorizontalAlignment.Right : HorizontalAlignment.Left;

        // Si soy yo, azul corporativo. Si es el Admin, gris oscuro.
        public SolidColorBrush BubbleColor => IsMe
            ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4318FF"))
            : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));

        public SolidColorBrush TextColor => new SolidColorBrush(Colors.White);
        public SolidColorBrush TimeColor => new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CBD5E1"));
    }


    // ==========================================
    // CLASE PRINCIPAL
    // ==========================================
    public partial class SupportPage : Page
    {
        public static ObservableCollection<ChatMessage> GlobalMessages { get; set; } = new ObservableCollection<ChatMessage>();
        private string _myLicenseKey;
        private RealtimeChannel _licenseChannel;

        public SupportPage()
        {
            InitializeComponent();

            // Contexto de datos
            this.DataContext = this;
            ChatList.ItemsSource = GlobalMessages;

            _myLicenseKey = SecurityService.GetLicenseKey();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            // Ocultar notificaciones si existe la ventana principal (Debes adaptarlo si usas otro nombre en WPF)
            // if (Application.Current.MainWindow is MainWindow main)
            // {
            //     main.UpdateSupportNotification(0);
            // }

            await CheckLicenseDetails();

            if (string.IsNullOrEmpty(_myLicenseKey))
            {
                if (GlobalMessages.Count == 0)
                {
                    GlobalMessages.Add(new ChatMessage
                    {
                        Message = "Inicia sesión con una licencia válida para activar el soporte.",
                        Time = DateTime.Now.ToShortTimeString(),
                        IsMe = false
                    });
                }
                return;
            }

            try
            {
                // Cargar historial
                var history = await SupabaseService.Client.From<MessageModel>()
                    .Where(x => x.LicenseKey == _myLicenseKey)
                    .Order("created_at", Supabase.Postgrest.Constants.Ordering.Ascending)
                    .Get();

                // Marcar como leídos
                var unreadMessages = history.Models.Where(m => m.IsAdmin && !m.IsRead).ToList();
                if (unreadMessages.Count > 0)
                {
                    foreach (var msg in unreadMessages)
                    {
                        await SupabaseService.Client.From<MessageModel>()
                            .Where(x => x.Id == msg.Id)
                            .Set(x => x.IsRead, true)
                            .Update();
                    }
                }

                GlobalMessages.Clear();
                foreach (var msg in history.Models)
                {
                    if (msg.Content == "CMD_CLEAR_CHAT") continue;

                    GlobalMessages.Add(new ChatMessage
                    {
                        Message = msg.Content,
                        IsMe = !msg.IsAdmin,
                        Time = msg.CreatedAt.ToLocalTime().ToString("HH:mm")
                    });
                }
                ScrollToBottom();

                // Suscripción al Chat
                var chatChannel = await SupabaseService.Client.From<MessageModel>()
                    .On(Supabase.Realtime.PostgresChanges.PostgresChangesOptions.ListenType.Inserts, (senderObj, change) =>
                    {
                        var newMsg = change.Model<MessageModel>();
                        if (newMsg != null && newMsg.LicenseKey == _myLicenseKey)
                        {
                            if (newMsg.Content == "CMD_CLEAR_CHAT")
                            {
                                Application.Current.Dispatcher.Invoke(() => { GlobalMessages.Clear(); });
                                return;
                            }

                            if (newMsg.IsAdmin)
                            {
                                Application.Current.Dispatcher.Invoke(() =>
                                {
                                    GlobalMessages.Add(new ChatMessage
                                    {
                                        Message = newMsg.Content,
                                        IsMe = false,
                                        Time = newMsg.CreatedAt.ToLocalTime().ToString("HH:mm")
                                    });
                                    ScrollToBottom();
                                });

                                Task.Run(async () =>
                                {
                                    await SupabaseService.Client.From<MessageModel>()
                                        .Where(x => x.Id == newMsg.Id)
                                        .Set(x => x.IsRead, true)
                                        .Update();
                                });
                            }
                        }
                    });

                await chatChannel.Subscribe();

                // Suscripción a la Licencia
                _licenseChannel = await SupabaseService.Client.From<LicenseModel>()
                    .On(Supabase.Realtime.PostgresChanges.PostgresChangesOptions.ListenType.Updates, (senderObj, change) =>
                    {
                        var updatedLicense = change.Model<LicenseModel>();
                        if (updatedLicense != null && updatedLicense.LicenseKey == _myLicenseKey)
                        {
                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                UpdateLicenseUI(updatedLicense);
                            });
                        }
                    });

                await _licenseChannel.Subscribe();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error Realtime: {ex.Message}");
            }
        }

        private void Page_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_licenseChannel != null)
            {
                _licenseChannel.Unsubscribe();
            }
        }

        private async Task CheckLicenseDetails()
        {
            if (string.IsNullOrEmpty(_myLicenseKey))
            {
                UpdateLicenseUI(null);
                return;
            }

            try
            {
                var result = await SupabaseService.Client.From<LicenseModel>()
                    .Where(x => x.LicenseKey == _myLicenseKey)
                    .Get();

                var license = result.Models.FirstOrDefault();
                Application.Current.Dispatcher.Invoke(() => UpdateLicenseUI(license));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching license: {ex.Message}");
            }
        }

        private void UpdateLicenseUI(LicenseModel license)
        {
            if (license == null)
            {
                TxtLicenseType.Text = "Licencia No Encontrada";
                TxtLicenseExpiry.Text = "---";
                IconLicenseStatus.Foreground = new SolidColorBrush(Colors.Red);
                return;
            }

            string typeCode = license.Type?.ToUpper() ?? "";
            string typeText = typeCode switch
            {
                "MEN" => "Licencia Mensual",
                "ANU" => "Licencia Anual",
                "PER" => "Licencia Permanente",
                _ => $"Licencia {typeCode}"
            };

            string expiryText;
            bool isExpired = false;

            if (typeCode == "PER")
            {
                expiryText = "Vencimiento: De por vida";
            }
            else
            {
                var localExpiry = license.ExpiryDate.ToLocalTime();
                expiryText = $"Vence el: {localExpiry:dd/MM/yyyy}";

                if (DateTime.Now > localExpiry)
                {
                    isExpired = true;
                    expiryText += " (VENCIDA)";
                }
            }

            TxtLicenseType.Text = typeText;
            TxtLicenseExpiry.Text = expiryText;

            if (!license.IsActive || isExpired)
            {
                IconLicenseStatus.Foreground = new SolidColorBrush(Colors.Red);
                if (!license.IsActive) TxtLicenseType.Text += " (Suspendida)";
            }
            else
            {
                IconLicenseStatus.Foreground = new SolidColorBrush(Colors.LimeGreen);
            }
        }

        private void SendMessage_Click(object sender, RoutedEventArgs e) => SendUserMessage();

        private void TxtMessage_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) SendUserMessage();
        }

        private async void SendUserMessage()
        {
            if (string.IsNullOrWhiteSpace(TxtMessage.Text)) return;
            if (string.IsNullOrEmpty(_myLicenseKey))
            {
                MessageBox.Show("Necesitas una licencia válida para enviar mensajes.", "Acceso Denegado", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string text = TxtMessage.Text;
            TxtMessage.Text = "";

            GlobalMessages.Add(new ChatMessage { Message = text, Time = DateTime.Now.ToShortTimeString(), IsMe = true });
            ScrollToBottom();

            await SupabaseService.SendMessage(_myLicenseKey, text);
        }

        private void ScrollToBottom()
        {
            if (GlobalMessages.Count > 0)
            {
                ChatList.ScrollIntoView(GlobalMessages[GlobalMessages.Count - 1]);
            }
        }

        private async void RefreshLicense_Click(object sender, RoutedEventArgs e)
        {
            TxtLicenseType.Text = "Verificando...";
            await CheckLicenseDetails();
            MessageBox.Show("Estado sincronizado con el servidor de licencias.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void EnterNewLicense_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("La activación de nuevas licencias estará disponible en la versión final.", "Próximamente", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}