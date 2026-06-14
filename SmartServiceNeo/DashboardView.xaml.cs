using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
            txtStatus.Text = "Liber";
            txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(5, 150, 105));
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
                            string textStatusComplet = $"În Lucru (Estimat: {timpLucrareOre}h)";

                            if (reader["Ora_Incepere_Lucru"] != DBNull.Value)
                            {
                                DateTime oraStart = Convert.ToDateTime(reader["Ora_Incepere_Lucru"]);
                                DateTime oraGata = oraStart.AddHours(timpLucrareOre);

                                textStatusComplet = $"🛠️ În Lucru (Mecanic: {mecanic})\n🕒 Început la: {oraStart:HH:mm}\n⏳ Estimat: {timpLucrareOre:F1}h\n🏁 Gata: ~{oraGata:HH:mm}";
                            }

                            if (post == "Post 1 (Elevator)")
                            {
                                TxtAuto1.Text = masina;
                                TxtDefect1.Text = defect;
                                SetareStatusOcupat(TxtStatus1, textStatusComplet);
                            }
                            else if (post == "Post 2 (Elevator)")
                            {
                                TxtAuto2.Text = masina;
                                TxtDefect2.Text = defect;
                                SetareStatusOcupat(TxtStatus2, textStatusComplet);
                            }
                            else if (post == "Post 3 (Diagnoză)")
                            {
                                TxtAuto3.Text = masina;
                                TxtDefect3.Text = defect;
                                SetareStatusOcupat(TxtStatus3, textStatusComplet);
                            }
                        }
                    }
                }
            }
        }

        private void SetareStatusOcupat(TextBlock txtStatus, string text)
        {
            txtStatus.Text = text;
            txtStatus.Foreground = new SolidColorBrush(Color.FromRgb(220, 38, 38));
        }
    }
}