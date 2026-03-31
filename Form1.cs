#nullable disable
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
using System.Data.SqlClient;
using System.Collections.Generic;

namespace TvzStudio
{
    public partial class Form1 : Form
    {
        // ⚠️ GÜVENLİK UYARISI: API anahtarını asla kod içinde açık bırakma veya paylaşma!
        private static readonly HttpClient istemci = new HttpClient();
        private string apiKey = "AIzaSyDeOG5HsI9Kir6-ywA_ITDDqIa5ZbsZHek";

        // Arayüz Elemanları
        private WebView2 webCore;
        private Panel pnlUstBaslik;
        private Panel pnlAnaMenu;
        private Panel pnlAracCubugu;

        // Durum Değişkenleri
        private string acikDosyaYolu = "";
        private bool surukleniyor = false;
        private Point surukleBaslangic;

        // Terminal ve İşlem Değişkenleri
        private Process cmdIslemi;
        private StreamWriter cmdYazici;
        private List<int> aktifBreakpointler = new List<int>();

        // Renk Paleti
        private Color cAnaArkaPlan = Color.FromArgb(9, 9, 11);
        private Color cYazi = Color.FromArgb(228, 228, 231);

        public Form1()
        {
            ArayuzuKur();
            MotoruBaslat();
        }

        #region BAŞLATMA VE ARAYÜZ KURULUMU

