using NpgsqlTypes;

namespace HastaneYonetimSistemi;

// Alanlar, önceden oluşturulmuş PostgreSQL şemasını tanımlar.
// Buradan CREATE TABLE üretilmez (Database-First).
internal record Alan(string Ad, string Baslik, NpgsqlDbType Tip,
    bool Anahtar = false, bool Otomatik = false, bool Bos = false,
    bool SaltOkunur = false, string? Referans = null,
    string[]? Secenekler = null, object? Varsayilan = null, int Uzunluk = 0,
    bool EklemedeKilitli = false, bool GuncellemedeKilitli = false);

internal record Tablo(string Ad, string Baslik, string Grup, Alan[] Alanlar,
    bool Ekle = true, bool Guncelle = true, bool Sil = true)
{
    public Alan[] Anahtarlar => Alanlar.Where(a => a.Anahtar).ToArray();
    public Alan[] Yazilabilir(bool yeni) => Alanlar.Where(a => !a.Otomatik && !a.SaltOkunur &&
        (yeni ? !a.EklemedeKilitli : !a.Anahtar && !a.GuncellemedeKilitli)).ToArray();
}

internal static class Model
{
    public const string Kisi = "Kişi ve Personel";
    public const string Tanim = "Bölüm ve Uzmanlık";
    public const string Oda = "Oda Yönetimi";
    public const string Randevu = "Randevu İşlemleri";
    public const string Muayene = "Muayene ve Reçete";
    public const string Yatis = "Hasta Yatış İşlemleri";
    public const string Staj = "Staj ve Değerlendirme";
    public const string Log = "İşlem Kayıtları";

    static Alan Id(string ad, string baslik) => new(ad, baslik, NpgsqlDbType.Integer, Anahtar: true, Otomatik: true);
    static Alan Fk(string ad, string baslik, string tablo, bool pk = false, bool kilit = false) =>
        new(ad, baslik, NpgsqlDbType.Integer, Anahtar: pk, Referans: tablo, GuncellemedeKilitli: kilit);
    static Alan Metin(string ad, string baslik, int n, string[]? sec = null, object? vars = null) =>
        new(ad, baslik, NpgsqlDbType.Varchar, Secenekler: sec, Varsayilan: vars, Uzunluk: n);
    static Alan Tarih(string ad, string baslik, bool bos = false) => new(ad, baslik, NpgsqlDbType.Date, Bos: bos);
    static Alan Tam(string ad, string baslik, bool kisa = false, object? vars = null, bool oku = false) =>
        new(ad, baslik, kisa ? NpgsqlDbType.Smallint : NpgsqlDbType.Integer, SaltOkunur: oku, Varsayilan: vars);
    static Alan Rol(string ad, string baslik) => new(ad, baslik, NpgsqlDbType.Boolean, SaltOkunur: true, Varsayilan: false);

