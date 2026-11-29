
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
        public static void Style(DataGridView g)
        {
            FormUi.StyleGrid(g);
        }

        public static DataTable Query(string sql)
        {
            using (var con = DbConnectionFactory.Create())
            using (var da = new MySqlDataAdapter(sql, con))
            {
                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static Button BackButton(Form form)
        {
            var b = new Button
            {
                Text = "â† Kembali",
                Size = new Size(112, 36),
                Location = new Point(
                    Math.Max(12, form.ClientSize.Width - 132), 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Theme.SurfaceAlt,
                ForeColor = Theme.Text,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            b.FlatAppearance.BorderColor = Theme.Border;
            b.Click += (s, e) => form.Close();

            return b;
        }
    }

    public class SalesForm : Form
    {
        private readonly int userId;
        private readonly SalesService service;
        private DataGridView grid, historyGrid;
        private TextBox qty, paid;
        private ComboBox product;
        private Label totalLabel;
        private DataTable cart;

        public SalesForm(int id)
        {
            userId = id;
            service = new SalesService(new SalesRepository());

            Text = "NEXPOS - Penjualan";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1100, 780);
            MinimumSize = new Size(900, 650);
            BackColor = Theme.Background;

            InitializeCart();
            Build();
            Controls.Add(OperationUi.BackButton(this));
            LoadProducts();
        }

        private void InitializeCart()
        {
            cart = new DataTable();
            cart.Columns.Add("product_id", typeof(int));
            cart.Columns.Add("product_code", typeof(string));
            cart.Columns.Add("product_name", typeof(string));
            cart.Columns.Add("quantity", typeof(int));
            cart.Columns.Add("unit_price", typeof(decimal));
            cart.Columns.Add("line_total", typeof(decimal));
        }

        private void Build()
        {
            Controls.Add(new Label
            {
                Text = "Penjualan / Checkout",
                Location = new Point(28, 22),
                AutoSize = true,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Theme.Text
            });

            Controls.Add(new Label
            {
                Text = "Pilih Produk",
                Location = new Point(30, 85),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            product = new ComboBox
            {
                Location = new Point(30, 110),
                Width = 570,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            Controls.Add(product);

            Controls.Add(new Label
            {
                Text = "Jumlah",
                Location = new Point(625, 85),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            qty = new TextBox
            {
                Location = new Point(625, 110),
                Width = 100,
                Text = "1"
            };
            Controls.Add(qty);

            var addButton = new Button
            {
                Text = "Tambah ke Keranjang",
                Location = new Point(750, 108),
                Size = new Size(190, 34),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            addButton.Click += AddToCart;
            Controls.Add(addButton);

            Controls.Add(new Label
            {
                Text = "Keranjang Belanja",
                Location = new Point(30, 165),
                AutoSize = true,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Theme.Text
            });

            grid = new DataGridView
            {
                Location = new Point(30, 195),
                Size = new Size(1000, 230),
                Anchor = AnchorStyles.Top | AnchorStyles.Left |
                         AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.Surface,
                BorderStyle = BorderStyle.None
            };

            OperationUi.Style(grid);
            grid.DataSource = cart;

            grid.Columns["product_id"].Visible = false;
            grid.Columns["product_code"].HeaderText = "Kode Produk";
            grid.Columns["product_name"].HeaderText = "Nama Produk";
            grid.Columns["quantity"].HeaderText = "Jumlah";
            grid.Columns["unit_price"].HeaderText = "Harga Satuan";
            grid.Columns["line_total"].HeaderText = "Subtotal";
            grid.Columns["unit_price"].DefaultCellStyle.Format = "N0";
            grid.Columns["line_total"].DefaultCellStyle.Format = "N0";

            Controls.Add(grid);

            var removeButton = new Button
            {
                Text = "Hapus Item",
                Location = new Point(30, 440),
                Size = new Size(130, 34),
                BackColor = Theme.SurfaceAlt,
                ForeColor = Theme.Text,
                FlatStyle = FlatStyle.Flat
            };
            removeButton.Click += RemoveFromCart;
            Controls.Add(removeButton);

            totalLabel = new Label
            {
                Text = "Total: Rp 0",
                Location = new Point(700, 440),
                AutoSize = true,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                ForeColor = Theme.Text
            };
            Controls.Add(totalLabel);

            Controls.Add(new Label
            {
                Text = "Uang Diterima",
                Location = new Point(30, 495),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            paid = new TextBox
            {
                Location = new Point(30, 520),
                Width = 220,
                Text = "0"
            };
            Controls.Add(paid);

            var checkoutButton = new Button
            {
                Text = "Proses Transaksi",
                Location = new Point(280, 517),
                Size = new Size(190, 36),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            checkoutButton.Click += Checkout;
            Controls.Add(checkoutButton);

            Controls.Add(new Label
            {
                Text = "Riwayat Transaksi Terakhir",
                Location = new Point(30, 580),
                AutoSize = true,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Theme.Text
            });

            historyGrid = new DataGridView
            {
                Location = new Point(30, 610),
                Size = new Size(1000, 100),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.Surface,
                BorderStyle = BorderStyle.None
            };

            OperationUi.Style(historyGrid);
            Controls.Add(historyGrid);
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

                historyGrid.DataSource = OperationUi.Query(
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

        private void AddToCart(object sender, EventArgs e)
        {
            int quantity;

            if (product.SelectedItem == null)
            {
                MessageBox.Show("Pilih produk terlebih dahulu.");
                return;
            }

            if (!Int32.TryParse(qty.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Jumlah harus lebih dari 0.");
                return;
            }

            DataRowView selected = product.SelectedItem as DataRowView;
            if (selected == null) return;

            int id = Convert.ToInt32(selected["product_id"]);
            int stock = Convert.ToInt32(selected["stock_qty"]);
            decimal price = Convert.ToDecimal(selected["selling_price"]);

            DataRow existing = null;

            foreach (DataRow row in cart.Rows)
            {
                if (Convert.ToInt32(row["product_id"]) == id)
                {
                    existing = row;
                    break;
                }
            }

            int oldQuantity = existing == null
                ? 0 : Convert.ToInt32(existing["quantity"]);

            if (oldQuantity + quantity > stock)
            {
                MessageBox.Show("Jumlah melebihi stok tersedia.");
                return;
            }

            if (existing == null)
            {
                cart.Rows.Add(
                    id,
                    Convert.ToString(selected["product_code"]),
                    Convert.ToString(selected["product_name"]),
                    quantity,
                    price,
                    price * quantity);
            }
            else
            {
                int newQuantity = oldQuantity + quantity;
                existing["quantity"] = newQuantity;
                existing["line_total"] = price * newQuantity;
            }

            qty.Text = "1";
            UpdateTotal();
        }

        private void RemoveFromCart(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null ||
                grid.CurrentRow.Index < 0 ||
                grid.CurrentRow.Index >= cart.Rows.Count)
            {
                MessageBox.Show("Pilih item yang ingin dihapus.");
                return;
            }

            cart.Rows.RemoveAt(grid.CurrentRow.Index);
            UpdateTotal();
        }

        private decimal GetTotal()
        {
            decimal total = 0;

            foreach (DataRow row in cart.Rows)
                total += Convert.ToDecimal(row["line_total"]);

            return total;
        }

        private void UpdateTotal()
        {
            totalLabel.Text = "Total: Rp " + GetTotal().ToString("N0");
        }

        private void Checkout(object sender, EventArgs e)
        {
            if (cart.Rows.Count == 0)
            {
                MessageBox.Show("Keranjang masih kosong.");
                return;
            }

            decimal cash;

            if (!Decimal.TryParse(paid.Text, out cash))
            {
                MessageBox.Show("Nominal pembayaran tidak valid.");
                return;
            }

            decimal total = GetTotal();

            if (cash < total)
            {
                MessageBox.Show("Uang pembayaran belum mencukupi.");
                return;
            }

            if (MessageBox.Show(
                "Total: Rp " + total.ToString("N0") +
                "\nUang diterima: Rp " + cash.ToString("N0") +
                "\nLanjutkan transaksi?",
                "Konfirmasi",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                string invoice = service.Checkout(userId, cash, cart);
                decimal change = cash - total;

                MessageBox.Show(
                    "Transaksi berhasil!\nInvoice: " + invoice +
                    "\nTotal: Rp " + total.ToString("N0") +
                    "\nKembalian: Rp " + change.ToString("N0"),
                    "NEXPOS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                cart.Clear();
                paid.Text = "0";
                UpdateTotal();
                LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Transaksi gagal:\n" + ex.Message,
                    "NEXPOS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                LoadProducts();
            }
        }
    }
    public class PurchaseForm : Form
    {
        private readonly int userId;
        private readonly PurchaseService service =
            new PurchaseService();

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
            Controls.Add(new Label
            {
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

            var addButton = new Button
            {
                Text = "Tambah",
                Location = new Point(750, 170),
                Size = new Size(110, 32),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            addButton.Click += AddItem;
            Controls.Add(addButton);

            // Membuat DataGridView tanpa AutoGenerateColumns.
            // Tujuannya agar kolom tersedia sebelum diakses.

            grid = new DataGridView
            {
                Location = new Point(30, 230),
                Size = new Size(830, 260),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode =
                    DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White
            };

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "product_id",
                DataPropertyName = "product_id",
                Visible = false
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "product_name",
                DataPropertyName = "product_name",
                HeaderText = "Nama Produk"
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "quantity",
                DataPropertyName = "quantity",
                HeaderText = "Jumlah"
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "unit_cost",
                DataPropertyName = "unit_cost",
                HeaderText = "Harga Satuan"
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "line_total",
                DataPropertyName = "line_total",
                HeaderText = "Subtotal"
            });

            grid.DataSource = cart;

            Controls.Add(grid);

            totalLabel = new Label
            {
                Text = "Total: Rp0",
                Location = new Point(30, 510),
                AutoSize = true,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Theme.Text
            };
            Controls.Add(totalLabel);

            var removeButton = new Button
            {
                Text = "Hapus Item",
                Location = new Point(550, 510),
                Size = new Size(130, 38),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            removeButton.Click += RemoveItem;
            Controls.Add(removeButton);

            var saveButton = new Button
            {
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
            Controls.Add(new Label
            {
                Text = label,
                Location = new Point(30, y),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            var combo = new ComboBox
            {
                Location = new Point(30, y + 25),
                Width = width,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            Controls.Add(combo);
            return combo;
        }

        private TextBox AddText(
            string label, int y, int x, int width, string value)
        {
            Controls.Add(new Label
            {
                Text = label,
                Location = new Point(x, y),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            var box = new TextBox
            {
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
            {
                cost.Text =
                    Convert.ToDecimal(selected["purchase_price"])
                    .ToString("0.##");
            }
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
                MessageBox.Show(
                    "Produk, jumlah, atau harga beli tidak valid.");
                return;
            }

            int productId = Convert.ToInt32(product.SelectedValue);

            foreach (DataRow row in cart.Rows)
            {
                if (Convert.ToInt32(row["product_id"]) == productId)
                {
                    MessageBox.Show(
                        "Produk tersebut sudah ada di keranjang.");
                    return;
                }
            }

            var selected = product.SelectedItem as DataRowView;

            if (selected == null)
                return;

            string productName =
                Convert.ToString(selected["product_name"]);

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

                if (result !=
                    "Pembelian berhasil dicatat dan stok diperbarui.")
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
            Controls.Add(new Label
            {
                Text = "Retur Penjualan",
                Location = new Point(25, 20),
                AutoSize = true,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Theme.Text
            });

            invoice = new TextBox
            {
                Location = new Point(25, 80),
                Width = 300
            };
            Controls.Add(invoice);

            var find = new Button
            {
                Text = "Cari Invoice",
                Location = new Point(340, 78),
                Size = new Size(120, 30),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            find.Click += Find;
            Controls.Add(find);

            grid = new DataGridView
            {
                Location = new Point(25, 130),
                Size = new Size(870, 270),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Theme.Surface,
                BorderStyle = BorderStyle.None
            };

            OperationUi.Style(grid);
            Controls.Add(grid);

            qty = new TextBox
            {
                Location = new Point(25, 435),
                Width = 100,
                Text = "1"
            };
            Controls.Add(qty);

            var ret = new Button
            {
                Text = "Proses Retur",
                Location = new Point(150, 433),
                Size = new Size(130, 32),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            ret.Click += Process;
            Controls.Add(ret);
        }

        private void Find(object sender, EventArgs e)
        {
            try
            {
                grid.DataSource = service.FindSale(invoice.Text);

                if (grid.Rows.Count == 0)
                {
                    MessageBox.Show(
                        "Invoice tidak ditemukan atau tidak dapat diretur.");
                }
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
                long saleId =
                    Convert.ToInt64(
                        grid.CurrentRow.Cells["sale_id"].Value);

                int productId =
                    Convert.ToInt32(
                        grid.CurrentRow.Cells["product_id"].Value);

                string result =
                    service.ReturnItem(
                        userId, saleId, productId, quantity);

                if (result ==
                    "Retur berhasil dicatat dan stok diperbarui.")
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
        private readonly InventoryRepository repository =
            new InventoryRepository();

        private DataTable stockData;
        private DataTable movementData;
        private DataGridView stockGrid;
        private DataGridView movementGrid;
        private Label stockSummary;

        public InventoryForm()
        {
            Text = "NEXPOS - Inventori";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(900, 600);
            BackColor = Theme.Background;

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Theme.Surface,
                Padding = new Padding(26, 0, 20, 0)
            };

            var title = new Label
            {
                Text = "Manajemen Inventori",
                Dock = DockStyle.Left,
                Width = 430,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Theme.Text
            };

            header.Controls.Add(title);

            var backButton = OperationUi.BackButton(this);
            backButton.Dock = DockStyle.Right;
            backButton.Location = Point.Empty;
            header.Controls.Add(backButton);

            var content = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(26, 20, 26, 24),
                BackColor = Theme.Background
            };

            stockSummary = new Label
            {
                Dock = DockStyle.Top,
                Height = 38,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Theme.Text,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var tabs = new TabControl { Dock = DockStyle.Fill };

            var stockTab = new TabPage("Ringkasan Stok");
            var movementTab = new TabPage("Kartu Stok");

            stockGrid = CreateGrid();
            movementGrid = CreateGrid();

            var stockSearch =
                CreateSearchPanel("Cari kode, nama, kategori, atau status...");

            var movementSearch =
                CreateSearchPanel(
                    "Cari produk, jenis pergerakan, atau catatan...");

            var stockBox = stockSearch.Controls[0] as TextBox;
            var movementBox = movementSearch.Controls[0] as TextBox;

            stockBox.TextChanged += (s, e) =>
                FilterGrid(
                    stockData,
                    stockGrid,
                    stockBox.Text,
                    "product_code",
                    "product_name",
                    "category_name",
                    "stock_status");

            movementBox.TextChanged += (s, e) =>
                FilterGrid(
                    movementData,
                    movementGrid,
                    movementBox.Text,
                    "product_code",
                    "product_name",
                    "movement_type",
                    "reference_type",
                    "notes");

            stockTab.Controls.Add(stockGrid);
            stockTab.Controls.Add(stockSearch);

            movementTab.Controls.Add(movementGrid);
            movementTab.Controls.Add(movementSearch);

            tabs.TabPages.Add(stockTab);
            tabs.TabPages.Add(movementTab);

            content.Controls.Add(tabs);
            content.Controls.Add(stockSummary);

            Controls.Add(content);
            Controls.Add(header);

            LoadInventory();
        }

        private DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.Fill,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
                ColumnHeadersHeight = 42,
                RowTemplate = { Height = 36 },
                BackgroundColor = Theme.Surface,
                BorderStyle = BorderStyle.None,
                SelectionMode =
                    DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };

            OperationUi.Style(grid);
            return grid;
        }

        private Panel CreateSearchPanel(string placeholder)
        {
            bool isMovement = placeholder.Contains("pergerakan");

            var panel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = Theme.Background
            };

            var label = new Label
            {
                Text = isMovement ? "Cari Riwayat" : "Cari Produk",
                Location = new Point(0, 10),
                Size = new Size(105, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Theme.Text
            };

            var search = new TextBox
            {
                Location = new Point(110, 10),
                Size = new Size(320, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                Font = new Font("Segoe UI", 10),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text
            };

            search.AccessibleDescription = placeholder;

            panel.Controls.Add(search);
            panel.Controls.Add(label);

            return panel;
        }

        private void LoadInventory()
        {
            try
            {
                stockData = repository.GetStock();
                movementData = repository.GetMovements();

                stockGrid.DataSource = stockData;
                movementGrid.DataSource = movementData;

                FormatGrid();
                UpdateStockSummary();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Gagal Memuat Inventori",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void FilterGrid(
            DataTable data,
            DataGridView grid,
            string keyword,
            params string[] columns)
        {
            if (data == null)
                return;

            string value = keyword.Replace("'", "''")
                                  .Replace("[", "[[]")
                                  .Replace("%", "[%]")
                                  .Replace("*", "[*]");

            if (string.IsNullOrWhiteSpace(value))
            {
                data.DefaultView.RowFilter = "";
                return;
            }

            var filters =
                new System.Collections.Generic.List<string>();

            foreach (string column in columns)
            {
                if (data.Columns.Contains(column))
                {
                    filters.Add(
                        "CONVERT([" + column +
                        "], 'System.String') LIKE '%" +
                        value + "%'");
                }
            }

            data.DefaultView.RowFilter =
                string.Join(" OR ", filters);
        }

        private void FormatGrid()
        {
            if (stockGrid.Columns.Contains("stock_qty"))
                stockGrid.Columns["stock_qty"].HeaderText = "Stok";

            if (stockGrid.Columns.Contains("min_stock"))
                stockGrid.Columns["min_stock"].HeaderText =
                    "Stok Minimum";

            if (stockGrid.Columns.Contains("product_code"))
                stockGrid.Columns["product_code"].HeaderText =
                    "Kode Produk";

            if (stockGrid.Columns.Contains("product_name"))
                stockGrid.Columns["product_name"].HeaderText =
                    "Nama Produk";

            if (stockGrid.Columns.Contains("category_name"))
                stockGrid.Columns["category_name"].HeaderText =
                    "Kategori";

            if (stockGrid.Columns.Contains("stock_status"))
                stockGrid.Columns["stock_status"].HeaderText =
                    "Status";

            if (movementGrid.Columns.Contains("movement_date"))
                movementGrid.Columns["movement_date"].HeaderText =
                    "Tanggal";

            if (movementGrid.Columns.Contains("product_code"))
                movementGrid.Columns["product_code"].HeaderText =
                    "Kode Produk";

            if (movementGrid.Columns.Contains("product_name"))
                movementGrid.Columns["product_name"].HeaderText =
                    "Nama Produk";

            if (movementGrid.Columns.Contains("movement_type"))
                movementGrid.Columns["movement_type"].HeaderText =
                    "Jenis Pergerakan";

            if (movementGrid.Columns.Contains("quantity"))
                movementGrid.Columns["quantity"].HeaderText =
                    "Jumlah";

            if (movementGrid.Columns.Contains("stock_before"))
                movementGrid.Columns["stock_before"].HeaderText =
                    "Stok Sebelum";

            if (movementGrid.Columns.Contains("stock_after"))
                movementGrid.Columns["stock_after"].HeaderText =
                    "Stok Sesudah";

            if (movementGrid.Columns.Contains("reference_type"))
                movementGrid.Columns["reference_type"].HeaderText =
                    "Referensi";

            if (movementGrid.Columns.Contains("notes"))
                movementGrid.Columns["notes"].HeaderText =
                    "Catatan";

            stockGrid.CellFormatting += (s, e) =>
            {
                if (e.RowIndex < 0 ||
                    !stockGrid.Columns.Contains("stock_status"))
                    return;

                string status = Convert.ToString(
                    stockGrid.Rows[e.RowIndex]
                    .Cells["stock_status"].Value);

                if (string.Equals(
                    status,
                    "LOW STOCK",
                    StringComparison.OrdinalIgnoreCase))
                {
                    e.CellStyle.BackColor = Color.MistyRose;
                    e.CellStyle.ForeColor = Color.DarkRed;
                }
            };
        }

        private void UpdateStockSummary()
        {
            if (stockData == null)
                return;

            int total = stockData.Rows.Count;
            int lowStock = 0;

            foreach (DataRow row in stockData.Rows)
            {
                if (stockData.Columns.Contains("stock_status") &&
                    string.Equals(
                        Convert.ToString(row["stock_status"]),
                        "LOW STOCK",
                        StringComparison.OrdinalIgnoreCase))
                {
                    lowStock++;
                }
            }

            stockSummary.Text =
                "Total produk: " + total +
                "     |     Stok menipis: " + lowStock;
        }
    }

    public class ReportsForm : Form
    {
        private readonly POSInventory.BLL.ReportsService service =
            new POSInventory.BLL.ReportsService(
                new POSInventory.DAL.InventoryRepository());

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
            Controls.Add(new Label
            {
                Text = "Laporan Penjualan",
                Location = new Point(25, 18),
                AutoSize = true,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Theme.Text
            });

            Controls.Add(new Label
            {
                Text = "Dari tanggal",
                Location = new Point(25, 75),
                AutoSize = true,
                ForeColor = Theme.Text
            });

            startDate = new DateTimePicker
            {
                Location = new Point(110, 70),
                Width = 150,
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(-30)
            };
            Controls.Add(startDate);

            Controls.Add(new Label
            {
                Text = "Sampai",
                Location = new Point(275, 75),
                AutoSize = true,
                ForeColor = Theme.Text
            });

            endDate = new DateTimePicker
            {
                Location = new Point(330, 70),
                Width = 150,
                Format = DateTimePickerFormat.Short
            };
            Controls.Add(endDate);

            var filter = new Button
            {
                Text = "Tampilkan",
                Location = new Point(495, 68),
                Size = new Size(110, 34),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            filter.Click += (s, e) => LoadReport();
            Controls.Add(filter);

            lblTransactions = new Label
            {
                Location = new Point(25, 120),
                Size = new Size(300, 45),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Theme.Text
            };
            Controls.Add(lblTransactions);

            lblRevenue = new Label
            {
                Location = new Point(340, 120),
                Size = new Size(350, 45),
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Theme.Text
            };
            Controls.Add(lblRevenue);

            var export = new Button
            {
                Text = "Ekspor CSV",
                Location = new Point(25, 180),
                Size = new Size(120, 34),
                BackColor = Theme.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };

            export.Click += Export;
            Controls.Add(export);

            grid = new DataGridView
            {
                Location = new Point(25, 230),
                Size = new Size(1100, 430),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                         AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode =
                    DataGridViewAutoSizeColumnsMode.Fill,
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
                    startDate.Value.Date,
                    endDate.Value.Date);

                DataTable summary = service.GetSalesSummary(
                    startDate.Value.Date,
                    endDate.Value.Date);

                grid.DataSource = report;

                if (summary.Rows.Count > 0)
                {
                    lblTransactions.Text =
                        "Jumlah Transaksi: " +
                        Convert.ToString(
                            summary.Rows[0]["jumlah_transaksi"]);

                    decimal revenue = Convert.ToDecimal(
                        summary.Rows[0]["total_penjualan"]);

                    lblRevenue.Text =
                        "Total Penjualan: Rp " +
                        revenue.ToString("N0");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Laporan",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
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

            using (var dialog = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = "laporan_penjualan.csv"
            })
            {
                if (dialog.ShowDialog() != DialogResult.OK)
                    return;

                DataTable dt = (DataTable)grid.DataSource;

                using (var writer = new StreamWriter(
                    dialog.FileName,
                    false,
                    System.Text.Encoding.UTF8))
                {
                    for (int c = 0; c < dt.Columns.Count; c++)
                    {
                        if (c > 0)
                            writer.Write(";");

                        writer.Write(
                            "\"" +
                            dt.Columns[c].ColumnName.Replace("\"", "\"\"") +
                            "\"");
                    }

                    writer.WriteLine();

                    foreach (DataRow row in dt.Rows)
                    {
                        for (int c = 0; c < dt.Columns.Count; c++)
                        {
                            if (c > 0)
                                writer.Write(";");

                            writer.Write(
                                "\"" +
                                Convert.ToString(row[c])
                                .Replace("\"", "\"\"") +
                                "\"");
                        }

                        writer.WriteLine();
                    }
                }

                MessageBox.Show("Laporan berhasil diekspor.");
            }
        }
    }
}
