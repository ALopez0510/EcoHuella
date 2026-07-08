using System.Net.Http.Json;
namespace EcoHuella.Mobile;

public partial class DashboardPage : ContentPage
{
	public DashboardPage()
	{
		InitializeComponent();
	}

    private async void OnRegistroTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(RegistrarHabitoPage));
    }

    private async void OnHuellaTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(CalculoHuellaPage));
    }

    private async void OnIATapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(IAPage));
    }

    private async void OnPerfilTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(PerfilPage));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarDatosReales();
    }

    private async Task CargarDatosReales()
    {
        try
        {
            var httpClient = new System.Net.Http.HttpClient();
            // Para Windows Localhost, el puerto web es 5149
            var response = await httpClient.GetAsync("http://localhost:5149/api/habitosapi");
            
            if (response.IsSuccessStatusCode)
            {
                var habitos = await response.Content.ReadFromJsonAsync<System.Collections.Generic.List<HabitoModel>>();
                if (habitos != null)
                {
                    double transporte = habitos.Where(h => h.Categoria == "Transporte").Sum(h => h.CO2Calculado);
                    double alimentacion = habitos.Where(h => h.Categoria == "Alimentación").Sum(h => h.CO2Calculado);
                    double energia = habitos.Where(h => h.Categoria == "Energía").Sum(h => h.CO2Calculado);
                    double residuos = habitos.Where(h => h.Categoria == "Residuos").Sum(h => h.CO2Calculado);

                    double totalCO2 = transporte + alimentacion + energia + residuos;

                    TotalCO2Label.Text = totalCO2.ToString("0");

                    double max = Math.Max(1, totalCO2); // prevent div by 0

                    TransporteLabel.Text = $"{transporte:0} kg";
                    TransporteBar.Progress = transporte / max;

                    AlimentacionLabel.Text = $"{alimentacion:0} kg";
                    AlimentacionBar.Progress = alimentacion / max;

                    EnergiaLabel.Text = $"{energia:0} kg";
                    EnergiaBar.Progress = energia / max;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error obteniendo datos: {ex.Message}");
        }
    }
}