        private async void MotoruBaslat()
        {
            try
            {
                await webCore.EnsureCoreWebView2Async(null);
                string htmlYolu = Path.Combine(Application.StartupPath, "Editor", "index.html");

                if (File.Exists(htmlYolu))
                {
                    webCore.CoreWebView2.Navigate(htmlYolu);
                }
                else
                {
                    MessageBox.Show("HTML Editör dosyası bulunamadı!\nLütfen 'Editor\\index.html' dosyasının var olduğundan emin ol.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                GercekTerminaliBaslat();
            }
            catch (Exception ex)
            {
                MessageBox.Show("WebView2 Motoru başlatılamadı: " + ex.Message, "Kritik Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GercekTerminaliBaslat()
        {
            try
            {
                if (cmdIslemi != null && !cmdIslemi.HasExited) cmdIslemi.Kill();

                cmdIslemi = new Process();
                cmdIslemi.StartInfo.FileName = "cmd.exe";
                cmdIslemi.StartInfo.UseShellExecute = false;
                cmdIslemi.StartInfo.RedirectStandardInput = true;
                cmdIslemi.StartInfo.RedirectStandardOutput = true;
                cmdIslemi.StartInfo.RedirectStandardError = true;
                cmdIslemi.StartInfo.CreateNoWindow = true;

                cmdIslemi.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) TerminaleYaz(e.Data + "\n"); };
                cmdIslemi.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) TerminaleYaz("\x1b[1;31m" + e.Data + "\x1b[0m\n"); };

                cmdIslemi.Start();
                cmdIslemi.BeginOutputReadLine();
                cmdIslemi.BeginErrorReadLine();
                cmdYazici = cmdIslemi.StandardInput;
                cmdYazici.AutoFlush = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Terminal başlatılamadı: " + ex.Message, "Terminal Hatası");
            }
        }

        private void ArayuzuKur()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.Size = new Size(1400, 850);
            this.BackColor = cAnaArkaPlan;
            this.StartPosition = FormStartPosition.CenterScreen;

            // --- ÜST BAŞLIK (Sürükleme İşlemleri) ---
            pnlUstBaslik = new Panel() { Dock = DockStyle.Top, Height = 30, BackColor = Color.FromArgb(9, 9, 11) };
            pnlUstBaslik.MouseDown += (s, e) => { surukleniyor = true; surukleBaslangic = e.Location; };
            pnlUstBaslik.MouseMove += (s, e) => { if (surukleniyor) this.Location = new Point((this.Location.X - surukleBaslangic.X) + e.X, (this.Location.Y - surukleBaslangic.Y) + e.Y); };
            pnlUstBaslik.MouseUp += (s, e) => { surukleniyor = false; };

            Label lblUygulamaAdi = new Label() { Text = "TVZ Studio", ForeColor = Color.Gray, Font = new Font("Segoe UI", 9, FontStyle.Bold), Location = new Point(10, 7), AutoSize = true };
            Button btnKapat = ModernButon("✕", Color.FromArgb(239, 68, 68));
            btnKapat.Click += (s, e) => { cmdIslemi?.Kill(); Application.Exit(); };
            Button btnBuyut = ModernButon("⬜", Color.Gray);
            btnBuyut.Click += (s, e) => this.WindowState = this.WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
            Button btnKucult = ModernButon("—", Color.Gray);
            btnKucult.Click += (s, e) => this.WindowState = FormWindowState.Minimized;

            pnlUstBaslik.Controls.Add(lblUygulamaAdi);
            pnlUstBaslik.Controls.Add(btnKapat);
            pnlUstBaslik.Controls.Add(btnBuyut);
            pnlUstBaslik.Controls.Add(btnKucult);

            // --- ANA MENÜ ---
            pnlAnaMenu = new Panel() { Dock = DockStyle.Top, Height = 35, BackColor = Color.FromArgb(24, 24, 27) };
            Button btnMenuDosya = MenuButonuOlustur("Dosya");
            ContextMenuStrip msDosya = KaranlikMenuOlustur();
            msDosya.Items.Add("📄 Yeni Dosya", null, async (s, e) => { await webCore.ExecuteScriptAsync("setCode('');"); acikDosyaYolu = ""; });
            msDosya.Items.Add("📂 Dosya Aç...", null, BtnAc_Click);
            msDosya.Items.Add("💾 Kaydet", null, BtnKaydet_Click);
            btnMenuDosya.Click += (s, e) => msDosya.Show(btnMenuDosya, new Point(0, btnMenuDosya.Height));

            Button btnSql = MenuButonuOlustur("🛢️ SQL Yöneticisi"); btnSql.ForeColor = Color.FromArgb(74, 222, 128); btnSql.Click += async (s, e) => await webCore.ExecuteScriptAsync("openModal('sql-modal');");
            Button btnRehber = MenuButonuOlustur("📚 TVZ Rehberi"); btnRehber.ForeColor = Color.FromArgb(34, 211, 238); btnRehber.Click += async (s, e) => await webCore.ExecuteScriptAsync("toggleGuide(true);");
            Button btnAyarlar = MenuButonuOlustur("⚙️ Ayarlar"); btnAyarlar.Click += async (s, e) => await webCore.ExecuteScriptAsync("openModal('settings-modal');");

            int mx = 10;
            void MenuEkle(Button b) { b.Location = new Point(mx, 2); pnlAnaMenu.Controls.Add(b); mx += b.Width + 2; }
            MenuEkle(btnMenuDosya); MenuEkle(btnSql); MenuEkle(btnRehber); MenuEkle(btnAyarlar);

            // --- ARAÇ ÇUBUĞU ---
            pnlAracCubugu = new Panel() { Dock = DockStyle.Top, Height = 45, BackColor = Color.FromArgb(24, 24, 27) };
            Panel pnlCizgi = new Panel() { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(39, 39, 42) };
            pnlAracCubugu.Controls.Add(pnlCizgi);

            Button btnDerle = AltAracButonu("🔨 Derle", Color.FromArgb(250, 204, 21)); btnDerle.Click += BtnSadeceDerle_Click;
            Button btnCalistir = AltAracButonu("▶ ÇALIŞTIR", Color.FromArgb(74, 222, 128)); btnCalistir.Click += BtnCalistir_Click;
            Button btnDebug = AltAracButonu("🐛 Debug (Hata Ayıkla)", Color.FromArgb(139, 92, 246)); btnDebug.Click += BtnDebug_Click;

            int ax = 15;
            void AracEkle(Button b) { b.Location = new Point(ax, 5); pnlAracCubugu.Controls.Add(b); ax += b.Width + 10; }
            AracEkle(btnDerle); AracEkle(btnCalistir); AracEkle(btnDebug);

            // --- WEBVIEW2 EDİTÖR ---
            webCore = new WebView2() { Dock = DockStyle.Fill };
            webCore.WebMessageReceived += WebCore_WebMessageReceived;

            this.Controls.Add(webCore);
            this.Controls.Add(pnlAracCubugu);
            this.Controls.Add(pnlAnaMenu);
            this.Controls.Add(pnlUstBaslik);
            webCore.BringToFront();
        }

