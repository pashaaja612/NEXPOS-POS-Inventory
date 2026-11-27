
using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using POSInventory.BLL;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    public class ProductForm : Form
    {
        private readonly ProductService service = new ProductService();
        private readonly string role;
        private readonly CultureInfo idCulture =
            CultureInfo.GetCultureInfo("id-ID");

        private DataGridView grid;
        private TextBox txtSearch, txtCode, txtBarcode,
            txtName, txtBuy, txtSell, txtStock, txtMin;

        private ComboBox cmbCategory;
        private int selectedId;
        private bool isLoadingProducts;

        private Button btnSave, btnClear, btnDelete;

        public ProductForm(int currentUserId, string currentRole)
        {
            role = currentRole;

            Text = "NEXPOS - Master Produk";
            StartPosition = FormStartPosition.CenterParent;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1000, 650);
            BackColor = Theme.Background;
            ForeColor = Theme.Text;
            Font = new Font("Segoe UI", 9);

            BuildUi();

            var header = FormUi.Header(this, "Master Produk");
            Controls.Add(header);
            header.BringToFront();

            LoadCategories();
            LoadProducts();
            ApplyPermissions();
        }

        private void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(18, 86, 18, 18),
                BackColor = Theme.Background
            };

            root.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 64));

            root.ColumnStyles.Add(
                new ColumnStyle(SizeType.Percent, 36));

            Controls.Add(root);

            var left = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Theme.Background
            };

            left.RowStyles.Add(
                new RowStyle(SizeType.Absolute, 62));

            left.RowStyles.Add(
                new RowStyle(SizeType.Percent, 100));

            var searchPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Background
            };

            searchPanel.Controls.Add(new Label
            {
                Text = "Cari kode, nama, atau barcode",
                AutoSize = true,
                ForeColor = Theme.Muted,
                Location = new Point(2, 0)
            });

            txtSearch = new TextBox
            {
                Location = new Point(0, 25),
                Width = 420,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                BackColor = Theme.Surface,
                ForeColor = Theme.Text,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10)
            };

            txtSearch.TextChanged += (s, e) => LoadProducts();
            searchPanel.Controls.Add(txtSearch);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoGenerateColumns = true,
                BackgroundColor = Theme.Surface
            };

            FormUi.StyleGrid(grid);
            grid.SelectionChanged += Grid_SelectionChanged;

            left.Controls.Add(searchPanel, 0, 0);
            left.Controls.Add(grid, 0, 1);

            var detail = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.Surface,
                Padding = new Padding(18),
                AutoScroll = true
            };

            detail.Controls.Add(new Label
            {
                Text = "Detail Produk",
                AutoSize = true,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Theme.Text,
                Location = new Point(18, 14)
            });

            int y = 55;

            txtCode = AddField(detail, "Kode Produk", ref y);
            txtBarcode = AddField(detail, "Barcode", ref y);
            txtName = AddField(detail, "Nama Produk", ref y);

            detail.Controls.Add(new Label
            {
                Text = "Kategori",
                Location = new Point(18, y),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            cmbCategory = new ComboBox
            {
                Location = new Point(18, y + 21),
                Width = 300,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Theme.SurfaceAlt,
                ForeColor = Theme.Text,
                FlatStyle = FlatStyle.Flat
            };

            detail.Controls.Add(cmbCategory);
            y += 62;

            txtBuy = AddField(detail, "Harga Beli (Rp)", ref y);
            txtSell = AddField(detail, "Harga Jual (Rp)", ref y);
            txtStock = AddField(detail, "Stok", ref y);
            txtMin = AddField(detail, "Stok Minimum", ref y);

            var actions = new FlowLayoutPanel
            {
                Location = new Point(12, y + 4),
                Height = 48,
                Width = 360,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                WrapContents = true,
                BackColor = Theme.Surface
            };

            btnSave = FormUi.ActionButton("Simpan", Theme.Primary);

            btnClear = FormUi.ActionButton(
                "Bersihkan", Theme.SurfaceAlt);

            btnClear.ForeColor = Theme.Text;

            btnDelete = FormUi.ActionButton(
                "Nonaktifkan", Color.FromArgb(127, 29, 29));

            btnSave.Click += Save_Click;
            btnClear.Click += (s, e) => ClearForm();
            btnDelete.Click += Delete_Click;

            actions.Controls.Add(btnSave);
            actions.Controls.Add(btnClear);
            actions.Controls.Add(btnDelete);

            detail.Controls.Add(actions);

            root.Controls.Add(left, 0, 0);
            root.Controls.Add(detail, 1, 0);
        }

        private TextBox AddField(
            Panel parent, string label, ref int y)
        {
            parent.Controls.Add(new Label
            {
                Text = label,
                Location = new Point(18, y),
                AutoSize = true,
                ForeColor = Theme.Muted
            });

            var box = new TextBox
            {
                Location = new Point(18, y + 21),
                Width = 300,
                Anchor = AnchorStyles.Top |
                         AnchorStyles.Left |
                         AnchorStyles.Right,
                BackColor = Theme.SurfaceAlt,
                ForeColor = Theme.Text,
                BorderStyle = BorderStyle.FixedSingle
            };

            parent.Controls.Add(box);
            y += 62;

            return box;
        }

        private void LoadCategories()
        {
            try
            {
                cmbCategory.DataSource = service.GetCategories();
                cmbCategory.DisplayMember = "category_name";
                cmbCategory.ValueMember = "category_id";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal memuat kategori: " + ex.Message,
                    "Database",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void LoadProducts()
        {
            try
            {
                isLoadingProducts = true;

                grid.DataSource = service.GetProducts(
                    txtSearch == null ? "" : txtSearch.Text.Trim());

                if (grid.Columns.Contains("product_id"))
                {
                    grid.Columns["product_id"].Visible = false;
                }

                SetColumnHeader("product_code", "Kode");
                SetColumnHeader("product_name", "Nama Produk");
                SetColumnHeader("category_name", "Kategori");
                SetColumnHeader("purchase_price", "Harga Beli");
                SetColumnHeader("selling_price", "Harga Jual");
                SetColumnHeader("stock_qty", "Stok");
                SetColumnHeader("min_stock", "Stok Minimum");
                SetColumnHeader("barcode", "Barcode");

                SetPriceColumn("purchase_price");
                SetPriceColumn("selling_price");

                if (grid.Columns.Contains("product_name"))
                {
                    grid.Columns["product_name"].AutoSizeMode =
                        DataGridViewAutoSizeColumnMode.Fill;
                }

                grid.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal memuat produk: " + ex.Message,
                    "Database",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                isLoadingProducts = false;
            }
        }

        private void SetColumnHeader(string column, string header)
        {
            if (grid.Columns.Contains(column))
            {
                grid.Columns[column].HeaderText = header;
            }
        }

        private void SetPriceColumn(string column)
        {
            if (grid.Columns.Contains(column))
            {
                grid.Columns[column].DefaultCellStyle.Format = "N0";
                grid.Columns[column].DefaultCellStyle.FormatProvider =
                    idCulture;
            }
        }

        private void Grid_SelectionChanged(object sender, EventArgs e)
        {
            if (isLoadingProducts)
                return;

            if (grid.CurrentRow == null ||
                !grid.Columns.Contains("product_id") ||
                grid.CurrentRow.Cells["product_id"].Value == null)
                return;

            try
            {
                selectedId = Convert.ToInt32(
                    grid.CurrentRow.Cells["product_id"].Value);

                txtCode.Text = Convert.ToString(
                    grid.CurrentRow.Cells["product_code"].Value);

                txtName.Text = Convert.ToString(
                    grid.CurrentRow.Cells["product_name"].Value);

                txtBarcode.Text = Convert.ToString(
                    grid.CurrentRow.Cells["barcode"].Value);

                txtBuy.Text = Convert.ToDecimal(
                    grid.CurrentRow.Cells["purchase_price"].Value)
                    .ToString("N0", idCulture);

                txtSell.Text = Convert.ToDecimal(
                    grid.CurrentRow.Cells["selling_price"].Value)
                    .ToString("N0", idCulture);

                txtStock.Text = Convert.ToString(
                    grid.CurrentRow.Cells["stock_qty"].Value);

                txtMin.Text = Convert.ToString(
                    grid.CurrentRow.Cells["min_stock"].Value);

                cmbCategory.SelectedIndex =
                    cmbCategory.FindStringExact(
                        Convert.ToString(
                            grid.CurrentRow.Cells["category_name"].Value));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Gagal membaca data produk: " + ex.Message,
                    "NEXPOS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private bool TryParseRupiah(string value, out decimal result)
        {
            bool valid = decimal.TryParse(
                value,
                NumberStyles.Number,
                idCulture,
                out result);

            if (!valid)
                return false;

            if (result < 0 ||
                result != decimal.Truncate(result) ||
                result > 999999999999m)
                return false;

            return true;
        }

        private void Save_Click(object sender, EventArgs e)
        {
            try
            {
                decimal buy, sell;
                int stock, min;

                if (!TryParseRupiah(txtBuy.Text, out buy) ||
                    !TryParseRupiah(txtSell.Text, out sell))
                {
                    MessageBox.Show(
                        "Harga harus berupa Rupiah tanpa desimal dan tidak boleh negatif.",
                        "Validasi Harga",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                if (!Int32.TryParse(txtStock.Text, out stock) ||
                    !Int32.TryParse(txtMin.Text, out min) ||
                    stock < 0 || min < 0)
                {
                    MessageBox.Show(
                        "Stok dan stok minimum harus berupa bilangan bulat nonnegatif.",
                        "Validasi Stok",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                int cat = cmbCategory.SelectedValue == null
                    ? 0
                    : Convert.ToInt32(cmbCategory.SelectedValue);

                string result = service.SaveProduct(
                    selectedId,
                    txtCode.Text,
                    txtBarcode.Text,
                    txtName.Text,
                    cat,
                    buy,
                    sell,
                    stock,
                    min
                );

                if (result.StartsWith("Produk berhasil"))
                {
                    MessageBox.Show(
                        result,
                        "NEXPOS",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    ClearForm();
                    LoadProducts();
                }
                else
                {
                    MessageBox.Show(
                        result,
                        "Validasi",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Terjadi kesalahan saat menyimpan produk.\n\n" +
                    ex.Message,
                    "NEXPOS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void Delete_Click(object sender, EventArgs e)
        {
            if (selectedId == 0)
            {
                MessageBox.Show(
                    "Pilih produk yang akan dinonaktifkan.");
                return;
            }

            if (MessageBox.Show(
                "Nonaktifkan produk yang dipilih?",
                "Konfirmasi",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                string result = service.DeactivateProduct(selectedId);

                if (result == "Produk berhasil dinonaktifkan.")
                {
                    ClearForm();
                    LoadProducts();

                    MessageBox.Show(
                        result,
                        "NEXPOS",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(
                        result,
                        "Validasi",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Terjadi kesalahan saat menonaktifkan produk.\n\n" +
                    ex.Message,
                    "NEXPOS",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ClearForm()
        {
            selectedId = 0;

            txtCode.Clear();
            txtBarcode.Clear();
            txtName.Clear();

            txtBuy.Text = "0";
            txtSell.Text = "0";
            txtStock.Text = "0";
            txtMin.Text = "0";

            if (cmbCategory.Items.Count > 0)
                cmbCategory.SelectedIndex = 0;

            grid.ClearSelection();
        }

        private void ApplyPermissions()
        {
            bool canManage = role == "Admin" || role == "Gudang";

            btnSave.Enabled = canManage;
            btnClear.Enabled = canManage;
            btnDelete.Enabled = canManage;

            txtCode.ReadOnly = !canManage;
            txtBarcode.ReadOnly = !canManage;
            txtName.ReadOnly = !canManage;
            txtBuy.ReadOnly = !canManage;
            txtSell.ReadOnly = !canManage;
            txtStock.ReadOnly = !canManage;
            txtMin.ReadOnly = !canManage;

            cmbCategory.Enabled = canManage;
        }
    }
}
