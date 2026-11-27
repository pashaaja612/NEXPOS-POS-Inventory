using System;
using System.Drawing;
using System.Windows.Forms;
using POSInventory.BLL;
using POSInventory.Helpers;

namespace POSInventory.UI
{
    public class LoginForm : Form
    {
        private TextBox txtUsername, txtPassword;
        private Label lblError;
        private readonly AuthService auth = new AuthService();

        public LoginForm()
        {
            Text = "NEXPOS - Login";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(900, 560);
            BackColor = Theme.Background;
            BuildUi();
        }

        private void BuildUi()
        {
            var left = new Panel { Dock=DockStyle.Left, Width=390, BackColor=Theme.Sidebar };
            var brand = new Label { Text="NEXPOS", Font=new Font("Segoe UI",28,FontStyle.Bold), ForeColor=Color.White, AutoSize=true, Location=new Point(48,190) };
            var tagline = new Label { Text="POINT OF SALE\n& INVENTORY MANAGEMENT", Font=new Font("Segoe UI",11), ForeColor=Theme.Muted, AutoSize=true, Location=new Point(52,245) };
            left.Controls.Add(brand); left.Controls.Add(tagline);
            Controls.Add(left);

            var title = new Label { Text="Selamat datang", Font=new Font("Segoe UI",22,FontStyle.Bold), ForeColor=Theme.Text, AutoSize=true, Location=new Point(470,115) };
            var desc = new Label { Text="Masuk untuk melanjutkan ke dashboard.", Font=new Font("Segoe UI",9), ForeColor=Theme.Muted, AutoSize=true, Location=new Point(473,158) };
            var userLabel = new Label { Text="USERNAME", Font=new Font("Segoe UI",8,FontStyle.Bold), ForeColor=Theme.Muted, Location=new Point(475,220), AutoSize=true };
            txtUsername = MakeInput(475,245);
            var passLabel = new Label { Text="PASSWORD", Font=new Font("Segoe UI",8,FontStyle.Bold), ForeColor=Theme.Muted, Location=new Point(475,310), AutoSize=true };
            txtPassword = MakeInput(475,335); txtPassword.UseSystemPasswordChar=true;
            var login = new Button { Text="Masuk", Location=new Point(475,405), Size=new Size(330,44), BackColor=Theme.Primary, ForeColor=Color.White, FlatStyle=FlatStyle.Flat, Font=new Font("Segoe UI",10,FontStyle.Bold), Cursor=Cursors.Hand };
            login.FlatAppearance.BorderSize=0; login.Click += Login_Click;
            lblError = new Label { Location=new Point(475,460), Size=new Size(340,38), ForeColor=Color.Red, Font=new Font("Segoe UI",8.5F) };
            Controls.Add(title); Controls.Add(desc); Controls.Add(userLabel); Controls.Add(txtUsername);
            Controls.Add(passLabel); Controls.Add(txtPassword); Controls.Add(login); Controls.Add(lblError);
            AcceptButton=login;
        }

        private TextBox MakeInput(int x,int y)
        {
            return new TextBox { Location=new Point(x,y), Size=new Size(330,36), Font=new Font("Segoe UI",11), BackColor=Theme.Surface, ForeColor=Theme.Text, BorderStyle=BorderStyle.FixedSingle };
        }

        private void Login_Click(object sender,EventArgs e)
        {
            try
            {
                var result=auth.Login(txtUsername.Text,txtPassword.Text);
                if(!result.Success){lblError.Text=result.Message;return;}
                Hide();
                using(var dashboard=new DashboardForm(result.UserId,result.FullName,result.RoleName))
                    dashboard.ShowDialog();
                Close();
            }
            catch(Exception ex)
            {
                lblError.Text="Tidak dapat terhubung ke database. Periksa MySQL dan konfigurasi.";
                MessageBox.Show(ex.Message,"Kesalahan koneksi",MessageBoxButtons.OK,MessageBoxIcon.Error);
            }
        }
    }
}
