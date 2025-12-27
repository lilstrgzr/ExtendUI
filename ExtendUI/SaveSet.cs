using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ExtendUI
{
    public partial class SaveSet : Form
    {
        Form1 form;
        private ComboBox cbAliases;
        private Label lblExisting;

        public SaveSet(Form1 form)
        {
            InitializeComponent();
            this.form = form;
            InitializeAliasesComboBox();
        }

        private void InitializeAliasesComboBox()
        {
            // Добавляем Label для существующих алиасов
            lblExisting = new Label();
            lblExisting.Text = "Выберите существующий алиас:";
            lblExisting.Location = new Point(32, 94);
            lblExisting.Size = new Size(200, 20);
            this.Controls.Add(lblExisting);

            // Добавляем ComboBox для выбора существующих алиасов
            cbAliases = new ComboBox();
            cbAliases.Location = new Point(32, 120);
            cbAliases.Size = new Size(501, 21);
            cbAliases.DropDownStyle = ComboBoxStyle.DropDownList;
            this.Controls.Add(cbAliases);

            // Загружаем существующие алиасы
            LoadExistingAliases();

            // Перемещаем кнопки ниже
            button1.Location = new Point(32, 160);
            button2.Location = new Point(316, 160);

            // Увеличиваем высоту формы
            this.ClientSize = new System.Drawing.Size(581, 210);
        }

        private void LoadExistingAliases()
        {
            var aliases = form.GetAllAliases();
            cbAliases.Items.Clear();
            cbAliases.Items.AddRange(aliases.ToArray());

            if (cbAliases.Items.Count > 0)
            {
                cbAliases.SelectedIndex = 0;
            }
        }

        private void btAliasName_Click(object sender, EventArgs e)
        {
            string aliasName;

            // Если выбран существующий алиас, используем его
            if (cbAliases.SelectedItem != null && !string.IsNullOrEmpty(tbAliasName.Text))
            {
                // Пользователь может перезаписать существующий алиас или создать новый
                aliasName = tbAliasName.Text;
            }
            else if (cbAliases.SelectedItem != null)
            {
                aliasName = cbAliases.SelectedItem.ToString();
            }
            else
            {
                aliasName = tbAliasName.Text;
            }

            if (string.IsNullOrEmpty(aliasName))
            {
                MessageBox.Show("Введите имя алиаса.");
                return;
            }

            form.SaveSeting(aliasName);
            this.Hide();
        }

        private void SaveSet_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = true;
            this.Hide();
        }
    }
}