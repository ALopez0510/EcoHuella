using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microcharts;
using SkiaSharp;

namespace EcoHuella.Mobile
{
    public partial class CalculoHuellaPage : ContentPage
    {
        public CalculoHuellaPage()
        {
            InitializeComponent();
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
                using var client = new HttpClient();
                var response = await client.GetAsync("http://localhost:5149/api/habitosapi");
                if (response.IsSuccessStatusCode)
                {
                    var habitos = await response.Content.ReadFromJsonAsync<List<HabitoModel>>();
                    
                    if (habitos != null && habitos.Any())
                    {
                        double totalCO2 = habitos.Sum(h => h.CO2Calculado);
                        double transporte = habitos.Where(h => h.Categoria == "Transporte").Sum(h => h.CO2Calculado);
                        double alimentacion = habitos.Where(h => h.Categoria == "Alimentación").Sum(h => h.CO2Calculado);
                        double energia = habitos.Where(h => h.Categoria == "Energía").Sum(h => h.CO2Calculado);
                        double residuos = habitos.Where(h => h.Categoria == "Residuos").Sum(h => h.CO2Calculado);

                        // Update text values
                        TotalCO2Label.Text = totalCO2.ToString("0.0");
                        if (totalCO2 > 500)
                        {
                            EstadoLabel.Text = "Impacto Alto";
                            EstadoLabel.TextColor = Color.FromArgb("#F44336");
                            RecomendacionLabel.Text = "Tu huella está por encima del promedio. Ve a IA para sugerencias.";
                        }
                        else
                        {
                            EstadoLabel.Text = "Impacto Moderado";
                            EstadoLabel.TextColor = Color.FromArgb("#FF9800");
                            RecomendacionLabel.Text = "Estás dentro del promedio, pero hay margen de mejora.";
                        }

                        // Update chart
                        GraficaChart.Chart = new Microcharts.DonutChart()
                        {
                            Entries = new[]
                            {
                                new Microcharts.ChartEntry((float)transporte) { Label = "Transp.", ValueLabel = transporte.ToString("0"), Color = SkiaSharp.SKColor.Parse("#FF5252") },
                                new Microcharts.ChartEntry((float)alimentacion) { Label = "Alim.", ValueLabel = alimentacion.ToString("0"), Color = SkiaSharp.SKColor.Parse("#4CAF50") },
                                new Microcharts.ChartEntry((float)energia) { Label = "Energía", ValueLabel = energia.ToString("0"), Color = SkiaSharp.SKColor.Parse("#FFC107") },
                                new Microcharts.ChartEntry((float)residuos) { Label = "Residuos", ValueLabel = residuos.ToString("0"), Color = SkiaSharp.SKColor.Parse("#9E9E9E") }
                            },
                            HoleRadius = 0.65f,
                            LabelTextSize = 22f,
                            Margin = 20f
                        };
                    }
                }
            }
            catch
            {
                // Fallback a visual si no corre la API
            }
        }

        private async void OnBackClicked(object sender, TappedEventArgs e)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