    public static readonly Tablo[] Tablolar =
    [
        new("kisi", "Kişiler", Kisi, [Id("kisi_id", "Kişi No"), new("tc_no", "T.C. Kimlik No", NpgsqlDbType.Char, Uzunluk: 11), Metin("ad", "Ad", 50), Metin("soyad", "Soyad", 50), new("cinsiyet", "Cinsiyet", NpgsqlDbType.Char, Secenekler: ["E", "K"], Uzunluk: 1), Metin("telefon", "Telefon", 20), Rol("doktor", "Doktor"), Rol("hasta", "Hasta"), Rol("hemsire", "Hemşire"), Rol("stajyer", "Stajyer")]),
        new("doktor", "Doktorlar", Kisi, [Fk("kisi_id", "Kişi", "kisi", true), Metin("sicil_no", "Sicil No", 20), Metin("unvan", "Unvan", 30), Fk("bolum_id", "Bölüm", "bolum"), Fk("uzmanlik_id", "Uzmanlık", "uzmanlik"), Fk("oda_no", "Doktor Odası", "doktor_odasi")]),
        new("hasta", "Hastalar", Kisi, [Fk("kisi_id", "Kişi", "kisi", true), Metin("kan_grubu", "Kan Grubu", 5, ["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"]), Metin("sigorta_turu", "Sigorta Türü", 30)]),
        new("hemsire", "Hemşireler", Kisi, [Fk("kisi_id", "Kişi", "kisi", true), Metin("sicil_no", "Sicil No", 20), Fk("bolum_id", "Bölüm", "bolum"), Fk("oda_no", "Hemşire Odası", "hemsire_odasi")]),
        new("stajyer", "Stajyer Öğrenciler", Kisi, [Fk("kisi_id", "Kişi", "kisi", true), Tam("sinif", "Sınıf", true, (short)1), Metin("universite", "Üniversite", 100)]),
        new("bolum", "Bölümler", Tanim, [Id("bolum_id", "Bölüm No"), Metin("bolum_kodu", "Bölüm Kodu", 10), Metin("bolum_adi", "Bölüm Adı", 80)]),
        new("uzmanlik", "Uzmanlıklar", Tanim, [Id("uzmanlik_id", "Uzmanlık No"), Metin("uzmanlik_kodu", "Uzmanlık Kodu", 10), Metin("uzmanlik_adi", "Uzmanlık Adı", 80)]),
        new("oda", "Odalar", Oda, [Id("oda_no", "Oda No"), Fk("bolum_id", "Bölüm", "bolum"), Tam("kapasite", "Kapasite", true, (short)1), new("tur", "Oda Türü", NpgsqlDbType.Varchar, Secenekler: ["hasta", "doktor", "hemsire"], Uzunluk: 10, GuncellemedeKilitli: true)]),
        new("hasta_odasi", "Hasta Odaları", Oda, [new("oda_no", "Oda No", NpgsqlDbType.Integer, Anahtar: true), Metin("oda_tipi", "Oda Tipi", 15, ["Tek Kişilik", "Çift Kişilik", "Yoğun Bakım"]), Tam("dolu_yatak", "Dolu Yatak", true, (short)0, true)], Ekle: false, Sil: false),
        new("doktor_odasi", "Doktor Odaları", Oda, [new("oda_no", "Oda No", NpgsqlDbType.Integer, Anahtar: true)], false, false, false),
        new("hemsire_odasi", "Hemşire Odaları", Oda, [new("oda_no", "Oda No", NpgsqlDbType.Integer, Anahtar: true)], false, false, false),
        new("randevu", "Randevular", Randevu, [Id("randevu_no", "Randevu No"), Fk("hasta_id", "Hasta", "hasta"), Fk("doktor_id", "Doktor", "doktor"), new("tarih_saat", "Tarih ve Saat", NpgsqlDbType.Timestamp), new("durum", "Durum", NpgsqlDbType.Varchar, Secenekler: ["bekliyor", "tamamlandi", "iptal"], Varsayilan: "bekliyor", Uzunluk: 15, EklemedeKilitli: true)]),
        new("muayene", "Muayeneler", Muayene, [Id("muayene_no", "Muayene No"), Fk("randevu_no", "Randevu", "randevu", kilit: true), Tarih("tarih", "Muayene Tarihi"), new("bulgular", "Bulgular", NpgsqlDbType.Text, Bos: true)]),
        new("teshis", "Teşhisler", Muayene, [Id("teshis_id", "Teşhis No"), Metin("teshis_kodu", "Teşhis Kodu", 10), Metin("teshis_adi", "Teşhis Adı", 120), new("aciklama", "Açıklama", NpgsqlDbType.Text, Bos: true)]),
        new("muayene_teshis", "Muayene Teşhisleri", Muayene, [Fk("muayene_no", "Muayene", "muayene", true), Fk("teshis_id", "Teşhis", "teshis", true)], Guncelle: false),
        new("ilac", "İlaçlar", Muayene, [Id("ilac_id", "İlaç No"), Metin("ilac_kodu", "İlaç Kodu", 15), Metin("ilac_adi", "İlaç Adı", 100), Tam("stok", "Stok", vars: 0)]),
        new("recete", "Reçeteler", Muayene, [Id("recete_no", "Reçete No"), Fk("muayene_no", "Muayene", "muayene"), Tarih("olusturma_tarihi", "Oluşturma Tarihi")]),
        new("recete_ilac", "Reçete İlaçları", Muayene, [Fk("recete_no", "Reçete", "recete", true), Fk("ilac_id", "İlaç", "ilac", true), Metin("doz", "Doz", 50), Tam("adet", "Adet", true, (short)1)]),
        new("yatis", "Hasta Yatışları", Yatis, [Id("yatis_id", "Yatış No"), Fk("hasta_id", "Hasta", "hasta"), Fk("oda_no", "Hasta Odası", "hasta_odasi"), Tarih("giris_tarihi", "Giriş Tarihi"), Tarih("cikis_tarihi", "Çıkış Tarihi", true)]),
        new("staj_programi", "Staj Programları", Staj, [Id("staj_id", "Staj No"), Fk("ogrenci_id", "Öğrenci", "stajyer"), Fk("bolum_id", "Bölüm", "bolum"), Fk("doktor_id", "Sorumlu Doktor", "doktor"), Tarih("baslangic_tarihi", "Başlangıç Tarihi"), Tarih("bitis_tarihi", "Bitiş Tarihi")]),
        new("muayene_katilim", "Muayene Katılımları", Staj, [Id("katilim_id", "Katılım No"), Fk("staj_id", "Staj Programı", "staj_programi"), Fk("muayene_no", "Muayene", "muayene"), Metin("rol", "Rol", 10, ["gozlemci", "asistan"])]),
        new("degerlendirme", "Değerlendirmeler", Staj, [Id("degerlendirme_no", "Değerlendirme No"), Fk("staj_id", "Staj Programı", "staj_programi", kilit: true), Tam("puan", "Puan", true, (short)0), new("yorum", "Yorum", NpgsqlDbType.Text, Bos: true)]),
        new("islem_log", "Randevu İşlem Geçmişi", Log, [Id("log_id", "Log No"), Metin("tablo_adi", "Tablo", 50), Metin("islem_turu", "İşlem", 10), Tam("kayit_id", "Kayıt No"), new("islem_tarihi", "İşlem Tarihi", NpgsqlDbType.Timestamp)], false, false, false)
    ];
    public static Tablo Bul(string ad) => Tablolar.Single(t => t.Ad == ad);
    public static string[] Gruplar => Tablolar.Select(t => t.Grup).Distinct().ToArray();
}
