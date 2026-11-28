using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
using POSInventory.BLL;
using POSInventory.DAL;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    internal static class OperationUi
    {
        public static void Style(DataGridView g) { FormUi.StyleGrid(g); }
        public static DataTable Query(string sql)
        {
            using (var con = DbConnectionFactory.Create())
            using (var da = new MySqlDataAdapter(sql, con))
            { var dt = new DataTable(); da.Fill(dt); return dt; }
        }
        public static Button BackButton(Form form)
        {
            var b = new Button { Text = "â† Kembali", Size = new Size(112, 36), Location = new Point(Math.Max(12, form.ClientSize.Width - 132), 18), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Theme.SurfaceAlt, ForeColor = Theme.Text, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            b.FlatAppearance.BorderColor = Theme.Border;
            b.Click += (s, e) => form.Close();
            return b;
        }
    }


public class SalesForm : Form
{
    private readonly int userId;
    private readonly SalesService service;
    private DataGridView grid;
    private TextBox qty, paid;
    private ComboBox product;

    public SalesForm(int id)
    {
        userId = id;
        service = new SalesService(new SalesRepository());

        Text = "NEXPOS - Penjualan";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1000, 680);
        MinimumSize = new Size(850, 580);
        BackColor = Theme.Background;

        Build();
        Controls.Add(OperationUi.BackButton(this));
        LoadProducts();
    }

    private void Build()
    {
        Controls.Add(new Label {
            Text = "Penjualan / Checkout",
            Location = new Point(28, 22),
            AutoSize = true,
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Theme.Text
        });

        Controls.Add(new Label {
            Text = "Produk",
            Location = new Point(30, 90),
            AutoSize = true,
            ForeColor = Theme.Muted
        });

        product = new ComboBox {
            Location = new Point(30, 115),
            Width = 600,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        Controls.Add(product);

        Controls.Add(new Label {
            Text = "Jumlah",
            Location = new Point(30, 165),
            AutoSize = true,
            ForeColor = Theme.Muted
        });

        qty = new TextBox {
            Location = new Point(30, 190),
            Width = 150,
            Text = "1"
        };
        Controls.Add(qty);

        Controls.Add(new Label {
            Text = "Uang diterima",
            Location = new Point(220, 165),
            AutoSize = true,
            ForeColor = Theme.Muted
        });

        paid = new TextBox {
            Location = new Point(220, 190),
            Width = 180,
            Text = "0"
        };
        Controls.Add(paid);

        var btn = new Button {
            Text = "Proses Transaksi",
            Location = new Point(430, 187),
            Size = new Size(180, 34),
            BackColor = Theme.Primary,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        btn.Click += Checkout;
        Controls.Add(btn);

        grid = new DataGridView {
            Location = new Point(30, 255),
            Size = new Size(800, 280),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                     AnchorStyles.Left | AnchorStyles.Right,
            ReadOnly = true,
            AllowUserToAddRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Theme.Surface,
            BorderStyle = BorderStyle.None
        };

        OperationUi.Style(grid);
        Controls.Add(grid);
    }

    private void LoadProducts()
    {
        try
        {
            DataTable dt = OperationUi.Query(
                @"SELECT product_id, product_code, product_name,
                         selling_price, stock_qty,
                         CONCAT(product_code, ' - ', product_name,
                         ' | Rp ', FORMAT(selling_price, 0),
                         ' | Stok ', stock_qty) AS label
                  FROM products
                  WHERE is_active = 1 AND stock_qty > 0
                  ORDER BY product_name");

            product.DataSource = dt;
            product.DisplayMember = "label";
            product.ValueMember = "product_id";

            grid.DataSource = OperationUi.Query(
                @"SELECT invoice_no, sale_date, total_amount,
                         payment_method, sale_status
                  FROM sales
                  ORDER BY sale_id DESC LIMIT 30");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Database");
        }
    }

    private void Checkout(object sender, EventArgs e)
    {
        int quantity;
        decimal cash;

        if (product.SelectedItem == null ||
            !Int32.TryParse(qty.Text, out quantity) ||
            !Decimal.TryParse(paid.Text, out cash))
        {
            MessageBox.Show("Periksa produk, jumlah, dan pembayaran.");
            return;
        }

        DataRowView selected = product.SelectedItem as DataRowView;

        if (selected == null)
            return;

        DataTable cart = new DataTable();
        cart.Columns.Add("product_id", typeof(int));
        cart.Columns.Add("product_code", typeof(string));
        cart.Columns.Add("product_name", typeof(string));
        cart.Columns.Add("quantity", typeof(int));
        cart.Columns.Add("unit_price", typeof(decimal));
        cart.Columns.Add("line_total", typeof(decimal));

        decimal price = Convert.ToDecimal(selected["selling_price"]);

        cart.Rows.Add(
            Convert.ToInt32(selected["product_id"]),
            Convert.ToString(selected["product_code"]),
            Convert.ToString(selected["product_name"]),
            quantity,
            price,
            price * quantity
        );

        try
        {
            string invoice = service.Checkout(userId, cash, cart);

            decimal total = price * quantity;

            MessageBox.Show(
                "Transaksi berhasil: " + invoice +
                "\nKembalian: Rp " + (cash - total).ToString("N0"),
                "NEXPOS",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );

            LoadProducts();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Transaksi gagal",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning
            );
        }
    }
}

    public class PurchaseForm : Form
    {
        private readonly int userId;
        private readonly PurchaseService service = new PurchaseService();
        private ComboBox supplier, product;
        private TextBox qty, cost;
        private DataGridView grid;
        private Label totalLabel;
        private DataTable cart;

        public PurchaseForm(int id)
        {
            userId = id;
            Text = "NEXPOS - Pembelian";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(920, 680);
            MinimumSize = new Size(850, 620);
            BackColor = Theme.Background;

            cart = new DataTable();
            cart.Columns.Add("product_id", typeof(int));
            cart.Columns.Add("product_name", typeof(string));
            cart.Columns.Add("quantity", typeof(int));
            cart.Columns.Add("unit_cost", typeof(decimal));
            cart.Columns.Add("line_total", typeof(decimal));

            Build();
            Controls.Add(OperationUi.BackButton(this));
            LoadData();
        }

        private void Build()
        {
            Controls.Add(new Label {
                Text = "Pembelian & Penerimaan Barang",
                Location = new Point(28, 24),
                AutoSize = true,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Theme.Text
            });

            supplier = AddCombo("Supplier", 80, 400);
            product = AddCombo("Produk", 145, 400);

            qty = AddText("Jumlah diterima", 145, 460, 100, "1");
            cost = AddText("Harga beli per unit", 145, 580, 150, "0");

            var addButton = new Button {
                Text = "Tambah",
                Location = new Point(750, 170),
                Size = new Size(110, 32),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            addButton.Click += AddItem;
            Controls.Add(addButton);

            grid = new DataGridView {
                Location = new Point(30, 230),
                Size = new Size(830, 260),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                DataSource = cart
            };
            grid.Columns["product_id"].Visible = false;
            grid.Columns["product_name"].HeaderText = "Nama Produk";
            grid.Columns["quantity"].HeaderText = "Jumlah";
            grid.Columns["unit_cost"].HeaderText = "Harga Satuan";
            grid.Columns["line_total"].HeaderText = "Subtotal";
            Controls.Add(grid);

            totalLabel = new Label {
                Text = "Total: Rp0",
                Location = new Point(30, 510),
                AutoSize = true,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Theme.Text
            };
            Controls.Add(totalLabel);

            var removeButton = new Button {
                Text = "Hapus Item",
                Location = new Point(550, 510),
                Size = new Size(130, 38),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            removeButton.Click += RemoveItem;
            Controls.Add(removeButton);

            var saveButton = new Button {
                Text = "Simpan & Terima",
                Location = new Point(695, 510),
                Size = new Size(165, 38),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            saveButton.Click += Save;
            Controls.Add(saveButton);
        }

        private ComboBox AddCombo(string label, int y, int width)
        {
            Controls.Add(new Label {
                Text = label,
                Location = new Point(30, y),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            var combo = new ComboBox {
                Location = new Point(30, y + 25),
                Width = width,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            Controls.Add(combo);
            return combo;
        }

        private TextBox AddText(string label, int y, int x, int width, string value)
        {
            Controls.Add(new Label {
                Text = label,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            var box = new TextBox {
                Location = new Point(x, y + 25),
                Width = width,
                Text = value
            };
            Controls.Add(box);
            return box;
        }

        private void LoadData()
        {
            try
            {
                supplier.DataSource = service.GetSuppliers();
                supplier.DisplayMember = "supplier_name";
                supplier.ValueMember = "supplier_id";

                product.DataSource = service.GetProducts();
                product.DisplayMember = "product_name";
                product.ValueMember = "product_id";

                product.SelectedIndexChanged += ProductChanged;
                ProductChanged(null, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gagal memuat data");
            }
        }

        private void ProductChanged(object sender, EventArgs e)
        {
            var selected = product.SelectedItem as DataRowView;
            if (selected != null)
                cost.Text = Convert.ToDecimal(selected["purchase_price"]).ToString("0.##");
        }

        private void AddItem(object sender, EventArgs e)
        {
            int quantity;
            decimal unitCost;

            if (product.SelectedValue == null ||
                !Int32.TryParse(qty.Text, out quantity) ||
                !Decimal.TryParse(cost.Text, out unitCost) ||
                quantity <= 0 || unitCost < 0)
            {
                MessageBox.Show("Produk, jumlah, atau harga beli tidak valid.");
                return;
            }

            int productId = Convert.ToInt32(product.SelectedValue);

            foreach (DataRow row in cart.Rows)
            {
                if (Convert.ToInt32(row["product_id"]) == productId)
                {
                    MessageBox.Show("Produk tersebut sudah ada di keranjang.");
                    return;
                }
            }

            var selected = product.SelectedItem as DataRowView;
            string productName = Convert.ToString(selected["product_name"]);

            cart.Rows.Add(
                productId,
                productName,
                quantity,
                unitCost,
                quantity * unitCost
            );

            UpdateTotal();
            qty.Text = "1";
        }

        private void RemoveItem(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null || grid.CurrentRow.IsNewRow)
            {
                MessageBox.Show("Pilih item yang ingin dihapus.");
                return;
            }

            int index = grid.CurrentRow.Index;
            if (index >= 0 && index < cart.Rows.Count)
                cart.Rows.RemoveAt(index);

            UpdateTotal();
        }

        private void UpdateTotal()
        {
            decimal total = 0m;

            foreach (DataRow row in cart.Rows)
                total += Convert.ToDecimal(row["line_total"]);

            totalLabel.Text = "Total: " + total.ToString("C0");
        }

        private void Save(object sender, EventArgs e)
        {
            if (supplier.SelectedValue == null)
            {
                MessageBox.Show("Supplier belum dipilih.");
                return;
            }

            string result;

            try
            {
                result = service.ReceivePurchase(
                    userId,
                    Convert.ToInt32(supplier.SelectedValue),
                    cart
                );

                if (result != "Pembelian berhasil dicatat dan stok diperbarui.")
                {
                    MessageBox.Show(result, "Validasi Pembelian");
                    return;
                }

                MessageBox.Show(result, "Pembelian Berhasil");
                cart.Rows.Clear();
                UpdateTotal();
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Pembelian Gagal");
            }
        }
    }
    public class ReturnForm : Form
    {
        private readonly int userId;
        private readonly ReturnService service;
        private TextBox invoice, qty;
        private DataGridView grid;

        public ReturnForm(int id)
        {
            userId = id;
            service = new ReturnService();
            Text = "NEXPOS - Retur";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1000, 650);
            MinimumSize = new Size(850, 560);
            BackColor = Theme.Background;
            Build();
            Controls.Add(OperationUi.BackButton(this));
        }

        private void Build()
        {
            Controls.Add(new Label { Text = "Retur Penjualan", Location = new Point(25, 20), AutoSize = true, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Theme.Text });

            invoice = new TextBox { Location = new Point(25, 80), Width = 300 };
            Controls.Add(invoice);

            var find = new Button { Text = "Cari Invoice", Location = new Point(340, 78), Size = new Size(120, 30), BackColor = Theme.Primary, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            find.Click += Find;
            Controls.Add(find);

            grid = new DataGridView { Location = new Point(25, 130), Size = new Size(870, 270), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, ReadOnly = true, AllowUserToAddRows = false, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Theme.Surface, BorderStyle = BorderStyle.None };
            OperationUi.Style(grid);
            Controls.Add(grid);

            qty = new TextBox { Location = new Point(25, 435), Width = 100, Text = "1" };
            Controls.Add(qty);

            var ret = new Button { Text = "Proses Retur", Location = new Point(150, 433), Size = new Size(130, 32), BackColor = Theme.Primary, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            ret.Click += Process;
            Controls.Add(ret);
        }

        private void Find(object sender, EventArgs e)
        {
            try
            {
                grid.DataSource = service.FindSale(invoice.Text);

                if (grid.Rows.Count == 0)
                    MessageBox.Show("Invoice tidak ditemukan atau tidak dapat diretur.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Pencarian gagal");
            }
        }

        private void Process(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null)
            {
                MessageBox.Show("Pilih barang yang akan diretur.");
                return;
            }

            int quantity;
            if (!Int32.TryParse(qty.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Jumlah retur tidak valid.");
                return;
            }

            try
            {
                long saleId = Convert.ToInt64(grid.CurrentRow.Cells["sale_id"].Value);
                int productId = Convert.ToInt32(grid.CurrentRow.Cells["product_id"].Value);

                string result = service.ReturnItem(userId, saleId, productId, quantity);

                if (result == "Retur berhasil dicatat dan stok diperbarui.")
                {
                    MessageBox.Show(result);
                    Find(null, EventArgs.Empty);
                }
                else
                {
                    MessageBox.Show(result, "Retur gagal");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Retur gagal");
            }
        }
    }
    public class InventoryForm : Form
    {
        public InventoryForm()
        {
            Text = "NEXPOS - Inventori";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 600);
            BackColor = Theme.Background;

            var header = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Theme.Surface, Padding = new Padding(26, 0, 20, 0) };
            var title = new Label { Text = "Ringkasan Stok & Kartu Stok", Dock = DockStyle.Left, Width = 430, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Theme.Text };
            header.Controls.Add(title);
            header.Controls.Add(OperationUi.BackButton(this));

            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
                ColumnHeadersHeight = 42,
                RowTemplate = { Height = 36 },
                BackgroundColor = Theme.Surface,
                BorderStyle = BorderStyle.None
            };
            OperationUi.Style(grid);
            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 22, 26, 24), BackColor = Theme.Background };
            content.Controls.Add(grid);

            Controls.Add(content);
            Controls.Add(header);
            try
            {
                grid.DataSource = OperationUi.Query("SELECT p.product_code,p.product_name,c.category_name,p.stock_qty,p.min_stock,CASE WHEN p.stock_qty<=p.min_stock THEN 'LOW STOCK' ELSE 'AVAILABLE' END AS status FROM products p JOIN categories c ON c.category_id=p.category_id WHERE p.is_active=1 ORDER BY p.product_name");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Database"); }
        }
    }

    public class ReportsForm : Form
    {
        private readonly POSInventory.BLL.ReportsService service =
            new POSInventory.BLL.ReportsService(new POSInventory.DAL.InventoryRepository());

        private DataGridView grid;
        private DateTimePicker startDate;
        private DateTimePicker endDate;
        private Label lblTransactions;
        private Label lblRevenue;

        public ReportsForm()
        {
            Text = "NEXPOS - Laporan";
            WindowState = FormWindowState.Maximized;
            BackColor = Theme.Background;

            Build();
            LoadReport();
            Controls.Add(OperationUi.BackButton(this));
        }

        private void Build()
        {
            Controls.Add(new Label {
                Text = "Laporan Penjualan",
                Location = new Point(25, 18),
                AutoSize = true,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Theme.Text
            });

            Controls.Add(new Label {
                Text = "Dari tanggal",
                Location = new Point(25, 75),
                AutoSize = true,
                ForeColor = Theme.Text
            });

            startDate = new DateTimePicker {
                Location = new Point(110, 70),
                Width = 150,
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(-30)
            };
            Controls.Add(startDate);

            Controls.Add(new Label {
                Text = "Sampai",
                Location = new Point(275, 75),
                AutoSize = true,
                ForeColor = Theme.Text
            });

            endDate = new DateTimePicker {
                Location = new Point(330, 70),
                Width = 150,
                Format = DateTimePickerFormat.Short
            };
            Controls.Add(endDate);

            var filter = new Button {
                Text = "Tampilkan",
                Location = new Point(495, 68),
                Size = new Size(110, 34),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            filter.Click += (s, e) => LoadReport();
            Controls.Add(filter);

            lblTransactions = new Label {
                Location = new Point(25, 120),
                Size = new Size(300, 45),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Theme.Text
            };
            Controls.Add(lblTransactions);

            lblRevenue = new Label {
                Location = new Point(340, 120),
                Size = new Size(350, 45),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Theme.Text
            };
            Controls.Add(lblRevenue);

            var export = new Button {
                Text = "Ekspor CSV",
                Location = new Point(25, 180),
                Size = new Size(120, 34),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            export.Click += Export;
            Controls.Add(export);

            grid = new DataGridView {
                Location = new Point(25, 230),
                Size = new Size(1100, 430),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.Surface,
                BorderStyle = BorderStyle.None
            };

            OperationUi.Style(grid);
            Controls.Add(grid);
        }

        private void LoadReport()
        {
            try
            {
                DataTable report = service.GetSalesReport(
                    startDate.Value.Date, endDate.Value.Date);

                DataTable summary = service.GetSalesSummary(
                    startDate.Value.Date, endDate.Value.Date);

                grid.DataSource = report;

                if (summary.Rows.Count > 0)
                {
                    lblTransactions.Text = "Jumlah Transaksi: " +
                        Convert.ToString(summary.Rows[0]["jumlah_transaksi"]);

                    decimal revenue = Convert.ToDecimal(
                        summary.Rows[0]["total_penjualan"]);

                    lblRevenue.Text = "Total Penjualan: Rp " +
                        revenue.ToString("N0");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Laporan",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Export(object sender, EventArgs e)
        {
            if (grid.DataSource == null ||
                ((DataTable)grid.DataSource).Rows.Count == 0)
            {
                MessageBox.Show("Tidak ada data untuk diekspor.");
                return;
            }

            using (var dialog = new SaveFileDialog {
                Filter = "CSV (*.csv)|*.csv",
                FileName = "laporan_penjualan.csv"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK)
                    return;

                DataTable dt = (DataTable)grid.DataSource;

                using (var writer = new System.IO.StreamWriter(
                    dialog.FileName, false, System.Text.Encoding.UTF8))
                {
                    for (int c = 0; c < dt.Columns.Count; c++)
                    {
                        if (c > 0) writer.Write(";");
                        writer.Write("\"" +
                            dt.Columns[c].ColumnName.Replace("\"", "\"\"") + "\"");
                    }
                    writer.WriteLine();

                    foreach (DataRow row in dt.Rows)
                    {
                        for (int c = 0; c < dt.Columns.Count; c++)
                        {
                            if (c > 0) writer.Write(";");
                            writer.Write("\"" +
                                Convert.ToString(row[c]).Replace("\"", "\"\"") + "\"");
                        }
                        writer.WriteLine();
                    }
                }

                MessageBox.Show("Laporan berhasil diekspor.");
            }
        }
    }
}