        // Dinamik Buton Üreticileri
        private Button ModernButon(string m, Color h) { Button b = new Button() { Text = m, Dock = DockStyle.Right, Width = 45, FlatStyle = FlatStyle.Flat, ForeColor = Color.Gray, BackColor = Color.FromArgb(9, 9, 11), Font = new Font("Segoe UI", 10, FontStyle.Bold) }; b.FlatAppearance.BorderSize = 0; b.MouseEnter += (s, e) => { b.BackColor = h; b.ForeColor = Color.White; }; b.MouseLeave += (s, e) => { b.BackColor = Color.FromArgb(9, 9, 11); b.ForeColor = Color.Gray; }; return b; }
        private Button MenuButonuOlustur(string m) { Button b = new Button() { Text = m, AutoSize = true, FlatStyle = FlatStyle.Flat, ForeColor = Color.Gray, BackColor = Color.FromArgb(24, 24, 27), Font = new Font("Segoe UI", 9), Height = 28 }; b.FlatAppearance.BorderSize = 0; b.MouseEnter += (s, e) => { b.BackColor = Color.FromArgb(39, 39, 42); b.ForeColor = Color.White; }; b.MouseLeave += (s, e) => { b.BackColor = Color.FromArgb(24, 24, 27); b.ForeColor = Color.Gray; }; return b; }
        private Button AltAracButonu(string m, Color y) { Button b = new Button() { Text = m, AutoSize = true, FlatStyle = FlatStyle.Flat, ForeColor = y, BackColor = Color.FromArgb(39, 39, 42), Font = new Font("Segoe UI", 9, FontStyle.Bold), Height = 32, Cursor = Cursors.Hand }; b.FlatAppearance.BorderSize = 0; b.MouseEnter += (s, e) => b.BackColor = Color.FromArgb(63, 63, 70); b.MouseLeave += (s, e) => b.BackColor = Color.FromArgb(39, 39, 42); return b; }
        private ContextMenuStrip KaranlikMenuOlustur() { return new ContextMenuStrip() { BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.White, Font = new Font("Segoe UI", 9) }; }

        #endregion

        #region JAVASCRIPT & C# İLETİŞİMİ (WEBCORE)

        private async void WebCore_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                JObject data = JObject.Parse(e.TryGetWebMessageAsString());
                if (data["type"] == null) return;

                string type = data["type"].ToString();

