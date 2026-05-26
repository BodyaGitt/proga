using Npgsql;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Market
{
    public partial class Form1 : Form
    {
        private string connString = "Host=localhost;Port=5432;Database=test;Username=postgres;Password=1234";
        Form2 form = new Form2();
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            foreach (Control control in this.Controls)
            {
                if (control is Button btn)
                {
                    btn.FlatStyle = FlatStyle.Popup;
                    btn.BackColor = ColorTranslator.FromHtml("#FF11FF");
                }
            }

            this.Text = $"Авторизация";
            // Загрузка изображения при старте формы
            string imagePath = @"C:\Users\Не сбежать из Тарков\Documents\Подготовка к Квалам и Демо\для демо\Это Самое То\экз_задание_пример\Test_Demo_ekz_zadanie\Вариант 1\import\Logo.png";
            if (System.IO.File.Exists(imagePath))
            {
                try
                {
                    picBox.Image = Image.FromFile(imagePath);
                    picBox.SizeMode = PictureBoxSizeMode.Zoom;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка загрузки изображения: " + ex.Message);
                }
            }

        }

        // Кнопка для входа
        private void btnUser_Click(object sender, EventArgs e)
        {
            string login = txtLogin.Text;
            string password = txtPassword.Text;
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Заполните все поля!");
                return;
            }
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connString))
                {
                    conn.Open();

                    string query = @"SELECT u.first_name, u.surname, u.id_role, r.roles as role 
                           FROM public.""Users"" u 
                           LEFT JOIN public.""Roles"" r ON u.id_role = r.id 
                           WHERE u.login = @login AND u.password = @password";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@login", login);
                        cmd.Parameters.AddWithValue("@password", password);

                        using (NpgsqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string firstName = reader["first_name"].ToString();
                                string surname = reader["surname"].ToString();
                                int roleId = Convert.ToInt32(reader["id_role"]);
                                string roleName = reader["role"]?.ToString() ?? "Неизвестно";

                                MessageBox.Show($"Добро пожаловать, {firstName} {surname}!");

                                CurrentUser.Login = login;
                                CurrentUser.Role = roleName;
                                this.Hide();
                                form.ShowDialog();
                                this.Close();
                            }
                            else
                            {
                                MessageBox.Show("Неверный логин или пароль!");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        // Кнопка для входа как гость
        private void btnGuest_Click(object sender, EventArgs e)
        {
            CurrentUser.Login = "Гость";
            CurrentUser.Role = "Гость";
            this.Hide();
            form.ShowDialog();
            this.Close();
        }
    }
    public static class CurrentUser
    {
        public static string Login { get; set; }
        public static string Role { get; set; }
    }
}
