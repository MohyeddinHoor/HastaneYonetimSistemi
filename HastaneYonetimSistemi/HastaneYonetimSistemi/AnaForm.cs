using System.Windows.Forms;
using System.Data;
using System.Drawing;

namespace HastaneYonetimSistemi;

internal sealed class AnaForm : Form
{
    private readonly Panel icerik=new(){Dock=DockStyle.Fill,BackColor=Arayuz.Zemin,Padding=new Padding(22)};
    private readonly Label durum=new(){Dock=DockStyle.Bottom,Height=29,TextAlign=ContentAlignment.MiddleLeft,ForeColor=Arayuz.Soluk,BackColor=Color.White,Padding=new Padding(12,0,0,0)};
    private readonly List<Button> menu=new();
    public AnaForm()
    {
        Text="Hastane ve Staj Yönetim Sistemi";StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(1280,760);MinimumSize=new Size(1160,650);Font=new Font("Segoe UI",10);BackColor=Arayuz.Zemin;
        var baslik=new Panel{Dock=DockStyle.Top,Height=66,BackColor=Arayuz.Lacivert};
        var logo=new Label{Text="  +  HASTANE  /  STAJ YÖNETİM SİSTEMİ",Dock=DockStyle.Fill,ForeColor=Color.White,Font=new Font("Segoe UI",16,FontStyle.Bold),TextAlign=ContentAlignment.MiddleLeft};
        var bilgi=new Label{Text="BSM 211  •  PostgreSQL  ",ForeColor=Color.FromArgb(199,220,233),Dock=DockStyle.Right,Width=235,TextAlign=ContentAlignment.MiddleRight};
        baslik.Controls.Add(logo);baslik.Controls.Add(bilgi);
        var sol=new FlowLayoutPanel{Dock=DockStyle.Left,Width=237,BackColor=Arayuz.Lacivert,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(12,16,10,12)};
        var navBaslik=new Label{Text="YÖNETİM PANELİ",ForeColor=Color.FromArgb(170,197,216),Width=210,Height=30,Padding=new Padding(8,0,0,0),Font=new Font("Segoe UI",9,FontStyle.Bold)};sol.Controls.Add(navBaslik);
        MenuEkle(sol,"Ana Sayfa",()=>GosterAna());
        foreach(var grup in Model.Gruplar) {string g=grup;MenuEkle(sol,g,()=>GosterGrup(g));}
        MenuEkle(sol,"Çıkış",()=>Close());
        durum.Text="Bağlı: "+Veritabani.VeritabaniAdi+"  |  public şeması  |  Database-First";
        Controls.Add(icerik);Controls.Add(sol);Controls.Add(durum);Controls.Add(baslik);GosterAna();
    }
    private void MenuEkle(FlowLayoutPanel p,string text,Action action)
    {
        var b=new Button{Text=text,Width=210,Height=44,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(10,0,0,0),FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Arayuz.Lacivert,Cursor=Cursors.Hand,Margin=new Padding(0,0,0,5)};
        b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Arayuz.Mavi;
        b.Click+=(_,_)=>{foreach(var m in menu)m.BackColor=Arayuz.Lacivert;b.BackColor=Arayuz.Mavi;try{action();}catch(Exception ex){Arayuz.Hata(ex);}};menu.Add(b);p.Controls.Add(b);
    }
    private void Temizle()
    {
        foreach(Control c in icerik.Controls.Cast<Control>().ToArray()){icerik.Controls.Remove(c);c.Dispose();}
    }
    private void GosterAna()
    {
        Temizle();if(menu.Count>0){foreach(var m in menu)m.BackColor=Arayuz.Lacivert;menu[0].BackColor=Arayuz.Mavi;}
        var ana=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4};
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute,64));ana.RowStyles.Add(new RowStyle(SizeType.Absolute,122));ana.RowStyles.Add(new RowStyle(SizeType.Absolute,50));ana.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var h=new Panel{Dock=DockStyle.Fill};var title=Arayuz.Etiket("Hastane Yönetim Paneli",22,true);title.Location=new Point(0,0);var sub=Arayuz.Etiket("Kayıtları görüntüleyin, arayın ve yönetin.",11);sub.ForeColor=Arayuz.Soluk;sub.Location=new Point(0,39);h.Controls.Add(title);h.Controls.Add(sub);ana.Controls.Add(h,0,0);
        var stats=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1};for(int i=0;i<3;i++)stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/3));
        try
        {
            var d=Veritabani.Ozet().Rows[0];
            var labels=new[]{("Kayıtlı Hasta", "hasta"),("Doktor", "doktor"),("Bekleyen Randevu", "randevu")};
            for(int i=0;i<3;i++)stats.Controls.Add(OzetKart(labels[i].Item1,Convert.ToString(d[labels[i].Item2])??"0"),i,0);
        }
        catch(Exception ex){stats.Controls.Add(Arayuz.Etiket("Özet yüklenemedi: "+ex.Message));}
        ana.Controls.Add(stats,0,1);var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};actions.Controls.Add(Arayuz.Dugme("Yenile",GosterAna,true));actions.Controls.Add(Arayuz.Dugme("Doktor dolu saatler",()=>DoluSaatler(),false,180));actions.Controls.Add(Arayuz.Dugme("Öğrenci ortalaması",()=>Ortalama(),false,180));ana.Controls.Add(actions,0,2);
        var kartlar=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=4};kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));for(int i=0;i<4;i++)kartlar.RowStyles.Add(new RowStyle(SizeType.Percent,25));
        string[] gruplar=Model.Gruplar;for(int i=0;i<gruplar.Length;i++)
        {
            string g=gruplar[i];var b=Arayuz.Dugme(g,()=>{try{foreach(var m in menu)m.BackColor=m.Text==g?Arayuz.Mavi:Arayuz.Lacivert;GosterGrup(g);}catch(Exception ex){Arayuz.Hata(ex);}},false);b.Dock=DockStyle.Fill;b.Font=new Font("Segoe UI",13,FontStyle.Bold);b.Margin=new Padding(0,0,12,12);kartlar.Controls.Add(b,i%2,i/2);
        }
        ana.Controls.Add(kartlar,0,3);icerik.Controls.Add(ana);
    }
    private static Panel OzetKart(string baslik,string deger)
    {
        var p=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,Margin=new Padding(0,0,12,14),Padding=new Padding(14)};
        var a=Arayuz.Etiket(baslik,11);a.ForeColor=Arayuz.Soluk;a.Location=new Point(15,14);var b=Arayuz.Etiket(deger,29,true);b.ForeColor=Arayuz.Mavi;b.Location=new Point(13,36);p.Controls.Add(a);p.Controls.Add(b);return p;
    }
    private void GosterGrup(string grup)
    {
        Temizle();var panel=new GrupPanel(grup, DoluSaatler, Ortalama);icerik.Controls.Add(panel);
    }
    private void DoluSaatler(int? doktor=null)
    {
        try{using var sec=new SecimForm("Doktorun Dolu Saatleri","doktor",true,doktor);if(sec.ShowDialog(this)!=DialogResult.OK)return;
            var dt=Veritabani.DoktorDoluSaatler(sec.No,sec.Gun);using var f=new Form{Text="Dolu Saatler — "+sec.Gun.ToString("dd.MM.yyyy"),StartPosition=FormStartPosition.CenterParent,Size=new Size(530,480),Font=new Font("Segoe UI",10),BackColor=Color.White};
            var grid=Arayuz.Izgara();grid.DataSource=dt;if(grid.Columns.Contains("saat")){grid.Columns["saat"].HeaderText="Dolu Tarih ve Saat";grid.Columns["saat"].DefaultCellStyle.Format="dd.MM.yyyy HH:mm";}var bilgi=new Label{Text=dt.Rows.Count==0?"Bu tarihte dolu randevu saati yok.":$"{dt.Rows.Count} dolu randevu saati",Dock=DockStyle.Top,Height=44,Padding=new Padding(10),Font=new Font("Segoe UI",11,FontStyle.Bold)};f.Controls.Add(grid);f.Controls.Add(bilgi);f.ShowDialog(this);
        }catch(Exception ex){Arayuz.Hata(ex);}
    }
    private void Ortalama(int? ogrenci=null)
    {
        try{using var sec=new SecimForm("Öğrenci Genel Başarı Puanı","stajyer",false,ogrenci);if(sec.ShowDialog(this)==DialogResult.OK)Arayuz.Bilgi("Öğrenci No: "+sec.No+"\nGenel Başarı Puanı: "+Veritabani.OgrenciOrtalama(sec.No));}catch(Exception ex){Arayuz.Hata(ex);}
    }
}

