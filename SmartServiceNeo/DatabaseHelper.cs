using System;
using System.Windows;
using MySql.Data.MySqlClient;

namespace SmartServiceNeo
{
    public class DatabaseHelper
    {
        private readonly string connectionString = "Server=localhost;Database=SmartServiceDB;Uid=root;Pwd=;";

        public MySqlConnection GetConnection()
        {
            MySqlConnection conn = new MySqlConnection(connectionString);
            try
            {
                conn.Open();
                return conn;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare critică la conectarea cu Baza de Date:\n" + ex.Message,
                                "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return null;
            }
        }
    }
}