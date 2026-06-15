using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Documents;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class DashboardView : UserControl
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        public DashboardView()
        {
            InitializeComponent();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            ResetarePanou(TxtAuto1, TxtDefect1, TxtStatus1);
            ResetarePanou(TxtAuto2, TxtDefect2, TxtStatus2);
            ResetarePanou(TxtAuto3, TxtDefect3, TxtStatus3);

            IncarcaDateLive();
        }

        private void ResetarePanou(TextBlock txtAuto, TextBlock txtDefect, TextBlock txtStatus)
        {
            txtAuto.Text = "Disponibil pentru alocare";
            txtDefect.Text = "-";
            txtStatus.Inlines.Clear();
            txtStatus.Inlines.Add(new Run("STATUS: LIBER") { Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52)), FontWeight = FontWeights.Bold });
        }

        private void IncarcaDateLive()
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = @"
                    SELECT 
                        v.Numar_Inmatriculare, 
                        v.Marca_Model, 
                        p.Defect_Reclamat, 
                        p.Status_Lucrare, 
                        p.Post_Lucru,
                        p.Ora_Incepere_Lucru,
                        p.Mecanic_Asignat,
                        IFNULL(t.TotalTimp, 0.00) AS TimpCalculat
                    FROM programari p
                    JOIN vehicule v ON p.ID_Vehicul = v.ID_Vehicul
                    LEFT JOIN (
                        SELECT ID_Programare, SUM(Timp) as TotalTimp FROM (
                            SELECT ID_Programare, Timp_Facturat AS Timp FROM manopera_utilizata
                            UNION ALL
                            SELECT ID_Programare, Timp_Estimat_Ore AS Timp FROM manopera_custom
                        ) sub GROUP BY ID_Programare
                    ) t ON p.ID_Programare = t.ID_Programare
                    WHERE p.Status_Lucrare = 'În Lucru'
                    GROUP BY p.ID_Programare, v.Numar_Inmatriculare, v.Marca_Model, p.Defect_Reclamat, p.Status_Lucrare, p.Post_Lucru, p.Ora_Incepere_Lucru, p.Mecanic_Asignat";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string masina = $"{reader["Marca_Model"]} ({reader["Numar_Inmatriculare"]})";
                            string defect = "Defect: " + reader["Defect_Reclamat"].ToString();
                            string post = reader["Post_Lucru"].ToString();
                            string mecanic = reader["Mecanic_Asignat"].ToString();
                            double timpLucrareOre = Convert.ToDouble(reader["TimpCalculat"]);

                            DateTime oraStart = reader["Ora_Incepere_Lucru"] != DBNull.Value ? Convert.ToDateTime(reader["Ora_Incepere_Lucru"]) : DateTime.Now;
                            DateTime oraGata = oraStart.AddHours(timpLucrareOre);

                            if (post == "Post 1 (Elevator)")
                            {
                                TxtAuto1.Text = masina;
                                TxtDefect1.Text = defect;
                                ActualizeazaStatusOcupat(TxtStatus1, mecanic, oraStart, timpLucrareOre, oraGata);
                            }
                            else if (post == "Post 2 (Elevator)")
                            {
                                TxtAuto2.Text = masina;
                                TxtDefect2.Text = defect;
                                ActualizeazaStatusOcupat(TxtStatus2, mecanic, oraStart, timpLucrareOre, oraGata);
                            }
                            else if (post == "Post 3 (Diagnoză)")
                            {
                                TxtAuto3.Text = masina;
                                TxtDefect3.Text = defect;
                                ActualizeazaStatusOcupat(TxtStatus3, mecanic, oraStart, timpLucrareOre, oraGata);
                            }
                        }
                    }
                }
            }
        }

        private void ActualizeazaStatusOcupat(TextBlock txtStatus, string mecanic, DateTime oraStart, double timp, DateTime oraGata)
        {
            txtStatus.Inlines.Clear();

            Run rStatus = new Run("STATUS: ÎN LUCRU\n")
            {
                Foreground = new SolidColorBrush(Color.FromRgb(16, 185, 129)),
                FontWeight = FontWeights.Bold
            };

            Run rDetalii = new Run($"Responsabil: {mecanic}\n" +
                                   $"Ora începerii: {oraStart:HH:mm}\n" +
                                   $"Timp alocat: {timp:F1} ore\n" +
                                   $"Termen estimat: {oraGata:HH:mm}")
            {
                Foreground = new SolidColorBrush(Color.FromRgb(75, 85, 99))
            };

            txtStatus.Inlines.Add(rStatus);
            txtStatus.Inlines.Add(rDetalii);
        }
    }
}