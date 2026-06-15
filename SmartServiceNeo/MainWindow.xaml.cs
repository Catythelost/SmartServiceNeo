using System.Windows;

namespace SmartServiceNeo
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            ZonaCentrala.Content = new DashboardView();

            AplicaRestrictiiRol();
        }

        private void AplicaRestrictiiRol()
        {
            if (LoginWindow.RolActivat == "Mecanic")
            {
                BtnReceptie.Visibility = Visibility.Collapsed;
                BtnStoc.Visibility = Visibility.Collapsed;
                BtnClienti.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnDashboard_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new DashboardView();
        private void BtnLogistica_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new LogisticaView();
        private void BtnReceptie_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new ReceptieView();
        private void BtnClienti_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new ClientiView();
        private void BtnStoc_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new StocPieseView();
        private void BtnWiki_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new WikiView();
    }
}