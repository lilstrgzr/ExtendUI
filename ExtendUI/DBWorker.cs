using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;

namespace ExtendUI
{
    internal class DBWorker
    {
        private string connection_string;
        private string db_provider;
        private List<object> fields_lst;
        private string query;
        private string query_init_data;
        private string query_save_data;
        private string query_sandbox;
        public string Query_sandbox { get { return query_sandbox; } }
        private string db_filename;
        public string Db_filename { get { return db_filename; } }
        private string storageName;
        public string StorageName { get { return storageName; } }
        private int tableCounter;

        public DBWorker(string db_filename, params object[] _fields)
        {
            connection_string = $"Data Source = {db_filename};";
            query = $"CREATE TABLE IF NOT EXISTS Store (id INTEGER PRIMARY KEY AUTOINCREMENT ";
            query_init_data = $"INSERT INTO Store (";
            fields_lst = _fields.ToList();
            query_sandbox = string.Empty;
        }

        public DBWorker(string db_filename)
        {
            connection_string = $"Data Source = {db_filename};";
            this.db_filename = db_filename;
        }

        // 04212. Получение всех алиасов из всех таблиц UserInputTable_x
        public List<string> GetAllAliases()
        {
            var aliases = new List<string>();

            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();

                // Получаем все таблицы UserInputTable_x
                string query = "SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 'UserInputTable_%';";
                SQLiteCommand cmd = new SQLiteCommand(query, conn);

                using (SQLiteDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string tableName = reader["name"].ToString();

                        // Получаем уникальные алиасы из каждой таблицы
                        string aliasQuery = $"SELECT DISTINCT alias FROM {tableName};";
                        SQLiteCommand aliasCmd = new SQLiteCommand(aliasQuery, conn);

                        using (SQLiteDataReader aliasReader = aliasCmd.ExecuteReader())
                        {
                            while (aliasReader.Read())
                            {
                                string alias = aliasReader["alias"].ToString();
                                if (!string.IsNullOrEmpty(alias) && !aliases.Contains(alias))
                                {
                                    aliases.Add(alias);
                                }
                            }
                        }
                    }
                }
            }

