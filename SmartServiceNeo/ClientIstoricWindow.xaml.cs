using System;
using System.Data;
using System.Windows;
using System.Windows.Input;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class ClientIstoricWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();
        int idClientCurent;

        public ClientIstoricWindow(int idClient)
        {
            InitializeComponent();
            idClientCurent = idClient;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            IncarcaDateClient();
            IncarcaIstoricReparatii();
        }

        private void IncarcaDateClient()
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                string query = "SELECT Nume_Complet, Telefon, Email FROM clienti WHERE ID_Client = @id";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", idClientCurent);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            TxtNumeClient.Text = reader["Nume_Complet"].ToString();
                            TxtTelefon.Text = reader["Telefon"].ToString();
                            TxtEmail.Text = reader["Email"].ToString();
                        }
                    }
                }
            }
        }

        private void IncarcaIstoricReparatii()
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = @"
                    SELECT 
                        p.ID_Programare, 
                        CONCAT(DATE_FORMAT(p.Data_Inregistrare, '%d.%m.%Y'), ' (Fișa #', p.ID_Programare, ')') AS DetaliiFisa,
                        CONCAT(v.Marca_Model, ' (', v.Numar_Inmatriculare, ')') AS Auto,
                        p.Defect_Reclamat,
                        p.Status_Lucrare
                    FROM programari p
                    JOIN vehicule v ON p.ID_Vehicul = v.ID_Vehicul
                    WHERE v.ID_Client = @idClient
                    ORDER BY p.Data_Inregistrare DESC";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@idClient", idClientCurent);
                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    GridIstoric.ItemsSource = dt.DefaultView;
                }
            }
        }

        private void GridIstoric_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (GridIstoric.SelectedItem is DataRowView randSelectat)
            {
                int idFisa = Convert.ToInt32(randSelectat["ID_Programare"]);

                FisaReparatieWindow fereastraDeviz = new FisaReparatieWindow(idFisa);
                fereastraDeviz.ShowDialog();
            }
        }
    }
}