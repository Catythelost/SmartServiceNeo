using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class FisaReparatieWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();
        int idProgramareCurenta;
        string detaliiMasinaPentruExport = "";
        string defectPentruExport = "";
        string mecanicPentruExport = "Neasignat";

        decimal totalPieseCalculat = 0;
        decimal totalManoperaCalculat = 0;
        decimal timpTotalCalculat = 0;
        decimal avansSalvat = 0;

        public FisaReparatieWindow(int idProgramare)
        {
            InitializeComponent();
            idProgramareCurenta = idProgramare;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            IncarcaDetaliiAutoSiAvans();
            IncarcaMecaniciDisponibili();
            IncarcaMagazia("");
            IncarcaCatalogManopera();
            IncarcaTotDevizul();

            // APLICAM RESTRICTIILE AICI
            AplicaRestrictiiRol();
        }

        private void AplicaRestrictiiRol()
        {
            if (LoginWindow.RolActivat == "Mecanic")
            {
                // Ascundem totalurile financiare (Folosim Hidden ca să păstrăm alinierea)
                TxtSumaPiese.Visibility = Visibility.Hidden;
                TxtSumaManopera.Visibility = Visibility.Hidden;
                TxtTotalGeneral.Visibility = Visibility.Hidden;
                TxtRestPlata.Visibility = Visibility.Hidden;

                // Ascundem încasarea avansului
                LblAvans.Visibility = Visibility.Collapsed;
                TxtAvans.Visibility = Visibility.Collapsed;
                BtnSalveazaAvans.Visibility = Visibility.Collapsed;

                // Dezactivăm Exportul (Document Contabil)
                if (BtnExport != null) BtnExport.Visibility = Visibility.Collapsed;
            }
        }

        private void IncarcaDetaliiAutoSiAvans()
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = @"SELECT v.Marca_Model, v.Numar_Inmatriculare, p.Defect_Reclamat, p.Avans_Incasat, p.Status_Lucrare, p.Mecanic_Asignat 
                                 FROM programari p JOIN vehicule v ON p.ID_Vehicul = v.ID_Vehicul WHERE p.ID_Programare = @id";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", idProgramareCurenta);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            detaliiMasinaPentruExport = $"{reader["Marca_Model"]} ({reader["Numar_Inmatriculare"]})";
                            defectPentruExport = reader["Defect_Reclamat"].ToString();
                            avansSalvat = Convert.ToDecimal(reader["Avans_Incasat"]);
                            mecanicPentruExport = reader["Mecanic_Asignat"].ToString();

                            TxtAuto.Text = detaliiMasinaPentruExport;
                            TxtDefect.Text = $"Defect: {defectPentruExport} | Mecanic: {mecanicPentruExport}";
                            TxtAvans.Text = avansSalvat.ToString("F2");

                            string status = reader["Status_Lucrare"].ToString().Trim().ToLower();

                            if (status == "finalizat")
                            {
                                this.Title = "Deviz Lucrare - [ISTORIC / DOAR CITIRE]";

                                BtnAdaugaPeDeviz.Visibility = Visibility.Collapsed;
                                BtnAdaugaComanda.Visibility = Visibility.Collapsed;
                                BtnEliminaPiesa.Visibility = Visibility.Collapsed;
                                BtnAdaugaManopera.Visibility = Visibility.Collapsed;
                                BtnAdaugaManoperaCustom.Visibility = Visibility.Collapsed;
                                BtnEliminaManopera.Visibility = Visibility.Collapsed;
                                BtnSalveazaAvans.Visibility = Visibility.Collapsed;

                                TxtAvans.IsReadOnly = true;
                                TxtCautareStoc.IsReadOnly = true;
                                TxtNumeComanda.IsReadOnly = true;
                                TxtPretComanda.IsReadOnly = true;
                                TxtNumeManoperaCustom.IsReadOnly = true;
                                TxtTimpManoperaCustom.IsReadOnly = true;
                                TxtPretManoperaCustom.IsReadOnly = true;

                                CmbMecanici.IsEnabled = false;
                            }
                            else if (status == "în lucru" || status == "in lucru")
                            {
                                CmbMecanici.IsEnabled = false;
                                CmbMecanici.ToolTip = "Mecanicul nu mai poate fi schimbat deoarece lucrarea a început deja!";
                            }
                        }
                    }
                }
            }
        }

        private void IncarcaMecaniciDisponibili()
        {
            CmbMecanici.Items.Clear();
            List<string> mecaniciLiberi = new List<string> { "Ionel Popescu", "Marian T.", "Gigel D." };

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                using (MySqlCommand cmd = new MySqlCommand("SELECT Mecanic_Asignat FROM programari WHERE Status_Lucrare = 'În Lucru' AND ID_Programare != @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", idProgramareCurenta);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            mecaniciLiberi.Remove(reader["Mecanic_Asignat"].ToString());
                        }
                    }
                }
            }

            foreach (string mec in mecaniciLiberi) CmbMecanici.Items.Add(mec);

            if (mecanicPentruExport != "Neasignat")
            {
                if (!CmbMecanici.Items.Contains(mecanicPentruExport)) CmbMecanici.Items.Add(mecanicPentruExport);
                CmbMecanici.SelectedItem = mecanicPentruExport;
            }
        }

        private void CmbMecanici_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbMecanici.SelectedItem != null && this.IsLoaded)
            {
                mecanicPentruExport = CmbMecanici.SelectedItem.ToString();
                TxtDefect.Text = $"Defect: {defectPentruExport} | Mecanic: {mecanicPentruExport}";

                using (MySqlConnection conn = dbHelper.GetConnection())
                {
                    if (conn == null) return;
                    using (MySqlCommand cmd = new MySqlCommand("UPDATE programari SET Mecanic_Asignat = @mec WHERE ID_Programare = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@mec", mecanicPentruExport);
                        cmd.Parameters.AddWithValue("@id", idProgramareCurenta);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        private void BtnSalveazaAvans_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(TxtAvans.Text.Trim().Replace(",", "."), out decimal avansNou))
            {
                using (MySqlConnection conn = dbHelper.GetConnection())
                {
                    if (conn == null) return;
                    using (MySqlCommand cmd = new MySqlCommand("UPDATE programari SET Avans_Incasat = @avans WHERE ID_Programare = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@avans", avansNou);
                        cmd.Parameters.AddWithValue("@id", idProgramareCurenta);
                        cmd.ExecuteNonQuery();
                    }
                }
                avansSalvat = avansNou;
                MessageBox.Show("Avansul a fost înregistrat cu succes!", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
                IncarcaTotDevizul();
            }
            else
            {
                MessageBox.Show("Suma introdusă nu este corectă!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TxtCautareStoc_TextChanged(object sender, TextChangedEventArgs e) { IncarcaMagazia(TxtCautareStoc.Text.Trim()); }

        private void IncarcaMagazia(string filtru)
        {
            if (!this.IsLoaded) return;
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                string query = "SELECT ID_Piesa, Cod_Piesa, Denumire, Pret, Cantitate FROM stocpiese WHERE Cantitate > 0 ";
                if (!string.IsNullOrEmpty(filtru)) query += "AND (Cod_Piesa LIKE @filtru OR Denumire LIKE @filtru) ";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    if (!string.IsNullOrEmpty(filtru)) cmd.Parameters.AddWithValue("@filtru", "%" + filtru + "%");
                    DataTable dt = new DataTable();
                    new MySqlDataAdapter(cmd).Fill(dt);
                    GridStoc.ItemsSource = dt.DefaultView;
                }
            }
        }

        private void BtnAdaugaPeDeviz_Click(object sender, RoutedEventArgs e)
        {
            if (GridStoc.SelectedItem is DataRowView randSelectat)
            {
                int idPiesa = Convert.ToInt32(randSelectat["ID_Piesa"]);
                decimal pret = Convert.ToDecimal(randSelectat["Pret"]);

                using (MySqlConnection conn = dbHelper.GetConnection())
                {
                    if (conn == null) return;
                    bool piesaExista = new MySqlCommand($"SELECT ID_Consum FROM piese_utilizate WHERE ID_Programare = {idProgramareCurenta} AND ID_Piesa = {idPiesa}", conn).ExecuteScalar() != null;

                    if (piesaExista) new MySqlCommand($"UPDATE piese_utilizate SET Cantitate = Cantitate + 1 WHERE ID_Programare = {idProgramareCurenta} AND ID_Piesa = {idPiesa}", conn).ExecuteNonQuery();
                    else new MySqlCommand($"INSERT INTO piese_utilizate (ID_Programare, ID_Piesa, Cantitate, Pret_Bucata) VALUES ({idProgramareCurenta}, {idPiesa}, 1, {pret.ToString().Replace(",", ".")})", conn).ExecuteNonQuery();

                    new MySqlCommand($"UPDATE stocpiese SET Cantitate = Cantitate - 1 WHERE ID_Piesa = {idPiesa}", conn).ExecuteNonQuery();
                }
                IncarcaMagazia(TxtCautareStoc.Text.Trim());
                IncarcaTotDevizul();
            }
        }

        private void BtnAdaugaComanda_Click(object sender, RoutedEventArgs e)
        {
            string denumire = TxtNumeComanda.Text.Trim();
            if (string.IsNullOrWhiteSpace(denumire)) { MessageBox.Show("Introduceți denumirea piesei!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!decimal.TryParse(TxtPretComanda.Text.Trim().Replace(",", "."), out decimal pret)) { MessageBox.Show("Preț invalid!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                using (MySqlCommand cmd = new MySqlCommand("INSERT INTO piese_comanda (ID_Programare, Denumire_Piesa, Cantitate, Pret_Bucata) VALUES (@id, @nume, 1, @pret)", conn))
                {
                    cmd.Parameters.AddWithValue("@id", idProgramareCurenta);
                    cmd.Parameters.AddWithValue("@nume", denumire);
                    cmd.Parameters.AddWithValue("@pret", pret);
                    cmd.ExecuteNonQuery();
                }
            }
            TxtNumeComanda.Clear();
            TxtPretComanda.Clear();
            IncarcaTotDevizul();
        }

        private void BtnEliminaPiesa_Click(object sender, RoutedEventArgs e)
        {
            if (GridDevizPiese.SelectedItem is DataRowView randSelectat)
            {
                int idRand = Convert.ToInt32(randSelectat["ID_Rand"]);
                string tip = randSelectat["Tip_Sursa"].ToString();
                int cantitate = Convert.ToInt32(randSelectat["CantitateUtilizata"]);

                using (MySqlConnection conn = dbHelper.GetConnection())
                {
                    if (conn == null) return;

                    if (tip == "Din Stoc")
                    {
                        int idPiesa = Convert.ToInt32(randSelectat["ID_Piesa_Backend"]);
                        if (cantitate <= 1) new MySqlCommand($"DELETE FROM piese_utilizate WHERE ID_Consum = {idRand}", conn).ExecuteNonQuery();
                        else new MySqlCommand($"UPDATE piese_utilizate SET Cantitate = Cantitate - 1 WHERE ID_Consum = {idRand}", conn).ExecuteNonQuery();
                        new MySqlCommand($"UPDATE stocpiese SET Cantitate = Cantitate + 1 WHERE ID_Piesa = {idPiesa}", conn).ExecuteNonQuery();
                        IncarcaMagazia(TxtCautareStoc.Text.Trim());
                    }
                    else if (tip == "La Comandă")
                    {
                        if (cantitate <= 1) new MySqlCommand($"DELETE FROM piese_comanda WHERE ID_PiesaComanda = {idRand}", conn).ExecuteNonQuery();
                        else new MySqlCommand($"UPDATE piese_comanda SET Cantitate = Cantitate - 1 WHERE ID_PiesaComanda = {idRand}", conn).ExecuteNonQuery();
                    }
                }
                IncarcaTotDevizul();
            }
        }

        private void IncarcaCatalogManopera()
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                DataTable dt = new DataTable();
                new MySqlDataAdapter(new MySqlCommand("SELECT ID_Operatiune, Denumire_Operatiune, Timp_Estimat_Ore, Pret_Manopera FROM catalog_manopera", conn)).Fill(dt);
                GridCatalogManopera.ItemsSource = dt.DefaultView;
            }
        }

        private void BtnAdaugaManopera_Click(object sender, RoutedEventArgs e)
        {
            if (GridCatalogManopera.SelectedItem is DataRowView randSelectat)
            {
                using (MySqlConnection conn = dbHelper.GetConnection())
                {
                    if (conn == null) return;
                    using (MySqlCommand cmd = new MySqlCommand("INSERT INTO manopera_utilizata (ID_Programare, ID_Operatiune, Timp_Facturat, Pret_Facturat) VALUES (@idProg, @idOp, @timp, @pret)", conn))
                    {
                        cmd.Parameters.AddWithValue("@idProg", idProgramareCurenta);
                        cmd.Parameters.AddWithValue("@idOp", Convert.ToInt32(randSelectat["ID_Operatiune"]));
                        cmd.Parameters.AddWithValue("@timp", Convert.ToDecimal(randSelectat["Timp_Estimat_Ore"]));
                        cmd.Parameters.AddWithValue("@pret", Convert.ToDecimal(randSelectat["Pret_Manopera"]));
                        cmd.ExecuteNonQuery();
                    }
                }
                IncarcaTotDevizul();
            }
        }

        private void BtnAdaugaManoperaCustom_Click(object sender, RoutedEventArgs e)
        {
            string denumire = TxtNumeManoperaCustom.Text.Trim();
            if (string.IsNullOrWhiteSpace(denumire)) { MessageBox.Show("Introduceți o descriere pentru lucrarea extra!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!decimal.TryParse(TxtTimpManoperaCustom.Text.Trim().Replace(",", "."), out decimal timp)) { MessageBox.Show("Timpul introdus nu este valid!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!decimal.TryParse(TxtPretManoperaCustom.Text.Trim().Replace(",", "."), out decimal pret)) { MessageBox.Show("Prețul introdus nu este valid!", "Eroare", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                using (MySqlCommand cmd = new MySqlCommand("INSERT INTO manopera_custom (ID_Programare, Denumire_Operatiune, Timp_Estimat_Ore, Pret_Manopera) VALUES (@idProg, @nume, @timp, @pret)", conn))
                {
                    cmd.Parameters.AddWithValue("@idProg", idProgramareCurenta);
                    cmd.Parameters.AddWithValue("@nume", denumire);
                    cmd.Parameters.AddWithValue("@timp", timp);
                    cmd.Parameters.AddWithValue("@pret", pret);
                    cmd.ExecuteNonQuery();
                }
            }
            TxtNumeManoperaCustom.Clear();
            TxtTimpManoperaCustom.Clear();
            TxtPretManoperaCustom.Clear();
            IncarcaTotDevizul();
        }

        private void BtnEliminaManopera_Click(object sender, RoutedEventArgs e)
        {
            if (GridDevizManopera.SelectedItem is DataRowView randSelectat)
            {
                int idRand = Convert.ToInt32(randSelectat["ID_Rand"]);
                string tipSursa = randSelectat["Tip_Sursa"].ToString();

                using (MySqlConnection conn = dbHelper.GetConnection())
                {
                    if (conn == null) return;
                    if (tipSursa == "Din Catalog") new MySqlCommand($"DELETE FROM manopera_utilizata WHERE ID_Consum_Manopera = {idRand}", conn).ExecuteNonQuery();
                    else if (tipSursa == "Personalizată") new MySqlCommand($"DELETE FROM manopera_custom WHERE ID_ManoperaCustom = {idRand}", conn).ExecuteNonQuery();
                }
                IncarcaTotDevizul();
            }
        }

        private void IncarcaTotDevizul()
        {
            totalPieseCalculat = 0;
            totalManoperaCalculat = 0;
            timpTotalCalculat = 0;

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string queryPiese = @"
                    SELECT pu.ID_Consum AS ID_Rand, pu.ID_Piesa AS ID_Piesa_Backend, 'Din Stoc' AS Tip_Sursa, s.Denumire, pu.Cantitate AS CantitateUtilizata, (pu.Cantitate * pu.Pret_Bucata) AS Subtotal 
                    FROM piese_utilizate pu JOIN stocpiese s ON pu.ID_Piesa = s.ID_Piesa WHERE pu.ID_Programare = @idProg
                    UNION ALL
                    SELECT pc.ID_PiesaComanda AS ID_Rand, 0 AS ID_Piesa_Backend, 'La Comandă' AS Tip_Sursa, pc.Denumire_Piesa AS Denumire, pc.Cantitate AS CantitateUtilizata, (pc.Cantitate * pc.Pret_Bucata) AS Subtotal 
                    FROM piese_comanda pc WHERE pc.ID_Programare = @idProg";

                using (MySqlCommand cmdPiese = new MySqlCommand(queryPiese, conn))
                {
                    cmdPiese.Parameters.AddWithValue("@idProg", idProgramareCurenta);
                    DataTable dtPiese = new DataTable();
                    new MySqlDataAdapter(cmdPiese).Fill(dtPiese);
                    GridDevizPiese.ItemsSource = dtPiese.DefaultView;
                    foreach (DataRow row in dtPiese.Rows) totalPieseCalculat += Convert.ToDecimal(row["Subtotal"]);
                }

                string queryManopera = @"
                    SELECT mu.ID_Consum_Manopera AS ID_Rand, 'Din Catalog' AS Tip_Sursa, cm.Denumire_Operatiune, mu.Timp_Facturat, mu.Pret_Facturat 
                    FROM manopera_utilizata mu JOIN catalog_manopera cm ON mu.ID_Operatiune = cm.ID_Operatiune WHERE mu.ID_Programare = @idProg
                    UNION ALL
                    SELECT mc.ID_ManoperaCustom AS ID_Rand, 'Personalizată' AS Tip_Sursa, mc.Denumire_Operatiune, mc.Timp_Estimat_Ore AS Timp_Facturat, mc.Pret_Manopera AS Pret_Facturat 
                    FROM manopera_custom mc WHERE mc.ID_Programare = @idProg";

                using (MySqlCommand cmdManopera = new MySqlCommand(queryManopera, conn))
                {
                    cmdManopera.Parameters.AddWithValue("@idProg", idProgramareCurenta);
                    DataTable dtManopera = new DataTable();
                    new MySqlDataAdapter(cmdManopera).Fill(dtManopera);
                    GridDevizManopera.ItemsSource = dtManopera.DefaultView;

                    foreach (DataRow row in dtManopera.Rows)
                    {
                        totalManoperaCalculat += Convert.ToDecimal(row["Pret_Facturat"]);
                        timpTotalCalculat += Convert.ToDecimal(row["Timp_Facturat"]);
                    }
                }
            }

            decimal totalGeneral = totalPieseCalculat + totalManoperaCalculat;
            decimal restPlata = totalGeneral - avansSalvat;
            if (restPlata < 0) restPlata = 0;

            TxtSumaPiese.Text = $"Subtotal Piese: {totalPieseCalculat:F2} RON";
            TxtSumaManopera.Text = $"Subtotal Manoperă: {totalManoperaCalculat:F2} RON";
            TxtTotalGeneral.Text = $"TOTAL: {totalGeneral:F2} RON";
            TxtRestPlata.Text = $"REST DE PLATĂ: {restPlata:F2} RON";
            TxtTimpEstimat.Text = $"⏳ Timp estimat: {timpTotalCalculat:F2} Ore";
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (totalManoperaCalculat == 0)
            {
                MessageBox.Show("EROARE: Trebuie să adăugați minim o manoperă pe deviz înainte de export!", "Deviz Incomplet", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (CmbMecanici.SelectedItem == null || mecanicPentruExport == "Neasignat" || string.IsNullOrEmpty(mecanicPentruExport))
            {
                MessageBox.Show("EROARE: Trebuie să alocați un mecanic din listă înainte de a exporta devizul!", "Mecanic Lipsă", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog { Filter = "Fișier Text (*.txt)|*.txt", FileName = $"Oferta_{DateTime.Now:yyyyMMdd_HHmm}.txt" };
            if (sfd.ShowDialog() == true)
            {
                decimal total = totalPieseCalculat + totalManoperaCalculat;
                string continut = "========================================================\n           SMART SERVICE NEO - OFERTĂ/DEVIZ       \n========================================================\n\n";
                continut += $"DATA: {DateTime.Now:dd.MM.yyyy HH:mm}\nAUTO: {detaliiMasinaPentruExport}\nDEFECT: {defectPentruExport}\n";
                continut += $"MECANIC RESPONSABIL: {mecanicPentruExport}\n";
                continut += "--------------------------------------------------------\n\n";
                continut += $"TOTAL LUCRĂRI: {total:F2} RON\n";
                continut += $"AVANS ACHITAT: {avansSalvat:F2} RON\n";
                continut += $"REST DE PLATĂ LA FINALIZARE: {(total - avansSalvat):F2} RON\n\n";
                continut += "Vă mulțumim pentru încredere!";

                File.WriteAllText(sfd.FileName, continut);
                MessageBox.Show("Documentul a fost generat și salvat cu succes!", "Export", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}