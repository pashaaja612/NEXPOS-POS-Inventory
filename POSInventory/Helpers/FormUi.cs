using System;
using System.Drawing;
using System.Windows.Forms;

namespace POSInventory.Helpers
{
    public static class FormUi
    {
        public static Panel Header(Form form, string title)
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 68, BackColor = Theme.Surface, Padding = new Padding(16, 10, 16, 10) };
            var back = new Button { Text = "â† Kembali", Width = 112, Height = 38, Location = new Point(16, 15), BackColor = Theme.SurfaceAlt, ForeColor = Theme.Text, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand };
            back.FlatAppearance.BorderColor = Theme.Border;
            back.Click += (s, e) => form.Close();
            var label = new Label { Text = title, AutoSize = true, Location = new Point(145, 18), ForeColor = Theme.Text, Font = new Font("Segoe UI", 17, FontStyle.Bold) };
            header.Controls.Add(back); header.Controls.Add(label);
            return header;
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.EnableHeadersVisualStyles = false;
            grid.BackgroundColor = Theme.Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.GridColor = Theme.Border;
            grid.RowHeadersVisible = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
            grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            grid.ScrollBars = ScrollBars.Both;
            grid.ColumnHeadersHeight = 38;
            grid.RowTemplate.Height = 32;
            grid.DefaultCellStyle.BackColor = Theme.Surface;
            grid.DefaultCellStyle.ForeColor = Theme.Text;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 64, 115);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.SurfaceAlt;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Muted;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(27, 37, 53);
        }

        public static Button ActionButton(string text, Color color)
        {
            var b = new Button { Text = text, Height = 38, AutoSize = true, MinimumSize = new Size(110, 38), Padding = new Padding(12, 0, 12, 0), BackColor = color, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand, Margin = new Padding(5) };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }
}

