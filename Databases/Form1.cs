using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.IO;       
using System.Data;            
using System.Collections.Generic;
using System.Data.SQLite;
using Microsoft.VisualBasic.FileIO;

namespace Databases
{
    public partial class Form1 : Form
    {
        private string rtbPlaceholder = "Example:\nName TEXT\nDate TEXT\nScore INTEGER";
        private string currentDbPath = "";
        private SQLiteDataAdapter adapter;
        private DataTable dataTable;
        private SQLiteConnection connection;

        public Form1()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Text = "Database Builder";
    

        }

        private void Form1_Load(object sender, EventArgs e)
        {
            rtbColumns.Text = rtbPlaceholder;
            rtbColumns.ForeColor = Color.Gray;
            rtbColumns.Enter += rtbColumns_Enter;
            rtbColumns.Leave += rtbColumns_Leave;
            txtSearch.TextChanged += txtSearch_TextChanged;
            cmbColumns.DropDownStyle = ComboBoxStyle.DropDownList;

            dataGridView1.DefaultCellStyle.Font = new Font("Microsoft YaHei", 12, FontStyle.Regular);

            Panel panelToolbar = new Panel();
            panelToolbar.Dock = DockStyle.Top;
            panelToolbar.Width = 500;
            panelToolbar.Height = 40;
            panel2.Controls.Add(panelToolbar);

            Button btnDeleteRow = new Button();
            btnDeleteRow.Text = "Delete Row";
            btnDeleteRow.Width = 140;
            btnDeleteRow.Height = 30;
            btnDeleteRow.Left = Left - 70;
            btnDeleteRow.Top = Top - 32;
            btnDeleteRow.Font = new Font(btnDeleteRow.Font.FontFamily, 12, FontStyle.Regular);
            btnDeleteRow.FlatStyle = FlatStyle.Flat;
            btnDeleteRow.BackColor = Color.Gainsboro;
            btnDeleteRow.Click += BtnDeleteRow_Click;

            Button btnDuplicateRow = new Button();
            btnDuplicateRow.Text = "Duplicate Row";
            btnDuplicateRow.Width = 140;
            btnDuplicateRow.Height = 30;
            btnDuplicateRow.Top = Top - 32;
            btnDuplicateRow.Left = btnDeleteRow.Right + 10;
            btnDuplicateRow.Font = new Font(btnDuplicateRow.Font.FontFamily, 12, FontStyle.Regular);
            btnDuplicateRow.FlatStyle = FlatStyle.Flat;
            btnDuplicateRow.BackColor = Color.Gainsboro;
            btnDuplicateRow.Click += BtnDuplicateRow_Click;


            ContextMenuStrip contextMenu = new ContextMenuStrip();

            contextMenu.Items.Add("Delete Row", null, (s, _) =>
            {
                if (dataGridView1.CurrentRow != null && !dataGridView1.CurrentRow.IsNewRow)
                    dataGridView1.Rows.RemoveAt(dataGridView1.CurrentRow.Index);
            });

            contextMenu.Items.Add("Duplicate Row", null, (s, _) =>
            {
                if (dataGridView1.CurrentRow != null && !dataGridView1.CurrentRow.IsNewRow)
                {
                    var clone = ((DataRowView)dataGridView1.CurrentRow.DataBoundItem).Row.ItemArray;
                    var newRow = dataTable.NewRow();
                    newRow.ItemArray = clone;
                    if (dataTable.Columns.Contains("ID"))
                        newRow["ID"] = DBNull.Value;
                    dataTable.Rows.Add(newRow);
                }
            });

            dataGridView1.ContextMenuStrip = contextMenu;

            
            dataGridView1.MouseDown += (s, eArgs) =>
            {
                if (eArgs.Button == MouseButtons.Right)
                {
                    var hit = dataGridView1.HitTest(eArgs.X, eArgs.Y);
                    if (hit.RowIndex >= 0)
                    {
                        dataGridView1.ClearSelection();
                        dataGridView1.Rows[hit.RowIndex].Selected = true;
                        dataGridView1.CurrentCell = dataGridView1.Rows[hit.RowIndex].Cells[0];
                    }
                }
            };

           
            panelToolbar.Controls.Add(btnDeleteRow);
            panelToolbar.Controls.Add(btnDuplicateRow);
           
        }
        private void BtnDeleteRow_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow != null && !dataGridView1.CurrentRow.IsNewRow)
                dataGridView1.Rows.RemoveAt(dataGridView1.CurrentRow.Index);
        }

        private void btnCreateDB_Click(object sender, EventArgs e)
        {
            panelcreatedb.Visible = true;
            panelcreatedb.BringToFront();
        }

        private void rtbColumns_Enter(object sender, EventArgs e)
        {
            if (rtbColumns.Text == rtbPlaceholder)
            {
                rtbColumns.Text = "";
                rtbColumns.ForeColor = Color.Black;
            }
        }
        private void BtnDuplicateRow_Click(object sender, EventArgs e)
        {
            if (dataGridView1.CurrentRow != null && !dataGridView1.CurrentRow.IsNewRow)
            {
                var clone = ((DataRowView)dataGridView1.CurrentRow.DataBoundItem).Row.ItemArray;
                var newRow = dataTable.NewRow();
                newRow.ItemArray = clone;
                if (dataTable.Columns.Contains("ID"))
                    newRow["ID"] = DBNull.Value;
                dataTable.Rows.Add(newRow);
            }
        }

        private void rtbColumns_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(rtbColumns.Text))
            {
                rtbColumns.Text = rtbPlaceholder;
                rtbColumns.ForeColor = Color.Gray;
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            txtDBName.Text = "";
            txtTableName.Text = "";
            rtbColumns.Text = rtbPlaceholder;
            rtbColumns.ForeColor = Color.Gray;
            panelcreatedb.Visible = false;

        }

        private void btnOpenDB_Click(object sender, EventArgs e)
        {
            panel2.Visible = true;
            panel2.BringToFront();
            string folderPath = Path.Combine(Application.StartupPath, "Databases");

            if (!Directory.Exists(folderPath))
            {
                MessageBox.Show("Databases folder not found.");
                return;
            }

            OpenFileDialog ofd = new OpenFileDialog();
            ofd.InitialDirectory = folderPath;
            ofd.Filter = "SQLite Databases (*.db)|*.db";
            ofd.Title = "Select a Database";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                string selectedDbPath = ofd.FileName;
                LoadTables(selectedDbPath);
            }
        }
        private void LoadTables(string dbPath)
        {
            currentDbPath = dbPath;
            connection = new SQLiteConnection("Data Source=" + currentDbPath + ";Version=3;");
            connection.Open();

            using (var conn = new System.Data.SQLite.SQLiteConnection("Data Source=" + dbPath + ";Version=3;"))
            {
                conn.Open();

                
                var tableNames = new List<string>();
                using (var cmd = new System.Data.SQLite.SQLiteCommand("SELECT name FROM sqlite_master WHERE type='table'", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        tableNames.Add(reader.GetString(0));
                    }
                }

                if (tableNames.Count == 0)
                {
                    MessageBox.Show("No tables found in this database.");
                    return;
                }
                LoadTableData(tableNames[0]);
            }
        }


        private void LoadTableData(string tableName)
        {
            adapter = new SQLiteDataAdapter("SELECT * FROM " + tableName, connection);
            var builder = new SQLiteCommandBuilder(adapter);

            dataTable = new DataTable();
            adapter.Fill(dataTable);

            dataGridView1.DataSource = dataTable;

            dataGridView1.AllowUserToAddRows = true;
            dataGridView1.AllowUserToDeleteRows = true;
            dataGridView1.ReadOnly = false;
            cmbColumns.Items.Clear();
            foreach (DataColumn col in dataTable.Columns)
            {
                cmbColumns.Items.Add(col.ColumnName);
            }
            if (cmbColumns.Items.Count > 0)
            {
                cmbColumns.SelectedIndex = 0; 
            }
        }

        private void btnCreate_Click(object sender, EventArgs e)
        {
            string dbName = txtDBName.Text.Trim();
            string tableName = txtTableName.Text.Trim();
            string columnsRaw = rtbColumns.Text.Trim();

            string placeholder = "Example:\nName TEXT\nDate TEXT\nScore INTEGER";
            if (columnsRaw == placeholder)
            {
                MessageBox.Show("Please enter valid column definitions.");
                return;
            }

            if (string.IsNullOrEmpty(dbName) || string.IsNullOrEmpty(tableName) || string.IsNullOrEmpty(columnsRaw))
            {
                MessageBox.Show("All fields are required.");
                return;
            }

            string folderPath = Path.Combine(Application.StartupPath, "Databases");
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string dbFilePath = Path.Combine(folderPath, dbName + ".db");
            if (File.Exists(dbFilePath))
            {
                MessageBox.Show("A database with this name already exists.");
                return;
            }

            try
            {
                SQLiteConnection.CreateFile(dbFilePath);

                using (var conn = new SQLiteConnection("Data Source=" + dbFilePath + ";Version=3;"))
                {
                    conn.Open();

                   
                    string formattedColumns = columnsRaw.Replace("\r\n", ", ").Replace("\n", ", ");

                   
                    if (chkAddIdPK.Checked)
                    {
                        formattedColumns = "ID INTEGER PRIMARY KEY, " + formattedColumns;
                    }

                    string sql = "CREATE TABLE " + tableName + " (" + formattedColumns + ")";

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.ExecuteNonQuery();
                    }

                    MessageBox.Show("Database and table created successfully!");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error creating database: " + ex.Message);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (connection != null)
            {
                connection.Close();
                connection.Dispose();
                connection = null;
            }

            
            if (adapter != null)
            {
                adapter.Dispose();
                adapter = null;
            }

           
            if (dataGridView1.DataSource != null)
            {
                dataGridView1.DataSource = null;
            }

           
            currentDbPath = "";

            
            panel2.Visible = false;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (adapter != null && dataTable != null)
            {
                try
                {
                    adapter.Update(dataTable);
                    MessageBox.Show("Changes saved to database.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error saving: " + ex.Message);
                }
            }
        }

        public void txtSearch_TextChanged(object sender, EventArgs e)
        {
            if (dataTable == null || cmbColumns.SelectedItem == null)
                return;

            string filterColumn = cmbColumns.SelectedItem.ToString();
            string filterText = txtSearch.Text.Replace("'", "''");

            if (string.IsNullOrWhiteSpace(filterText))
            {
                dataTable.DefaultView.RowFilter = "";
                return;
            }

            var colType = dataTable.Columns[filterColumn].DataType;

            if (colType == typeof(string))
            {
                dataTable.DefaultView.RowFilter = string.Format("{0} LIKE '%{1}%'", filterColumn, filterText);
            }
            else if (colType == typeof(int) || colType == typeof(long) || colType == typeof(double) || colType == typeof(float) || colType == typeof(decimal))
            {
                long val;  
                if (long.TryParse(filterText, out val))
                {
                    dataTable.DefaultView.RowFilter = string.Format("{0} = {1}", filterColumn, val);
                }
                else
                {
                    dataTable.DefaultView.RowFilter = "1=0"; // no rows
                }
            }
            else
            {
                dataTable.DefaultView.RowFilter = "";
            }
        }

        private void rectangleShape2_Click(object sender, EventArgs e)
        {

        }

        private void label2_MouseClick(object sender, MouseEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start("https://github.com/jafar1011");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to open link: " + ex.Message);
            }
        }

        private void label2_MouseHover(object sender, EventArgs e)
        {
          
        }

        private void label2_MouseEnter(object sender, EventArgs e)
        {
            label2.ForeColor = SystemColors.ActiveCaption;
        }

        private void label2_MouseLeave(object sender, EventArgs e)
        {
            label2.ForeColor = SystemColors.ButtonHighlight;
        }

        private void button3_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to delete a database?",
                                 "Warning",
                                 MessageBoxButtons.YesNo,
                                 MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                string folderPath = Path.Combine(Application.StartupPath, "Databases");
                if (!Directory.Exists(folderPath))
                {
                    MessageBox.Show("Databases folder not found.");
                    return;
                }

                OpenFileDialog ofd = new OpenFileDialog();
                ofd.InitialDirectory = folderPath;
                ofd.Filter = "SQLite Databases (*.db)|*.db";
                ofd.Title = "Select a Database to Delete";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                      
                        FileSystem.DeleteFile(ofd.FileName,
                            UIOption.OnlyErrorDialogs,
                            RecycleOption.SendToRecycleBin);

                        MessageBox.Show("Database Deleted.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Failed to delete database: " + ex.Message);
                    }
                }
            }
        }
    }
}
