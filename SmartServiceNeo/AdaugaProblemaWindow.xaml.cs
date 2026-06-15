using System.Windows;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class AdaugaProblemaWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public AdaugaProblemaWindow()
        {
            InitializeComponent();
        }

        private void BtnSalveaza_Click(object sender, RoutedEventArgs e)
        {
            string cod = TxtCodEroare.Text.Trim();
            string marca = TxtMarca.Text.Trim();
            string simptom = TxtSimptom.Text.Trim();

            if (string.IsNullOrEmpty(cod) || string.IsNullOrEmpty(simptom))
            {
                MessageBox.Show("Codul de eroare și Simptomul sunt obligatorii!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrEmpty(marca)) marca = "Universal";

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                using (MySqlCommand cmd = new MySqlCommand("INSERT INTO wikisolutii (Cod_Eroare, Marca_Auto, Simptom, Pasi_Rezolvare) VALUES (@cod, @marca, @simptom, 'Investigație inițială / Așteaptă soluție')", conn))
                {
                    cmd.Parameters.AddWithValue("@cod", cod);
                    cmd.Parameters.AddWithValue("@marca", marca);
                    cmd.Parameters.AddWithValue("@simptom", simptom);
                    cmd.ExecuteNonQuery();
                }
            }

            MessageBox.Show("Problema a fost adăugată cu succes! Poți acum să introduci pașii de rezolvare și poze din meniul principal.", "Succes", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }
    }
}