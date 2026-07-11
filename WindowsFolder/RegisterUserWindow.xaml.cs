using System;
using System.Windows;
using MySqlConnector;
using System.Globalization;

namespace Credit.Sabrina.WindowsFolder
{
    public partial class RegisterUserWindow : Window
    {
        private readonly string connStr = "server=localhost;user=root;password=123456;database=creditbase";

        public RegisterUserWindow()
        {
            InitializeComponent();
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInputs()) return;

            using (var connection = new MySqlConnection(connStr))
            {
                try
                {
                    connection.Open();
                    // Проверка логина
                    using (var checkCmd = new MySqlCommand("SELECT COUNT(*) FROM client WHERE Login = @login", connection))
                    {
                        checkCmd.Parameters.AddWithValue("@login", LoginTextBox.Text.Trim());
                        if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                        {
                            ErrorTextBox.Text = "❌ Этот логин уже занят!";
                            return;
                        }
                    }

                    using var transaction = connection.BeginTransaction();
                    try
                    {
                        // 1. Вставка клиента
                        string userSql = @"INSERT INTO client (Name, Phone, PassportID, Address, Login, Password, Role) 
                                         VALUES (@name, @phone, @passport, @address, @login, @password, 'user');
                                         SELECT LAST_INSERT_ID();";

                        int newUserId;
                        using (var cmd = new MySqlCommand(userSql, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@name", UserNameTextBox.Text.Trim());
                            cmd.Parameters.AddWithValue("@login", LoginTextBox.Text.Trim());
                            cmd.Parameters.AddWithValue("@password", PasswordTextBox.Password);
                            cmd.Parameters.AddWithValue("@passport", Passport.Text.Trim());
                            cmd.Parameters.AddWithValue("@phone", Phonenumber.Text.Trim());
                            cmd.Parameters.AddWithValue("@address", AddressBox.Text.Trim());
                            newUserId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        // 2. Вставка кредита (если заполнены поля)
                        if (!string.IsNullOrWhiteSpace(SummaKreditBox.Text) && !string.IsNullOrWhiteSpace(ProcentBox.Text))
                        {
                            // Безопасно парсим числа (заменяем точку на запятую если надо)
                            string rawSum = SummaKreditBox.Text.Replace('.', ',');
                            string rawProc = ProcentBox.Text.Replace('.', ',');

                            if (double.TryParse(rawSum, out double summaK) && double.TryParse(rawProc, out double procent))
                            {
                                string kreditSql = "INSERT INTO kredit (ClientId, Summa, Procent, Srok) VALUES (@uid, @sum, @prc, 5)";
                                using var kCmd = new MySqlCommand(kreditSql, connection, transaction);
                                kCmd.Parameters.AddWithValue("@uid", newUserId);
                                kCmd.Parameters.AddWithValue("@sum", summaK);
                                kCmd.Parameters.AddWithValue("@prc", procent);
                                kCmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        MessageBox.Show("✅ Регистрация прошла успешно!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        new LoginWindow().Show();
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new Exception("Ошибка при записи в БД: " + ex.Message);
                    }
                }
                catch (Exception ex)
                {
                    ErrorTextBox.Text = $"❌ {ex.Message}";
                }
            }
        }

        private bool ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(UserNameTextBox.Text) || string.IsNullOrWhiteSpace(LoginTextBox.Text))
            {
                ErrorTextBox.Text = "❌ Заполните ФИО и Логин!";
                return false;
            }
            if (PasswordTextBox.Password.Length < 4)
            {
                ErrorTextBox.Text = "❌ Пароль слишком короткий!";
                return false;
            }
            if (PasswordTextBox.Password != ReqTextBox.Password)
            {
                ErrorTextBox.Text = "❌ Пароли не совпадают!";
                return false;
            }
            return true;
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e) { new LoginWindow().Show(); this.Close(); }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e) => CheckPasswords();
        private void ReqBox_PasswordChanged(object sender, RoutedEventArgs e) => CheckPasswords();

        private void CheckPasswords()
        {
            if (string.IsNullOrEmpty(ReqTextBox.Password)) { ErrorTextBox.Text = ""; return; }
            bool match = PasswordTextBox.Password == ReqTextBox.Password;
            ErrorTextBox.Text = match ? "✅ Пароли совпадают" : "❌ Пароли не совпадают";
            ErrorTextBox.Foreground = match ? System.Windows.Media.Brushes.LightGreen : System.Windows.Media.Brushes.Salmon;
        }
    }
}