using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Controls;

namespace EcoHuella.Mobile
{
    public class HabitoModel
    {
        public int Id { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string Detalle { get; set; } = string.Empty;
        public double ValorNumerico { get; set; }
        public DateTime FechaRegistro { get; set; }
        public double CO2Calculado { get; set; }
    }

    public partial class RegistrarHabitoPage : ContentPage, INotifyPropertyChanged
    {
        private string _categoriaSeleccionada = "Transporte";
        private string _detalle = string.Empty;
        private string _valorNumericoString = "0";

        // CRUD Properties
        private ObservableCollection<HabitoModel> _habitosList = new();
        private bool _cargandoHabitos;
        private int? _idHabitoEnEdicion = null;

        public ObservableCollection<HabitoModel> HabitosList
        {
            get => _habitosList;
            set
            {
                _habitosList = value;
                OnPropertyChanged();
            }
        }

        public bool CargandoHabitos
        {
            get => _cargandoHabitos;
            set
            {
                if (_cargandoHabitos != value)
                {
                    _cargandoHabitos = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool EstaEditando => _idHabitoEnEdicion.HasValue;
        public string TextoBotonGuardar => EstaEditando ? "Actualizar hábito →" : "Guardar hábito →";

        public string CategoriaSeleccionada
        {
            get => _categoriaSeleccionada;
            set
            {
                if (_categoriaSeleccionada != value)
                {
                    _categoriaSeleccionada = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(EsTransporte));
                    OnPropertyChanged(nameof(EsAlimentacion));
                    OnPropertyChanged(nameof(EsEnergia));
                    OnPropertyChanged(nameof(EsResiduos));
                    OnPropertyChanged(nameof(UnidadTexto));
                }
            }
        }

        public string Detalle
        {
            get => _detalle;
            set
            {
                if (_detalle != value)
                {
                    _detalle = value;
                    OnPropertyChanged();
                }
            }
        }

        public string ValorNumericoString
        {
            get => _valorNumericoString;
            set
            {
                if (_valorNumericoString != value)
                {
                    _valorNumericoString = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool EsTransporte => CategoriaSeleccionada == "Transporte";
        public bool EsAlimentacion => CategoriaSeleccionada == "Alimentación";
        public bool EsEnergia => CategoriaSeleccionada == "Energía";
        public bool EsResiduos => CategoriaSeleccionada == "Residuos";

        public string UnidadTexto
        {
            get
            {
                return CategoriaSeleccionada switch
                {
                    "Transporte" => "Distancia recorrida (km)",
                    "Alimentación" => "Porciones por semana",
                    "Energía" => "Consumo (kWh)",
                    "Residuos" => "Kilos por semana",
                    _ => "Valor numérico"
                };
            }
        }

        public ICommand SeleccionarCategoriaCommand { get; }
        public ICommand GuardarCommand { get; }
        public ICommand EditarCommand { get; }
        public ICommand EliminarCommand { get; }
        public ICommand CancelarEdicionCommand { get; }

        public RegistrarHabitoPage()
        {
            InitializeComponent();

            SeleccionarCategoriaCommand = new Command<string>((categoria) =>
            {
                CategoriaSeleccionada = categoria;
                ActualizarBordesVisules();
            });

            GuardarCommand = new Command(async () => await GuardarHabitoAsync());
            EditarCommand = new Command<HabitoModel>(EditarHabito);
            EliminarCommand = new Command<int>(async (id) => await EliminarHabitoAsync(id));
            CancelarEdicionCommand = new Command(CancelarEdicion);

            BindingContext = this;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            ActualizarBordesVisules();
            await CargarHabitosAsync();
        }

        private async Task CargarHabitosAsync()
        {
            CargandoHabitos = true;
            try
            {
                using var client = new HttpClient();
                var response = await client.GetAsync("http://localhost:5149/api/habitosapi");
                if (response.IsSuccessStatusCode)
                {
                    var habitos = await response.Content.ReadFromJsonAsync<List<HabitoModel>>();
                    HabitosList.Clear();
                    if (habitos != null)
                    {
                        foreach (var habito in habitos.OrderByDescending(h => h.Id))
                        {
                            HabitosList.Add(habito);
                        }
                    }
                }
            }
            catch { }
            finally
            {
                CargandoHabitos = false;
            }
        }

        private void ActualizarBordesVisules()
        {
            BorderTransporte.Stroke = EsTransporte ? Color.FromArgb("#4CAF50") : Color.FromArgb("#E0E0E0");
            BorderTransporte.StrokeThickness = EsTransporte ? 2 : 1;

            BorderAlimentacion.Stroke = EsAlimentacion ? Color.FromArgb("#4CAF50") : Color.FromArgb("#E0E0E0");
            BorderAlimentacion.StrokeThickness = EsAlimentacion ? 2 : 1;

            BorderEnergia.Stroke = EsEnergia ? Color.FromArgb("#4CAF50") : Color.FromArgb("#E0E0E0");
            BorderEnergia.StrokeThickness = EsEnergia ? 2 : 1;

            BorderResiduos.Stroke = EsResiduos ? Color.FromArgb("#4CAF50") : Color.FromArgb("#E0E0E0");
            BorderResiduos.StrokeThickness = EsResiduos ? 2 : 1;
        }

        private async Task GuardarHabitoAsync()
        {
            if (string.IsNullOrWhiteSpace(Detalle))
            {
                await DisplayAlert("Error", "Por favor seleccione un detalle", "OK");
                return;
            }

            if (!double.TryParse(ValorNumericoString, out double valor))
            {
                await DisplayAlert("Error", "Ingrese un valor numérico válido", "OK");
                return;
            }

            var habito = new HabitoModel
            {
                Id = _idHabitoEnEdicion ?? 0,
                Categoria = CategoriaSeleccionada,
                Detalle = Detalle,
                ValorNumerico = valor,
                FechaRegistro = DateTime.Now
            };

            try
            {
                using var client = new HttpClient();
                HttpResponseMessage response;

                if (_idHabitoEnEdicion.HasValue)
                {
                    // Editar (PUT)
                    response = await client.PutAsJsonAsync($"http://localhost:5149/api/habitosapi/{_idHabitoEnEdicion.Value}", habito);
                }
                else
                {
                    // Crear (POST)
                    response = await client.PostAsJsonAsync("http://localhost:5149/api/habitosapi", habito);
                }
                
                if (response.IsSuccessStatusCode)
                {
                    await DisplayAlert("Éxito", _idHabitoEnEdicion.HasValue ? "Hábito actualizado." : "Hábito registrado.", "OK");
                    CancelarEdicion(); // Reset form
                    await CargarHabitosAsync(); // Recargar la lista
                }
                else
                {
                    await DisplayAlert("Aviso", "Error al comunicarse con el servidor local. Verifique que la Web API esté corriendo.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", "No se pudo conectar a la base de datos (API). " + ex.Message, "OK");
            }
        }

        private void EditarHabito(HabitoModel habito)
        {
            _idHabitoEnEdicion = habito.Id;
            CategoriaSeleccionada = habito.Categoria;
            ActualizarBordesVisules();
            Detalle = habito.Detalle;
            ValorNumericoString = habito.ValorNumerico.ToString();

            OnPropertyChanged(nameof(EstaEditando));
            OnPropertyChanged(nameof(TextoBotonGuardar));
        }

        private async Task EliminarHabitoAsync(int id)
        {
            bool answer = await DisplayAlert("Confirmar", "¿Está seguro de eliminar este hábito?", "Sí", "No");
            if (!answer) return;

            try
            {
                using var client = new HttpClient();
                var response = await client.DeleteAsync($"http://localhost:5149/api/habitosapi/{id}");
                if (response.IsSuccessStatusCode)
                {
                    await CargarHabitosAsync(); // Recargar lista
                }
                else
                {
                    await DisplayAlert("Error", "No se pudo eliminar el hábito.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", "No se pudo conectar a la API. " + ex.Message, "OK");
            }
        }

        private void CancelarEdicion()
        {
            _idHabitoEnEdicion = null;
            CategoriaSeleccionada = "Transporte";
            Detalle = string.Empty;
            ValorNumericoString = "0";
            ActualizarBordesVisules();

            OnPropertyChanged(nameof(EstaEditando));
            OnPropertyChanged(nameof(TextoBotonGuardar));
        }

        private async void OnBackClicked(object sender, TappedEventArgs e)
        {
            await Shell.Current.GoToAsync("..");
        }
    }
}