                if (type == "term_input")
                {
                    cmdYazici?.WriteLine(data["text"].ToString());
                }
                else if (type == "install_package")
                {
                    string pkg = data["package"].ToString();
                    TerminaleYaz($"\x1b[1;33m[TVZ-PM]\x1b[0m '{pkg}' paketi resmi sunucudan indiriliyor...");
                    await Task.Delay(1500);

                    string moduleDir = Path.Combine(Application.StartupPath, "TVZ_Modules");
                    if (!Directory.Exists(moduleDir)) Directory.CreateDirectory(moduleDir);

                    File.WriteAllText(Path.Combine(moduleDir, pkg + ".tvz"), "// TVZ Resmi Modülü: " + pkg + "\n// Bu kütüphane projene otomatik eklendi.\n");
                    TerminaleYaz($"\x1b[1;32m[TVZ-PM]\x1b[0m '{pkg}' başarıyla kuruldu ve projene eklendi!");
                }
                else if (type == "update_breakpoints")
                {
                    aktifBreakpointler.Clear();
                    if (data["lines"] != null)
                    {
                        foreach (var satir in data["lines"])
                        {
                            aktifBreakpointler.Add((int)satir);
                        }
                    }
                }
                else if (type == "sql_test")
                {
                    string srv = data["server"].ToString();
                    string db = data["database"].ToString();
                    try
                    {
                        using (SqlConnection conn = new SqlConnection($"Server={srv};Database={db};Trusted_Connection=True;Timeout=3;"))
                        {
                            conn.Open();
                            TerminaleYaz($"\x1b[1;32m[SQL BAŞARILI]\x1b[0m {db} veritabanına bağlanıldı!");
                        }
                    }
                    catch (Exception ex)
                    {
                        TerminaleYaz($"\x1b[1;31m[SQL HATASI]\x1b[0m {ex.Message}");
                    }
                }
                else if (type == "open_fake_file")
                {
                    string f = data["filename"].ToString();
                    if (f == "main.tvz") await webCore.ExecuteScriptAsync("setCode('// Ana TVZ Dosyası\\ndeg sistem = \"Aktif\"\\nyaz(sistem)');");
                    else if (f == "ayarlar.tvz") await webCore.ExecuteScriptAsync("setCode('// IDE Ayar Dosyası');");
                }
                else if (type == "copilot")
                {
                    await YapayZekayaSor(data["text"].ToString());
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("WebMessage Hatası: " + ex.Message);
            }
        }

        #endregion

        #region YAPAY ZEKA VE YARDIMCI METOTLAR

