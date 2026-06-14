using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class StocPieseView : UserControl
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public StocPieseView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            IncarcaStoc("");
        }

        private void TxtCautarePiesa_TextChanged(object sender, TextChangedEventArgs e)
        {
            IncarcaStoc(TxtCautarePiesa.Text.Trim());
        }

        private void IncarcaStoc(string filtru)
        {
            if (!this.IsLoaded || GridStoc == null) return;

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query;
                if (string.IsNullOrEmpty(filtru))
                {
                    query = "SELECT Cod_Piesa, Denumire, Cantitate, Pret FROM stocpiese ORDER BY Denumire ASC";
                }
                else
                {
                    query = "SELECT Cod_Piesa, Denumire, Cantitate, Pret FROM stocpiese WHERE Denumire LIKE @filtru OR Cod_Piesa LIKE @filtru ORDER BY Denumire ASC";
                }

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    if (!string.IsNullOrEmpty(filtru))
                    {
                        cmd.Parameters.AddWithValue("@filtru", "%" + filtru + "%");
                    }

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();

                    try
                    {
                        adapter.Fill(dt);
                        GridStoc.ItemsSource = dt.DefaultView;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Eroare la încărcarea stocului: " + ex.Message);
                    }
                }
            }
        }

        private void BtnAdaugaPiesa_Click(object sender, RoutedEventArgs e)
        {
            PiesaAdaugaWindow fereastraPiesa = new PiesaAdaugaWindow();
            fereastraPiesa.ShowDialog();

            IncarcaStoc(TxtCautarePiesa.Text.Trim());
        }
        private void GridStoc_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (GridStoc.SelectedItem is DataRowView randSelectat)
            {
                string cod = randSelectat["Cod_Piesa"].ToString();
                string denumire = randSelectat["Denumire"].ToString();
                int stocCurent = Convert.ToInt32(randSelectat["Cantitate"]);
                decimal pretCurent = Convert.ToDecimal(randSelectat["Pret"]);

                PiesaUpdateWindow fereastraUpdate = new PiesaUpdateWindow(cod, denumire, stocCurent, pretCurent);
                fereastraUpdate.ShowDialog();

                IncarcaStoc(TxtCautarePiesa.Text.Trim());
            }
        }
    }
}