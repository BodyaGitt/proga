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
    public partial class Form3 : Form
    {
        private string connString = "Host=localhost;Port=5432;Database=test;Username=postgres;Password=1234";
        private DataTable fullDataTable;
        public Form3()
        {
            InitializeComponent();
        }

        private void Form3_Load(object sender, EventArgs e)
        {
            LoadData();
            SetPermissions();
            foreach (Control control in this.Controls)
            {
                if (control is Button btn)
                {
                    btn.FlatStyle = FlatStyle.Popup;
                    btn.BackColor = ColorTranslator.FromHtml("#11FFFF");
                }
            }
        }

        // Загрузка таблицы
        private void LoadData()
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connString))
            {
                conn.Open();
                string sql = @"SELECT id_order AS ""Номер заказа"",
                    id_user AS ""Номер пользователя"",
                    date_order AS ""Время создания заказа"",
                    date_delivery AS ""Время доставки"", 
                    id_point AS ""Номер пункта выдачи"", 
                    code AS ""Код заказа"", 
                    status_order AS ""Статус заказа"" 
                    FROM public.""Orders""";
                NpgsqlDataAdapter da = new NpgsqlDataAdapter(sql, conn);
                fullDataTable = new DataTable();
                da.Fill(fullDataTable);
                dataGridView1.DataSource = fullDataTable;

                if (dataGridView1.Columns["id_order"] != null)
                    dataGridView1.Columns["id_order"].Visible = false;
            }
        }

        // В зависимости от роли показывается разный функционал
        private void SetPermissions()
        {
            string role = CurrentUser.Role?.ToLower();
            switch (role)
            {
                case "администратор":
                    dataGridView1.ReadOnly = false;
                    btnReset.Visible = true;
                    btnAdd.Visible = true;
                    txtSearch.Visible = true;
                    lblSearch.Visible = true;
                    break;

                default:
                    dataGridView1.ReadOnly = true;
                    btnReset.Visible = false;
                    btnAdd.Visible = false;
                    txtSearch.Visible = false;
                    lblSearch.Visible = false;
                    foreach (DataGridViewColumn column in dataGridView1.Columns)
                    {
                        column.SortMode = DataGridViewColumnSortMode.NotSortable;
                    }
                    break;
            }

            this.Text = $"Просмотр заказов | Пользователь: {CurrentUser.Login} | Роль: {CurrentUser.Role}";
        }
        private void PerformSearch()
        {
            if (fullDataTable == null)
            {
                return;
            }

            string searchText = txtSearch.Text.Trim();

            if (string.IsNullOrEmpty(searchText))
            {
                dataGridView1.DataSource = fullDataTable;
                return;
            }

            DataTable filteredTable = fullDataTable.Clone();

            foreach (DataRow row in fullDataTable.Rows)
            {
                foreach (var item in row.ItemArray)
                {
                    if (item != null && item.ToString().ToLower().Contains(searchText.ToLower()))
                    {
                        filteredTable.ImportRow(row);
                        break;
                    }
                }
            }

            dataGridView1.DataSource = filteredTable;
        }

        // Кнопка для возвращения на форму с продуктами
        private void btnReturn_Click(object sender, EventArgs e)
        {
            Form2 form = new Form2();
            this.Hide();
            form.ShowDialog();
            this.Close();
        }

        // Кнопка для сброса поиска
        private void btnReset_Click(object sender, EventArgs e)
        {
            txtSearch.Clear();
            dataGridView1.DataSource = fullDataTable;
        }

        // Кнопка для добавления записи
        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (CurrentUser.Role?.ToLower() != "администратор")
            {
                MessageBox.Show("У вас нет прав для добавления!", "Доступ запрещен",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Получаем схему таблицы
            DataTable schema;
            using (NpgsqlConnection conn = new NpgsqlConnection(connString))
            {
                conn.Open();
                string sql = "SELECT * FROM public.\"Orders\" WHERE 1=0";
                NpgsqlDataAdapter da = new NpgsqlDataAdapter(sql, conn);
                schema = new DataTable();
                da.Fill(schema);
            }

            Dictionary<string, object> values;
            if (AutoForm.ShowAddForm(schema, "Добавление заказа", out values) == DialogResult.OK)
            {
                SaveOrderToDatabase(values);
                LoadData();
            }
        }

        // Поиск
        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            if (fullDataTable != null)
            {
                PerformSearch();
            }
        }

        // Редактирование заказа
        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            string role = CurrentUser.Role?.ToLower();

            if (role != "администратор")
            {
                MessageBox.Show("У вас нет прав для редактирования!", "Доступ запрещен",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (e.RowIndex >= 0)
            {
                int orderId = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["id_order"].Value);

                DataRow selectedRow = GetOrderById(orderId);

                if (selectedRow != null)
                {
                    Dictionary<string, object> values;
                    DialogResult result = AutoForm.ShowEditForm(selectedRow, "Редактирование заказа", out values);

                    if (result == DialogResult.OK)
                    {
                        UpdateOrderInDatabase(orderId, values);
                        LoadData();
                    }
                }
            }
        }

        // Получение заказа по номеру
        private DataRow GetOrderById(int orderId)
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connString))
            {
                conn.Open();
                string sql = "SELECT * FROM public.\"Orders\" WHERE id_order = @id";

                using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", orderId);

                    NpgsqlDataAdapter da = new NpgsqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    if (dt.Rows.Count > 0)
                        return dt.Rows[0];
                }
            }
            return null;
        }

        // Сохранение нового заказа
        private void SaveOrderToDatabase(Dictionary<string, object> values)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connString))
                {
                    conn.Open();

                    string getIdSql = "SELECT COALESCE(MAX(id_order), 0) + 1 FROM public.\"Orders\"";
                    int newId;
                    using (NpgsqlCommand cmd = new NpgsqlCommand(getIdSql, conn))
                    {
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    string sql = @"INSERT INTO public.""Orders"" 
                          (id_order, id_user, date_order, date_delivery, id_point, code, status_order) 
                          VALUES 
                          (@id_order, @id_user, @date_order, @date_delivery, @id_point, @code, @status_order)";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id_order", newId);

                        foreach (var kvp in values)
                        {
                            if (kvp.Key == "id_order" || kvp.Key == "id_user" || kvp.Key == "id_point")
                            {
                                int intValue;
                                int.TryParse(kvp.Value?.ToString(), out intValue);
                                cmd.Parameters.AddWithValue("@" + kvp.Key, intValue);
                            }
                            else if (kvp.Key == "date_order" || kvp.Key == "date_delivery")
                            {
                                DateTime dateValue;
                                if (DateTime.TryParse(kvp.Value?.ToString(), out dateValue))
                                    cmd.Parameters.AddWithValue("@" + kvp.Key, dateValue);
                                else
                                    cmd.Parameters.AddWithValue("@" + kvp.Key, DBNull.Value);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@" + kvp.Key, kvp.Value ?? DBNull.Value);
                            }
                        }

                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Заказ добавлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения заказа: " + ex.Message);
            }
        }

        // Обновление заказа
        private void UpdateOrderInDatabase(int orderId, Dictionary<string, object> values)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connString))
                {
                    conn.Open();

                    List<string> setClauses = new List<string>();
                    foreach (var kvp in values)
                    {
                        setClauses.Add($"\"{kvp.Key}\" = @{kvp.Key}");
                    }

                    string sql = $"UPDATE public.\"Orders\" SET {string.Join(", ", setClauses)} WHERE id_order = @id_order";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        foreach (var kvp in values)
                        {
                            if (kvp.Key == "id_user" || kvp.Key == "id_point")
                            {
                                int intValue;
                                int.TryParse(kvp.Value?.ToString(), out intValue);
                                cmd.Parameters.AddWithValue("@" + kvp.Key, intValue);
                            }
                            else if (kvp.Key == "date_order" || kvp.Key == "date_delivery")
                            {
                                DateTime dateValue;
                                if (DateTime.TryParse(kvp.Value?.ToString(), out dateValue))
                                    cmd.Parameters.AddWithValue("@" + kvp.Key, dateValue);
                                else
                                    cmd.Parameters.AddWithValue("@" + kvp.Key, DBNull.Value);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@" + kvp.Key, kvp.Value ?? DBNull.Value);
                            }
                        }
                        cmd.Parameters.AddWithValue("@id_order", orderId);

                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Заказ обновлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка обновления заказа: " + ex.Message);
            }
        }
    }
}
