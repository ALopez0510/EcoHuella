using System.Collections.ObjectModel;
using System.Text;
using System.Text.Json;
using System.Windows.Input;
using Microsoft.Maui.Controls;

namespace EcoHuella.Mobile
{
    public class ChatMessage
    {
        public string Text { get; set; } = string.Empty;
        public bool IsBot { get; set; }
        public Color BackgroundColor => IsBot ? Color.FromArgb("#E8F5E9") : Color.FromArgb("#2E7D32");
        public Color TextColor => IsBot ? Color.FromArgb("#333333") : Color.FromArgb("#FFFFFF");
        public LayoutOptions Alignment => IsBot ? LayoutOptions.Start : LayoutOptions.End;
        public Thickness Margin => IsBot ? new Thickness(0, 0, 40, 0) : new Thickness(40, 0, 0, 0);
    }

    public partial class IAPage : ContentPage
    {
        private readonly string _geminiApiKey = "AIzaSyB6KM8aC5ZOIW5NH2x1TVxdCjOXmN-rgjc";

        private List<object> _chatHistory = new List<object>();

        public IAPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (RetosContainer.Children.Count == 0)
            {
                await CargarRetos();
            }
        }

        private async Task<string> GetHabitosTextAsync()
        {
            try
            {
                using var client = new HttpClient();
                var response = await client.GetAsync("http://localhost:5149/api/habitosapi");
                if (response.IsSuccessStatusCode)
                {
                    var responseString = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(responseString);
                    var root = doc.RootElement;
                    if (root.GetArrayLength() == 0) return "El usuario no tiene hábitos registrados.";
                    
                    var text = "Hábitos registrados del usuario:\n";
                    foreach(var item in root.EnumerateArray())
                    {
                        var cat = item.GetProperty("categoria").GetString();
                        var desc = item.GetProperty("descripcion").GetString();
                        var val = item.GetProperty("valor").GetDouble();
                        var co2 = item.GetProperty("cO2Calculado").GetDouble();
                        text += $"- {cat}: {desc} ({val}) -> {co2:0.##} kg CO2\n";
                    }
                    return text;
                }
            }
            catch { }
            return "No hay hábitos cargados.";
        }