            return aliases;
        }

        // 0422. Загрузка конфигурации по алиасу
        public List<UserInput> LoadConfigurationByAlias(string alias)
        {
            var userInputs = new List<UserInput>();

            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();

                // Ищем таблицу с указанным алиасом
                string findTableQuery = $"SELECT name FROM sqlite_master WHERE type='table' AND name LIKE 'UserInputTable_%';";
                SQLiteCommand findTableCmd = new SQLiteCommand(findTableQuery, conn);

                using (SQLiteDataReader reader = findTableCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string tableName = reader["name"].ToString();

                        // Проверяем, есть ли в таблице указанный алиас
                        string checkAliasQuery = $"SELECT COUNT(*) FROM {tableName} WHERE alias = '{alias}';";
                        SQLiteCommand checkCmd = new SQLiteCommand(checkAliasQuery, conn);
                        int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                        if (count > 0)
                        {
                            // Загружаем элементы из этой таблицы
                            string loadQuery = $"SELECT name, x, y FROM {tableName} WHERE alias = '{alias}';";
                            SQLiteCommand loadCmd = new SQLiteCommand(loadQuery, conn);

                            using (SQLiteDataReader dataReader = loadCmd.ExecuteReader())
                            {
                                while (dataReader.Read())
                                {
                                    string name = dataReader["name"].ToString();
                                    int x = Convert.ToInt32(dataReader["x"]);
                                    int y = Convert.ToInt32(dataReader["y"]);

                                    // Создаем UserInput
                                    UserInput userInput = new UserInput(name, new Point(x, y));
                                    userInputs.Add(userInput);
                                }
                            }
                            break; // Нашли нужную таблицу, выходим
                        }
                    }
                }
            }

            return userInputs;
        }

        // 044. Сохранение данных из полей в таблицу DataTable
        public void SaveDataToDataTable(string alias, params object[] data)
        {
            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();

                // Находим соответствующую DataTable
                string tableNumber = alias; // упрощенный подход
                string dataTableName = $"DataTable_{tableNumber}";

                // Создаем таблицу для данных, если её нет
                string createTableQuery = $"CREATE TABLE IF NOT EXISTS {dataTableName} (id INTEGER PRIMARY KEY AUTOINCREMENT, data BLOB);";
                SQLiteCommand createCmd = new SQLiteCommand(createTableQuery, conn);
                createCmd.ExecuteNonQuery();

                // Сохраняем данные
                foreach (var item in data)
                {
                    string insertQuery = $"INSERT INTO {dataTableName} (data) VALUES (@data);";
                    SQLiteCommand insertCmd = new SQLiteCommand(insertQuery, conn);
                    insertCmd.Parameters.AddWithValue("@data", item.ToString());
                    insertCmd.ExecuteNonQuery();
                }
            }
        }

        // 045. Чтение данных из DataTable с навигацией
        public DataTable GetDataFromTable(string alias, int offset = 0, int limit = 10)
        {
            DataTable dataTable = new DataTable();

            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();

                string tableNumber = alias; // упрощенный подход
                string dataTableName = $"DataTable_{tableNumber}";

                // Проверяем существование таблицы
                string checkQuery = $"SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='{dataTableName}';";
                SQLiteCommand checkCmd = new SQLiteCommand(checkQuery, conn);
                int tableExists = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (tableExists > 0)
                {
                    string selectQuery = $"SELECT * FROM {dataTableName} LIMIT {limit} OFFSET {offset};";
                    SQLiteCommand selectCmd = new SQLiteCommand(selectQuery, conn);

                    SQLiteDataAdapter adapter = new SQLiteDataAdapter(selectCmd);
                    adapter.Fill(dataTable);
                }
            }

            return dataTable;
        }

        public void DropTable()
        {
            string query_drop = $"DROP TABLE IF EXISTS Store;";
            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();
                query_sandbox += $"\r\n{query_drop}";
                SQLiteCommand cmd_drop = new SQLiteCommand(query_drop, conn);
                cmd_drop.ExecuteNonQuery();
            }
        }

        private void GetTableName()
        {
            string query_countOfDataTables =
                "SELECT COUNT(name) FROM sqlite_master WHERE name like 'DataTable_%';";
            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();
                SQLiteCommand cmd_getTables = new SQLiteCommand(query_countOfDataTables, conn);
                int.TryParse(cmd_getTables.ExecuteScalar().ToString(), out tableCounter);
                tableCounter++;
            }
        }

        public void InitStorage02(string storageName, params object[] _fields)
        {
            GetTableName();
            string DataTable = $"DataTable_{tableCounter}";
            string UserInputTable = $"UserInputTable_{tableCounter}";

            string query_dataTable = $"CREATE TABLE IF NOT EXISTS" +
                $" {DataTable} (id INTEGER PRIMARY KEY AUTOINCREMENT ";
            for (int i = 0; i < _fields.Length; i++)
            {
                query_dataTable += $", colunm_{i} BLOB ";
            }
            query_dataTable += ");";

            string query_userInputTable = $"CREATE TABLE IF NOT EXISTS {UserInputTable} " +
                $"(id INTEGER PRIMARY KEY AUTOINCREMENT," +
                $" name varchar," +
                $" x int," +
                $" y int," +
                $" alias varchar);";

            string query_init_names = $"INSERT INTO {UserInputTable} (name, x, y, alias) " +
                $"VALUES {DataUserInputTable(storageName, _fields)}";

            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();
                SQLiteCommand cmd_DT = new SQLiteCommand(query_dataTable, conn);
                SQLiteCommand cmd_UI = new SQLiteCommand(query_userInputTable, conn);
                SQLiteCommand cmd_UI_insert = new SQLiteCommand(query_init_names, conn);
                cmd_DT.ExecuteNonQuery();
                cmd_UI.ExecuteNonQuery();
                cmd_UI_insert.ExecuteNonQuery();
            }
        }

        public string GetAlias(string tableName)
        {
            string result = "SELECT DISTINCT alias FROM";
            return result;
        }

        string DataUserInputTable(string storageName, object[] _fields)
        {
            string result = string.Empty;
            for (int i = 0; i < _fields.Length; i++)
            {
                result += $"('{((UserInput)_fields[i]).GetValueName()}'," +
                $"{((UserInput)_fields[i]).GetX()}," +
                $"{((UserInput)_fields[i]).GetY()}," +
                $"'{storageName}'),";
            }
            result = result.Trim(',');
            result += ';';
            return result;
        }

        public void InitStorage(string storageName, params object[] _fields)
        {
            this.storageName = storageName;
            query = $"CREATE TABLE IF NOT EXISTS {storageName} (id INTEGER PRIMARY KEY AUTOINCREMENT ";
            for (int i = 0; i < _fields.Length; i++)
            {
                query += $", colunm_{i} BLOB ";
            }
            query += ");";
            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();
                SQLiteCommand cmd = new SQLiteCommand(query, conn);
                cmd.ExecuteNonQuery();
            }
        }

        public void SaveSetOfObject(string storageName, params object[] _fields)
        {
            InitStorage(storageName, _fields);
            query_save_data = $"INSERT INTO Store (";
            for (int i = 0; i < _fields.Length; i++)
            {
                query_save_data += $"colunm_{i},";
                fields_lst.Add(_fields[i]);
            }
            query_save_data = query_save_data.Trim(',');
            query_save_data += ") VALUES (";
            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();
                for (int i = 0; i < fields_lst.Count; i++)
                {
                    query_init_data += $"@colunm_{i},";
                }
                query_init_data = query_init_data.Trim(',');
                query_init_data += ");";
                SQLiteCommand cmd_add = new SQLiteCommand(query_init_data, conn);
                for (int i = 0; i < fields_lst.Count; i++)
                {
                    cmd_add.Parameters.Add(new SQLiteParameter($"@colunm_{i}", fields_lst[i]));
                }
                query_sandbox += $"\r\n{query_init_data}";
                cmd_add.ExecuteNonQuery();
            }
            fields_lst.Clear();
        }

        public void initDB_sqlite(params object[] _fields)
        {
            for (int i = 0; i < _fields.Length; i++)
            {
                query += $", colunm_{i} BLOB ";
                query_init_data += $"colunm_{i},";
                fields_lst.Add(_fields[i]);
            }
            query += ");";
            query_init_data = query_init_data.Trim(',');
            query_init_data += ") VALUES (";
            using (SQLiteConnection conn = new SQLiteConnection(connection_string))
            {
                conn.Open();
                query_sandbox += $"\r\n{query}";
                SQLiteCommand cmd_init = new SQLiteCommand(query, conn);
                cmd_init.ExecuteNonQuery();

                for (int i = 0; i < fields_lst.Count; i++)
                {
                    query_init_data += $"@colunm_{i},";
                }
                query_init_data = query_init_data.Trim(',');
                query_init_data += ");";
                SQLiteCommand cmd_add = new SQLiteCommand(query_init_data, conn);
                for (int i = 0; i < fields_lst.Count; i++)
                {
                    cmd_add.Parameters.Add(new SQLiteParameter($"@colunm_{i}", fields_lst[i]));
                }
                query_sandbox += $"\r\n{query_init_data}";
                cmd_add.ExecuteNonQuery();
            }
        }
    }
}