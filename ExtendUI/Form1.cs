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
    public partial class Form1 : Form
    {
        List<UserInput> userInputs;
        int x;
        int y;
        int x2;
        int y2;
        int xMR;
        int yMR;
        Rectangle area;
        bool IsFormWritable;
        Color currentBackgroundColor;
        string dbFileName;
        string storageName;
        DBWorker storage;
        string br = "\r\n";
        List<string> aliasUsers;
        string aliasCurrent;
        SaveSet saveSet;
        private Button btnLoadConfig;
        private Button btnSaveData;
        private Button btnNavigateData;
        private int currentDataOffset = 0;

        public Form1()
        {
            InitializeComponent();
            x = 90;
            y = 90;
            this.Text = "Uxtended User Interface";
            userInputs = new List<UserInput>();
            IsFormWritable = false;
            currentBackgroundColor = this.BackColor;
            dbFileName = "Storage.db";
            storageName = "First";
            storage = new DBWorker(dbFileName);
            aliasUsers = new List<string>();
            saveSet = new SaveSet(this);

            // Добавляем кнопки для новых функций
            AddFunctionButtons();
        }

        private void AddFunctionButtons()
        {
            // Кнопка загрузки конфигурации
            btnLoadConfig = new Button();
            btnLoadConfig.Text = "Загрузить конфиг";
            btnLoadConfig.Location = new Point(500, 40);
            btnLoadConfig.Size = new Size(120, 30);
            btnLoadConfig.Click += BtnLoadConfig_Click;
            this.Controls.Add(btnLoadConfig);

            // Кнопка сохранения данных
            btnSaveData = new Button();
            btnSaveData.Text = "Сохранить данные";
            btnSaveData.Location = new Point(500, 80);
            btnSaveData.Size = new Size(120, 30);
            btnSaveData.Click += BtnSaveData_Click;
            this.Controls.Add(btnSaveData);

            // Кнопка навигации по данным
            btnNavigateData = new Button();
            btnNavigateData.Text = "Просмотр данных";
            btnNavigateData.Location = new Point(500, 120);
            btnNavigateData.Size = new Size(120, 30);
            btnNavigateData.Click += BtnNavigateData_Click;
            this.Controls.Add(btnNavigateData);
        }

        // 04212. Метод для получения всех алиасов
        public List<string> GetAllAliases()
        {
            return storage.GetAllAliases();
        }

        // 0422. Загрузка конфигурации по алиасу
        private void LoadConfiguration(string alias)
        {
            // Очищаем текущие элементы
            foreach (var ui in userInputs)
            {
                ui.RemoveFromForm(this);
            }
            userInputs.Clear();

            // Загружаем новую конфигурацию
            var loadedInputs = storage.LoadConfigurationByAlias(alias);

            foreach (var ui in loadedInputs)
            {
                ui.addToForm(this);
                userInputs.Add(ui);
            }

            MessageBox.Show($"Конфигурация '{alias}' загружена. Элементов: {loadedInputs.Count}");
        }

        // 044. Сохранение данных из полей
        private void SaveCurrentData(string alias)
        {
            if (userInputs.Count == 0)
            {
                MessageBox.Show("Нет данных для сохранения.");
                return;
            }

            List<object> data = new List<object>();

            foreach (var ui in userInputs)
            {
                data.Add(ui.GetValue());
            }

            storage.SaveDataToDataTable(alias, data.ToArray());
            MessageBox.Show($"Данные сохранены в таблицу для алиаса '{alias}'");
        }

        // 045. Навигация по данным
        private void NavigateData(string alias)
        {
            DataTable data = storage.GetDataFromTable(alias, currentDataOffset, 10);

            if (data.Rows.Count > 0)
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine($"Данные из '{alias}' (записи {currentDataOffset + 1}-{currentDataOffset + data.Rows.Count}):");
                sb.AppendLine();

                foreach (DataRow row in data.Rows)
                {
                    sb.AppendLine($"ID: {row["id"]}, Данные: {row["data"]}");
                }

                var result = MessageBox.Show(sb.ToString(), "Просмотр данных",
                    MessageBoxButtons.OKCancel);

                if (result == DialogResult.OK && data.Rows.Count == 10)
                {
                    currentDataOffset += 10;
                    NavigateData(alias); // Следующая страница
                }
                else
                {
                    currentDataOffset = 0; // Сброс
                }
            }
            else
            {
                MessageBox.Show("Нет данных для отображения или достигнут конец.");
                currentDataOffset = 0;
            }
        }

        private void BtnLoadConfig_Click(object sender, EventArgs e)
        {
            var aliases = GetAllAliases();
            if (aliases.Count > 0)
            {
                var aliasForm = new Form();
                aliasForm.Text = "Выберите конфигурацию";
                aliasForm.Size = new Size(300, 400);

                ListBox listBox = new ListBox();
                listBox.Dock = DockStyle.Fill;
                listBox.Items.AddRange(aliases.ToArray());

                Button selectBtn = new Button();
                selectBtn.Text = "Загрузить";
                selectBtn.Dock = DockStyle.Bottom;
                selectBtn.Click += (s, args) =>
                {
                    if (listBox.SelectedItem != null)
                    {
                        LoadConfiguration(listBox.SelectedItem.ToString());
                        aliasForm.Close();
                    }
                };

                aliasForm.Controls.Add(listBox);
                aliasForm.Controls.Add(selectBtn);
                aliasForm.ShowDialog();
            }
            else
            {
                MessageBox.Show("Нет сохраненных конфигураций.");
            }
        }

        private void BtnSaveData_Click(object sender, EventArgs e)
        {
            if (userInputs.Count == 0)
            {
                MessageBox.Show("Нет данных для сохранения.");
                return;
            }

            var aliases = GetAllAliases();
            if (aliases.Count > 0)
            {
                var aliasForm = new Form();
                aliasForm.Text = "Выберите алиас для сохранения данных";
                aliasForm.Size = new Size(300, 400);

                ListBox listBox = new ListBox();
                listBox.Dock = DockStyle.Fill;
                listBox.Items.AddRange(aliases.ToArray());

                TextBox newAliasBox = new TextBox();
                newAliasBox.Dock = DockStyle.Top;
                newAliasBox.Text = "Или введите новый алиас";

                Button selectBtn = new Button();
                selectBtn.Text = "Сохранить";
                selectBtn.Dock = DockStyle.Bottom;
                selectBtn.Click += (s, args) =>
                {
                    string alias;
                    if (!string.IsNullOrEmpty(newAliasBox.Text) && newAliasBox.Text != "Или введите новый алиас")
                    {
                        alias = newAliasBox.Text;
                    }
                    else if (listBox.SelectedItem != null)
                    {
                        alias = listBox.SelectedItem.ToString();
                    }
                    else
                    {
                        MessageBox.Show("Выберите алиас или введите новый.");
                        return;
                    }

                    SaveCurrentData(alias);
                    aliasForm.Close();
                };

                aliasForm.Controls.Add(listBox);
                aliasForm.Controls.Add(newAliasBox);
                aliasForm.Controls.Add(selectBtn);
                aliasForm.ShowDialog();
            }
            else
            {
                string alias = Microsoft.VisualBasic.Interaction.InputBox("Введите алиас для сохранения данных:", "Сохранение данных");
                if (!string.IsNullOrEmpty(alias))
                {
                    SaveCurrentData(alias);
                }
            }
        }

        private void BtnNavigateData_Click(object sender, EventArgs e)
        {
            var aliases = GetAllAliases();
            if (aliases.Count > 0)
            {
                var aliasForm = new Form();
                aliasForm.Text = "Выберите алиас для просмотра данных";
                aliasForm.Size = new Size(300, 200);

                ListBox listBox = new ListBox();
                listBox.Dock = DockStyle.Fill;
                listBox.Items.AddRange(aliases.ToArray());

                Button selectBtn = new Button();
                selectBtn.Text = "Просмотреть";
                selectBtn.Dock = DockStyle.Bottom;
                selectBtn.Click += (s, args) =>
                {
                    if (listBox.SelectedItem != null)
                    {
                        NavigateData(listBox.SelectedItem.ToString());
                        aliasForm.Close();
                    }
                };

                aliasForm.Controls.Add(listBox);
                aliasForm.Controls.Add(selectBtn);
                aliasForm.ShowDialog();
            }
            else
            {
                MessageBox.Show("Нет сохраненных данных для просмотра.");
            }
        }

        public void SaveSeting(string aliasName)
        {
            storage.InitStorage02(aliasName, userInputs.ToArray());
            MessageBox.Show($"Конфигурация '{aliasName}' сохранена.");
        }

        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            if (!IsFormWritable)
            {
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                x = e.X;
                y = e.Y;
            }
            if (e.Button == MouseButtons.Right)
            {
                xMR = e.X;
                yMR = e.Y;
                this.Text = $"Добавить элемент управления в {xMR}:{yMR} ?";
                AddUIForm addUIForm = new AddUIForm(userInputs,
                    new Point(xMR, yMR), this);
                addUIForm.Show();
                addUIForm.Focus();
            }
        }

        private void Form1_MouseUp(object sender, MouseEventArgs e)
        {
            if (!IsFormWritable)
            {
                return;
            }
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            List<UserInput> deleteUI = new List<UserInput>();
            x2 = e.X;
            y2 = e.Y;
            int xLeft, yUp;
            int width = Math.Abs(x - x2);
            int height = Math.Abs(y - y2);

            xLeft = x < x2 ? x : x2;
            yUp = y < y2 ? y : y2;
            area = new Rectangle(xLeft, yUp, width, height);
            string foundElements = string.Empty;
            foreach (UserInput item in userInputs)
            {
                if (area.IntersectsWith(item.Area))
                {
                    foundElements += item.NameElement + br;
                    deleteUI.Add(item);
                }
            }
            if (MessageBox.Show($"Удалить {foundElements} ?",
                "Удалить элементы",
                MessageBoxButtons.YesNo)
                == DialogResult.Yes)
            {
                for (int i = 0; i < deleteUI.Count; i++)
                {
                    userInputs.Remove(deleteUI[i]);
                    deleteUI[i].RemoveFromForm(this);
                }
            }
        }

        private void MIOpen_Click(object sender, EventArgs e)
        {
            // Теперь открываем диалог выбора конфигурации
            BtnLoadConfig_Click(sender, e);
        }

        private void MINew_Click(object sender, EventArgs e)
        {
            IsFormWritable = true;
            this.BackColor = Color.Green;

            // Очищаем текущую конфигурацию
            foreach (var ui in userInputs)
            {
                ui.RemoveFromForm(this);
            }
            userInputs.Clear();
        }

        private void MISave_Click(object sender, EventArgs e)
        {
            IsFormWritable = false;
            this.BackColor = currentBackgroundColor;
            saveSet.Show();
        }
    }
}