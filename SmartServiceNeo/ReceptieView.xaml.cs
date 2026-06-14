using System;
using System.Windows.Controls;
using System.Windows.Media;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class ReceptieView : UserControl
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public ReceptieView()
        {
            InitializeComponent();
        }

        private void TxtNumarAuto_TextChanged(object sender, TextChangedEventArgs e)
        {
            string numarCautat = TxtNumarAuto.Text.Replace("-", "").Replace(" ", "").ToUpper();

            if (numarCautat.Length >= 6)
            {
                CautareInBazaDeDate(numarCautat);
            }
            else
            {
                ResetareCampuri();
            }
        }

        private void CautareInBazaDeDate(string numar)
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = @"
                    SELECT c.Nume_Complet, c.Telefon, c.Email, v.VIN, v.Marca_Model 
                    FROM vehicule v
                    LEFT JOIN clienti c ON v.ID_Client = c.ID_Client
                    WHERE REPLACE(REPLACE(v.Numar_Inmatriculare, '-', ''), ' ', '') = @numar";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@numar", numar);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            TxtNume.Text = reader["Nume_Complet"]?.ToString();
                            TxtTelefon.Text = reader["Telefon"]?.ToString();
                            TxtEmail.Text = reader["Email"]?.ToString();
                            TxtVIN.Text = reader["VIN"]?.ToString();
                            TxtMarca.Text = reader["Marca_Model"]?.ToString();

                            TxtNumarAuto.BorderBrush = new SolidColorBrush(Colors.MediumSeaGreen);
                        }
                        else
                        {
                            ResetareCampuri();
                        }
                    }
                }
            }
        }

        private void ResetareCampuri()
        {
            if (TxtNume != null)
            {
                TxtNume.Clear();
                TxtTelefon.Clear();
                TxtEmail.Clear();
                TxtVIN.Clear();
                TxtMarca.Clear();

                TxtNumarAuto.BorderBrush = new SolidColorBrush(Color.FromRgb(37, 99, 235));
            }
        }

        private void BtnDeschideFisa_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            string numar = TxtNumarAuto.Text.Replace("-", "").Replace(" ", "").ToUpper();
            string defect = TxtDefect.Text.Trim();
            string nume = TxtNume.Text.Trim();
            string telefon = TxtTelefon.Text.Trim();
            string email = TxtEmail.Text.Trim();
            string marca = TxtMarca.Text.Trim();
            string vin = TxtVIN.Text.Trim();

            if (string.IsNullOrEmpty(numar) || string.IsNullOrEmpty(defect) ||
                string.IsNullOrEmpty(nume) || string.IsNullOrEmpty(telefon) ||
                string.IsNullOrEmpty(email) || string.IsNullOrEmpty(marca) ||
                string.IsNullOrEmpty(vin))
            {
                System.Windows.MessageBox.Show(
                    "Toate datele sunt obligatorii!\n\nTe rugăm să completezi datele clientului (Nume, Telefon, Email), datele mașinii (Număr, Marcă, Serie Șasiu) și defectul reclamat.",
                    "Date Incomplete",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error);
                return;
            }

            if (!email.Contains("@") || !email.Contains(".") || email.Length < 5)
            {
                System.Windows.MessageBox.Show(
                    "Adresa de email introdusă nu pare să fie validă!\nAsigură-te că include caracterul '@' și un domeniu (ex: nume@email.com).",
                    "Format Email Invalid",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Warning);
                return;
            }

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                int vehiculId = -1;
                int clientId = -1;

                string checkQuery = "SELECT ID_Vehicul, ID_Client FROM vehicule WHERE REPLACE(REPLACE(Numar_Inmatriculare, '-', ''), ' ', '') = @numar";
                using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@numar", numar);
                    using (MySqlDataReader reader = checkCmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            vehiculId = Convert.ToInt32(reader["ID_Vehicul"]);
                            if (reader["ID_Client"] != DBNull.Value)
                            {
                                clientId = Convert.ToInt32(reader["ID_Client"]);
                            }
                        }
                    }
                }

                if (vehiculId == -1)
                {
                    string insertClient = "INSERT INTO clienti (Nume_Complet, Telefon, Email) VALUES (@nume, @telefon, @email)";
                    using (MySqlCommand cmdClient = new MySqlCommand(insertClient, conn))
                    {
                        cmdClient.Parameters.AddWithValue("@nume", nume);
                        cmdClient.Parameters.AddWithValue("@telefon", telefon);
                        cmdClient.Parameters.AddWithValue("@email", email);
                        cmdClient.ExecuteNonQuery();
                        clientId = (int)cmdClient.LastInsertedId;
                    }

                    string insertVehicul = "INSERT INTO vehicule (Numar_Inmatriculare, VIN, Marca_Model, ID_Client) VALUES (@numar, @vin, @marca, @idClient)";
                    using (MySqlCommand cmdVehicul = new MySqlCommand(insertVehicul, conn))
                    {
                        cmdVehicul.Parameters.AddWithValue("@numar", numar);
                        cmdVehicul.Parameters.AddWithValue("@vin", vin);
                        cmdVehicul.Parameters.AddWithValue("@marca", marca);
                        cmdVehicul.Parameters.AddWithValue("@idClient", clientId);
                        cmdVehicul.ExecuteNonQuery();
                        vehiculId = (int)cmdVehicul.LastInsertedId;
                    }
                }
                else
                {
                    string updateVehicul = "UPDATE vehicule SET Marca_Model = @marca, VIN = @vin WHERE ID_Vehicul = @id";
                    using (MySqlCommand updateCmd = new MySqlCommand(updateVehicul, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@marca", marca);
                        updateCmd.Parameters.AddWithValue("@vin", vin);
                        updateCmd.Parameters.AddWithValue("@id", vehiculId);
                        updateCmd.ExecuteNonQuery();
                    }
                }

                string insertProgramare = "INSERT INTO programari (ID_Vehicul, Defect_Reclamat) VALUES (@idVehicul, @defect)";
                using (MySqlCommand finalCmd = new MySqlCommand(insertProgramare, conn))
                {
                    finalCmd.Parameters.AddWithValue("@idVehicul", vehiculId);
                    finalCmd.Parameters.AddWithValue("@defect", defect);
                    finalCmd.ExecuteNonQuery();
                }

                System.Windows.MessageBox.Show("Fișă salvată cu succes! Datele au fost înregistrate corect.", "Succes", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                ResetareCampuri();
                TxtDefect.Clear();
                TxtNumarAuto.Clear();
            }
        }
    }
}