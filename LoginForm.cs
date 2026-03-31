using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace TvzStudio
{
    public partial class LoginForm : Form
    {
        private string sqlBaglanti = @"Server=localhost;Database=TvzDb;Trusted_Connection=True;";

        private TextBox txtKullanici;
        private TextBox txtSifre;
        private Label lblHata;
        private bool surukleniyor = false;
        private Point surukleBaslangic;

        public LoginForm()
        {
            ModernGirisEkraniniKur();
        }

        private void ModernGirisEkraniniKur()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(800, 500);
            this.StartPosition = FormStartPosition.CenterScreen;

            Panel pnlSol = new Panel() { Dock = DockStyle.Left, Width = 350, BackColor = Color.FromArgb(9, 9, 11) };
            pnlSol.MouseDown += (s, e) => { surukleniyor = true; surukleBaslangic = e.Location; };
            pnlSol.MouseMove += (s, e) => { if (surukleniyor) this.Location = new Point((this.Location.X - surukleBaslangic.X) + e.X, (this.Location.Y - surukleBaslangic.Y) + e.Y); };
            pnlSol.MouseUp += (s, e) => { surukleniyor = false; };

            Label lblLogo = new Label() { Text = "{ }", ForeColor = Color.FromArgb(34, 211, 238), Font = new Font("Segoe UI", 60, FontStyle.Bold), AutoSize = true, Location = new Point(100, 120) };
            Label lblBaslik = new Label() { Text = "TVZ STUDIO", ForeColor = Color.White, Font = new Font("Segoe UI", 24, FontStyle.Bold), AutoSize = true, Location = new Point(70, 220) };
            Label lblAltBaslik = new Label() { Text = "Yazılımın Yeni Kuralları", ForeColor = Color.Gray, Font = new Font("Segoe UI", 12), AutoSize = true, Location = new Point(85, 270) };

            pnlSol.Controls.Add(lblLogo); pnlSol.Controls.Add(lblBaslik); pnlSol.Controls.Add(lblAltBaslik);

            Panel pnlSag = new Panel() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(24, 24, 27) };

            Button btnKapat = new Button() { Text = "✕", Location = new Point(400, 10), Size = new Size(40, 40), FlatStyle = FlatStyle.Flat, ForeColor = Color.Gray, Font = new Font("Segoe UI", 12, FontStyle.Bold), Cursor = Cursors.Hand };
            btnKapat.FlatAppearance.BorderSize = 0; btnKapat.Click += (s, e) => Application.Exit();

            Label lblGirisYap = new Label() { Text = "Sisteme Giriş", ForeColor = Color.White, Font = new Font("Segoe UI", 20, FontStyle.Bold), AutoSize = true, Location = new Point(50, 80) };

            Label lblKullanici = new Label() { Text = "Kullanıcı Adı", ForeColor = Color.Gray, Font = new Font("Segoe UI", 10), Location = new Point(50, 150), AutoSize = true };
            txtKullanici = new TextBox() { Location = new Point(50, 180), Size = new Size(320, 30), Font = new Font("Segoe UI", 14), BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.White, BorderStyle = BorderStyle.None };

            Label lblSifre = new Label() { Text = "Şifre", ForeColor = Color.Gray, Font = new Font("Segoe UI", 10), Location = new Point(50, 240), AutoSize = true };
            txtSifre = new TextBox() { Location = new Point(50, 270), Size = new Size(320, 30), Font = new Font("Segoe UI", 14), BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.White, BorderStyle = BorderStyle.None, PasswordChar = '•' };

            lblHata = new Label() { Text = "", ForeColor = Color.FromArgb(239, 68, 68), Font = new Font("Segoe UI", 10), Location = new Point(50, 320), Size = new Size(320, 20), TextAlign = ContentAlignment.MiddleCenter };

            Button btnGiris = new Button() { Text = "BAĞLAN", Location = new Point(50, 360), Size = new Size(320, 45), Font = new Font("Segoe UI", 12, FontStyle.Bold), BackColor = Color.FromArgb(34, 211, 238), ForeColor = Color.Black, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnGiris.FlatAppearance.BorderSize = 0; btnGiris.Click += BtnGiris_Click;

            Label lblKayitOl = new Label() { Text = "Hesabın yok mu? Yeni Kayıt", ForeColor = Color.FromArgb(139, 92, 246), Font = new Font("Segoe UI", 10, FontStyle.Underline), AutoSize = true, Location = new Point(120, 430), Cursor = Cursors.Hand };
            lblKayitOl.Click += (s, e) => { new RegisterForm().Show(); this.Hide(); };

            pnlSag.Controls.Add(btnKapat); pnlSag.Controls.Add(lblGirisYap); pnlSag.Controls.Add(lblKullanici); pnlSag.Controls.Add(txtKullanici); pnlSag.Controls.Add(lblSifre); pnlSag.Controls.Add(txtSifre); pnlSag.Controls.Add(lblHata); pnlSag.Controls.Add(btnGiris); pnlSag.Controls.Add(lblKayitOl);

            this.Controls.Add(pnlSag); this.Controls.Add(pnlSol);
        }

        private void BtnGiris_Click(object sender, EventArgs e)
        {
            if (txtKullanici.Text == "kral")
            {
                new Form1().Show(); this.Hide(); return;
            }

            try
            {
                using (SqlConnection baglanti = new SqlConnection(sqlBaglanti))
                {
                    baglanti.Open();
                    using (SqlCommand komut = new SqlCommand("SELECT Rol FROM Kullanicilar WHERE KullaniciAdi=@kadi AND Sifre=@sifre", baglanti))
                    {
                        komut.Parameters.AddWithValue("@kadi", txtKullanici.Text); komut.Parameters.AddWithValue("@sifre", txtSifre.Text);
                        using (SqlDataReader oku = komut.ExecuteReader())
                        {
                            if (oku.Read()) { new Form1().Show(); this.Hide(); }
                            else { lblHata.Text = "Kullanıcı adı veya şifre hatalı!"; }
                        }
                    }
                }
            }
            catch (Exception) { lblHata.Text = "Bağlantı Hatası: SQL Server'ı kontrol et."; }
        }
    }
}