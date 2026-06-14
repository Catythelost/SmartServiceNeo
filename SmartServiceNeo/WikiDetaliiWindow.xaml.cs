using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public partial class WikiDetaliiWindow : Window
    {
        DatabaseHelper dbHelper = new DatabaseHelper();
        int idEroareCurenta;

        List<byte[]> listaGalerie = new List<byte[]>();
        int indexPozaCurenta = 0;

        public WikiDetaliiWindow(int idSolutie)
        {
            InitializeComponent();
            idEroareCurenta = idSolutie;
            IncarcaDetalii();
            IncarcaGaleria();
        }

        private void IncarcaDetalii()
        {
            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;

                string query = "SELECT Cod_Eroare, Marca_Auto, Simptom, Pasi_Rezolvare, Comentarii_Mecanic FROM wikisolutii WHERE ID_Solutie = @id";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", idEroareCurenta);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            TxtCod.Text = reader["Cod_Eroare"].ToString();
                            TxtMarca.Text = reader["Marca_Auto"].ToString();
                            TxtSimptom.Text = reader["Simptom"].ToString();
                            TxtRezolvareBaza.Text = reader["Pasi_Rezolvare"].ToString();

                            string comments = reader["Comentarii_Mecanic"].ToString();
                            TxtComentarii.Text = string.IsNullOrEmpty(comments) ? "Niciun mecanic nu a adăugat observații încă." : comments;
                        }
                    }
                }
            }
        }

        private void IncarcaGaleria()
        {
            listaGalerie.Clear();
            indexPozaCurenta = 0;

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                string query = "SELECT Imagine FROM wiki_imagini WHERE ID_Solutie = @id ORDER BY ID_Imagine ASC";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", idEroareCurenta);
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            listaGalerie.Add((byte[])reader["Imagine"]);
                        }
                    }
                }
            }
            AfiseazaPozaCurenta();
        }

        private void AfiseazaPozaCurenta()
        {
            if (listaGalerie.Count == 0)
            {
                ImgSchema.Source = null;
                TxtContorPoze.Text = "Nicio poză atașată";
                BtnPrev.IsEnabled = false;
                BtnNext.IsEnabled = false;
                return;
            }

            ImgSchema.Source = ExtrageImagineDinBaza(listaGalerie[indexPozaCurenta]);
            TxtContorPoze.Text = $"Poză {indexPozaCurenta + 1} din {listaGalerie.Count}";

            BtnPrev.IsEnabled = (indexPozaCurenta > 0);
            BtnNext.IsEnabled = (indexPozaCurenta < listaGalerie.Count - 1);
        }

        private void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            if (indexPozaCurenta > 0)
            {
                indexPozaCurenta--;
                AfiseazaPozaCurenta();
            }
        }

        private void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            if (indexPozaCurenta < listaGalerie.Count - 1)
            {
                indexPozaCurenta++;
                AfiseazaPozaCurenta();
            }
        }

        private BitmapImage ExtrageImagineDinBaza(byte[] imageData)
        {
            if (imageData == null || imageData.Length == 0) return null;
            var image = new BitmapImage();
            using (var mem = new MemoryStream(imageData))
            {
                mem.Position = 0;
                image.BeginInit();
                image.CreateOptions = BitmapCreateOptions.PreservePixelFormat;
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = null;
                image.StreamSource = mem;
                image.EndInit();
            }
            image.Freeze();
            return image;
        }

        private void BtnIncarcaPoza_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog op = new OpenFileDialog();
            op.Title = "Selectează o schemă sau o poză";
            op.Filter = "Imagini (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png";

            if (op.ShowDialog() == true)
            {
                try
                {
                    byte[] imgBytes = File.ReadAllBytes(op.FileName);

                    using (MySqlConnection conn = dbHelper.GetConnection())
                    {
                        if (conn == null) return;
                        string query = "INSERT INTO wiki_imagini (ID_Solutie, Imagine) VALUES (@id, @poza)";
                        using (MySqlCommand cmd = new MySqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@id", idEroareCurenta);
                            cmd.Parameters.AddWithValue("@poza", imgBytes);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    MessageBox.Show("Fotografia a fost adăugată în galerie cu succes!", "Succes", MessageBoxButton.OK, MessageBoxImage.Information);
                    IncarcaGaleria();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Eroare la încărcarea imaginii: " + ex.Message, "Eroare", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BtnAdaugaComentariu_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtComentariuNou.Text)) return;

            string comentariuFormatat = $"\n\n[{DateTime.Now:dd.MM.yyyy HH:mm}] Observație Atelier:\n{TxtComentariuNou.Text.Trim()}";

            using (MySqlConnection conn = dbHelper.GetConnection())
            {
                if (conn == null) return;
                string query = "UPDATE wikisolutii SET Comentarii_Mecanic = CONCAT(IFNULL(Comentarii_Mecanic, ''), @comentariu) WHERE ID_Solutie = @id";
                using (MySqlCommand cmd = new MySqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@comentariu", comentariuFormatat);
                    cmd.Parameters.AddWithValue("@id", idEroareCurenta);
                    cmd.ExecuteNonQuery();
                }
            }
            TxtComentariuNou.Clear();
            IncarcaDetalii();
        }
    }
}