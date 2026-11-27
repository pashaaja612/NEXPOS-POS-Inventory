using System;
using System.Drawing;
using System.Windows.Forms;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    public class DashboardForm : Form
    {
        private readonly int userId;
        private readonly string fullName;
        private readonly string role;

        public DashboardForm(int id, string name, string roleName)
        {
            userId = id;
            fullName = name;
            role = roleName;
            Text = "NEXPOS - Dashboard";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 650);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            BuildDashboard();
        }

        private void BuildDashboard()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Theme.Sidebar, Padding = new Padding(30, 12, 30, 8) };
            header.Controls.Add(new Label { Text = "NEXPOS", Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = Color.White, Location = new Point(0, 5), AutoSize = true });
            header.Controls.Add(new Label { Text = "Selamat datang, " + fullName + " | Role: " + role, Font = new Font("Segoe UI", 10), ForeColor = Theme.Muted, Location = new Point(2, 54), AutoSize = true });

            var body = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background,
                Padding = new Padding(34, 24, 34, 24),
                ColumnCount = 1,
                RowCount = 3
            };
            body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, 230));
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var title = new Label
            {
                Text = "Dashboard",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 25, FontStyle.Bold),
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleLeft
            };
            body.Controls.Add(title, 0, 0);

            var menu = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 210,
                ColumnCount = 3,
                RowCount = 2,
                BackColor = Theme.Background,
                Margin = new Padding(0)
            };
            for (int i = 0; i < 3; i++) menu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
            menu.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            menu.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            int index = 0;
            AddMenu(menu, index++, "Master Produk", () => new ProductForm(userId, role));
            if (role == "Admin" || role == "Kasir")
            {
                AddMenu(menu, index++, "Penjualan", () => new SalesForm(userId));
                AddMenu(menu, index++, "Retur Penjualan", () => new ReturnForm(userId));
            }
            if (role == "Admin" || role == "Gudang")
            {
                AddMenu(menu, index++, "Pembelian", () => new PurchaseForm(userId));
                AddMenu(menu, index++, "Inventori", () => new InventoryForm());
            }
            if (role == "Admin") AddMenu(menu, index++, "Laporan", () => new ReportsForm());
            body.Controls.Add(menu, 0, 1);

            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
            var logout = new Button
            {
                Text = "Keluar",
                Size = new Size(190, 46),
                Location = new Point(0, 20),
                BackColor = Color.FromArgb(127, 29, 29),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };
            logout.FlatAppearance.BorderColor = Theme.Border;
            logout.Click += (s, e) => Close();
            footer.Controls.Add(logout);
            body.Controls.Add(footer, 0, 2);

            Controls.Add(body);
            Controls.Add(header);
        }

        private void AddMenu(TableLayoutPanel parent, int index, string text, Func<Form> createForm)
        {
            int row = index / 3;
            int col = index % 3;
            var button = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Margin = new Padding(0, 0, 18, 16),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderColor = Theme.Border;
            button.Click += (s, e) => { using (Form form = createForm()) form.ShowDialog(this); };
            parent.Controls.Add(button, col, row);
        }
    }
}
