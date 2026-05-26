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
    public partial class Form2 : Form
    {
        private string connString = "Host=localhost;Port=5432;Database=test;Username=postgres;Password=1234";
        private DataTable fullDataTable;
        public Form2()
        {
            InitializeComponent();
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            LoadData();
            SetPermissions();
            foreach (Control control in this.Controls)
            {
                if (control is Button btn)
                {
                    btn.FlatStyle = FlatStyle.Popup;
                    btn.BackColor = ColorTranslator.FromHtml("#FFFF11");
                }
            }
        }

        // Загрузка таблицы
        private void LoadData()
        {
            using (NpgsqlConnection conn = new NpgsqlConnection(connString))
            {
                conn.Open();
                string sql = @"SELECT id_product,
                        article_number AS ""Артикул"",
                        product_name AS ""Название продукта"", 
                        measurement_unit AS ""Единица измерения"", 
                        price AS ""Стоимость продукта"", 
                        id_supplier AS ""Номер поставщика"", 
                        id_manufacturer AS ""Номер производителя"", 
                        id_product_category AS ""Номер категории"", 
                        current_discount AS ""Действующая скидка"", 
                        stock_quality AS ""Количество на складе"", 
                        description AS ""Описание"", 
                        image AS ""Изображение""
                        FROM public.""Products""";
                NpgsqlDataAdapter da = new NpgsqlDataAdapter(sql, conn);
                fullDataTable = new DataTable();
                da.Fill(fullDataTable);
                dataGridView1.DataSource = fullDataTable;

                if (dataGridView1.Columns["id_product"] != null)
                    dataGridView1.Columns["id_product"].Visible = false;
            }
        }

        // В зависимости от роли показывается разный функционал
        private void SetPermissions()
        {
            string role = CurrentUser.Role?.ToLower() ?? "гость";

            switch (role)
            {
                case "менеджер":
                    btnOrders.Visible = true;
                    btnAdd.Visible = false;
                    btnReset.Visible = false;
                    txtSearch.Visible = true;
                    lblSearch.Visible = true;
                    dataGridView1.ReadOnly = false;
                    foreach (DataGridViewColumn column in dataGridView1.Columns)
                    {
                        column.SortMode = DataGridViewColumnSortMode.Automatic;
                    }
                    break;

                case "администратор":
                    btnOrders.Visible = true;
                    btnAdd.Visible = true;
                    btnReset.Visible = true;
                    txtSearch.Visible = true;
                    lblSearch.Visible = true;
                    dataGridView1.ReadOnly = false;
                    break;

                default:
                    btnOrders.Visible = false;
                    btnAdd.Visible = false;
                    btnReset.Visible = false;
                    txtSearch.Visible = false;
                    lblSearch.Visible = false;
                    dataGridView1.ReadOnly = true;
                    foreach (DataGridViewColumn column in dataGridView1.Columns)
                    {
                        column.SortMode = DataGridViewColumnSortMode.NotSortable;
                    }
                    break;
            }

            this.Text = $"Просмотр товаров | Пользователь: {CurrentUser.Login} | Роль: {CurrentUser.Role}";
        }

        // Кнопка для возвращения на форму авторизации
        private void btnExit_Click(object sender, EventArgs e)
        {
            Form1 form = new Form1();
            this.Hide();
            form.ShowDialog();
            this.Close();
        }

        // Кнопка для перехода на форму с заказами
        private void btnOrders_Click(object sender, EventArgs e)
        {
            Form3 form = new Form3();
            this.Hide();
            form.ShowDialog();
            this.Close();
        }

        // Кнопка для добавления новых записей
        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (CurrentUser.Role?.ToLower() != "администратор")
            {
                MessageBox.Show("У вас нет прав для добавления!", "Доступ запрещен",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataTable schema;
            using (NpgsqlConnection conn = new NpgsqlConnection(connString))
            {
                conn.Open();
                string sql = "SELECT * FROM public.\"Products\" WHERE 1=0";
                NpgsqlDataAdapter da = new NpgsqlDataAdapter(sql, conn);
                schema = new DataTable();
                da.Fill(schema);
            }

            Dictionary<string, object> values;
            if (AutoForm.ShowAddForm(schema, "Добавление товара", out values) == DialogResult.OK)
            {
                SaveToDatabase(values);
                LoadData();
            }
        }

        // Вызов формы для редактирования
        private void dataGridView1_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            string role = CurrentUser.Role?.ToLower();

            if (role != "администратор")
            {
                MessageBox.Show("У вас нет прав для редактирования или удаления!", "Доступ запрещен",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (e.RowIndex >= 0)
            {
                int productId = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["id_product"].Value);
                DataRow selectedRow = GetProductById(productId);

                if (selectedRow != null)
                {
                    Dictionary<string, object> values;
                    DialogResult result = AutoForm.ShowEditForm(selectedRow, "Редактирование товара", out values);

                    if (result == DialogResult.OK)
                    {
                        // Обновление существующей записи
                        UpdateDatabase(productId, values);
                        LoadData();
                    }
                    else if (result == DialogResult.Abort)
                    {
                        // Запрос подтверждения удаления
                        DialogResult confirm = MessageBox.Show("Вы уверены, что хотите удалить этот товар?",
                            "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (confirm == DialogResult.Yes)
                        {
                            DeleteFromDatabase(productId);
                            LoadData(); // обновляем таблицу после удаления
                        }
                    }
                }
                else
                {
                    MessageBox.Show("Товар не найден в базе данных!", "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // Получение товара по номеру
        private DataRow GetProductById(int productId)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connString))
                {
                    conn.Open();
                    string sql = "SELECT * FROM public.\"Products\" WHERE id_product = @id";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", productId);

                        NpgsqlDataAdapter da = new NpgsqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        if (dt.Rows.Count > 0)
                            return dt.Rows[0];
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товара: " + ex.Message);
            }
            return null;
        }

        // Удаление предмета
        private void DeleteFromDatabase(int productId)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connString))
                {
                    conn.Open();
                    string sql = "DELETE FROM public.\"Products\" WHERE id_product = @id";
                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", productId);
                        int rowsAffected = cmd.ExecuteNonQuery();
                        if (rowsAffected > 0)
                            MessageBox.Show("Товар успешно удален!", "Успех",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else
                            MessageBox.Show("Товар не найден!", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (PostgresException ex) when (ex.SqlState == "23503") // Нарушение внешнего ключа
            {
                MessageBox.Show("Невозможно удалить товар, так как он используется в заказах или других связанных таблицах!",
                    "Ошибка удаления", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Обновление записи в базе данных
        private void UpdateDatabase(object productId, Dictionary<string, object> values)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connString))
                {
                    conn.Open();

                    values.Remove("id_product");

                    List<string> setClauses = new List<string>();
                    foreach (var kvp in values)
                    {
                        setClauses.Add($"\"{kvp.Key}\" = @{kvp.Key}");
                    }

                    if (setClauses.Count == 0)
                    {
                        MessageBox.Show("Нет данных для обновления!", "Внимание",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    string sql = $"UPDATE public.\"Products\" SET {string.Join(", ", setClauses)} WHERE id_product = @id_product";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        foreach (var kvp in values)
                        {
                            if (kvp.Key == "price" || kvp.Key == "id_supplier" ||
                                kvp.Key == "id_manufacturer" || kvp.Key == "id_product_category" ||
                                kvp.Key == "current_discount" || kvp.Key == "stock_quality")
                            {
                                int intValue;
                                int.TryParse(kvp.Value?.ToString(), out intValue);
                                cmd.Parameters.AddWithValue("@" + kvp.Key, intValue);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@" + kvp.Key, kvp.Value ?? DBNull.Value);
                            }
                        }
                        cmd.Parameters.AddWithValue("@id_product", productId);

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                            MessageBox.Show("Товар успешно обновлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        else
                            MessageBox.Show("Не удалось обновить товар!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка обновления: " + ex.Message);
            }
        }

        // Добавление новой записи в базу данных
        private void SaveToDatabase(Dictionary<string, object> values)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(connString))
                {
                    conn.Open();

                    string getIdSql = "SELECT COALESCE(MAX(id_product), 0) + 1 FROM public.\"Products\"";
                    int newId;
                    using (NpgsqlCommand cmd = new NpgsqlCommand(getIdSql, conn))
                    {
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    string sql = @"INSERT INTO public.""Products"" 
                          (id_product, article_number, product_name, measurement_unit, 
                           price, id_supplier, id_manufacturer, id_product_category, 
                           current_discount, stock_quality, description, image) 
                          VALUES 
                          (@id_product, @article_number, @product_name, @measurement_unit, 
                           @price, @id_supplier, @id_manufacturer, @id_product_category, 
                           @current_discount, @stock_quality, @description, @image)";

                    using (NpgsqlCommand cmd = new NpgsqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id_product", newId);

                        foreach (var kvp in values)
                        {
                            if (kvp.Key == "price" || kvp.Key == "id_supplier" ||
                                kvp.Key == "id_manufacturer" || kvp.Key == "id_product_category" ||
                                kvp.Key == "current_discount" || kvp.Key == "stock_quality")
                            {
                                int intValue;
                                int.TryParse(kvp.Value?.ToString(), out intValue);
                                cmd.Parameters.AddWithValue("@" + kvp.Key, intValue);
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@" + kvp.Key, kvp.Value ?? DBNull.Value);
                            }
                        }

                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Товар добавлен!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        // Кнопка для сброса поиска
        private void btnReset_Click(object sender, EventArgs e)
        {
            txtSearch.Clear();
            dataGridView1.DataSource = fullDataTable;
        }

        // Поиск
        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            if (fullDataTable != null)
            {
                PerformSearch();
            }
        }

        // Метод поиска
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
    }
}
