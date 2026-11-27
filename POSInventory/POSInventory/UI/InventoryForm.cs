using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using POSInventory.DAL;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    public class InventoryForm : Form
    {
        private InventoryRepository repo=new InventoryRepository();
        private DataGridView grid;
        private Button stockButton,movementButton;
        public InventoryForm(){Text="NEXPOS - Inventori";WindowState=FormWindowState.Maximized;BackColor=Theme.Background;Build();LoadStock();}
        private void Build()
        {
            var head=new Panel{Dock=DockStyle.Top,Height=72,BackColor=Theme.Surface};
            head.Controls.Add(new Label{Text="Inventori & Kartu Stok",Location=new Point(24,18),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text});Controls.Add(head);
            stockButton=new Button{Text="Ringkasan Stok",Location=new Point(25,95),Size=new Size(145,36),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            movementButton=new Button{Text="Riwayat Pergerakan",Location=new Point(180,95),Size=new Size(170,36),BackColor=Theme.Surface,ForeColor=Theme.Text,FlatStyle=FlatStyle.Flat};
            stockButton.Click+=(s,e)=>LoadStock();movementButton.Click+=(s,e)=>LoadMovements();
            grid=new DataGridView{Location=new Point(25,150),Size=new Size(1100,520),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None};
            grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=Theme.SurfaceAlt;grid.ColumnHeadersDefaultCellStyle.ForeColor=Theme.Muted;grid.DefaultCellStyle.BackColor=Theme.Surface;grid.DefaultCellStyle.ForeColor=Theme.Text;grid.DefaultCellStyle.SelectionBackColor=Theme.Primary;grid.DefaultCellStyle.SelectionForeColor=Color.White;grid.GridColor=Theme.Border;
            Controls.Add(stockButton);Controls.Add(movementButton);Controls.Add(grid);
        }
        private void LoadStock(){try{grid.DataSource=repo.GetStock();}catch(Exception ex){MessageBox.Show(ex.Message,"Database");}}
        private void LoadMovements(){try{grid.DataSource=repo.GetMovements();}catch(Exception ex){MessageBox.Show(ex.Message,"Database");}}
    }
}
