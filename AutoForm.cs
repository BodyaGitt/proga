using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Market
{
    internal class AutoForm
    {
        public static DialogResult ShowAddForm(DataTable schema, string title, out Dictionary<string, object> result)
        {
            result = new Dictionary<string, object>();

            Form form = new Form();
            form.Text = title;
            form.Size = new Size(500, 650);
            form.StartPosition = FormStartPosition.CenterParent;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;

            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.AutoScroll = true;

            Dictionary<string, Control> controls = new Dictionary<string, Control>();
            int yPos = 20;

            foreach (DataColumn column in schema.Columns)
            {
                if (column.ColumnName == "id_product" || column.ColumnName == "id_order")
                    continue;

                Label label = new Label();
                label.Text = GetRussianColumnName(column.ColumnName) + ":";
                label.Location = new Point(20, yPos);
                label.AutoSize = true;
                panel.Controls.Add(label);

                Control control = CreateControlForColumn(column);
                control.Location = new Point(200, yPos - 3);
                control.Size = new Size(250, 20);
                control.Name = column.ColumnName;
                panel.Controls.Add(control);
                controls.Add(column.ColumnName, control);

                yPos += 35;
            }

            // Кнопки
            Button btnOK = new Button();
            btnOK.Text = "Сохранить";
            btnOK.Location = new Point(180, yPos + 10);
            btnOK.Size = new Size(100, 30);
            btnOK.DialogResult = DialogResult.OK;
            btnOK.FlatStyle = FlatStyle.Popup;
            btnOK.BackColor = ColorTranslator.FromHtml("#33FFFF");
            panel.Controls.Add(btnOK);

            Button btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Location = new Point(300, yPos + 10);
            btnCancel.Size = new Size(100, 30);
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.FlatStyle = FlatStyle.Popup;
            btnCancel.BackColor = ColorTranslator.FromHtml("#33FFFF");
            panel.Controls.Add(btnCancel);

            form.Controls.Add(panel);

            if (form.ShowDialog() == DialogResult.OK)
            {
                foreach (var ctrl in controls)
                {
                    result[ctrl.Key] = GetControlValue(ctrl.Value);
                }
                return DialogResult.OK;
            }

            return DialogResult.Cancel;
        }

        // Автоматическое создание формы для редактирования
        public static DialogResult ShowEditForm(DataRow row, string title, out Dictionary<string, object> result)
        {
            result = new Dictionary<string, object>();

            Form form = new Form();
            form.Text = title;
            form.Size = new Size(500, 650);
            form.StartPosition = FormStartPosition.CenterParent;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;

            Panel panel = new Panel();
            panel.Dock = DockStyle.Fill;
            panel.AutoScroll = true;

            Dictionary<string, Control> controls = new Dictionary<string, Control>();
            int yPos = 20;

            foreach (DataColumn column in row.Table.Columns)
            {
                if (column.ColumnName == "id_product" || column.ColumnName == "id_order")
                    continue;

                Label label = new Label();
                label.Text = GetRussianColumnName(column.ColumnName) + ":";
                label.Location = new Point(20, yPos);
                label.AutoSize = true;
                panel.Controls.Add(label);

                Control control = CreateControlForColumn(column);
                control.Location = new Point(200, yPos - 3);
                control.Size = new Size(250, 20);
                control.Name = column.ColumnName;
                SetControlValue(control, row[column]);
                panel.Controls.Add(control);
                controls.Add(column.ColumnName, control);

                yPos += 35;
            }

            // Кнопки
            Button btnOK = new Button();
            btnOK.Text = "Сохранить";
            btnOK.Location = new Point(90, yPos + 10);
            btnOK.Size = new Size(100, 30);
            btnOK.DialogResult = DialogResult.OK;
            btnOK.FlatStyle = FlatStyle.Popup;
            btnOK.BackColor = ColorTranslator.FromHtml("#22FFFF");
            panel.Controls.Add(btnOK);

            Button btnDelete = new Button();
            btnDelete.Text = "Удалить";
            btnDelete.Location = new Point(200, yPos + 10);
            btnDelete.Size = new Size(100, 30);
            btnDelete.DialogResult = DialogResult.Abort;
            btnDelete.FlatStyle = FlatStyle.Popup;
            btnDelete.BackColor = ColorTranslator.FromHtml("#22FFFF");
            panel.Controls.Add(btnDelete);

            Button btnCancel = new Button();
            btnCancel.Text = "Отмена";
            btnCancel.Location = new Point(310, yPos + 10);
            btnCancel.Size = new Size(100, 30);
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.FlatStyle = FlatStyle.Popup;
            btnCancel.BackColor = ColorTranslator.FromHtml("#22FFFF");
            panel.Controls.Add(btnCancel);

            form.Controls.Add(panel);

            DialogResult dialogResult = form.ShowDialog();

            if (dialogResult == DialogResult.OK || dialogResult == DialogResult.Abort)
            {
                foreach (var ctrl in controls)
                {
                    result[ctrl.Key] = GetControlValue(ctrl.Value);
                }
                return dialogResult;
            }

            return DialogResult.Cancel;
        }

        // Создание контрола в зависимости от типа столбца
        private static Control CreateControlForColumn(DataColumn column)
        {
            string colName = column.ColumnName.ToLower();

            if (colName.Contains("date"))
            {
                DateTimePicker dtp = new DateTimePicker();
                dtp.Format = DateTimePickerFormat.Custom;
                dtp.CustomFormat = "dd-MM-yyyy HH:mm:ss";
                return dtp;
            }

            if (colName == "image")
            {
                Panel imagePanel = new Panel();
                TextBox txtPath = new TextBox();
                txtPath.Width = 170;
                Button btnBrowse = new Button();
                btnBrowse.Text = "Обзор...";
                btnBrowse.Width = 70;
                btnBrowse.Left = 175;
                btnBrowse.Click += (s, e) =>
                {
                    OpenFileDialog ofd = new OpenFileDialog();
                    ofd.Filter = "Изображения|*.jpg;*.jpeg;*.png;*.gif;*.bmp|Все файлы|*.*";
                    if (ofd.ShowDialog() == DialogResult.OK)
                    {
                        txtPath.Text = ofd.FileName;
                    }
                };
                imagePanel.Controls.Add(txtPath);
                imagePanel.Controls.Add(btnBrowse);
                imagePanel.Tag = txtPath;
                return imagePanel;
            }

            if (colName == "description")
            {
                TextBox txt = new TextBox();
                txt.Multiline = true;
                txt.Height = 60;
                txt.ScrollBars = ScrollBars.Vertical;
                return txt;
            }

            if (colName == "status_order")
            {
                ComboBox cmb = new ComboBox();
                cmb.DropDownStyle = ComboBoxStyle.DropDownList;
                cmb.Items.AddRange(new[] { "Новый", "В обработке", "Отправлен", "Доставлен", "Отменен" });
                return cmb;
            }

            if (colName == "measurement_unit")
            {
                ComboBox cmb = new ComboBox();
                cmb.DropDownStyle = ComboBoxStyle.DropDownList;
                cmb.Items.AddRange(new[] { "шт.", "кг", "л", "м", "уп.", "кор." });
                return cmb;
            }

            return new TextBox();
        }

        // Получение значения из контрола
        private static object GetControlValue(Control control)
        {
            if (control is DateTimePicker dtp)
                return dtp.Value;

            if (control is TextBox txt)
                return txt.Text;

            if (control is ComboBox cmb)
                return cmb.SelectedItem?.ToString() ?? "";

            if (control is Panel panel && panel.Tag is TextBox txtPath)
                return txtPath.Text;

            if (control is NumericUpDown nud)
                return (int)nud.Value;

            return control.Text;
        }

        // Установка значения в контрол
        private static void SetControlValue(Control control, object value)
        {
            if (value == null || value == DBNull.Value)
                return;

            if (control is DateTimePicker dtp)
            {
                DateTime dateValue;
                if (DateTime.TryParse(value.ToString(), out dateValue))
                    dtp.Value = dateValue;
            }
            else if (control is TextBox txt)
            {
                txt.Text = value.ToString();
            }
            else if (control is ComboBox cmb)
            {
                cmb.SelectedItem = value.ToString();
            }
            else if (control is Panel panel && panel.Tag is TextBox txtPath)
            {
                txtPath.Text = value.ToString();
            }
            else if (control is NumericUpDown nud)
            {
                int intValue;
                if (int.TryParse(value.ToString(), out intValue))
                    nud.Value = intValue;
            }
        }

        // Русские названия полей
        private static string GetRussianColumnName(string columnName)
        {
            var names = new Dictionary<string, string>
            {
                { "id_product", "Номер товара" },
                { "article_number", "Артикул" },
                { "product_name", "Название товара" },
                { "measurement_unit", "Единица измерения" },
                { "price", "Цена (руб.)" },
                { "id_supplier", "Номер поставщика" },
                { "id_manufacturer", "Номер производителя" },
                { "id_product_category", "Номер категории" },
                { "current_discount", "Действующая скидка (%)" },
                { "stock_quality", "Количество на складе" },
                { "description", "Описание" },
                { "image", "Изображение" },

                { "id_order", "Номер заказа" },
                { "id_user", "Номер пользователя" },
                { "date_order", "Дата создания заказа" },
                { "date_delivery", "Дата доставки" },
                { "id_point", "Номер пункта выдачи" },
                { "code", "Код заказа" },
                { "status_order", "Статус заказа" }
            };

            return names.ContainsKey(columnName) ? names[columnName] : columnName;
        }
    }
}
