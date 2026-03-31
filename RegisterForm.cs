#nullable disable
using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace TvzStudio
{
    public partial class RegisterForm : Form
    {
        // SSMS Bağlantı dizen (LoginForm'daki ile aynı)
        private string sqlBaglanti = @"Server=AHMETB\SQL1;Database=TvzDb;Trusted_Connection=True;";

        private TextBox txtKullanici;
        private TextBox txtSifre;
        private TextBox txtSifreTekrar;
        private Button btnKayitOl;
        private Label lblGirisYap;
        private Label lblHata;

        public RegisterForm()
        {
            ModernKayitEkraniniKur();
        }

        private void ModernKayitEkraniniKur()
        {
            this.Text = "TVZ Studio - Yeni Kayıt";
            this.Size = new Size(400, 550);
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            Label lblBaslik = new Label() { Text = "YENİ HESAP OLUŞTUR", ForeColor = Color.FromArgb(0, 122, 204), Font = new Font("Segoe UI", 18, FontStyle.Bold), AutoSize = true, Location = new Point(50, 30) };

            Label lblKullanici = new Label() { Text = "Kullanıcı Adı (veya E-Mail):", ForeColor = Color.Gray, Font = new Font("Segoe UI", 10), Location = new Point(50, 100), AutoSize = true };
            txtKullanici = new TextBox() { Location = new Point(50, 130), Size = new Size(280, 30), Font = new Font("Segoe UI", 12), BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };

            Label lblSifre = new Label() { Text = "Şifre:", ForeColor = Color.Gray, Font = new Font("Segoe UI", 10), Location = new Point(50, 180), AutoSize = true };
            txtSifre = new TextBox() { Location = new Point(50, 210), Size = new Size(280, 30), Font = new Font("Segoe UI", 12), BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, PasswordChar = '•' };

            Label lblSifreTekrar = new Label() { Text = "Şifreyi Tekrar Girin:", ForeColor = Color.Gray, Font = new Font("Segoe UI", 10), Location = new Point(50, 260), AutoSize = true };
            txtSifreTekrar = new TextBox() { Location = new Point(50, 290), Size = new Size(280, 30), Font = new Font("Segoe UI", 12), BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle, PasswordChar = '•' };

            lblHata = new Label() { Text = "", ForeColor = Color.FromArgb(244, 71, 71), Font = new Font("Segoe UI", 9), Location = new Point(50, 335), Size = new Size(280, 20), TextAlign = ContentAlignment.MiddleCenter };

            btnKayitOl = new Button() { Text = "KAYIT OL", Location = new Point(50, 370), Size = new Size(280, 45), Font = new Font("Segoe UI", 12, FontStyle.Bold), BackColor = Color.FromArgb(0, 150, 136), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            btnKayitOl.FlatAppearance.BorderSize = 0;
            btnKayitOl.Click += BtnKayitOl_Click;

            lblGirisYap = new Label() { Text = "Zaten hesabın var mı? Giriş Yap", ForeColor = Color.LightGray, Font = new Font("Segoe UI", 9, FontStyle.Underline), AutoSize = true, Location = new Point(95, 440), Cursor = Cursors.Hand };
            lblGirisYap.Click += LblGirisYap_Click;

            this.Controls.Add(lblBaslik);
            this.Controls.Add(lblKullanici);
            this.Controls.Add(txtKullanici);
            this.Controls.Add(lblSifre);
            this.Controls.Add(txtSifre);
            this.Controls.Add(lblSifreTekrar);
            this.Controls.Add(txtSifreTekrar);
            this.Controls.Add(lblHata);
            this.Controls.Add(btnKayitOl);
            this.Controls.Add(lblGirisYap);
        }

        private void BtnKayitOl_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtKullanici.Text) || string.IsNullOrWhiteSpace(txtSifre.Text))
            {
                lblHata.Text = "Tüm alanları doldurmalısın!";
                return;
            }

            if (txtSifre.Text != txtSifreTekrar.Text)
            {
                lblHata.Text = "Şifreler birbiriyle eşleşmiyor!";
                return;
            }

            try
            {
                using (SqlConnection baglanti = new SqlConnection(sqlBaglanti))
                {
                    baglanti.Open();

                    // Önce bu kullanıcı adıyla başka biri var mı kontrol et
                    string kontrolSorgu = "SELECT COUNT(*) FROM Kullanicilar WHERE KullaniciAdi=@kadi";
                    using (SqlCommand kontrolKomut = new SqlCommand(kontrolSorgu, baglanti))
                    {
                        kontrolKomut.Parameters.AddWithValue("@kadi", txtKullanici.Text);
                        int kayitSayisi = (int)kontrolKomut.ExecuteScalar();

                        if (kayitSayisi > 0)
                        {
                            lblHata.Text = "Bu kullanıcı adı zaten alınmış!";
                            return;
                        }
                    }

                    // Eğer yoksa, yeni kullanıcıyı "Kullanici" rolüyle SQL'e kaydet
                    string kayitSorgu = "INSERT INTO Kullanicilar (KullaniciAdi, Sifre, Rol) VALUES (@kadi, @sifre, 'Kullanici')";
                    using (SqlCommand komut = new SqlCommand(kayitSorgu, baglanti))
                    {
                        komut.Parameters.AddWithValue("@kadi", txtKullanici.Text);
                        komut.Parameters.AddWithValue("@sifre", txtSifre.Text);
                        komut.ExecuteNonQuery();

                        MessageBox.Show("Kayıt başarıyla oluşturuldu! Şimdi giriş yapabilirsin.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        // Giriş ekranına geri dön
                        LoginForm login = new LoginForm();
                        login.Show();
                        this.Hide();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veritabanı hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LblGirisYap_Click(object sender, EventArgs e)
        {
            LoginForm login = new LoginForm();
            login.Show();
            this.Hide();
        }
    }
}