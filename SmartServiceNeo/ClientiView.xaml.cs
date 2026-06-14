using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class ClientiView : UserControl
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public ClientiView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            IncarcaClienti("");
        }

        private void TxtCautareClient_TextChanged(object sender, TextChangedEventArgs e)
        {
            IncarcaClienti(TxtCautareClient.Text.Trim());
        }

        private void IncarcaClienti(string filtru)
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = string.IsNullOrEmpty(filtru)
                    ? "SELECT ID_Client, Nume_Complet, Telefon, Data_Inregistrare FROM clienti ORDER BY Nume_Complet ASC"
                    : "SELECT ID_Client, Nume_Complet, Telefon, Data_Inregistrare FROM clienti WHERE Nume_Complet LIKE @filtru OR Telefon LIKE @filtru ORDER BY Nume_Complet ASC";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    if (!string.IsNullOrEmpty(filtru))
                        cmd.Parameters.AddWithValue("@filtru", "%" + filtru + "%");

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    GridClienti.ItemsSource = dt.DefaultView;
                }
            }
        }

        private void GridClienti_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GridClienti.SelectedItem is DataRowView rowView)
            {
                int idClient = Convert.ToInt32(rowView["ID_Client"]);
                IncarcaVehiculePentruClient(idClient);
            }
            else
            {
                GridVehicule.ItemsSource = null;
            }
        }

        private void IncarcaVehiculePentruClient(int idClient)
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = "SELECT Numar_Inmatriculare, Marca_Model, VIN FROM vehicule WHERE ID_Client = @idClient";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@idClient", idClient);

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    GridVehicule.ItemsSource = dt.DefaultView;
                }
            }
    }
        private void GridClienti_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (GridClienti.SelectedItem is DataRowView randSelectat)
            {
                int idClient = Convert.ToInt32(randSelectat["ID_Client"]);

                ClientIstoricWindow istoric = new ClientIstoricWindow(idClient);
                istoric.ShowDialog();
            }
        }
    }
}