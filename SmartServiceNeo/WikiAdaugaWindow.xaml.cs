using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class WikiAdaugaWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public WikiAdaugaWindow()
        {
            InitializeComponent();
        }

        private void BtnSalveaza_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtCod.Text) || string.IsNullOrWhiteSpace(TxtSimptom.Text) || string.IsNullOrWhiteSpace(TxtRezolvare.Text))
            {
                MessageBox.Show("Toate câmpurile sunt obligatorii!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string marcaAleasa = (CmbMarca.SelectedItem as ComboBoxItem).Content.ToString();

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = "INSERT INTO wikisolutii (Cod_Eroare, Marca_Auto, Simptom, Pasi_Rezolvare, Comentarii_Mecanic) VALUES (@cod, @marca, @simptom, @rezolvare, '')";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@cod", TxtCod.Text.Trim());
                    cmd.Parameters.AddWithValue("@marca", marcaAleasa);
                    cmd.Parameters.AddWithValue("@simptom", TxtSimptom.Text.Trim());
                    cmd.Parameters.AddWithValue("@rezolvare", TxtRezolvare.Text.Trim());
                    cmd.ExecuteNonQuery();
                }
            }
            MessageBox.Show("Eroarea a fost adăugată cu succes în WIKI!", "Succes", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }
    }
}