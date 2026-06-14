using System;
using System.Data;
using System.Windows;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class CatalogManoperaWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public CatalogManoperaWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            IncarcaCatalog();
        }

        private void IncarcaCatalog()
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                string query = "SELECT ID_Operatiune, Denumire_Operatiune, Timp_Estimat_Ore, Pret_Manopera FROM catalog_manopera ORDER BY Denumire_Operatiune ASC";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    GridManopera.ItemsSource = dt.DefaultView;
                }
            }
        }

        private void BtnAdauga_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtDenumire.Text) || string.IsNullOrWhiteSpace(TxtTimp.Text) || string.IsNullOrWhiteSpace(TxtPret.Text))
            {
                MessageBox.Show("Toate câmpurile sunt obligatorii!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(TxtTimp.Text.Trim().Replace(",", "."), out decimal timpOre))
            {
                MessageBox.Show("Timpul trebuie să fie un număr valid (ex: 1.5)!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!decimal.TryParse(TxtPret.Text.Trim().Replace(",", "."), out decimal pret))
            {
                MessageBox.Show("Prețul trebuie să fie un număr valid (ex: 150)!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                string query = "INSERT INTO catalog_manopera (Denumire_Operatiune, Timp_Estimat_Ore, Pret_Manopera) VALUES (@denumire, @timp, @pret)";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@denumire", TxtDenumire.Text.Trim());
                    cmd.Parameters.AddWithValue("@timp", timpOre);
                    cmd.Parameters.AddWithValue("@pret", pret);
                    cmd.ExecuteNonQuery();
                }
            }

            TxtDenumire.Clear();
            TxtTimp.Clear();
            TxtPret.Clear();
            IncarcaCatalog();
        }

        private void BtnSterge_Click(object sender, RoutedEventArgs e)
        {
            if (GridManopera.SelectedItem is DataRowView randSelectat)
            {
                int idOperatiune = Convert.ToInt32(randSelectat["ID_Operatiune"]);

                MessageBoxResult raspuns = MessageBox.Show("Ești sigur că vrei să ștergi această operațiune din catalog?", "Confirmare", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (raspuns == MessageBoxResult.Yes)
                {
                    using (MySqlConnection conn = dbHelper.GetConnection())
                    {
                        if (conn == null) return;
                        string query = "DELETE FROM catalog_manopera WHERE ID_Operatiune = @id";
                        using (MySqlCommand cmd = new MySqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@id", idOperatiune);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    IncarcaCatalog();
                }
            }
            else
            {
                MessageBox.Show("Selectați un rând din tabel pentru a-l șterge!", "Atenție", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}