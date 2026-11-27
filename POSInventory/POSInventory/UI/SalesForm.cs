using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using POSInventory.DAL;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    public class SalesForm : Form
    {
        private SalesRepository repo=new SalesRepository();
        private DataGridView products,cartGrid;
        private TextBox search,paid;
        private Label totalLabel;
        private DataTable cart;

        public SalesForm(int userId)
        {
            Text="NEXPOS - Penjualan"; WindowState=FormWindowState.Maximized;
            BackColor=Theme.Background; ForeColor=Theme.Text;
            cart=new DataTable(); cart.Columns.Add("product_id",typeof(int)); cart.Columns.Add("product_code",typeof(string));
            cart.Columns.Add("product_name",typeof(string)); cart.Columns.Add("quantity",typeof(int));
            cart.Columns.Add("unit_price",typeof(decimal)); cart.Columns.Add("line_total",typeof(decimal));
            Build(userId); LoadProducts();
        }

        private void Build(int userId)
        {
            var head=new Panel{Dock=DockStyle.Top,Height=70,BackColor=Theme.Surface};
            head.Controls.Add(new Label{Text="Penjualan / Checkout",Location=new Point(24,18),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text});
            Controls.Add(head);

            var left=new Panel{Dock=DockStyle.Left,Width=560,Padding=new Padding(20),BackColor=Theme.Background};
            left.Controls.Add(new Label{Text="Pilih Produk",Location=new Point(20,16),AutoSize=true,ForeColor=Theme.Text,Font=new Font("Segoe UI",12,FontStyle.Bold)});
            search=new TextBox{Location=new Point(20,50),Width=500,Font=new Font("Segoe UI",10)};
            search.TextChanged+=(s,e)=>LoadProducts();
            products=new DataGridView{Location=new Point(20,90),Size=new Size(500,500),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None,SelectionMode=DataGridViewSelectionMode.FullRowSelect};
            StyleGrid(products); products.CellDoubleClick+=Products_CellDoubleClick;
            left.Controls.Add(search);left.Controls.Add(products);Controls.Add(left);

            var right=new Panel{Dock=DockStyle.Fill,Padding=new Padding(22),BackColor=Theme.Background};
            right.Controls.Add(new Label{Text="Keranjang",Location=new Point(22,18),AutoSize=true,ForeColor=Theme.Text,Font=new Font("Segoe UI",12,FontStyle.Bold)});
            cartGrid=new DataGridView{Location=new Point(22,55),Size=new Size(640,340),Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right,DataSource=cart,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None};
            StyleGrid(cartGrid); right.Controls.Add(cartGrid);
            var remove=new Button{Text="Hapus item terpilih",Location=new Point(22,410),Size=new Size(160,34),BackColor=Theme.Surface,ForeColor=Theme.Text,FlatStyle=FlatStyle.Flat};
            remove.Click+=(s,e)=>{if(cartGrid.CurrentRow!=null)cart.Rows.RemoveAt(cartGrid.CurrentRow.Index);UpdateTotal();};
            totalLabel=new Label{Text="Total: Rp 0",Location=new Point(22,465),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text};
            var payLabel=new Label{Text="Uang diterima",Location=new Point(22,510),AutoSize=true,ForeColor=Theme.Muted};
            paid=new TextBox{Location=new Point(22,535),Width=220,Text="0"};
            var checkout=new Button{Text="Proses Pembayaran",Location=new Point(270,530),Size=new Size(190,40),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            checkout.Click+=(s,e)=>Checkout(userId);
            right.Controls.Add(remove);right.Controls.Add(totalLabel);right.Controls.Add(payLabel);right.Controls.Add(paid);right.Controls.Add(checkout);
            Controls.Add(right);
        }

        private void StyleGrid(DataGridView g)
        {
            g.EnableHeadersVisualStyles=false;g.ColumnHeadersDefaultCellStyle.BackColor=Theme.SurfaceAlt;g.ColumnHeadersDefaultCellStyle.ForeColor=Theme.Muted;
            g.DefaultCellStyle.BackColor=Theme.Surface;g.DefaultCellStyle.ForeColor=Theme.Text;g.DefaultCellStyle.SelectionBackColor=Theme.Primary;g.DefaultCellStyle.SelectionForeColor=Color.White;g.GridColor=Theme.Border;
        }

        private void LoadProducts(){try{products.DataSource=repo.SearchProducts(search==null?"":search.Text);}catch(Exception ex){if(IsHandleCreated)MessageBox.Show(ex.Message,"Database");}}
        private void Products_CellDoubleClick(object sender,DataGridViewCellEventArgs e)
        {
            if(e.RowIndex<0)return;
            DataGridViewRow r=products.Rows[e.RowIndex];
            int id=Convert.ToInt32(r.Cells["product_id"].Value),stock=Convert.ToInt32(r.Cells["stock_qty"].Value);
            if(stock<=0){MessageBox.Show("Stok produk habis.");return;}
            foreach(DataRow item in cart.Rows) if((int)item["product_id"]==id){if((int)item["quantity"]>=stock){MessageBox.Show("Jumlah melebihi stok.");return;}item["quantity"]=(int)item["quantity"]+1;item["line_total"]=(decimal)item["unit_price"]*(int)item["quantity"];UpdateTotal();return;}
            decimal price=Convert.ToDecimal(r.Cells["selling_price"].Value);
            cart.Rows.Add(id,r.Cells["product_code"].Value.ToString(),r.Cells["product_name"].Value.ToString(),1,price,price);
            UpdateTotal();
        }
        private decimal GetTotal(){decimal total=0;foreach(DataRow r in cart.Rows)total+=(decimal)r["line_total"];return total;}
        private void UpdateTotal(){totalLabel.Text="Total: Rp "+GetTotal().ToString("N0");}
        private void Checkout(int userId)
        {
            decimal money;
            if(!Decimal.TryParse(paid.Text,out money)){MessageBox.Show("Masukkan nominal pembayaran yang valid.");return;}
            try
            {
                string invoice=repo.Checkout(userId,"CASH",money,cart);
                MessageBox.Show("Transaksi berhasil. Nomor invoice: "+invoice+"\nKembalian: Rp "+(money-GetTotal()).ToString("N0"),"NEXPOS",MessageBoxButtons.OK,MessageBoxIcon.Information);
                cart.Clear();UpdateTotal();LoadProducts();
            }
            catch(Exception ex){MessageBox.Show(ex.Message,"Transaksi gagal",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
    }
}
