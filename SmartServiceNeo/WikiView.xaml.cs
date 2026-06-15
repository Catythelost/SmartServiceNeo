using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class WikiView : UserControl
    {
        DatabaseHelper dbHelper = new DatabaseHelper();

        string codEroareSelectat = "";
        string simptomSelectat = "";
        string marcaSelectata = "";
        int idSolutieReprezentativ = 0;

        private const string PlaceholderSolutie = "Descrie aici o nouă soluție pentru această problemă...";

        public WikiView()
        {
            InitializeComponent();
            SeteazaPlaceholder();
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            IncarcaProbleme();
        }
        private void TxtFiltruMasina_TextChanged(object sender, TextChangedEventArgs e) { IncarcaProbleme(); }
        private void TxtCautareEroare_TextChanged(object sender, TextChangedEventArgs e) { IncarcaProbleme(); }

        public void IncarcaProbleme()
        {
            string filtruMasina = TxtFiltruMasina.Text.Trim();
            string filtruText = TxtCautareEroare.Text.Trim();

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = @"
                    SELECT MIN(ID_Solutie) AS ID_Solutie, Cod_Eroare, Simptom, Marca_Auto 
                    FROM wikisolutii 
                    WHERE 1=1 ";

                if (!string.IsNullOrEmpty(filtruMasina))
                {
                    query += " AND REPLACE(REPLACE(Marca_Auto, '-', ''), ' ', '') LIKE @marca ";
                }

                if (!string.IsNullOrEmpty(filtruText))
                {
                    query += " AND (Cod_Eroare LIKE @text OR Simptom LIKE @text) ";
                }

                query += " GROUP BY Cod_Eroare, Simptom, Marca_Auto";

                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    if (!string.IsNullOrEmpty(filtruMasina))
                    {
                        string marcaCuratata = filtruMasina.Replace("-", "").Replace(" ", "");
                        cmd.Parameters.AddWithValue("@marca", "%" + marcaCuratata + "%");
                    }

                    if (!string.IsNullOrEmpty(filtruText))
                    {
                        cmd.Parameters.AddWithValue("@text", "%" + filtruText + "%");
                    }

                    DataTable dt = new DataTable();
                    new MySqlDataAdapter(cmd).Fill(dt);
                    GridProbleme.ItemsSource = dt.DefaultView;
                }
            }
        }

        private void GridProbleme_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (GridProbleme.SelectedItem is DataRowView randSelectat)
            {
                idSolutieReprezentativ = Convert.ToInt32(randSelectat["ID_Solutie"]);
                codEroareSelectat = randSelectat["Cod_Eroare"].ToString();
                simptomSelectat = randSelectat["Simptom"].ToString();
                marcaSelectata = randSelectat["Marca_Auto"].ToString();

                TxtTitluProblema.Text = $"Eroare: {codEroareSelectat} - {simptomSelectat}";
                TxtMasinaProblema.Text = $"Aplicabilitate: {marcaSelectata}";

                SeteazaPlaceholder(); // Resetăm căsuța când selectăm o altă eroare

                IncarcaSolutiiSiPoze();
            }
        }

        private void IncarcaSolutiiSiPoze()
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                using (MySqlCommand cmd = new MySqlCommand("SELECT Pasi_Rezolvare FROM wikisolutii WHERE Cod_Eroare = @cod AND Simptom = @simptom", conn))
                {
                    cmd.Parameters.AddWithValue("@cod", codEroareSelectat);
                    cmd.Parameters.AddWithValue("@simptom", simptomSelectat);
                    DataTable dtSolutii = new DataTable();
                    new MySqlDataAdapter(cmd).Fill(dtSolutii);
                    ListaSolutii.ItemsSource = dtSolutii.DefaultView;
                }

                List<BitmapImage> pozeDecodate = new List<BitmapImage>();
                string queryPoze = @"SELECT i.Imagine FROM wiki_imagini i JOIN wikisolutii w ON i.ID_Solutie = w.ID_Solutie WHERE w.Cod_Eroare = @cod AND w.Simptom = @simptom";

                using (MySqlCommand cmdPoze = new MySqlCommand(queryPoze, conn))
                {
                    cmdPoze.Parameters.AddWithValue("@cod", codEroareSelectat);
                    cmdPoze.Parameters.AddWithValue("@simptom", simptomSelectat);
                    using (MySqlDataReader reader = cmdPoze.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (reader["Imagine"] != DBNull.Value)
                            {
                                try
                                {
                                    byte[] imageData = (byte[])reader["Imagine"];
                                    using (MemoryStream ms = new MemoryStream(imageData))
                                    {
                                        BitmapImage img = new BitmapImage();
                                        img.BeginInit();
                                        img.CacheOption = BitmapCacheOption.OnLoad;
                                        img.StreamSource = ms;
                                        img.EndInit();
                                        pozeDecodate.Add(img);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
                ListaImagini.ItemsSource = pozeDecodate;
            }
        }

        private void Poza_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is BitmapImage img)
            {
                Window fereastraZoom = new Window
                {
                    Title = "Vizualizare Fotografie Reparație",
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    Width = 900,
                    Height = 700,
                    Background = new SolidColorBrush(Color.FromRgb(24, 24, 27)),
                    Content = new Image { Source = img, Margin = new Thickness(20), Stretch = Stretch.Uniform }
                };
                fereastraZoom.ShowDialog();
            }
        }

        private void SeteazaPlaceholder()
        {
            TxtSolutieNoua.Text = PlaceholderSolutie;
            TxtSolutieNoua.Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175));
        }

        private void TxtSolutieNoua_GotFocus(object sender, RoutedEventArgs e)
        {
            if (TxtSolutieNoua.Text == PlaceholderSolutie)
            {
                TxtSolutieNoua.Text = "";
                TxtSolutieNoua.Foreground = new SolidColorBrush(Color.FromRgb(31, 41, 55));
            }
        }

        private void TxtSolutieNoua_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtSolutieNoua.Text))
            {
                SeteazaPlaceholder();
            }
        }

        private void BtnAdaugaSolutie_Click(object sender, RoutedEventArgs e)
        {
            string solutieNoua = TxtSolutieNoua.Text.Trim();
            if (string.IsNullOrEmpty(codEroareSelectat)) { MessageBox.Show("Selectează o problemă întâi!", "Atenție", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (string.IsNullOrWhiteSpace(solutieNoua) || solutieNoua == PlaceholderSolutie)
            {
                MessageBox.Show("Scrie pașii de rezolvare!", "Atenție", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                using (MySqlCommand cmd = new MySqlCommand("INSERT INTO wikisolutii (Cod_Eroare, Marca_Auto, Simptom, Pasi_Rezolvare) VALUES (@cod, @marca, @simptom, @pasi)", conn))
                {
                    cmd.Parameters.AddWithValue("@cod", codEroareSelectat);
                    cmd.Parameters.AddWithValue("@marca", marcaSelectata);
                    cmd.Parameters.AddWithValue("@simptom", simptomSelectat);
                    cmd.Parameters.AddWithValue("@pasi", solutieNoua);
                    cmd.ExecuteNonQuery();
                }
            }
            SeteazaPlaceholder();
            IncarcaSolutiiSiPoze();
        }

        private void BtnEroareNoua_Click(object sender, RoutedEventArgs e)
        {
            AdaugaProblemaWindow fereastraNoua = new AdaugaProblemaWindow();
            fereastraNoua.ShowDialog();
            IncarcaProbleme();
        }

        private void BtnIncarcaPoza_Click(object sender, RoutedEventArgs e)
        {
            if (idSolutieReprezentativ == 0) return;

            OpenFileDialog opf = new OpenFileDialog { Title = "Alege o fotografie", Filter = "Imagini JPEG/PNG (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
            if (opf.ShowDialog() == true)
            {
                try
                {
                    byte[] imagineBytes = File.ReadAllBytes(opf.FileName);
                    using (MySqlConnection conn = dbHelper.GetConnection())
                    {
                        if (conn == null) return;
                        using (MySqlCommand cmd = new MySqlCommand("INSERT INTO wiki_imagini (ID_Solutie, Imagine) VALUES (@id, @img)", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", idSolutieReprezentativ);
                            cmd.Parameters.AddWithValue("@img", imagineBytes);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("Poză salvată cu succes!", "Succes", MessageBoxButton.OK, MessageBoxImage.Information);
                    IncarcaSolutiiSiPoze();
                }
                catch (Exception ex) { MessageBox.Show("Eroare la salvare: " + ex.Message); }
            }
        }
    }
}