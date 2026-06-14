using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
    /// Логика взаимодействия для LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        private Database db = new Database();
        public User LoggedUser { get; private set; }

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            var reg = new RegisterWindow();
            reg.Owner = this;
            bool? res = reg.ShowDialog();
            if (res == true)
            {
                // після успішної реєстрації можна автоматично заповнити email
                EmailBox.Text = reg.RegisteredEmail;
            }
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            string email = EmailBox.Text.Trim();
            string pwd = PasswordBox.Password;

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pwd))
            {
                ErrorText.Text = "Введіть пошту та пароль.";
                return;
            }

            var user = db.AuthenticateUser(email, pwd);
            if (user == null)
            {
                ErrorText.Text = "Невірна пошта або пароль.";
                return;
            }

            LoggedUser = user;
            this.DialogResult = true;
            this.Close();
        }
    }
}
