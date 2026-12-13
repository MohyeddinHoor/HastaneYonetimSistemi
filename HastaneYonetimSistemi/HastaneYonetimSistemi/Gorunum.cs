namespace HastaneYonetimSistemi;

// Listeleme ve arama için ilişkili tablolar. Asıl alanlar t.* içinde korunur;
// ekranda gizlense bile PK/FK değerleri güncelleme ve silmede kullanılır.
internal record GosterimAlani(string Ad, string Baslik, string Ifade);
internal record Gosterim(string Join, GosterimAlani[] Ek, string[] Gizli);
internal static class Gorunum
{
    static GosterimAlani A(string ad,string baslik,string ifade)=>new(ad,baslik,ifade);
    static string AdSoyad(string a)=>$"concat_ws(' ', {a}.ad, {a}.soyad)";
    static readonly GosterimAlani[] KisiAlanlari = [
        A("kisi_ad_soyad","Ad Soyad",AdSoyad("k")), A("kisi_ad","Ad","k.ad"), A("kisi_soyad","Soyad","k.soyad"),
        A("kisi_tc_no","T.C. Kimlik No","k.tc_no"), A("kisi_cinsiyet","Cinsiyet","k.cinsiyet"),
        A("kisi_telefon","Telefon","k.telefon")];
    const string KisiJoin=" JOIN public.kisi k ON k.kisi_id=t.kisi_id";
    const string BolumJoin=" JOIN public.bolum b ON b.bolum_id=t.bolum_id";
    const string HastaDoktorJoin=" JOIN public.kisi h ON h.kisi_id=r.hasta_id JOIN public.kisi d ON d.kisi_id=r.doktor_id";
    const string MuayeneJoin=" JOIN public.muayene m ON m.muayene_no=t.muayene_no JOIN public.randevu r ON r.randevu_no=m.randevu_no"+HastaDoktorJoin;
    const string StajJoin=" JOIN public.staj_programi s ON s.staj_id=t.staj_id JOIN public.kisi o ON o.kisi_id=s.ogrenci_id JOIN public.kisi sd ON sd.kisi_id=s.doktor_id JOIN public.bolum sb ON sb.bolum_id=s.bolum_id";
    static GosterimAlani Hasta()=>A("hasta_adi","Hasta",AdSoyad("h"));
    static GosterimAlani Doktor()=>A("doktor_adi","Doktor",AdSoyad("d"));
    static GosterimAlani Ogrenci()=>A("ogrenci_adi","Öğrenci",AdSoyad("o"));
    static GosterimAlani Sorumlu()=>A("sorumlu_adi","Sorumlu Doktor",AdSoyad("sd"));
    static GosterimAlani Bolum()=>A("bolum_adi","Bölüm","b.bolum_adi");
    static GosterimAlani StajBolum()=>A("staj_bolum_adi","Staj Bölümü","sb.bolum_adi");
    static GosterimAlani Teshisler(string m)=>A("teshisler","Teşhisler",$"(SELECT string_agg(x.teshis_adi, ', ' ORDER BY x.teshis_adi) FROM public.muayene_teshis mt JOIN public.teshis x USING(teshis_id) WHERE mt.muayene_no={m}.muayene_no)");
    static GosterimAlani Ilaclar()=>A("ilaclar","İlaçlar / Doz / Adet","(SELECT string_agg(i.ilac_adi || ' / ' || ri.doz || ' / ' || ri.adet::text, '; ' ORDER BY i.ilac_adi) FROM public.recete_ilac ri JOIN public.ilac i USING(ilac_id) WHERE ri.recete_no=t.recete_no)");
    public static bool RolTablosu(string ad)=>ad is "doktor" or "hasta" or "hemsire" or "stajyer";
    public static Gosterim Bul(string ad)=>ad switch
    {
        "kisi"=>new("",[A("ad_soyad","Ad Soyad",AdSoyad("t"))],["ad","soyad"]),
        "doktor"=>new(KisiJoin+BolumJoin+" JOIN public.uzmanlik u ON u.uzmanlik_id=t.uzmanlik_id", [..KisiAlanlari,Bolum(),A("uzmanlik_adi","Uzmanlık","u.uzmanlik_adi")],["bolum_id","uzmanlik_id","kisi_ad","kisi_soyad"]),
        "hasta"=>new(KisiJoin,KisiAlanlari,["kisi_ad","kisi_soyad"]),
        "hemsire"=>new(KisiJoin+BolumJoin,[..KisiAlanlari,Bolum()],["bolum_id","kisi_ad","kisi_soyad"]),
        "stajyer"=>new(KisiJoin,[..KisiAlanlari,A("basari_puani","Başarı Puanı","round(public.\"ogrenciOrtalama\"(t.kisi_id),2)")],["kisi_ad","kisi_soyad"]),
        "oda"=>new(BolumJoin+" LEFT JOIN public.hasta_odasi ho ON ho.oda_no=t.oda_no",[Bolum(),A("oda_tipi","Oda Tipi","ho.oda_tipi"),A("dolu_yatak","Dolu Yatak","ho.dolu_yatak"),A("bos_yatak","Boş Yatak","t.kapasite-ho.dolu_yatak")],["bolum_id"]),
        "hasta_odasi" or "doktor_odasi" or "hemsire_odasi"=>new(" JOIN public.oda od ON od.oda_no=t.oda_no JOIN public.bolum b ON b.bolum_id=od.bolum_id", ad=="hasta_odasi"?[Bolum(),A("kapasite","Kapasite","od.kapasite"),A("bos_yatak","Boş Yatak","od.kapasite-t.dolu_yatak")]:[Bolum(),A("kapasite","Kapasite","od.kapasite")],[]),
        "randevu"=>new(" JOIN public.kisi h ON h.kisi_id=t.hasta_id JOIN public.kisi d ON d.kisi_id=t.doktor_id JOIN public.doktor dk ON dk.kisi_id=t.doktor_id JOIN public.bolum b ON b.bolum_id=dk.bolum_id",[Hasta(),Doktor(),Bolum()],["hasta_id","doktor_id"]),
        "muayene"=>new(" JOIN public.randevu r ON r.randevu_no=t.randevu_no"+HastaDoktorJoin,[Hasta(),Doktor(),Teshisler("t"),A("randevu_zamani","Randevu Saati","r.tarih_saat")],[]),
        "muayene_teshis"=>new(MuayeneJoin+" JOIN public.teshis x ON x.teshis_id=t.teshis_id",[Hasta(),Doktor(),A("muayene_tarihi","Muayene Tarihi","m.tarih"),A("teshis_adi","Teşhis","x.teshis_adi")],["teshis_id"]),
        "recete"=>new(MuayeneJoin,[Hasta(),Doktor(),Ilaclar()],[]),
        "recete_ilac"=>new(" JOIN public.recete re ON re.recete_no=t.recete_no JOIN public.muayene m ON m.muayene_no=re.muayene_no JOIN public.randevu r ON r.randevu_no=m.randevu_no"+HastaDoktorJoin+" JOIN public.ilac i ON i.ilac_id=t.ilac_id",[Hasta(),Doktor(),A("ilac_adi","İlaç","i.ilac_adi")],["ilac_id"]),
        "yatis"=>new(" JOIN public.kisi h ON h.kisi_id=t.hasta_id JOIN public.hasta_odasi ho ON ho.oda_no=t.oda_no JOIN public.oda od ON od.oda_no=t.oda_no JOIN public.bolum b ON b.bolum_id=od.bolum_id",[Hasta(),Bolum(),A("oda_tipi","Oda Tipi","ho.oda_tipi"),A("yatis_durumu","Yatış Durumu","CASE WHEN t.cikis_tarihi IS NULL THEN 'Aktif' ELSE 'Taburcu' END")],["hasta_id"]),
        "staj_programi"=>new(" JOIN public.kisi o ON o.kisi_id=t.ogrenci_id JOIN public.kisi sd ON sd.kisi_id=t.doktor_id"+BolumJoin,[Ogrenci(),Sorumlu(),Bolum()],["ogrenci_id","doktor_id","bolum_id"]),
        "muayene_katilim"=>new(StajJoin+MuayeneJoin,[Ogrenci(),StajBolum(),Hasta(),Doktor(),A("muayene_tarihi","Muayene Tarihi","m.tarih")],[]),
        "degerlendirme"=>new(StajJoin,[Ogrenci(),Sorumlu(),StajBolum(),A("ogrenci_id","Öğrenci No","s.ogrenci_id")],["ogrenci_id"]),
        _=>new("",[],[])
    };
}