        private async Task CargarRetos()
        {
            CargandoRetos.IsVisible = true;
            CargandoRetos.IsRunning = true;

            string prompt = "El usuario quiere reducir su huella de carbono. " +
                            "Genera exactamente 3 retos específicos y alcanzables para reducir emisiones. " +
                            "Devuelve solo los retos, separados por una nueva línea, sin viñetas ni asteriscos.";

            try
            {
                string habitos = await GetHabitosTextAsync();
                using var client = new HttpClient();
                var requestBody = new { 
                    system_instruction = new { parts = new[] { new { text = "Eres un experto ambiental. " + habitos } } },
                    contents = new[] { new { parts = new[] { new { text = prompt } } } } 
                };
                var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_geminiApiKey}", jsonContent);
                var responseString = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(responseString);
                    var textResponse = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();

                    var lines = textResponse?.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                    if (lines != null)
                    {
                        foreach (var line in lines)
                        {
                            if (!string.IsNullOrWhiteSpace(line))
                            {
                                AddRetoToUI(line.Trim());
                            }
                        }
                    }
                }
                else
                {
                    AddRetoToUI("Error al conectar con la IA.");
                }
            }
            catch (Exception)
            {
                AddRetoToUI("Fallo de conexión. Verifica tu red.");
            }

            CargandoRetos.IsVisible = false;
            CargandoRetos.IsRunning = false;
        }

        private void AddRetoToUI(string text)
        {
            var border = new Border
            {
                Stroke = Color.FromArgb("#81C784"),
                StrokeThickness = 1,
                BackgroundColor = Colors.White,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(12) },
                Padding = new Thickness(15),
                Margin = new Thickness(0, 0, 0, 15)
            };

            var layout = new VerticalStackLayout { Spacing = 10 };
            layout.Children.Add(new Label { Text = text, FontSize = 14, TextColor = Color.FromArgb("#333") });

            var btnContainer = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Star }, new ColumnDefinition { Width = GridLength.Star } }, ColumnSpacing = 10 };

            var btnAceptar = new Button { Text = "Aceptar reto", BackgroundColor = Color.FromArgb("#E8F5E9"), TextColor = Color.FromArgb("#2E7D32"), FontAttributes = FontAttributes.Bold, CornerRadius = 8, HeightRequest = 40 };
            btnAceptar.Clicked += async (s, e) => { RetosContainer.Children.Remove(border); await DisplayAlert("¡Excelente!", "Reto aceptado.", "OK"); };

            var btnDescartar = new Button { Text = "❌", BackgroundColor = Color.FromArgb("#FFEBEE"), TextColor = Color.FromArgb("#C62828"), FontAttributes = FontAttributes.Bold, CornerRadius = 8, HeightRequest = 40 };
            btnDescartar.Clicked += (s, e) => { RetosContainer.Children.Remove(border); };

            btnContainer.Add(btnAceptar, 0, 0);
            btnContainer.Add(btnDescartar, 1, 0);

            layout.Children.Add(btnContainer);
            border.Content = layout;

            RetosContainer.Children.Add(border);
        }

        private void OnTabRetosClicked(object sender, EventArgs e)
        {
            TabRetos.BackgroundColor = Color.FromArgb("#2E7D32");
            TabRetos.TextColor = Colors.White;
            TabChat.BackgroundColor = Color.FromArgb("#EFECE5");
            TabChat.TextColor = Color.FromArgb("#333333");

            RetosView.IsVisible = true;
            ChatView.IsVisible = false;
            HeaderTitle.Text = "Recomendaciones IA";
        }

        private void OnTabChatClicked(object sender, EventArgs e)
        {
            TabChat.BackgroundColor = Color.FromArgb("#2E7D32");
            TabChat.TextColor = Colors.White;
            TabRetos.BackgroundColor = Color.FromArgb("#EFECE5");
            TabRetos.TextColor = Color.FromArgb("#333333");

            RetosView.IsVisible = false;
            ChatView.IsVisible = true;
            HeaderTitle.Text = "Asistente EcoBot";
            
            // Add initial greeting if empty
            if (ChatContainer.Children.Count == 0)
            {
                AddMessageToChat("Hola \ud83d\udc4b Soy EcoBot. ¿En qué puedo ayudarte a reducir tu huella hoy?", true);
            }
        }

        private async void OnSendChatClicked(object sender, EventArgs e)
        {
            string userText = ChatInput.Text;
            if (string.IsNullOrWhiteSpace(userText)) return;

            ChatInput.Text = string.Empty;
            AddMessageToChat(userText, false);

            _chatHistory.Add(new { role = "user", parts = new[] { new { text = userText } } });

            // Show typing indicator
            var typingLabel = new Label { Text = "Escribiendo...", TextColor = Colors.Gray, FontAttributes = FontAttributes.Italic, Margin = new Thickness(10, 0) };
            ChatContainer.Children.Add(typingLabel);

            await Task.Delay(100);
            _ = ChatScrollView.ScrollToAsync(0, ChatContainer.Height, true);

            try
            {
                string habitos = await GetHabitosTextAsync();
                using var client = new HttpClient();
                var requestBody = new { 
                    system_instruction = new { parts = new[] { new { text = "Eres EcoBot, un asistente ambiental muy amigable y experto. " + habitos } } },
                    contents = _chatHistory 
                };
                var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={_geminiApiKey}", jsonContent);
                var responseString = await response.Content.ReadAsStringAsync();

                ChatContainer.Children.Remove(typingLabel);

                if (response.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(responseString);
                    var botReply = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();

                    AddMessageToChat(botReply, true);
                    _chatHistory.Add(new { role = "model", parts = new[] { new { text = botReply } } });
                }
                else
                {
                    AddMessageToChat("Lo siento, no pude procesar tu mensaje.", true);
                }
            }
            catch (Exception)
            {
                ChatContainer.Children.Remove(typingLabel);
                AddMessageToChat("Error de conexión.", true);
            }

            await Task.Delay(100);
            _ = ChatScrollView.ScrollToAsync(0, ChatContainer.Height, true);
        }

        private void AddMessageToChat(string text, bool isBot)
        {
            var msg = new ChatMessage { Text = text, IsBot = isBot };
            var border = new Border
            {
                BackgroundColor = msg.BackgroundColor,
                Stroke = Colors.Transparent,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(15) },
                Padding = new Thickness(15),
                HorizontalOptions = msg.Alignment,
                Margin = msg.Margin
            };

            border.Content = new Label { Text = msg.Text, TextColor = msg.TextColor, FontSize = 14 };
            
            var grid = new Grid();
            grid.Children.Add(border);
            ChatContainer.Children.Add(grid);
        }

        private async void OnBackClicked(object sender, TappedEventArgs e)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
