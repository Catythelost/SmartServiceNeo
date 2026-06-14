using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class WikiView : UserControl
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public WikiView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            IncarcaErori();
        }

        private void TxtCautare_TextChanged(object sender, TextChangedEventArgs e)
        {
            IncarcaErori();
        }

        private void CmbFiltruMarca_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            IncarcaErori();
        }

        private void IncarcaErori()
        {
            if (!this.IsLoaded) return;

            string filtruText = TxtCautare.Text?.Trim() ?? "";
            string marcaSelectata = (CmbFiltruMarca.SelectedItem as ComboBoxItem)?.Content?.ToString();

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = "SELECT ID_Solutie, Cod_Eroare, Marca_Auto, Simptom, Pasi_Rezolvare FROM wikisolutii WHERE 1=1 ";

                if (!string.IsNullOrEmpty(marcaSelectata) && marcaSelectata != "Toate Mărcile (Fără Filtru)")
                {
                    if (marcaSelectata == "Universal (Toate Mărcile)")
                    { 
                        query += "AND Marca_Auto LIKE 'Universal%' ";
                    }
                    else
                    {
                        query += "AND Marca_Auto = @marca ";
                    }
                }

                if (!string.IsNullOrEmpty(filtruText))
                {
                    query += "AND (Cod_Eroare LIKE @filtru OR Simptom LIKE @filtru OR Pasi_Rezolvare LIKE @filtru) ";
                }

                query += "ORDER BY Cod_Eroare ASC";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    if (!string.IsNullOrEmpty(marcaSelectata) && marcaSelectata != "Toate Mărcile (Fără Filtru)" && marcaSelectata != "Universal (Toate Mărcile)")
                    {
                        cmd.Parameters.AddWithValue("@marca", marcaSelectata);
                    }

                    if (!string.IsNullOrEmpty(filtruText))
                    {
                        cmd.Parameters.AddWithValue("@filtru", "%" + filtruText + "%");
                    }

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    GridWiki.ItemsSource = dt.DefaultView;
                }
            }
        }
        private void BtnAdaugaEroare_Click(object sender, RoutedEventArgs e)
        {
            WikiAdaugaWindow fereastraNoua = new WikiAdaugaWindow();
            fereastraNoua.ShowDialog();
            IncarcaErori();
        }

        private void GridWiki_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (GridWiki.SelectedItem is DataRowView randSelectat)
            {
                int idSolutie = Convert.ToInt32(randSelectat["ID_Solutie"]);

                WikiDetaliiWindow fereastraDetalii = new WikiDetaliiWindow(idSolutie);
                fereastraDetalii.ShowDialog();
            }
        }
    }
}