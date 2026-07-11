using System;
using System.Windows;
using System.Windows.Input;
using MySqlConnector;

namespace Credit.Sabrina.WindowsFolder
{
    public partial class LoginWindow : Window
    {
        private const string ConnStr = "server=localhost;user=root;password=123456;database=creditbase";

        public LoginWindow()
        {
            InitializeComponent();
            txtLogin.Focus();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                ErrorTextBox.Text = "❌ Заполните поля!";
                return;
            }

            try
            {
                using var conn = new MySqlConnection(ConnStr);
                conn.Open();

                const string sql = "SELECT Role FROM client WHERE Login = @login AND Password = @password";
                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@login", login);
                cmd.Parameters.AddWithValue("@password", password);

                var result = cmd.ExecuteScalar();

                if (result != null)
                {
                    string role = result.ToString();
                    // Использование StringComparison.OrdinalIgnoreCase для безопасного сравнения ролей
                    bool isAdmin = string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase);

                    new MainWindow(login, isAdmin ? "admin" : "user").Show();
                    this.Close();
                }
                else
                {
                    ErrorTextBox.Text = "❌ Неверные данные!";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка БД: {ex.Message}");
            }
        }

        private void BtnToRegister_Click(object sender, RoutedEventArgs e)
        {
            new RegisterUserWindow().Show();
            this.Close();
        }
    }
}