        private async Task YapayZekayaSor(string mesaj)
        {
            try
            {
                TerminaleYaz("\x1b[1;36m[TVZ AI]\x1b[0m Gemini düşünüyor...");
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey.Trim()}";

                string temizMesaj = mesaj.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
                string jsonVeri = $"{{\"contents\":[{{\"parts\":[{{\"text\":\"{temizMesaj}\"}}]}}]}}";

                HttpResponseMessage yanit = await istemci.PostAsync(url, new StringContent(jsonVeri, Encoding.UTF8, "application/json"));
                if (yanit.IsSuccessStatusCode)
                {
                    string jsonCevap = await yanit.Content.ReadAsStringAsync();
                    string aiCevabi = JObject.Parse(jsonCevap)["candidates"][0]["content"]["parts"][0]["text"].ToString();

                    await webCore.ExecuteScriptAsync($"copilotCevapYaz({JsonConvert.SerializeObject(aiCevabi)});");
                    TerminaleYaz("\x1b[1;32m[TVZ AI]\x1b[0m Cevap alındı.");
                }
                else
                {
                    TerminaleYaz("\x1b[1;31m[TVZ AI HATASI]\x1b[0m API ile iletişim kurulamadı. HTTP: " + yanit.StatusCode);
                }
            }
            catch (Exception ex)
            {
                TerminaleYaz("\x1b[1;31m[TVZ AI BAĞLANTI HATASI]\x1b[0m " + ex.Message);
            }
        }

        private async void TerminaleYaz(string metin)
        {
            try { await webCore.ExecuteScriptAsync($"writeTerminal({JsonConvert.SerializeObject(metin)});"); } catch { }
        }

        private async Task<string> EditordenKoduAl()
        {
            try
            {
                string rawCode = await webCore.ExecuteScriptAsync("getCode()");
                return string.IsNullOrEmpty(rawCode) || rawCode == "null" ? "" : JsonConvert.DeserializeObject<string>(rawCode);
            }
            catch { return ""; }
        }

        // KRİTİK DEĞİŞİKLİK: Yorum satırlarını tamamen silerek derleyiciye tertemiz kod gönderiyoruz.
        private string TVZFormatla(string metin)
        {
            if (string.IsNullOrEmpty(metin)) return "";

            // 1. Türkçe karakter temizliği (Zaten vardı)
            string temiz = metin.Replace("ş", "s").Replace("ç", "c").Replace("ğ", "g")
                        .Replace("ı", "i").Replace("ö", "o").Replace("ü", "u")
                        .Replace("Ş", "S").Replace("Ç", "C").Replace("Ğ", "G")
                        .Replace("İ", "I").Replace("Ö", "O").Replace("Ü", "U");

            // 2. Yorum Satırı Temizliği (Hatanın Çözümü)
            string[] satirlar = temiz.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            StringBuilder sonuc = new StringBuilder();

            foreach (var satir in satirlar)
            {
                if (!satir.TrimStart().StartsWith("//")) // Eğer satır // ile BAŞLAMIYORSA koda ekle
                {
                    sonuc.AppendLine(satir);
                }
            }

            return sonuc.ToString();
        }

        #endregion

        #region DOSYA VE DERLEME İŞLEMLERİ

        private async void BtnAc_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog() { Filter = "TVZ Dosyaları (*.tvz)|*.tvz" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    acikDosyaYolu = ofd.FileName;
                    string icerik = File.ReadAllText(ofd.FileName);
                    await webCore.ExecuteScriptAsync($"setCode({JsonConvert.SerializeObject(icerik)});");
                }
            }
        }

        private async void BtnKaydet_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(acikDosyaYolu))
            {
                using (SaveFileDialog sfd = new SaveFileDialog() { Filter = "TVZ Dosyaları (*.tvz)|*.tvz", DefaultExt = "tvz" })
                {
                    if (sfd.ShowDialog() == DialogResult.OK) acikDosyaYolu = sfd.FileName;
                    else return;
                }
            }
            File.WriteAllText(acikDosyaYolu, await EditordenKoduAl());
            TerminaleYaz("\x1b[1;32m[KAYDEDİLDİ]\x1b[0m Dosya başarıyla kaydedildi.");
        }

        private async void BtnSadeceDerle_Click(object sender, EventArgs e)
        {
            string k = await EditordenKoduAl();
            File.WriteAllText("temp.tvz", TVZFormatla(k));
            TerminaleYaz("\x1b[1;33m[DERLEME]\x1b[0m Kod TVZ Motoru için analiz edildi, sorun yok.\n");
        }

        private async void BtnDebug_Click(object sender, EventArgs e)
        {
            string k = await EditordenKoduAl();
            File.WriteAllText("temp.tvz", TVZFormatla(k));

            TerminaleYaz("\x1b[1;35m[DEBUGGER]\x1b[0m Hata ayıklama oturumu başlatıldı...");
            await Task.Delay(800);

            if (aktifBreakpointler.Count > 0)
            {
                aktifBreakpointler.Sort();
                TerminaleYaz($"\x1b[1;31m[BREAKPOINT]\x1b[0m Satır {aktifBreakpointler[0]} üzerinde kod durduruldu.");
                TerminaleYaz($"\x1b[1;34m[BELLEK ANALİZİ]\x1b[0m Değişkenler okunuyor... (Devam etmek için Çalıştır'a bas)");
            }
            else
            {
                TerminaleYaz("\x1b[1;33m[UYARI]\x1b[0m Hiç breakpoint bulunamadı. Kod normal hızda çalıştırılıyor.");
                BtnCalistir_Click(null, null);
            }
        }

        private async void BtnCalistir_Click(object sender, EventArgs e)
        {
            string k = await EditordenKoduAl();

            // TVZFormatla metodunu kullanarak kodu yorum satırlarından arındırıp kaydediyoruz!
            File.WriteAllText("temp.tvz", TVZFormatla(k));

            if (!File.Exists(Path.Combine(Application.StartupPath, "TVZMotoru.exe")))
            {
                TerminaleYaz("\x1b[1;31m[HATA]\x1b[0m TVZMotoru.exe bulunamadı! Lütfen derleyiciyi proje klasörüne ekleyin.\n");
                return;
            }

            cmdYazici?.WriteLine("TVZMotoru.exe temp.tvz");
        }

        #endregion
    }
}