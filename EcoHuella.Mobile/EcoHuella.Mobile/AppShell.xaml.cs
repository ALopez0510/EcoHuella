namespace EcoHuella.Mobile
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(nameof(DashboardPage), typeof(DashboardPage));
            Routing.RegisterRoute(nameof(RegistrarHabitoPage), typeof(RegistrarHabitoPage));
            Routing.RegisterRoute(nameof(CalculoHuellaPage), typeof(CalculoHuellaPage));
            Routing.RegisterRoute(nameof(IAPage), typeof(IAPage));
            Routing.RegisterRoute(nameof(PerfilPage), typeof(PerfilPage));
        }
    }
}