internal sealed class GrupPanel : UserControl
{
    private readonly ComboBox tablolar=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=270,Font=new Font("Segoe UI",11)};
    private readonly TextBox arama=new(){Width=265,PlaceholderText="Ad, bölüm veya değer ara..."};
    private readonly DataGridView grid=Arayuz.Izgara();
    private readonly Label sonuc=new(){AutoSize=true,ForeColor=Arayuz.Soluk,Padding=new Padding(0,8,0,0)};
    private readonly Label aciklama=new(){Dock=DockStyle.Fill,ForeColor=Arayuz.Soluk,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
    private readonly Button ekle,guncelle,sil,taburcu,dolu,ortalama,detay;
    private readonly Action<int?> doluEylem,ortalamaEylem;
    private Tablo? tablo;
    public GrupPanel(string grup,Action<int?> doluEylem,Action<int?> ortalamaEylem)
    {
        this.doluEylem=doluEylem;this.ortalamaEylem=ortalamaEylem;Dock=DockStyle.Fill;BackColor=Arayuz.Zemin;
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6};foreach(int h in new[]{49,47,50,34})root.RowStyles.Add(new RowStyle(SizeType.Absolute,h));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
        var h1=Arayuz.Etiket(grup,21,true);root.Controls.Add(h1,0,0);
        var sec=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};var l=Arayuz.Etiket("Ekran:",11,true);l.Margin=new Padding(0,6,8,0);sec.Controls.Add(l);sec.Controls.Add(tablolar);sec.Controls.Add(arama);sec.Controls.Add(Arayuz.Dugme("Ara",()=>Yukle(),true,72));sec.Controls.Add(Arayuz.Dugme("Temizle",()=>{arama.Clear();Yukle();},false,85));root.Controls.Add(sec,0,1);
        var islemler=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};ekle=Arayuz.Dugme("+ Ekle",Ekle,true,95);guncelle=Arayuz.Dugme("Güncelle",Guncelle,false,100);sil=Arayuz.Dugme("Sil",Sil,false,75);taburcu=Arayuz.Dugme("Taburcu Et",Taburcu,true,120);dolu=Arayuz.Dugme("Dolu Saatler",()=>this.doluEylem(SeciliDoktor()),false,125);ortalama=Arayuz.Dugme("Başarı Puanı",()=>this.ortalamaEylem(SeciliOgrenci()),false,125);
        detay=Arayuz.Dugme("Detay",Detay,false,85);islemler.Controls.AddRange(new Control[]{ekle,guncelle,sil,detay,Arayuz.Dugme("Yenile",()=>Yukle(),false,85),taburcu,dolu,ortalama});root.Controls.Add(islemler,0,2);root.Controls.Add(aciklama,0,3);root.Controls.Add(grid,0,4);root.Controls.Add(sonuc,0,5);Controls.Add(root);
        grid.SelectionChanged+=(_,_)=>Butonlar();grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0)Detay();};
        arama.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;Yukle();}};
        tablolar.DisplayMember="Baslik";tablolar.SelectedIndexChanged+=(_,_)=>{tablo=tablolar.SelectedItem as Tablo;arama.Clear();Yukle();};
        tablolar.DataSource=Model.Tablolar.Where(t=>t.Grup==grup).ToList();
    }
    private DataRow? Secili()=>grid.CurrentRow?.DataBoundItem is DataRowView r?r.Row:null;
    private void Butonlar()
    {
        var t=tablo;bool secili=Secili()!=null;ekle.Enabled=t?.Ekle==true;guncelle.Enabled=t?.Guncelle==true&&secili;sil.Enabled=t?.Sil==true&&secili;detay.Enabled=secili;
        taburcu.Visible=t?.Ad=="yatis";taburcu.Enabled=t?.Ad=="yatis" && Secili() is DataRow y && y.Table.Columns.Contains("cikis_tarihi") && y["cikis_tarihi"] is DBNull;
        dolu.Visible=t?.Ad is "randevu" or "doktor";ortalama.Visible=t?.Ad is "stajyer" or "staj_programi" or "degerlendirme";
    }
    private void Yukle()
    {
        if(tablo is null)return;
        try
        {
            grid.DataSource=Veritabani.Listele(tablo,arama.Text);
            var g=Gorunum.Bul(tablo.Ad);
            foreach(var a in tablo.Alanlar)if(grid.Columns.Contains(a.Ad))
            {
                var c=grid.Columns[a.Ad];c.HeaderText=a.Baslik;c.Visible=!g.Gizli.Contains(a.Ad);
                if(a.Tip==NpgsqlTypes.NpgsqlDbType.Date)c.DefaultCellStyle.Format="dd.MM.yyyy";
                if(a.Tip==NpgsqlTypes.NpgsqlDbType.Timestamp)c.DefaultCellStyle.Format="dd.MM.yyyy HH:mm";
            }
            foreach(var a in g.Ek)if(grid.Columns.Contains(a.Ad))
            {
                var c=grid.Columns[a.Ad];c.HeaderText=a.Baslik;c.Visible=!g.Gizli.Contains(a.Ad);
                if(a.Ad=="randevu_zamani")c.DefaultCellStyle.Format="dd.MM.yyyy HH:mm";
                if(a.Ad=="muayene_tarihi")c.DefaultCellStyle.Format="dd.MM.yyyy";
                if(a.Ad=="basari_puani")c.DefaultCellStyle.Format="0.00";
            }
            int index=0;
            // Kişi adları ve diğer anlamlı alanlar önce; kimlik numaraları ve teknik alanlar sonra.
            foreach(var a in g.Ek.Where(x=>!g.Gizli.Contains(x.Ad)))grid.Columns[a.Ad].DisplayIndex=index++;
            foreach(var a in tablo.Alanlar.Where(x=>!g.Gizli.Contains(x.Ad)))grid.Columns[a.Ad].DisplayIndex=index++;
            foreach(DataGridViewColumn c in grid.Columns)if(c.Visible&&c.Width>310){c.AutoSizeMode=DataGridViewAutoSizeColumnMode.None;c.Width=310;}
            sonuc.Text=$"{grid.Rows.Count} kayıt  •  {tablo.Baslik}  •  Ayrıntılar için çift tıklayın";
            aciklama.Text=tablo.Ad switch{"kisi"=>"Rol bilgileri alt kayıtlardan otomatik güncellenir. Kişi ve rol ekranlarından kayıt oluşturabilirsiniz.","doktor" or "hasta" or "hemsire" or "stajyer"=>"Kişisel bilgiler ve rol bilgileri birlikte düzenlenir. Sil, yalnızca seçili rolü kaldırır.","oda"=>"Oda eklenince uygun alt oda otomatik oluşur. Oda türü sonradan değiştirilemez.","hasta_odasi"=>"Oda ekleme/silme Odalar ekranından; dolu yatak yatış işlemleriyle yapılır.","doktor_odasi" or "hemsire_odasi"=>"Bu alt tablo salt okunurdur. Oda ekleme/silme Odalar ekranından yapılır.","islem_log"=>"Randevu işlem geçmişi tetikleyici tarafından oluşturulur. Salt okunur.","randevu"=>"Ekle işlemi randevuOlustur fonksiyonunu kullanır. Saatler 30 dakikalık aralıklıdır.","yatis"=>"Taburcu Et düğmesi hastaTaburcuEt fonksiyonunu çağırır.","degerlendirme"=>"İşlemi yapan sorumlu doktoru seçin. Bu eğitim sürümünde kimlik doğrulama yoktur.",_=>"Bir kayıt seçerek güncelleme veya silme yapabilirsiniz."};
            Butonlar();
        }
        catch(Exception ex){grid.DataSource=null;sonuc.Text="Liste yüklenemedi.";Butonlar();Arayuz.Hata(ex);}
    }
    private void Ekle()
    {
        if(tablo is null||!tablo.Ekle)return;
        try{using var f=new KayitForm(tablo,null);if(f.ShowDialog(this)==DialogResult.OK){var m=Veritabani.Ekle(tablo,f.Degerler,f.OdaTipi,f.DoktorNo,f.KisiDegerler);arama.Clear();Yukle();Arayuz.Bilgi(m);}}catch(Exception ex){Arayuz.Hata(ex);}
    }
    private void Guncelle()
    {
        var r=Secili();if(tablo is null||!tablo.Guncelle||r is null)return;
        try{using var f=new KayitForm(tablo,r);if(f.ShowDialog(this)==DialogResult.OK){var m=Veritabani.Guncelle(tablo,r,f.Degerler,f.DoktorNo,f.KisiDegerler);Yukle();Arayuz.Bilgi(m);}}catch(Exception ex){Arayuz.Hata(ex);}
    }
    private void Detay()
    {
        var r=Secili();if(tablo is null||r is null)return;
        try{using var f=new DetayForm(tablo,r);if(f.ShowDialog(this)==DialogResult.OK&&tablo.Guncelle)Guncelle();}catch(Exception ex){Arayuz.Hata(ex);}
    }
    private void Sil()
    {
        var r=Secili();if(tablo is null||!tablo.Sil||r is null)return;
        if(MessageBox.Show("Seçili kaydı silmek istediğinize emin misiniz?\nBağlı kayıt varsa işlem reddedilebilir.","Silme Onayı",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try{int? d=null;if(tablo.Ad=="degerlendirme"){using var sec=new SecimForm("İşlemi Yapan Doktor","doktor");if(sec.ShowDialog(this)!=DialogResult.OK)return;d=sec.No;}var m=Veritabani.Sil(tablo,r,d);Yukle();Arayuz.Bilgi(m);}catch(Exception ex){Arayuz.Hata(ex);}
    }
    private void Taburcu()
    {
        var r=Secili();if(r is null||tablo?.Ad!="yatis")return;
        if(MessageBox.Show("Hastayı bugün taburcu etmek istiyor musunuz?","Taburcu Onayı",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        try{var m=Veritabani.TaburcuEt(Convert.ToInt32(r["yatis_id"]));Yukle();Arayuz.Bilgi(m);}catch(Exception ex){Arayuz.Hata(ex);}
    }
    private int? SeciliDoktor(){var r=Secili();return r is null?null:tablo?.Ad=="doktor"?Convert.ToInt32(r["kisi_id"]):tablo?.Ad=="randevu"?Convert.ToInt32(r["doktor_id"]):null;}
    private int? SeciliOgrenci(){var r=Secili();return r is null?null:tablo?.Ad=="stajyer"?Convert.ToInt32(r["kisi_id"]):tablo?.Ad is "staj_programi" or "degerlendirme"?Convert.ToInt32(r["ogrenci_id"]):null;}
}
