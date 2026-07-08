using Microsoft.Maui.Controls;

namespace EcoHuella.Mobile
{
    public partial class PerfilPage : ContentPage
    {
        public PerfilPage()
        {
            InitializeComponent();
        }

        private async void OnBackClicked(object sender, TappedEventArgs e)
        {
            await Shell.Current.GoToAsync("..");
        }

        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            bool logout = await DisplayAlert("Cerrar sesión", "¿Estás seguro que deseas salir?", "Sí", "No");
            if (logout)
            {
                // To logout, we switch the main page back to the login page (AppShell default or just set it)
                Application.Current.MainPage = new AppShell();
                // Wait, if AppShell is already the root, we just navigate to the login route
                await Shell.Current.GoToAsync($"//{nameof(MainPage)}");
            }
        }
    }
}
