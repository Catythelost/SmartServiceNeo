using System;
using System.Windows;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class PiesaUpdateWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();
        string codPiesaCurenta;

        public PiesaUpdateWindow(string cod, string denumire, int stocCurent, decimal pretCurent)
        {
            InitializeComponent();
            codPiesaCurenta = cod;

            TxtCod.Text = cod;
            TxtDenumire.Text = denumire;
            TxtStocCurent.Text = $"Stoc actual: {stocCurent} buc";
            TxtPret.Text = pretCurent.ToString("F2");
            TxtAdaosCantitate.Focus();
        }

        private void BtnSalveaza_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtAdaosCantitate.Text.Trim(), out int cantitateAdaugata) || cantitateAdaugata < 0)
            {
                MessageBox.Show("Vă rugăm să introduceți un număr valid (pozitiv) de bucăți adăugate!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!decimal.TryParse(TxtPret.Text.Trim().Replace(",", "."), out decimal pretNou))
            {
                MessageBox.Show("Prețul trebuie să fie un număr valid (ex: 45.50)!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (cantitateAdaugata == 0 && TxtPret.Text == TxtPret.Text)
            {
            }

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = "UPDATE stocpiese SET Cantitate = Cantitate + @adaos, Pret = @pretNou WHERE Cod_Piesa = @cod";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@adaos", cantitateAdaugata);
                    cmd.Parameters.AddWithValue("@pretNou", pretNou);
                    cmd.Parameters.AddWithValue("@cod", codPiesaCurenta);
                    cmd.ExecuteNonQuery();
                }
            }

            MessageBox.Show($"Stocul pentru {codPiesaCurenta} a fost actualizat cu succes!", "Recepție Finalizată", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }
    }
}