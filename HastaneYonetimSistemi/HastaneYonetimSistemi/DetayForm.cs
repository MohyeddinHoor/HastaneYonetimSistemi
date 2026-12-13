using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace HastaneYonetimSistemi;

internal sealed class DetayForm : Form
{
    public DetayForm(Tablo tablo,DataRow kayit)
    {
        Text=tablo.Baslik+" — Kayıt Detayı";
        Font=new Font("Segoe UI",10);BackColor=Color.White;StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(740,620);MinimumSize=new Size(520,380);
        string? ad=kayit.Table.Columns.Contains("kisi_ad")?Convert.ToString(kayit["kisi_ad"])+" "+Convert.ToString(kayit["kisi_soyad"]):null;
        var baslik=new Label{Text=ad??tablo.Baslik,Font=new Font("Segoe UI",17,FontStyle.Bold),ForeColor=Color.White,BackColor=Arayuz.Lacivert,Dock=DockStyle.Top,Height=65,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(20,0,0,0)};
        var p=Arayuz.FormTablosu();var g=Gorunum.Bul(tablo.Ad);
        foreach(var a in g.Ek.Where(x=>!g.Gizli.Contains(x.Ad)))Satir(p,a.Baslik,kayit[a.Ad]);
        foreach(var a in tablo.Alanlar.Where(x=>!g.Gizli.Contains(x.Ad)))Satir(p,a.Baslik,kayit[a.Ad]);
        // Teknik anahtarlar da ayrıntıda görülebilir; ana liste kullanıcı odaklıdır.
        foreach(var a in tablo.Alanlar.Where(x=>g.Gizli.Contains(x.Ad)))Satir(p,a.Baslik+(a.Referans is not null?" (No)":""),kayit[a.Ad]);
        var alt=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=60,Padding=new Padding(12,8,8,0),FlowDirection=FlowDirection.RightToLeft};
        var kapat=Arayuz.Dugme("Kapat",()=>Close());alt.Controls.Add(kapat);
        if(tablo.Guncelle)alt.Controls.Add(Arayuz.Dugme("Güncelle",()=>{DialogResult=DialogResult.OK;Close();},true));
        Controls.Add(p);Controls.Add(alt);Controls.Add(baslik);CancelButton=kapat;
    }
    private static void Satir(TableLayoutPanel p,string ad,object deger)
    {
        string metin=deger switch {DBNull=>"—", bool b=>b?"Evet":"Hayır",DateOnly d=>d.ToString("dd.MM.yyyy"),DateTime dt=>dt.TimeOfDay==TimeSpan.Zero?dt.ToString("dd.MM.yyyy"):dt.ToString("dd.MM.yyyy HH:mm"),decimal n=>n.ToString("0.##"),_=>Convert.ToString(deger)??"—"};
        bool uzun=metin.Length>70;
        var c=new TextBox{Text=metin,ReadOnly=true,BackColor=Color.FromArgb(245,248,251),BorderStyle=BorderStyle.FixedSingle,Multiline=uzun,ScrollBars=uzun?ScrollBars.Vertical:ScrollBars.None};
        Arayuz.Satir(p,ad,c,uzun?90:43);
    }
}
