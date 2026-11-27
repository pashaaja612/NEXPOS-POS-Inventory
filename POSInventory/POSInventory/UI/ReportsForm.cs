using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using POSInventory.DAL;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    public class ReportsForm : Form
    {
        private InventoryRepository repo=new InventoryRepository();
        private DataGridView grid;
        public ReportsForm(){Text="NEXPOS - Laporan";WindowState=FormWindowState.Maximized;BackColor=Theme.Background;Build();LoadReport();}
        private void Build()
        {
            var head=new Panel{Dock=DockStyle.Top,Height=72,BackColor=Theme.Surface};
            head.Controls.Add(new Label{Text="Laporan Penjualan",Location=new Point(24,18),AutoSize=true,Font=new Font("Segoe UI",18,FontStyle.Bold),ForeColor=Theme.Text});Controls.Add(head);
            var export=new Button{Text="Ekspor CSV",Location=new Point(25,95),Size=new Size(120,36),BackColor=Theme.Primary,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
            export.Click+=(s,e)=>ExportCsv();
            grid=new DataGridView{Location=new Point(25,150),Size=new Size(1100,520),Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Theme.Surface,BorderStyle=BorderStyle.None};
            grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=Theme.SurfaceAlt;grid.ColumnHeadersDefaultCellStyle.ForeColor=Theme.Muted;grid.DefaultCellStyle.BackColor=Theme.Surface;grid.DefaultCellStyle.ForeColor=Theme.Text;grid.DefaultCellStyle.SelectionBackColor=Theme.Primary;grid.DefaultCellStyle.SelectionForeColor=Color.White;grid.GridColor=Theme.Border;
            Controls.Add(export);Controls.Add(grid);
        }
        private void LoadReport(){try{grid.DataSource=repo.GetSalesReport();}catch(Exception ex){MessageBox.Show(ex.Message,"Database");}}
        private void ExportCsv()
        {
            if(grid.DataSource==null){MessageBox.Show("Tidak ada data untuk diekspor.");return;}
            using(var dialog=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="laporan_penjualan.csv"})
            {
                if(dialog.ShowDialog()!=DialogResult.OK)return;
                DataTable dt=(DataTable)grid.DataSource;
                using(var writer=new System.IO.StreamWriter(dialog.FileName,false,System.Text.Encoding.UTF8))
                {
                    for(int c=0;c<dt.Columns.Count;c++){if(c>0)writer.Write(",");writer.Write("\""+dt.Columns[c].ColumnName.Replace("\"","\"\"")+"\"");}writer.WriteLine();
                    foreach(DataRow row in dt.Rows){for(int c=0;c<dt.Columns.Count;c++){if(c>0)writer.Write(",");writer.Write("\""+Convert.ToString(row[c]).Replace("\"","\"\"")+"\"");}writer.WriteLine();}
                }
                MessageBox.Show("Laporan berhasil diekspor.");
            }
        }
    }
}
