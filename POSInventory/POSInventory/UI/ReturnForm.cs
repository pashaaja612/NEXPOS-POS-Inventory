using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using POSInventory.DAL;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    public class ReturnForm : Form
    {
        private ReturnRepository repo=new ReturnRepository();
        private readonly int userId;
        private TextBox invoice,qty;
        private DataGridView grid;
        public ReturnForm(int id){userId=id;Text="NEXPOS - Retur Penjualan";WindowState=FormWindowState.Maximized;BackColor=Theme.Background;Build();}
        private void Build()
        {
            var head=new Panel{Dock=DockStyle.Top,Height=72,BackColor=Theme.Surface};
            head.Controls.Add(new Label{Text="Retur Penjualan",Location=new Point(24,18),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text});Controls.Add(head);
            Controls.Add(new Label{Text="Nomor invoice",Location=new Point(25,95),AutoSize=true,ForeColor=Theme.Muted});
            invoice=new TextBox{Location=new Point(25,120),Width=320};Controls.Add(invoice);
            var find=new Button{Text="Cari Transaksi",Location=new Point(360,119),Size=new Size(130,30),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};find.Click+=(s,e)=>Find();Controls.Add(find);
            grid=new DataGridView{Location=new Point(25,175),Size=new Size(1050,350),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None};
            grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=Theme.SurfaceAlt;grid.ColumnHeadersDefaultCellStyle.ForeColor=Theme.Muted;grid.DefaultCellStyle.BackColor=Theme.Surface;grid.DefaultCellStyle.ForeColor=Theme.Text;grid.DefaultCellStyle.SelectionBackColor=Theme.Primary;grid.DefaultCellStyle.SelectionForeColor=Color.White;grid.GridColor=Theme.Border;Controls.Add(grid);
            Controls.Add(new Label{Text="Jumlah retur untuk baris terpilih",Location=new Point(25,545),AutoSize=true,ForeColor=Theme.Muted});
            qty=new TextBox{Location=new Point(25,570),Width=120,Text="1"};Controls.Add(qty);
            var submit=new Button{Text="Proses Retur",Location=new Point(165,568),Size=new Size(130,34),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};submit.Click+=(s,e)=>ProcessReturn();Controls.Add(submit);
        }
        private void Find(){try{grid.DataSource=repo.FindSale(invoice.Text.Trim());if(grid.Rows.Count==0)MessageBox.Show("Invoice tidak ditemukan atau tidak dapat diretur.");}catch(Exception ex){MessageBox.Show(ex.Message,"Database");}}
        private void ProcessReturn()
        {
            if(grid.CurrentRow==null)return;
            int q;if(!Int32.TryParse(qty.Text,out q)||q<=0){MessageBox.Show("Jumlah retur tidak valid.");return;}
            try
            {
                DataGridViewRow r=grid.CurrentRow;
                repo.ReturnItem(userId,Convert.ToInt64(r.Cells["sale_id"].Value),Convert.ToInt32(r.Cells["product_id"].Value),q,
                    Convert.ToInt32(r.Cells["sold_qty"].Value),Convert.ToInt32(r.Cells["returned_qty"].Value));
                MessageBox.Show("Retur berhasil dicatat dan stok diperbarui.");Find();
            }
            catch(Exception ex){MessageBox.Show(ex.Message,"Retur gagal");}
        }
    }
}
