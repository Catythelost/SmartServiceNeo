using System;
using System.Windows;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class PiesaAdaugaWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public PiesaAdaugaWindow()
        {
            InitializeComponent();
        }

        private void BtnAdauga_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtCod.Text) || string.IsNullOrWhiteSpace(TxtDenumire.Text) ||
                string.IsNullOrWhiteSpace(TxtCantitate.Text) || string.IsNullOrWhiteSpace(TxtPret.Text))
            {
                MessageBox.Show("Te rog să completezi toate datele piesei!", "Atenție", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(TxtCantitate.Text.Trim(), out int cantitateNoua))
            {
                MessageBox.Show("Cantitatea trebuie să fie un număr întreg!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!decimal.TryParse(TxtPret.Text.Trim().Replace(",", "."), out decimal pretNou))
            {
                MessageBox.Show("Prețul trebuie să fie un număr valid!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string codPiesa = TxtCod.Text.Trim();

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                string checkQuery = "SELECT Cantitate FROM stocpiese WHERE Cod_Piesa = @cod";
                bool piesaExista = false;
                int stocCurent = 0;

                using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@cod", codPiesa);
                    object result = checkCmd.ExecuteScalar();
                    if (result != null)
                    {
                        piesaExista = true;
                        stocCurent = Convert.ToInt32(result);
                    }
                }

                if (piesaExista)
                {
                    MessageBoxResult raspuns = MessageBox.Show(
                        $"Piesa cu codul '{codPiesa}' există deja în gestiune (Stoc curent: {stocCurent} buc).\n\nDoriți să adăugați cele {cantitateNoua} bucăți la stocul existent și să actualizați prețul?",
                        "Actualizare Stoc", MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (raspuns == MessageBoxResult.Yes)
                    {
                        string updateQuery = "UPDATE stocpiese SET Cantitate = Cantitate + @cantNoua, Pret = @pretNou, Denumire = @denumire WHERE Cod_Piesa = @cod";
                        using (MySqlCommand updateCmd = new MySqlCommand(updateQuery, conn))
                        {
                            updateCmd.Parameters.AddWithValue("@cantNoua", cantitateNoua);
                            updateCmd.Parameters.AddWithValue("@pretNou", pretNou);
                            updateCmd.Parameters.AddWithValue("@denumire", TxtDenumire.Text.Trim());
                            updateCmd.Parameters.AddWithValue("@cod", codPiesa);
                            updateCmd.ExecuteNonQuery();
                        }
                        MessageBox.Show("Stocul a fost suplimentat cu succes!", "Succes", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.Close();
                    }
                }
                else
                {
                    string insertQuery = "INSERT INTO stocpiese (Cod_Piesa, Denumire, Cantitate, Pret) VALUES (@cod, @denumire, @cantitate, @pret)";
                    using (MySqlCommand insertCmd = new MySqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@cod", codPiesa);
                        insertCmd.Parameters.AddWithValue("@denumire", TxtDenumire.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@cantitate", cantitateNoua);
                        insertCmd.Parameters.AddWithValue("@pret", pretNou);
                        insertCmd.ExecuteNonQuery();
                    }
                    MessageBox.Show("Piesă nouă adăugată în gestiune!", "Succes", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.Close();
                }
            }
        }
    }
}