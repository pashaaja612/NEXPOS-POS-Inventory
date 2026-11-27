using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MySql.Data.MySqlClient;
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
            var b = new Button { Text = "← Kembali", Size = new Size(112, 36), Location = new Point(Math.Max(12, form.ClientSize.Width - 132), 18), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Theme.SurfaceAlt, ForeColor = Theme.Text, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            b.FlatAppearance.BorderColor = Theme.Border;
            b.Click += (s, e) => form.Close();
            return b;
        }
    }

    public class SalesForm : Form
    {
        private readonly int userId;
        private DataGridView grid;
        private TextBox qty, paid;
        private ComboBox product;
        public SalesForm(int id)
        {
            userId=id; Text="NEXPOS - Penjualan"; StartPosition=FormStartPosition.CenterParent;
            Size=new Size(1000,680); MinimumSize=new Size(850,580); BackColor=Theme.Background; Build(); Controls.Add(OperationUi.BackButton(this)); LoadProducts();
        }
        private void Build()
        {
            Controls.Add(new Label{Text="Penjualan / Checkout",Location=new Point(28,22),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text});
            Controls.Add(new Label{Text="Produk",Location=new Point(30,90),AutoSize=true,ForeColor=Theme.Muted});
            product=new ComboBox{Location=new Point(30,115),Width=600,DropDownStyle=ComboBoxStyle.DropDownList}; Controls.Add(product);
            Controls.Add(new Label{Text="Jumlah",Location=new Point(30,165),AutoSize=true,ForeColor=Theme.Muted});
            qty=new TextBox{Location=new Point(30,190),Width=150,Text="1"};Controls.Add(qty);
            Controls.Add(new Label{Text="Uang diterima",Location=new Point(220,165),AutoSize=true,ForeColor=Theme.Muted});
            paid=new TextBox{Location=new Point(220,190),Width=180,Text="0"};Controls.Add(paid);
            var btn=new Button{Text="Proses Transaksi",Location=new Point(430,187),Size=new Size(180,34),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            btn.Click+=Checkout;Controls.Add(btn);
            grid=new DataGridView{Location=new Point(30,255),Size=new Size(800,280),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None};
            OperationUi.Style(grid);Controls.Add(grid);
        }
        private void LoadProducts()
        {
            try
            {
                DataTable dt=OperationUi.Query("SELECT product_id,CONCAT(product_code,' - ',product_name,' | Rp ',FORMAT(selling_price,0),' | Stok ',stock_qty) AS label FROM products WHERE is_active=1 AND stock_qty>0 ORDER BY product_name");
                product.DataSource=dt;product.DisplayMember="label";product.ValueMember="product_id";
                grid.DataSource=OperationUi.Query("SELECT invoice_no,sale_date,total_amount,payment_method,sale_status FROM sales ORDER BY sale_id DESC LIMIT 30");
            }catch(Exception ex){MessageBox.Show(ex.Message,"Database");}
        }
        private void Checkout(object sender,EventArgs e)
        {
            int q;decimal cash;
            if(product.SelectedValue==null||!Int32.TryParse(qty.Text,out q)||q<=0||!Decimal.TryParse(paid.Text,out cash)){MessageBox.Show("Periksa produk, jumlah, dan pembayaran.");return;}
            try
            {
                using(var con=DbConnectionFactory.Create())
                {
                    con.Open();using(var tx=con.BeginTransaction())
                    {
                        try
                        {
                            int pid=Convert.ToInt32(product.SelectedValue),stock;decimal price;
                            using(var cmd=new MySqlCommand("SELECT stock_qty,selling_price FROM products WHERE product_id=@id FOR UPDATE",con,tx))
                            {cmd.Parameters.AddWithValue("@id",pid);using(var rd=cmd.ExecuteReader()){if(!rd.Read())throw new Exception("Produk tidak ditemukan.");stock=rd.GetInt32("stock_qty");price=rd.GetDecimal("selling_price");}}
                            if(stock<q)throw new Exception("Stok tidak mencukupi.");
                            decimal total=price*q;if(cash<total)throw new Exception("Pembayaran kurang.");
                            string invoice="INV-"+DateTime.Now.ToString("yyyyMMddHHmmssfff");long sid;
                            using(var cmd=new MySqlCommand("INSERT INTO sales(invoice_no,user_id,subtotal,total_amount,paid_amount,change_amount,payment_method) VALUES(@inv,@uid,@sub,@total,@paid,@change,'CASH');SELECT LAST_INSERT_ID();",con,tx))
                            {cmd.Parameters.AddWithValue("@inv",invoice);cmd.Parameters.AddWithValue("@uid",userId);cmd.Parameters.AddWithValue("@sub",total);cmd.Parameters.AddWithValue("@total",total);cmd.Parameters.AddWithValue("@paid",cash);cmd.Parameters.AddWithValue("@change",cash-total);sid=Convert.ToInt64(cmd.ExecuteScalar());}
                            using(var cmd=new MySqlCommand("INSERT INTO sale_items(sale_id,product_id,quantity,unit_price,line_total) VALUES(@sid,@pid,@q,@price,@total)",con,tx))
                            {cmd.Parameters.AddWithValue("@sid",sid);cmd.Parameters.AddWithValue("@pid",pid);cmd.Parameters.AddWithValue("@q",q);cmd.Parameters.AddWithValue("@price",price);cmd.Parameters.AddWithValue("@total",total);cmd.ExecuteNonQuery();}
                            using(var cmd=new MySqlCommand("UPDATE products SET stock_qty=stock_qty-@q WHERE product_id=@pid",con,tx))
                            {cmd.Parameters.AddWithValue("@q",q);cmd.Parameters.AddWithValue("@pid",pid);cmd.ExecuteNonQuery();}
                            using(var cmd=new MySqlCommand("INSERT INTO stock_movements(product_id,user_id,movement_type,reference_type,reference_id,quantity,stock_before,stock_after,notes) VALUES(@pid,@uid,'OUT','SALE',@sid,@q,@before,@after,@note)",con,tx))
                            {cmd.Parameters.AddWithValue("@pid",pid);cmd.Parameters.AddWithValue("@uid",userId);cmd.Parameters.AddWithValue("@sid",sid);cmd.Parameters.AddWithValue("@q",q);cmd.Parameters.AddWithValue("@before",stock);cmd.Parameters.AddWithValue("@after",stock-q);cmd.Parameters.AddWithValue("@note",invoice);cmd.ExecuteNonQuery();}
                            tx.Commit();MessageBox.Show("Transaksi berhasil: "+invoice+"\nKembalian: Rp "+(cash-total).ToString("N0"));
                        }catch{tx.Rollback();throw;}
                    }
                }
                LoadProducts();
            }catch(Exception ex){MessageBox.Show(ex.Message,"Transaksi gagal");}
        }
    }

    public class PurchaseForm : Form
    {
        private readonly int userId; private ComboBox supplier,product; private TextBox qty,cost;
        public PurchaseForm(int id){userId=id;Text="NEXPOS - Pembelian";StartPosition=FormStartPosition.CenterParent;Size=new Size(820,580);MinimumSize=new Size(700,500);BackColor=Theme.Background;Build();Controls.Add(OperationUi.BackButton(this));LoadData();}
        private void Build()
        {
            Controls.Add(new Label{Text="Pembelian & Penerimaan Barang",Location=new Point(28,24),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text});
            supplier=AddCombo("Supplier",90);product=AddCombo("Produk",165);
            qty=AddText("Jumlah diterima",240,"1");cost=AddText("Harga beli per unit",315,"0");
            var btn=new Button{Text="Simpan & Terima",Location=new Point(30,390),Size=new Size(170,40),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};btn.Click+=Save;Controls.Add(btn);
        }
        private ComboBox AddCombo(string label,int y){Controls.Add(new Label{Text=label,Location=new Point(30,y),AutoSize=true,ForeColor=Theme.Muted});var c=new ComboBox{Location=new Point(30,y+25),Width=620,DropDownStyle=ComboBoxStyle.DropDownList};Controls.Add(c);return c;}
        private TextBox AddText(string label,int y,string value){Controls.Add(new Label{Text=label,Location=new Point(30,y),AutoSize=true,ForeColor=Theme.Muted});var t=new TextBox{Location=new Point(30,y+25),Width=250,Text=value};Controls.Add(t);return t;}
        private void LoadData(){try{supplier.DataSource=OperationUi.Query("SELECT supplier_id,supplier_name FROM suppliers ORDER BY supplier_name");supplier.DisplayMember="supplier_name";supplier.ValueMember="supplier_id";product.DataSource=OperationUi.Query("SELECT product_id,product_name FROM products WHERE is_active=1 ORDER BY product_name");product.DisplayMember="product_name";product.ValueMember="product_id";}catch(Exception ex){MessageBox.Show(ex.Message,"Database");}}
        private void Save(object sender,EventArgs e)
        {
            int q;decimal price;if(supplier.SelectedValue==null||product.SelectedValue==null||!Int32.TryParse(qty.Text,out q)||!Decimal.TryParse(cost.Text,out price)||q<=0||price<0){MessageBox.Show("Data pembelian tidak valid.");return;}
            try
            {
                using(var con=DbConnectionFactory.Create()){con.Open();using(var tx=con.BeginTransaction()){try{
                    long id;string no="PUR-"+DateTime.Now.ToString("yyyyMMddHHmmssfff");
                    using(var cmd=new MySqlCommand("INSERT INTO purchases(purchase_no,supplier_id,user_id,total_amount,purchase_status,received_date) VALUES(@no,@s,@u,@total,'RECEIVED',NOW());SELECT LAST_INSERT_ID();",con,tx)){cmd.Parameters.AddWithValue("@no",no);cmd.Parameters.AddWithValue("@s",supplier.SelectedValue);cmd.Parameters.AddWithValue("@u",userId);cmd.Parameters.AddWithValue("@total",q*price);id=Convert.ToInt64(cmd.ExecuteScalar());}
                    int before;int pid=Convert.ToInt32(product.SelectedValue);
                    using(var cmd=new MySqlCommand("SELECT stock_qty FROM products WHERE product_id=@id FOR UPDATE",con,tx)){cmd.Parameters.AddWithValue("@id",pid);before=Convert.ToInt32(cmd.ExecuteScalar());}
                    using(var cmd=new MySqlCommand("INSERT INTO purchase_items(purchase_id,product_id,quantity,unit_cost,line_total) VALUES(@p,@pid,@q,@c,@t)",con,tx)){cmd.Parameters.AddWithValue("@p",id);cmd.Parameters.AddWithValue("@pid",pid);cmd.Parameters.AddWithValue("@q",q);cmd.Parameters.AddWithValue("@c",price);cmd.Parameters.AddWithValue("@t",q*price);cmd.ExecuteNonQuery();}
                    using(var cmd=new MySqlCommand("UPDATE products SET stock_qty=stock_qty+@q,purchase_price=@c WHERE product_id=@id",con,tx)){cmd.Parameters.AddWithValue("@q",q);cmd.Parameters.AddWithValue("@c",price);cmd.Parameters.AddWithValue("@id",pid);cmd.ExecuteNonQuery();}
                    using(var cmd=new MySqlCommand("INSERT INTO stock_movements(product_id,user_id,movement_type,reference_type,reference_id,quantity,stock_before,stock_after,notes) VALUES(@pid,@u,'IN','PURCHASE',@ref,@q,@b,@a,@note)",con,tx)){cmd.Parameters.AddWithValue("@pid",pid);cmd.Parameters.AddWithValue("@u",userId);cmd.Parameters.AddWithValue("@ref",id);cmd.Parameters.AddWithValue("@q",q);cmd.Parameters.AddWithValue("@b",before);cmd.Parameters.AddWithValue("@a",before+q);cmd.Parameters.AddWithValue("@note",no);cmd.ExecuteNonQuery();}
                    tx.Commit();MessageBox.Show("Penerimaan barang berhasil: "+no);
                }catch{tx.Rollback();throw;}}}
            }catch(Exception ex){MessageBox.Show(ex.Message,"Pembelian gagal");}
        }
    }

    public class ReturnForm : Form
    {
        private readonly int userId;private TextBox invoice,qty;private DataGridView grid;
        public ReturnForm(int id){userId=id;Text="NEXPOS - Retur";StartPosition=FormStartPosition.CenterParent;Size=new Size(1000,650);MinimumSize=new Size(850,560);BackColor=Theme.Background;Build();Controls.Add(OperationUi.BackButton(this));}
        private void Build()
        {
            Controls.Add(new Label{Text="Retur Penjualan",Location=new Point(25,20),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text});
            invoice=new TextBox{Location=new Point(25,80),Width=300};Controls.Add(invoice);
            var find=new Button{Text="Cari Invoice",Location=new Point(340,78),Size=new Size(120,30),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};find.Click+=Find;Controls.Add(find);
            grid=new DataGridView{Location=new Point(25,130),Size=new Size(870,270),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None};OperationUi.Style(grid);Controls.Add(grid);
            qty=new TextBox{Location=new Point(25,435),Width=100,Text="1"};Controls.Add(qty);
            var ret=new Button{Text="Proses Retur",Location=new Point(150,433),Size=new Size(130,32),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};ret.Click+=Process;Controls.Add(ret);
        }
        private void Find(object sender,EventArgs e)
        {
            try{using(var con=DbConnectionFactory.Create())using(var da=new MySqlDataAdapter(@"SELECT s.sale_id,si.product_id,p.product_name,si.quantity AS qty_terjual,si.unit_price FROM sales s JOIN sale_items si ON si.sale_id=s.sale_id JOIN products p ON p.product_id=si.product_id WHERE s.invoice_no=@inv AND s.sale_status IN('COMPLETED','PARTIAL_RETURN')",con)){da.SelectCommand.Parameters.AddWithValue("@inv",invoice.Text.Trim());var dt=new DataTable();da.Fill(dt);grid.DataSource=dt;}}catch(Exception ex){MessageBox.Show(ex.Message);}
        }
        private void Process(object sender,EventArgs e)
        {
            if(grid.CurrentRow==null)return;int q;if(!Int32.TryParse(qty.Text,out q)||q<=0){MessageBox.Show("Jumlah tidak valid.");return;}
            try
            {
                long sale=Convert.ToInt64(grid.CurrentRow.Cells["sale_id"].Value);int pid=Convert.ToInt32(grid.CurrentRow.Cells["product_id"].Value);int sold=Convert.ToInt32(grid.CurrentRow.Cells["qty_terjual"].Value);
                using(var con=DbConnectionFactory.Create()){con.Open();using(var tx=con.BeginTransaction()){try{
                    int already=0,stock=0;
                    using(var cmd=new MySqlCommand("SELECT COALESCE(SUM(quantity),0) FROM stock_movements WHERE reference_type='SALE_RETURN' AND reference_id=@sale AND product_id=@pid",con,tx)){cmd.Parameters.AddWithValue("@sale",sale);cmd.Parameters.AddWithValue("@pid",pid);already=Convert.ToInt32(cmd.ExecuteScalar());}
                    if(already+q>sold)throw new Exception("Jumlah retur melebihi sisa qty yang dapat diretur.");
                    using(var cmd=new MySqlCommand("SELECT stock_qty FROM products WHERE product_id=@pid FOR UPDATE",con,tx)){cmd.Parameters.AddWithValue("@pid",pid);stock=Convert.ToInt32(cmd.ExecuteScalar());}
                    using(var cmd=new MySqlCommand("UPDATE products SET stock_qty=stock_qty+@q WHERE product_id=@pid",con,tx)){cmd.Parameters.AddWithValue("@q",q);cmd.Parameters.AddWithValue("@pid",pid);cmd.ExecuteNonQuery();}
                    using(var cmd=new MySqlCommand("INSERT INTO stock_movements(product_id,user_id,movement_type,reference_type,reference_id,quantity,stock_before,stock_after,notes) VALUES(@pid,@u,'RETURN_IN','SALE_RETURN',@sale,@q,@b,@a,'Retur penjualan')",con,tx)){cmd.Parameters.AddWithValue("@pid",pid);cmd.Parameters.AddWithValue("@u",userId);cmd.Parameters.AddWithValue("@sale",sale);cmd.Parameters.AddWithValue("@q",q);cmd.Parameters.AddWithValue("@b",stock);cmd.Parameters.AddWithValue("@a",stock+q);cmd.ExecuteNonQuery();}
                    using(var cmd=new MySqlCommand("UPDATE sales SET sale_status='PARTIAL_RETURN' WHERE sale_id=@sale",con,tx)){cmd.Parameters.AddWithValue("@sale",sale);cmd.ExecuteNonQuery();}
                    tx.Commit();MessageBox.Show("Retur berhasil dan stok diperbarui.");
                }catch{tx.Rollback();throw;}}}
                Find(null,EventArgs.Empty);
            }catch(Exception ex){MessageBox.Show(ex.Message,"Retur gagal");}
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
        private DataGridView grid;
        public ReportsForm(){Text="NEXPOS - Laporan";WindowState=FormWindowState.Maximized;BackColor=Theme.Background;Controls.Add(new Label{Text="Laporan Penjualan Harian",Location=new Point(25,20),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text});var b=new Button{Text="Ekspor CSV",Location=new Point(25,65),Size=new Size(120,34),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};b.Click+=Export;Controls.Add(b);grid=new DataGridView{Location=new Point(25,115),Size=new Size(1100,550),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None};OperationUi.Style(grid);Controls.Add(grid);try{grid.DataSource=OperationUi.Query("SELECT DATE(sale_date) tanggal,COUNT(*) jumlah_transaksi,SUM(total_amount) total_penjualan FROM sales WHERE sale_status IN('COMPLETED','PARTIAL_RETURN') GROUP BY DATE(sale_date) ORDER BY tanggal DESC");}catch(Exception ex){MessageBox.Show(ex.Message,"Database");}Controls.Add(OperationUi.BackButton(this));}
        private void Export(object sender,EventArgs e){if(grid.DataSource==null)return;using(var d=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="laporan_penjualan.csv"}){if(d.ShowDialog()!=DialogResult.OK)return;var dt=(DataTable)grid.DataSource;using(var w=new StreamWriter(d.FileName,false,System.Text.Encoding.UTF8)){for(int c=0;c<dt.Columns.Count;c++){if(c>0)w.Write(",");w.Write("\""+dt.Columns[c].ColumnName.Replace("\"","\"\"")+"\"");}w.WriteLine();foreach(DataRow r in dt.Rows){for(int c=0;c<dt.Columns.Count;c++){if(c>0)w.Write(",");w.Write("\""+Convert.ToString(r[c]).Replace("\"","\"\"")+"\"");}w.WriteLine();}}MessageBox.Show("CSV berhasil diekspor.");}}
    }
}
