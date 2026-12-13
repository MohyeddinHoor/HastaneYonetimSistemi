using System.Windows.Forms;
using System.Data;
using System.Drawing;
using NpgsqlTypes;

namespace HastaneYonetimSistemi;

internal sealed class KayitForm : Form
{
    private readonly Tablo tablo;
    private readonly bool yeni;
    private readonly Dictionary<string,Func<object?>> okuyucular=new();
    private ComboBox? odaTipi;
    private ComboBox? doktor;
    private CheckBox? yeniKisi;
    private ComboBox? mevcutKisi;
    private readonly List<Control> kisiKontrolleri=new();
    public Dictionary<string,object?>? KisiDegerler {get;private set;}
    public Dictionary<string,object?> Degerler {get;private set;}=new();
    public string? OdaTipi {get;private set;}
    public int? DoktorNo {get;private set;}
    public KayitForm(Tablo t,DataRow? eski)
    {
        tablo=t;yeni=eski is null;
        Text=t.Baslik+" — "+(yeni?"Yeni Kayıt":"Güncelle");
        Font=new Font("Segoe UI",10);BackColor=Color.White;StartPosition=FormStartPosition.CenterParent;ClientSize=new Size(680,Math.Min(740,Math.Max(300,150+t.Yazilabilir(yeni).Length*48+(t.Ad is "oda" or "degerlendirme"?48:0)+(Gorunum.RolTablosu(t.Ad)?280:0))));MinimumSize=new Size(540,320);
        var baslik=new Label{Text=Text,Font=new Font("Segoe UI",15,FontStyle.Bold),ForeColor=Color.White,BackColor=Arayuz.Lacivert,Height=57,Dock=DockStyle.Top,TextAlign=ContentAlignment.MiddleCenter};
        var p=Arayuz.FormTablosu();
        if(Gorunum.RolTablosu(t.Ad))
        {
            if(yeni)
            {
                yeniKisi=new CheckBox{Text="Yeni kişi oluştur (mevcut kişi seçmek yerine)",AutoSize=true};
                Arayuz.Satir(p,"Kayıt türü",yeniKisi);
            }
            foreach(var a in Model.Bul("kisi").Yazilabilir(yeni))
            {
                var ka=a with {Ad="kisi_"+a.Ad};
                Control c=AlanOlustur(ka,eski is null?null:eski[ka.Ad]);
                c.Enabled=!yeni;kisiKontrolleri.Add(c);Arayuz.Satir(p,a.Baslik,c);
            }
        }
        foreach(var a in t.Yazilabilir(yeni))
        {
            object? v=eski is null?a.Varsayilan:eski[a.Ad];
            if(v is DBNull) v=null;
            Control c=AlanOlustur(a,v);
            if(yeni && Gorunum.RolTablosu(t.Ad) && a.Ad=="kisi_id") mevcutKisi=(ComboBox)c;
            Arayuz.Satir(p,a.Baslik+(a.Bos?" (isteğe bağlı)":""),c,a.Tip==NpgsqlDbType.Text?78:a.Tip==NpgsqlDbType.Timestamp?76:43);
        }
        if(yeniKisi is not null) yeniKisi.CheckedChanged+=(_,_)=>{
            foreach(Control c in kisiKontrolleri)c.Enabled=yeniKisi.Checked;
            if(mevcutKisi is not null)mevcutKisi.Enabled=!yeniKisi.Checked;
        };
        if(yeniKisi is not null && mevcutKisi?.Items.Count==0)yeniKisi.Checked=true;
        if(t.Ad=="oda"&&yeni)
        {
            odaTipi=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};odaTipi.Items.AddRange(new object[]{"Tek Kişilik","Çift Kişilik","Yoğun Bakım"});odaTipi.SelectedIndex=0;
            Arayuz.Satir(p,"Hasta Odası Tipi",odaTipi);
        }
        if(t.Ad=="degerlendirme")
        {
            doktor=Arayuz.Secim("doktor");Arayuz.Satir(p,"İşlemi Yapan Doktor",doktor);
        }
        var alt=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=60,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(12,8,8,0)};
        var kaydet=Arayuz.Dugme("Kaydet",Kaydet,true,130);var iptal=Arayuz.Dugme("Vazgeç",()=>{DialogResult=DialogResult.Cancel;Close();});alt.Controls.Add(kaydet);alt.Controls.Add(iptal);
        Controls.Add(p);Controls.Add(alt);Controls.Add(baslik);AcceptButton=kaydet;CancelButton=iptal;
    }
    private Control AlanOlustur(Alan a,object? v)
    {
        if(a.Referans is not null)
        {
            var cb=Arayuz.Secim(a.Referans,yeni&&a.Ad=="kisi_id"&&Gorunum.RolTablosu(tablo.Ad)?tablo.Ad:null);if(v is not null)cb.SelectedValue=Convert.ToInt32(v);
            okuyucular[a.Ad]=()=>cb.SelectedIndex>=0&&cb.SelectedValue is int i?i:throw new InvalidOperationException(a.Baslik+" seçiniz.");return cb;
        }
        if(a.Secenekler is not null)
        {
            var cb=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};cb.Items.AddRange(a.Secenekler.Cast<object>().ToArray());cb.SelectedIndex=v is null?0:cb.FindStringExact(Convert.ToString(v));
            okuyucular[a.Ad]=()=>cb.SelectedItem??throw new InvalidOperationException(a.Baslik+" seçiniz.");return cb;
        }
        if(a.Tip==NpgsqlDbType.Date)
        {
            var d=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",ShowCheckBox=a.Bos};
            d.Value=v is DateOnly dd?dd.ToDateTime(TimeOnly.MinValue):v is null?DateTime.Today:Convert.ToDateTime(v);d.Checked=!a.Bos||v is not null;
            okuyucular[a.Ad]=()=>a.Bos&&!d.Checked?null:d.Value.Date;return d;
        }
        if(a.Tip==NpgsqlDbType.Timestamp)
        {
            DateTime once=v is null?DateTime.Today.AddDays(1).AddHours(9):Convert.ToDateTime(v);
            var p=new TableLayoutPanel{RowCount=2,ColumnCount=1,Dock=DockStyle.Fill};p.RowStyles.Add(new RowStyle(SizeType.Percent,50));p.RowStyles.Add(new RowStyle(SizeType.Percent,50));
            var gun=new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",Value=once,Dock=DockStyle.Fill};
            var saat=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Fill};for(int i=0;i<16;i++)saat.Items.Add(TimeSpan.FromHours(9).Add(TimeSpan.FromMinutes(i*30)).ToString(@"hh\:mm"));
            saat.SelectedItem=once.ToString("HH:mm");if(saat.SelectedIndex<0)saat.SelectedIndex=0;p.Controls.Add(gun,0,0);p.Controls.Add(saat,0,1);
            okuyucular[a.Ad]=()=>DateTime.SpecifyKind(gun.Value.Date+TimeSpan.Parse((string)saat.SelectedItem!),DateTimeKind.Unspecified);return p;
        }
        var tb=new TextBox{Text=Convert.ToString(v)??"",Multiline=a.Tip==NpgsqlDbType.Text,ScrollBars=a.Tip==NpgsqlDbType.Text?ScrollBars.Vertical:ScrollBars.None};if(a.Uzunluk>0)tb.MaxLength=a.Uzunluk;
        okuyucular[a.Ad]=()=>{
            string s=tb.Text.Trim();if(s.Length==0){if(a.Bos)return null;throw new InvalidOperationException(a.Baslik+" boş bırakılamaz.");}
            if(a.Tip==NpgsqlDbType.Integer){if(!int.TryParse(s,out int i))throw new InvalidOperationException(a.Baslik+" tam sayı olmalıdır.");return i;}
            if(a.Tip==NpgsqlDbType.Smallint){if(!short.TryParse(s,out short i))throw new InvalidOperationException(a.Baslik+" geçerli bir tam sayı olmalıdır.");return i;}
            if((a.Ad=="tc_no"||a.Ad=="kisi_tc_no")&&(s.Length!=11||s.Any(ch=>ch<'0'||ch>'9')))throw new InvalidOperationException("T.C. kimlik numarası 11 rakam olmalıdır.");
            return s;
        };return tb;
    }
    private void Kaydet()
    {
        try
        {
            bool kisiYaz=Gorunum.RolTablosu(tablo.Ad)&&(!yeni||yeniKisi?.Checked==true);
            var d=new Dictionary<string,object?>();
            var kd=new Dictionary<string,object?>();
            foreach(var x in okuyucular)
            {
                if(x.Key.StartsWith("kisi_",StringComparison.Ordinal)&&x.Key!="kisi_id")
                {
                    if(kisiYaz)kd[x.Key[5..]]=x.Value();
                }
                else if(!(yeni&&kisiYaz&&x.Key=="kisi_id"))d[x.Key]=x.Value();
            }
            KisiDegerler=kisiYaz?kd:null;
            if(doktor is not null&&doktor.SelectedValue is not int)throw new InvalidOperationException("İşlemi yapan doktoru seçin.");
            Degerler=d;OdaTipi=Convert.ToString(odaTipi?.SelectedItem);DoktorNo=doktor?.SelectedValue as int?;
            DialogResult=DialogResult.OK;Close();
        }
        catch(Exception ex){Arayuz.Hata(ex);}
    }
}

