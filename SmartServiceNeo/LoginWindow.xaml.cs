using System.Windows;
using System.Windows.Input;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class LoginWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public static string RolActivat = "";

        public LoginWindow()
        {
            InitializeComponent();

            this.KeyDown += (s, e) => { if (e.Key == Key.Enter) BtnLogin_Click(null, null); };
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string user = TxtUsername.Text.Trim();
            string pass = TxtParola.Password;

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                TxtEroare.Text = "Completează ambele câmpuri!";
                TxtEroare.Visibility = Visibility.Visible;
                return;
            }

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null)
                {
                    MessageBox.Show("Eroare la conectarea cu baza de date!", "Eroare Server", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                using (MySqlCommand cmd = new MySqlCommand("SELECT Rol FROM utilizatori WHERE Username = @u AND Parola = @p", conn))
                {
                    cmd.Parameters.AddWithValue("@u", user);
                    cmd.Parameters.AddWithValue("@p", pass);

                    object rezultat = cmd.ExecuteScalar();

                    if (rezultat != null)
                    {
                        RolActivat = rezultat.ToString();

                        MainWindow fereastraPrincipala = new MainWindow();
                        fereastraPrincipala.Show();

                        this.Close();
                    }
                    else
                    {
                        TxtEroare.Text = "Username sau parolă incorecte!";
                        TxtEroare.Visibility = Visibility.Visible;
                        TxtParola.Clear();
                    }
                }
            }
        }
    }
}