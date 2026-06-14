using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace CafeSystem
{
    /// <summary>
    /// Логика взаимодействия для RegisterWindow.xaml
    /// </summary>
    public partial class RegisterWindow : Window
    {
        private Database db = new Database();
        public string RegisteredEmail { get; private set; }

        public RegisterWindow()
        {
            InitializeComponent();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            string email = EmailBox.Text.Trim();
            string pwd = PasswordBox.Password;
            string confirm = ConfirmBox.Password;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pwd) || string.IsNullOrEmpty(confirm))
            {
                ErrorText.Text = "Заповніть всі поля.";
                return;
            }

            // Простий формат email перевірка
            if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ErrorText.Text = "Невірний формат пошти.";
                return;
            }

            if (pwd.Length < 6)
            {
                ErrorText.Text = "Пароль має бути щонайменше 6 символів.";
                return;
            }

            if (pwd != confirm)
            {
                ErrorText.Text = "Паролі не співпадають.";
                return;
            }

            if (db.UserExists(email))
            {
                ErrorText.Text = "Користувач з такою поштою вже існує.";
                return;
            }

            // Створюємо користувача (за замовчуванням не адмін)
            db.CreateUser(email, pwd, isAdmin: false);
            RegisteredEmail = email;
            MessageBox.Show("Реєстрація пройшла успішно. Увійдіть у систему.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            this.DialogResult = true;
            this.Close();
        }
    }
}
