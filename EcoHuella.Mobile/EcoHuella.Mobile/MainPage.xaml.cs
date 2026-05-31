namespace EcoHuella.Mobile
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }

        private void OnLoginClicked(object sender, EventArgs e)
        {
            Application.Current.MainPage = new DashboardPage();
        }
    }
}