// Fonksiyonlarda kullanılacak doktor/tarih veya öğrenci seçimi.
internal sealed class SecimForm : Form
{
    private readonly ComboBox secim;
    private readonly DateTimePicker? gun;
    public int No {get;private set;}
    public DateTime Gun {get;private set;}
    public SecimForm(string baslik,string tablo,bool tarih=false,int? varsayilan=null)
    {
        Text=baslik;StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",10);BackColor=Color.White;ClientSize=new Size(540,tarih?205:155);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;
        var p=Arayuz.FormTablosu();secim=Arayuz.Secim(tablo);if(varsayilan.HasValue)secim.SelectedValue=varsayilan.Value;Arayuz.Satir(p,tablo=="doktor"?"Doktor":"Öğrenci",secim);
        if(tarih){gun=new DateTimePicker{Format=DateTimePickerFormat.Short};Arayuz.Satir(p,"Tarih",gun);}
        var alt=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=55,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(10,6,0,0)};
        var ok=Arayuz.Dugme("Tamam",()=>{if(secim.SelectedValue is int id){No=id;Gun=gun?.Value.Date??DateTime.Today;DialogResult=DialogResult.OK;Close();}else Arayuz.Bilgi("Lütfen bir kayıt seçiniz.");},true);
        var iptal=Arayuz.Dugme("Vazgeç",()=>{DialogResult=DialogResult.Cancel;Close();});alt.Controls.Add(ok);alt.Controls.Add(iptal);Controls.Add(p);Controls.Add(alt);AcceptButton=ok;CancelButton=iptal;
    }
}
