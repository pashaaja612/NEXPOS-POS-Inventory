using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using POSInventory.DAL;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    public class PurchaseForm : Form
    {
        private PurchaseRepository repo=new PurchaseRepository();
        private ComboBox supplier,product;
        private TextBox qty,cost;
        private readonly int userId;
        public PurchaseForm(int id){userId=id;Text="NEXPOS - Pembelian";StartPosition=FormStartPosition.CenterParent;Size=new Size(720,520);BackColor=Theme.Background;Build();LoadData();}
        private void Build()
        {
            var title=new Label{Text="Pembelian & Penerimaan Stok",Location=new Point(28,25),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text};
            Controls.Add(title);
            AddLabel("Supplier",70);supplier=new ComboBox{Location=new Point(30,98),Width=620,DropDownStyle=ComboBoxStyle.DropDownList};Controls.Add(supplier);
            AddLabel("Produk",145);product=new ComboBox{Location=new Point(30,173),Width=620,DropDownStyle=ComboBoxStyle.DropDownList};Controls.Add(product);
            AddLabel("Jumlah diterima",220);qty=new TextBox{Location=new Point(30,248),Width=290,Text="1"};Controls.Add(qty);
            AddLabel("Harga beli per unit",220,350);cost=new TextBox{Location=new Point(350,248),Width=300,Text="0"};Controls.Add(cost);
            var info=new Label{Text="Simpan akan mencatat pembelian dan menambah stok dalam satu transaksi database.",Location=new Point(30,310),Size=new Size(620,45),ForeColor=Theme.Muted};Controls.Add(info);
            var save=new Button{Text="Simpan & Terima Barang",Location=new Point(30,380),Size=new Size(220,44),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};save.Click+=Save_Click;Controls.Add(save);
        }
        private void AddLabel(string text,int y,int x=30){Controls.Add(new Label{Text=text,Location=new Point(x,y),AutoSize=true,ForeColor=Theme.Muted});}
        private void LoadData(){try{supplier.DataSource=repo.GetSuppliers();supplier.DisplayMember="supplier_name";supplier.ValueMember="supplier_id";product.DataSource=repo.GetProducts();product.DisplayMember="product_name";product.ValueMember="product_id";if(product.SelectedItem is DataRowView){cost.Text=Convert.ToDecimal(((DataRowView)product.SelectedItem)["purchase_price"]).ToString("0.##");}}catch(Exception ex){MessageBox.Show(ex.Message,"Database");}}
        private void Save_Click(object sender,EventArgs e)
        {
            int q;decimal c;
            if(supplier.SelectedValue==null||product.SelectedValue==null||!Int32.TryParse(qty.Text,out q)||!Decimal.TryParse(cost.Text,out c)||q<=0||c<0){MessageBox.Show("Periksa supplier, produk, jumlah, dan harga beli.");return;}
            try{repo.ReceivePurchase(userId,Convert.ToInt32(supplier.SelectedValue),Convert.ToInt32(product.SelectedValue),q,c);MessageBox.Show("Pembelian dicatat dan stok berhasil diperbarui.","NEXPOS");}
            catch(Exception ex){MessageBox.Show(ex.Message,"Pembelian gagal");}
        }
    }
}
