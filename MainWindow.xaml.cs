using System;
using System.Data;
using System.Windows;
using MySqlConnector;
using Credit.Sabrina.WindowsFolder;

namespace Credit.Sabrina
{
    public partial class MainWindow : Window
    {
        private readonly string connStr = "server=localhost;user=root;password=123456;database=creditbase";
        private readonly string currentUserLogin;
        private readonly string currentUserRole;

        public MainWindow(string login, string role)
        {
            InitializeComponent();
            currentUserLogin = login;
            currentUserRole = role;

            txtUserRole.Text = $"{role.ToUpper()}: {login}";

            // Для обычного пользователя скрываем панель добавления кредита
            if (role != "admin")
            {
                AddCreditPanel.Visibility = Visibility.Collapsed;
            }

            LoadData();
        }

        // Расчет кредита
        private void BtnCalculate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtSumma.Text) ||
                    string.IsNullOrWhiteSpace(txtProcent.Text) ||
                    string.IsNullOrWhiteSpace(txtYears.Text))
                {
                    MessageBox.Show("Заполните все поля для расчета!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                double summaKredit = Convert.ToDouble(txtSumma.Text);
                double procent = Convert.ToDouble(txtProcent.Text);
                int years = Convert.ToInt32(txtYears.Text);

                double overpay = (summaKredit * procent / 100) * years;
                double totalSumma = summaKredit + overpay;
                double monthlyPayment = totalSumma / (years * 12);

                // Форматируем с двумя знаками после запятой (заменил на SOM для соответствия вашему скриншоту)
                txtResultPercent.Text = $"{overpay:F2} SOM";
                txtResultSumma.Text = $"{totalSumma:F2} SOM";
                txtMonthlyPayment.Text = $"{monthlyPayment:F2} SOM";
            }
            catch (FormatException)
            {
                MessageBox.Show("Ошибка ввода! Введите числа в поля.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Загрузка данных
        private void LoadData()
        {
            try
            {
                using (MySqlConnection connection = new MySqlConnection(connStr))
                {
                    connection.Open();

                    DataTable dt = new DataTable();

                    if (currentUserRole == "admin")
                    {
                        // АДМИН: показывает всех пользователей и все их кредиты
                        // Добавлен расчет ежемесячного платежа в SQL
                        string query = @"
                            SELECT 
                                c.Id AS 'ID',
                                c.Name AS 'ФИО',
                                c.Phone AS 'Телефон',
                                k.Summa AS 'Сумма кредита',
                                k.Procent AS 'Ставка %',
                                k.Srok AS 'Срок (лет)',
                                ROUND(((k.Summa * k.Procent / 100 * k.Srok) + k.Summa), 2) AS 'Общая сумма',
                                k.MonthlyPayment AS 'Платеж/мес'
                            FROM client c
                            INNER JOIN kredit k ON c.Id = k.ClientId
                            WHERE c.Role = 'user'
                            ORDER BY c.Id, k.Id";

                        using (MySqlCommand cmd = new MySqlCommand(query, connection))
                        using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                    }
                    else
                    {
                        // ПОЛЬЗОВАТЕЛЬ: показывает только свои кредиты
                        // Добавлен расчет ежемесячного платежа в SQL
                        string query = @"
                            SELECT 
                                k.Id AS 'ID',
                                k.Summa AS 'Сумма кредита',
                                k.Procent AS 'Ставка %',
                                k.Srok AS 'Срок (лет)',
                                ROUND(((k.Summa * k.Procent / 100 * k.Srok) + k.Summa), 2) AS 'Общая сумма',
                                k.MonthlyPayment AS 'Платеж/мес'
                            FROM client c
                            INNER JOIN kredit k ON c.Id = k.ClientId
                            WHERE c.Login = @login
                            ORDER BY k.Id";

                        using (MySqlCommand cmd = new MySqlCommand(query, connection))
                        {
                            cmd.Parameters.AddWithValue("@login", currentUserLogin);
                            using (MySqlDataAdapter adapter = new MySqlDataAdapter(cmd))
                            {
                                adapter.Fill(dt);
                            }
                        }
                    }

                    UserDataGrid.ItemsSource = dt.DefaultView;

                    if (dt.Rows.Count == 0 && currentUserRole != "admin")
                    {
                        MessageBox.Show("У вас пока нет кредитов. Обратитесь к администратору.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else if (dt.Rows.Count == 0 && currentUserRole == "admin")
                    {
                        MessageBox.Show("Нет ни одного кредита в системе.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Добавление кредита (только для админа)
        private void BtnAddCredit_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUserId.Text))
            {
                MessageBox.Show("Введите ID клиента!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtSumma.Text) ||
                string.IsNullOrWhiteSpace(txtProcent.Text) ||
                string.IsNullOrWhiteSpace(txtYears.Text))
            {
                MessageBox.Show("Сначала рассчитайте кредит!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                int clientId = Convert.ToInt32(txtUserId.Text);
                double summaKredit = Convert.ToDouble(txtSumma.Text);
                double procent = Convert.ToDouble(txtProcent.Text);
                int srok = Convert.ToInt32(txtYears.Text);

                using (MySqlConnection connection = new MySqlConnection(connStr))
                {
                    connection.Open();

                    // Проверяем существование клиента и получаем его имя
                    string checkQuery = "SELECT Name FROM client WHERE Id = @id AND Role = 'user'";
                    using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, connection))
                    {
                        checkCmd.Parameters.AddWithValue("@id", clientId);
                        object clientName = checkCmd.ExecuteScalar();

                        if (clientName == null)
                        {
                            MessageBox.Show($"Клиент с ID {clientId} не найден!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        // Добавляем кредит
                        string insertQuery = "INSERT INTO kredit (ClientId, Summa, Procent, Srok) VALUES (@clientId, @summa, @procent, @srok)";
                        using (MySqlCommand insertCmd = new MySqlCommand(insertQuery, connection))
                        {
                            insertCmd.Parameters.AddWithValue("@clientId", clientId);
                            insertCmd.Parameters.AddWithValue("@summa", summaKredit);
                            insertCmd.Parameters.AddWithValue("@procent", procent);
                            insertCmd.Parameters.AddWithValue("@srok", srok);

                            int rowsAffected = insertCmd.ExecuteNonQuery();

                            if (rowsAffected > 0)
                            {
                                double totalSumma = (summaKredit * procent / 100 * srok) + summaKredit;
                                double monthlyPayment = totalSumma / (srok * 12);

                                MessageBox.Show($"✅ Кредит добавлен клиенту {clientName}!\n\n" +
                                              $"Сумма: {summaKredit:F2} SOM\n" +
                                              $"Ставка: {procent}%\n" +
                                              $"Срок: {srok} лет\n" +
                                              $"Общая сумма: {totalSumma:F2} SOM\n" +
                                              $"Ежемесячный платеж: {monthlyPayment:F2} SOM",
                                              "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                                // Очищаем поля
                                txtUserId.Text = "";
                                txtSumma.Text = "";
                                txtProcent.Text = "";
                                txtYears.Text = "";
                                txtResultPercent.Text = "0 SOM";
                                txtResultSumma.Text = "0 SOM";
                                txtMonthlyPayment.Text = "0 SOM";

                                // Обновляем таблицу
                                LoadData();
                            }
                        }
                    }
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("Ошибка! ID клиента должен быть числом.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
    }
}