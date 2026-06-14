using System;
using System.Collections.Generic;
using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class LogisticaView : UserControl
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public LogisticaView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            IncarcaFluxAtelier("");
            ActualizeazaPosturiLibere();
        }

        private void TxtCautare_TextChanged(object sender, TextChangedEventArgs e)
        {
            IncarcaFluxAtelier(TxtCautare.Text.Trim());
        }

        private void IncarcaFluxAtelier(string filtru)
        {
            if (!this.IsLoaded || GridFlux == null) return;

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = @"
                    SELECT 
                        p.ID_Programare, 
                        CONCAT(v.Marca_Model, ' (', v.Numar_Inmatriculare, ')') AS Auto, 
                        p.Defect_Reclamat, 
                        p.Status_Lucrare,
                        p.Post_Lucru,
                        CONCAT(IFNULL(t.TotalTimp, 0.00), ' Ore') AS Timp_Total
                    FROM programari p
                    JOIN vehicule v ON p.ID_Vehicul = v.ID_Vehicul
                    LEFT JOIN (
                        SELECT ID_Programare, SUM(Timp) as TotalTimp FROM (
                            SELECT ID_Programare, Timp_Facturat AS Timp FROM manopera_utilizata
                            UNION ALL
                            SELECT ID_Programare, Timp_Estimat_Ore AS Timp FROM manopera_custom
                        ) sub GROUP BY ID_Programare
                    ) t ON p.ID_Programare = t.ID_Programare
                    WHERE p.Status_Lucrare != 'Finalizat' ";

                if (!string.IsNullOrEmpty(filtru)) query += "AND (v.Numar_Inmatriculare LIKE @filtru OR v.Marca_Model LIKE @filtru OR p.Defect_Reclamat LIKE @filtru) ";

                query += "ORDER BY p.Data_Inregistrare DESC";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    if (!string.IsNullOrEmpty(filtru)) cmd.Parameters.AddWithValue("@filtru", "%" + filtru + "%");
                    DataTable dt = new DataTable();
                    new MySqlDataAdapter(cmd).Fill(dt);
                    GridFlux.ItemsSource = dt.DefaultView;
                }
            }
        }

        private void ActualizeazaPosturiLibere()
        {
            if (CmbPosturi == null) return;
            CmbPosturi.Items.Clear();
            List<string> toatePosturile = new List<string> { "Post 1 (Elevator)", "Post 2 (Elevator)", "Post 3 (Diagnoză)" };

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                using (MySqlCommand cmd = new MySqlCommand("SELECT Post_Lucru FROM programari WHERE Status_Lucrare = 'În Lucru'", conn))
                {
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read()) { toatePosturile.Remove(reader["Post_Lucru"].ToString()); }
                    }
                }
            }

            foreach (string postLiber in toatePosturile) CmbPosturi.Items.Add(postLiber);
            if (CmbPosturi.Items.Count > 0) CmbPosturi.SelectedIndex = 0;
            else { CmbPosturi.Items.Add("ATELIER PLIN!"); CmbPosturi.SelectedIndex = 0; }
        }

        private void BtnAsteptare_Click(object sender, RoutedEventArgs e)
        {
            if (GridFlux.SelectedItem is DataRowView randSelectat)
            {
                if (randSelectat["Status_Lucrare"].ToString() == "Așteptare Piese")
                {
                    MessageBox.Show("Mașina este deja în așteptare de piese!", "Info", MessageBoxButton.OK, MessageBoxImage.Information); return;
                }

                int idFisa = Convert.ToInt32(randSelectat["ID_Programare"]);

                using (MySqlConnection conn = dbHelper.GetConnection())
                {
                    if (conn == null) return;

                    string checkQuery = @"
                        SELECT 
                            (SELECT COUNT(*) FROM manopera_utilizata WHERE ID_Programare = @id) + 
                            (SELECT COUNT(*) FROM manopera_custom WHERE ID_Programare = @id) AS TotalManopera,
                            (SELECT COUNT(*) FROM piese_utilizate WHERE ID_Programare = @id) + 
                            (SELECT COUNT(*) FROM piese_comanda WHERE ID_Programare = @id) AS TotalPiese,
                            Mecanic_Asignat
                        FROM programari WHERE ID_Programare = @id";

                    using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@id", idFisa);
                        using (MySqlDataReader reader = checkCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int countManopera = Convert.ToInt32(reader["TotalManopera"]);
                                int countPiese = Convert.ToInt32(reader["TotalPiese"]);
                                string mec = reader["Mecanic_Asignat"].ToString();

                                if (countPiese == 0)
                                {
                                    MessageBox.Show("EROARE DE LOGICĂ!\n\nNu puteți trece mașina în 'Așteptare Piese' deoarece nu ați adăugat nicio piesă pe Deviz.\n\nVă rugăm să deschideți Devizul și să adăugați piesa necesară (din Stoc sau la Comandă).", "Lipsă Piese", MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }

                                if (countManopera == 0 || mec == "Neasignat" || string.IsNullOrEmpty(mec))
                                {
                                    MessageBox.Show("EROARE DE OFERTARE!\n\nNu puteți trece mașina în așteptare piese fără un Deviz complet.\nAsigurați-vă că ați adăugat minim o manoperă și ați alocat un mecanic.", "Ofertă Incompletă", MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }
                            }
                        }
                    }

                    using (MySqlCommand cmd = new MySqlCommand("UPDATE programari SET Status_Lucrare = 'Așteptare Piese', Post_Lucru = 'Parcare' WHERE ID_Programare = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", idFisa);
                        cmd.ExecuteNonQuery();
                    }
                }
                IncarcaFluxAtelier(TxtCautare.Text.Trim());
                ActualizeazaPosturiLibere();
            }
            else { MessageBox.Show("Selectați o mașină din listă!", "Atenție", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void BtnInLucru_Click(object sender, RoutedEventArgs e)
        {
            if (CmbPosturi.SelectedItem?.ToString() == "ATELIER PLIN!")
            {
                MessageBox.Show("Toate posturile de lucru sunt ocupate!", "Atelier Blocat", MessageBoxButton.OK, MessageBoxImage.Warning); return;
            }

            if (GridFlux.SelectedItem is DataRowView randSelectat)
            {
                if (randSelectat["Status_Lucrare"].ToString() == "În Lucru")
                {
                    MessageBox.Show("Această mașină este deja pe un post de lucru!", "Atenție", MessageBoxButton.OK, MessageBoxImage.Information); return;
                }

                int idFisa = Convert.ToInt32(randSelectat["ID_Programare"]);

                using (MySqlConnection conn = dbHelper.GetConnection())
                {
                    if (conn == null) return;

                    string checkQuery = @"
                        SELECT 
                            (SELECT COUNT(*) FROM manopera_utilizata WHERE ID_Programare = @id) + 
                            (SELECT COUNT(*) FROM manopera_custom WHERE ID_Programare = @id) AS TotalManopera,
                            Mecanic_Asignat
                        FROM programari WHERE ID_Programare = @id";

                    using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@id", idFisa);
                        using (MySqlDataReader reader = checkCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int countManopera = Convert.ToInt32(reader["TotalManopera"]);
                                string mec = reader["Mecanic_Asignat"].ToString();

                                if (countManopera == 0 || mec == "Neasignat" || string.IsNullOrEmpty(mec))
                                {
                                    MessageBox.Show("EROARE DE PROCEDURĂ!\n\nNu puteți introduce mașina pe post fără Deviz complet.\nAsigurați-vă că ați adăugat minim o manoperă ȘI ați alocat un mecanic din fereastra de Deviz.", "Deviz Incomplet", MessageBoxButton.OK, MessageBoxImage.Error);
                                    return;
                                }
                            }
                        }
                    }

                    using (MySqlCommand checkMec = new MySqlCommand("SELECT COUNT(*) FROM programari WHERE Mecanic_Asignat = (SELECT Mecanic_Asignat FROM programari WHERE ID_Programare = @id) AND Status_Lucrare = 'În Lucru' AND ID_Programare != @id", conn))
                    {
                        checkMec.Parameters.AddWithValue("@id", idFisa);
                        if (Convert.ToInt32(checkMec.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Mecanicul alocat pe acest deviz lucrează chiar acum la o altă mașină pe elevator!\n\nTe rugăm să deschizi Devizul și să aloci un alt mecanic liber, sau să aștepți eliberarea acestuia.", "Mecanic Indisponibil", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }
                    }

                    string postAles = CmbPosturi.SelectedItem.ToString();

                    using (MySqlCommand cmd = new MySqlCommand("UPDATE programari SET Status_Lucrare = 'În Lucru', Post_Lucru = @post, Ora_Incepere_Lucru = NOW() WHERE ID_Programare = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@post", postAles);
                        cmd.Parameters.AddWithValue("@id", idFisa);
                        cmd.ExecuteNonQuery();
                    }
                }
                IncarcaFluxAtelier(TxtCautare.Text.Trim());
                ActualizeazaPosturiLibere();
            }
            else { MessageBox.Show("Selectați o mașină din listă!", "Atenție", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        private void BtnFinalizat_Click(object sender, RoutedEventArgs e)
        {
            if (GridFlux.SelectedItem is DataRowView randSelectat)
            {
                if (randSelectat["Status_Lucrare"].ToString() != "În Lucru")
                {
                    MessageBox.Show("Doar mașinile care sunt 'În Lucru' pot fi finalizate!", "Atenție", MessageBoxButton.OK, MessageBoxImage.Warning); return;
                }

                if (MessageBox.Show("Marchezi lucrarea ca FINALIZATĂ?", "Confirmare", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    int idFisa = Convert.ToInt32(randSelectat["ID_Programare"]);

                    using (MySqlConnection conn = dbHelper.GetConnection())
                    {
                        if (conn == null) return;
                        using (MySqlCommand cmd = new MySqlCommand("UPDATE programari SET Status_Lucrare = 'Finalizat', Post_Lucru = 'Predată Clientului' WHERE ID_Programare = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", idFisa);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    IncarcaFluxAtelier(TxtCautare.Text.Trim());
                    ActualizeazaPosturiLibere();
                }
            }
        }

        private void GridFlux_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (GridFlux.SelectedItem is DataRowView randSelectat)
            {
                int idFisa = Convert.ToInt32(randSelectat["ID_Programare"]);
                FisaReparatieWindow fereastraDeviz = new FisaReparatieWindow(idFisa);
                fereastraDeviz.ShowDialog();
                IncarcaFluxAtelier(TxtCautare.Text.Trim());
            }
        }
    }
}