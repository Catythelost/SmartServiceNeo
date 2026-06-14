using System.Windows;

namespace SmartServiceNeo
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            ZonaCentrala.Content = new DashboardView();
        }

        private void BtnDashboard_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new DashboardView();
        private void BtnReceptie_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new ReceptieView();
        private void BtnLogistica_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new LogisticaView();
        private void BtnWiki_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new WikiView();
        private void BtnStoc_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new StocPieseView();
        private void BtnClienti_Click(object sender, RoutedEventArgs e) => ZonaCentrala.Content = new ClientiView();
    }
}