using System.Data;
using Npgsql;
using NpgsqlTypes;

namespace HastaneYonetimSistemi;

internal static class Veritabani
{
    private static string baglantiMetni = "";
    public static string VeritabaniAdi { get; private set; } = "";
    public static NpgsqlConnection BaglantiGetir() => new(baglantiMetni);
    internal static string Q(string ad) => "\"" + ad.Replace("\"", "\"\"") + "\"";
    internal static string T(string ad) => "public." + Q(ad);

    public static void Baglan(string sunucu, int port, string db, string kullanici, string sifre)
    {
        var b = new NpgsqlConnectionStringBuilder
        {
            Host = sunucu, Port = port, Database = db, Username = kullanici,
            Password = sifre, SearchPath = "public", Timeout = 8, CommandTimeout = 30,
            IncludeErrorDetail = false
        };
        using var c = new NpgsqlConnection(b.ConnectionString);
        c.Open();
        SemaKontrol(c);
        baglantiMetni = b.ConnectionString;
        VeritabaniAdi = db;
    }

    private static void SemaKontrol(NpgsqlConnection c)
    {
        var cols = Oku(c, null, "SELECT table_name,column_name,data_type FROM information_schema.columns WHERE table_schema='public'");
        var eksik = new List<string>();
        foreach (var t in Model.Tablolar)
            foreach (var a in t.Alanlar)
            {
                string tip = a.Tip switch
                {
                    NpgsqlDbType.Integer => "integer", NpgsqlDbType.Smallint => "smallint",
                    NpgsqlDbType.Boolean => "boolean", NpgsqlDbType.Char => "character",
                    NpgsqlDbType.Varchar => "character varying", NpgsqlDbType.Text => "text",
                    NpgsqlDbType.Date => "date", NpgsqlDbType.Timestamp => "timestamp without time zone",
                    _ => throw new InvalidOperationException("Bilinmeyen alan türü")
                };
                if (!cols.Rows.Cast<DataRow>().Any(r => (string)r[0] == t.Ad && (string)r[1] == a.Ad && (string)r[2] == tip))
                    eksik.Add(t.Ad + "." + a.Ad + " (" + tip + ")");
            }
        foreach (string f in new[] { "\"randevuOlustur\"(integer,integer,timestamp without time zone)", "\"doktorDoluSaatler\"(integer,date)", "\"hastaTaburcuEt\"(integer)", "\"ogrenciOrtalama\"(integer)" })
            if (!(bool)Skaler(c, null, "SELECT to_regprocedure(@f) IS NOT NULL", ("f", NpgsqlDbType.Text, "public." + f))!) eksik.Add(f);
        var tr = Oku(c, null, "SELECT c.relname,t.tgname,t.tgenabled::text FROM pg_trigger t JOIN pg_class c ON c.oid=t.tgrelid JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public' AND NOT t.tgisinternal");
        var gereken = new (string, string)[] { ("randevu","randevuCakismaTrigger"), ("recete_ilac","ilacStokTrigger"), ("yatis","yatisTrigger"), ("muayene_katilim","katilimTrigger"), ("randevu","randevuLogTrigger"), ("muayene","muayeneTrigger") };
        foreach (var (t, n) in gereken)
            if (!tr.Rows.Cast<DataRow>().Any(r => (string)r[0] == t && (string)r[1] == n && (Convert.ToString(r[2]) is "O" or "A"))) eksik.Add(t + ": " + n);
        foreach (string i in new[] { "randevuDoktorSaatIndex", "yatisHastaIndex" })
            if (!(bool)Skaler(c, null, "SELECT EXISTS(SELECT 1 FROM pg_index i JOIN pg_class c ON c.oid=i.indexrelid JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public' AND c.relname=@i AND i.indisunique AND i.indisvalid)", ("i", NpgsqlDbType.Text, i))!) eksik.Add(i);
        if (eksik.Count > 0) throw new InvalidOperationException("Veritabanı şeması beklenen sürümle uyuşmuyor.\nEksik veya farklı nesneler:\n" + string.Join("\n", eksik.Take(30)));
        int fkSayisi = Convert.ToInt32(Skaler(c, null, "SELECT count(*) FROM information_schema.table_constraints WHERE table_schema='public' AND constraint_type='FOREIGN KEY'"));
        if (fkSayisi < 29) throw new InvalidOperationException("Beklenen 29 yabancı anahtar bulunamadı. Önce ALTER TABLE ilişkilerini kontrol edin.");
        // Bu uygulama kullanıcının INSERT-only stok ve INSERT/UPDATE yatış tetikleyicilerini tamamlar.
        // Farklı bir sürüm varsa çift stok/yatak güncellemesini engellemek için bağlantıyı reddet.
        foreach (var (t,n) in new[] { ("recete_ilac", "ilacStokTrigger"), ("yatis", "yatisTrigger") })
        {
            int tur = Convert.ToInt32(Skaler(c, null, "SELECT t.tgtype::integer FROM pg_trigger t JOIN pg_class c ON c.oid=t.tgrelid JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='public' AND c.relname=@t AND t.tgname=@n", ("t", NpgsqlDbType.Text,t), ("n",NpgsqlDbType.Text,n)));
            int beklenen = t == "recete_ilac" ? 7 : 23; // ROW + BEFORE + INSERT (+ UPDATE)
            if (tur != beklenen) throw new InvalidOperationException(n + " farklı bir sürümde. Uygulama, kullanıcının son 6 tetikleyicili SQL sürümünü bekler.");
        }
        if (tr.Rows.Cast<DataRow>().Any(r => ((string)r[0] is "recete_ilac" or "yatis") && !gereken.Any(g => g.Item1 == (string)r[0] && g.Item2 == (string)r[1]) && (Convert.ToString(r[2]) is "O" or "A")))
            throw new InvalidOperationException("recete_ilac/yatis üzerinde ek tetikleyici bulundu. Çift güncelleme riskini önlemek için bağlantı durduruldu.");
    }

    private static NpgsqlCommand Komut(NpgsqlConnection c, NpgsqlTransaction? tr, string sql, params (string, NpgsqlDbType, object?)[] p)
    {
        var cmd = new NpgsqlCommand(sql, c, tr);
        foreach (var (ad, tip, deger) in p) cmd.Parameters.AddWithValue(ad, tip, deger ?? DBNull.Value);
        return cmd;
    }
    internal static DataTable Oku(NpgsqlConnection c, NpgsqlTransaction? tr, string sql, params (string,NpgsqlDbType,object?)[] p)
    {
        using var cmd = Komut(c,tr,sql,p);
        using var reader = cmd.ExecuteReader();
        var dt = new DataTable(); dt.Load(reader); return dt;
    }
    internal static object? Skaler(NpgsqlConnection c,NpgsqlTransaction? tr,string sql,params (string,NpgsqlDbType,object?)[] p)
    { using var cmd = Komut(c,tr,sql,p); return cmd.ExecuteScalar(); }
    internal static int Calistir(NpgsqlConnection c,NpgsqlTransaction? tr,string sql,params (string,NpgsqlDbType,object?)[] p)
    { using var cmd = Komut(c,tr,sql,p); return cmd.ExecuteNonQuery(); }
    private static (string,NpgsqlDbType,object?) I(string ad,int deger) => (ad,NpgsqlDbType.Integer,deger);
    private static (string,NpgsqlDbType,object?) S(string ad,string deger) => (ad,NpgsqlDbType.Varchar,deger);
    private static int No(object value) => Convert.ToInt32(value);
    private static bool Bos(object? value) => value is null or DBNull;
    private static DateTime Tarih(object value) => value is DateOnly d ? d.ToDateTime(TimeOnly.MinValue) : Convert.ToDateTime(value);

    public static DataTable Listele(Tablo t,string arama="")
    {
        using var c=BaglantiGetir(); c.Open();
        var g=Gorunum.Bul(t.Ad);
        var ek=g.Ek.Select(x=>x.Ifade+" AS "+Q(x.Ad));
        string alanlar="t.*"+(g.Ek.Length==0?"":","+string.Join(",",ek));
        string filtre=string.Join(" OR ",t.Alanlar.Select(x=>x.Ad).Concat(g.Ek.Select(x=>x.Ad)).Select(ad=>"position(lower(@ara) in lower(coalesce("+Q(ad)+"::text,'')))>0"));
        string siralama=string.Join(",",t.Anahtarlar.Select(x=>Q(x.Ad)));
        return Oku(c,null,$"SELECT * FROM (SELECT {alanlar} FROM {T(t.Ad)} t{g.Join}) liste WHERE @ara='' OR ({filtre}) ORDER BY {siralama}"+(t.Ad=="islem_log"?" DESC":""),("ara",NpgsqlDbType.Text,arama.Trim()));
    }

    public static DataTable Secenekler(string tablo,string? yeniRol=null)
    {
        using var c=BaglantiGetir();c.Open();
        if(yeniRol is not null && (tablo!="kisi" || !RolTablosu(yeniRol)))
            throw new InvalidOperationException("Geçersiz rol seçimi.");
        string sql=tablo switch
        {
            "kisi" => "SELECT kisi_id AS id, ad||' '||soyad||' | TC: '||tc_no||' (#'||kisi_id||')' AS etiket FROM public.kisi k"+(yeniRol is null?"":$" WHERE NOT EXISTS (SELECT 1 FROM {T(yeniRol)} x WHERE x.kisi_id=k.kisi_id)")+" ORDER BY kisi_id",
            "doktor" => "SELECT t.kisi_id AS id,k.ad||' '||k.soyad||' / '||b.bolum_adi||' (#'||t.kisi_id||')' AS etiket FROM public.doktor t JOIN public.kisi k ON k.kisi_id=t.kisi_id JOIN public.bolum b USING(bolum_id) ORDER BY k.ad,k.soyad,t.kisi_id",
            "hasta" or "hemsire" or "stajyer" => $"SELECT t.kisi_id AS id,k.ad||' '||k.soyad||' | TC: '||k.tc_no||' (#'||t.kisi_id||')' AS etiket FROM {T(tablo)} t JOIN public.kisi k ON k.kisi_id=t.kisi_id ORDER BY t.kisi_id",
            "bolum" => "SELECT bolum_id AS id,bolum_id||' - '||bolum_adi AS etiket FROM public.bolum ORDER BY bolum_id",
            "uzmanlik" => "SELECT uzmanlik_id AS id,uzmanlik_id||' - '||uzmanlik_adi AS etiket FROM public.uzmanlik ORDER BY uzmanlik_id",
            "doktor_odasi" or "hemsire_odasi" or "hasta_odasi" => $"SELECT o.oda_no AS id,o.oda_no||' - '||b.bolum_adi||' ('||o.kapasite||' kişilik)' AS etiket FROM {T(tablo)} t JOIN public.oda o ON o.oda_no=t.oda_no JOIN public.bolum b ON b.bolum_id=o.bolum_id ORDER BY o.oda_no",
            "randevu" => "SELECT r.randevu_no AS id,k.ad||' '||k.soyad||' / Dr. '||d.ad||' '||d.soyad||' / '||to_char(r.tarih_saat,'DD.MM.YYYY HH24:MI')||' / '||r.durum||' (#'||r.randevu_no||')' AS etiket FROM public.randevu r JOIN public.kisi k ON k.kisi_id=r.hasta_id JOIN public.kisi d ON d.kisi_id=r.doktor_id ORDER BY r.randevu_no",
            "muayene" => "SELECT m.muayene_no AS id,k.ad||' '||k.soyad||' / Dr. '||d.ad||' '||d.soyad||' / '||m.tarih::text||' (#'||m.muayene_no||')' AS etiket FROM public.muayene m JOIN public.randevu r USING(randevu_no) JOIN public.kisi k ON k.kisi_id=r.hasta_id JOIN public.kisi d ON d.kisi_id=r.doktor_id ORDER BY m.muayene_no",
            "teshis" => "SELECT teshis_id AS id,teshis_id||' - '||teshis_adi AS etiket FROM public.teshis ORDER BY teshis_id",
            "recete" => "SELECT re.recete_no AS id,k.ad||' '||k.soyad||' / '||re.olusturma_tarihi::text||' (#'||re.recete_no||')' AS etiket FROM public.recete re JOIN public.muayene m USING(muayene_no) JOIN public.randevu r USING(randevu_no) JOIN public.kisi k ON k.kisi_id=r.hasta_id ORDER BY re.recete_no",
            "ilac" => "SELECT ilac_id AS id,ilac_id||' - '||ilac_adi||' (Stok: '||stok||')' AS etiket FROM public.ilac ORDER BY ilac_id",
            "staj_programi" => "SELECT s.staj_id AS id,s.staj_id||' - '||k.ad||' '||k.soyad||' / '||b.bolum_adi AS etiket FROM public.staj_programi s JOIN public.kisi k ON k.kisi_id=s.ogrenci_id JOIN public.bolum b ON b.bolum_id=s.bolum_id ORDER BY s.staj_id",
            _ => throw new InvalidOperationException("Tanımsız seçim tablosu: " + tablo)
        };
        return Oku(c,null,sql);
    }

    public static DataTable Ozet()
    {
        using var c=BaglantiGetir();c.Open();
        return Oku(c,null,"SELECT (SELECT count(*) FROM public.hasta) AS hasta,(SELECT count(*) FROM public.doktor) AS doktor,(SELECT count(*) FROM public.randevu WHERE durum='bekliyor') AS randevu,(SELECT count(*) FROM public.yatis WHERE cikis_tarihi IS NULL) AS yatis,(SELECT count(*) FROM public.stajyer) AS stajyer,(SELECT count(*) FROM public.islem_log) AS log");
    }

    // Uygulamadaki ek kuralların aynı işlem içinde uygulanması için yazma işlemleri tek transaction.
    // Eğitim projesi: tüm tabloları sabit sırayla kilitleyerek eşzamanlı yazma çakışmalarını azaltır.
    private static string Islem(Func<NpgsqlConnection,NpgsqlTransaction,string> eylem)
    {
        using var c=BaglantiGetir();c.Open();using var tr=c.BeginTransaction();
        try
        {
            Calistir(c,tr,"LOCK TABLE "+string.Join(",",Model.Tablolar.OrderBy(t=>t.Ad,StringComparer.Ordinal).Select(t=>T(t.Ad)))+" IN SHARE ROW EXCLUSIVE MODE");
            string sonuc=eylem(c,tr);tr.Commit();return sonuc;
        }
        catch { try { tr.Rollback(); } catch { } throw; }
    }

    private static (string,NpgsqlDbType,object?)[] AnahtarParam(Tablo t,DataRow r) => t.Anahtarlar.Select((a,i)=>("k"+i,a.Tip,(object?)r[a.Ad])).ToArray();
    private static string AnahtarKosul(Tablo t) => string.Join(" AND ",t.Anahtarlar.Select((a,i)=>Q(a.Ad)+"=@k"+i));
    private static DataRow Eski(NpgsqlConnection c,NpgsqlTransaction tr,Tablo t,DataRow secili)
    {
        var dt=Oku(c,tr,$"SELECT * FROM {T(t.Ad)} WHERE {AnahtarKosul(t)}",AnahtarParam(t,secili));
        if(dt.Rows.Count!=1) throw new InvalidOperationException("Kayıt artık bulunamıyor. Listeyi yenileyin.");return dt.Rows[0];
    }
    private static object? Deger(Dictionary<string,object?> d,string ad,DataRow? eski=null)=>d.TryGetValue(ad,out var v)?v:eski?[ad];
    private static (string,NpgsqlDbType,object?)[] AlanParam(Alan[] a,Dictionary<string,object?> d)=>a.Select((x,i)=>("p"+i,x.Tip,d[x.Ad])).ToArray();

    private static object? EkleSql(NpgsqlConnection c,NpgsqlTransaction tr,Tablo t,Dictionary<string,object?> d)
    {
        var a=t.Yazilabilir(true); string alan=string.Join(",",a.Select(x=>Q(x.Ad)));
        string p=string.Join(",",a.Select((_,i)=>"@p"+i));
        return Skaler(c,tr,$"INSERT INTO {T(t.Ad)} ({alan}) VALUES ({p}) RETURNING {Q(t.Anahtarlar[0].Ad)}",AlanParam(a,d));
    }
    private static void GuncelleSql(NpgsqlConnection c,NpgsqlTransaction tr,Tablo t,Dictionary<string,object?> d,DataRow eski)
    {
        var a=t.Yazilabilir(false);if(a.Length==0) throw new InvalidOperationException("Bu tabloda düzenlenebilir alan yok.");
        string set=string.Join(",",a.Select((x,i)=>Q(x.Ad)+"=@p"+i));
        if(Calistir(c,tr,$"UPDATE {T(t.Ad)} SET {set} WHERE {AnahtarKosul(t)}",AlanParam(a,d).Concat(AnahtarParam(t,eski)).ToArray())!=1) throw new InvalidOperationException("Kayıt güncellenemedi.");
    }
    private static void SilSql(NpgsqlConnection c,NpgsqlTransaction tr,Tablo t,DataRow eski)
    { if(Calistir(c,tr,$"DELETE FROM {T(t.Ad)} WHERE {AnahtarKosul(t)}",AnahtarParam(t,eski))!=1) throw new InvalidOperationException("Kayıt silinemedi."); }

    private static bool RolTablosu(string t)=>t is "doktor" or "hasta" or "hemsire" or "stajyer";
    private static void RolGuncelle(NpgsqlConnection c,NpgsqlTransaction tr,string rol,int kisi,bool deger)
    { Calistir(c,tr,$"UPDATE public.kisi SET {Q(rol)}=@d WHERE kisi_id=@k",("d",NpgsqlDbType.Boolean,deger),I("k",kisi)); }
    private static void StokDegistir(NpgsqlConnection c,NpgsqlTransaction tr,int ilac,int fark)
    {
        if(Calistir(c,tr,"UPDATE public.ilac SET stok=stok+@f WHERE ilac_id=@i AND stok+@f>=0",I("f",fark),I("i",ilac))!=1)
            throw new InvalidOperationException("İlaç stoku yetersiz veya ilaç bulunamadı.");
    }
    private static void YatakDegistir(NpgsqlConnection c,NpgsqlTransaction tr,int oda,int fark)
    {
        if(Calistir(c,tr,"UPDATE public.hasta_odasi h SET dolu_yatak=h.dolu_yatak+@f FROM public.oda o WHERE o.oda_no=h.oda_no AND h.oda_no=@i AND h.dolu_yatak+@f BETWEEN 0 AND o.kapasite",I("f",fark),I("i",oda))!=1)
            throw new InvalidOperationException("Oda kapasitesi veya dolu yatak bilgisi uygun değil.");
    }
    private static void SorumluKontrol(NpgsqlConnection c,NpgsqlTransaction tr,int staj,int? doktor)
    {
        if(doktor is null || No(Skaler(c,tr,"SELECT COALESCE((SELECT doktor_id FROM public.staj_programi WHERE staj_id=@s),-1)",I("s",staj))!)!=doktor.Value)
            throw new InvalidOperationException("Değerlendirmeyi yalnızca stajın sorumlu doktoru yapabilir. Doğru doktoru seçin.");
    }
    private static void Kontrol(NpgsqlConnection c,NpgsqlTransaction tr,string sql,string mesaj)
    { if((bool)Skaler(c,tr,sql)!) throw new InvalidOperationException(mesaj); }
    private static void IliskiKontrol(NpgsqlConnection c,NpgsqlTransaction tr,string tablo)
    {
        if(tablo=="kisi" || RolTablosu(tablo))
            Kontrol(c,tr,"SELECT EXISTS(SELECT 1 FROM public.kisi k WHERE k.doktor != EXISTS(SELECT 1 FROM public.doktor d WHERE d.kisi_id=k.kisi_id) OR k.hasta != EXISTS(SELECT 1 FROM public.hasta h WHERE h.kisi_id=k.kisi_id) OR k.hemsire != EXISTS(SELECT 1 FROM public.hemsire n WHERE n.kisi_id=k.kisi_id) OR k.stajyer != EXISTS(SELECT 1 FROM public.stajyer s WHERE s.kisi_id=k.kisi_id))","Kişi rol bilgileri ile alt kayıtlar uyuşmuyor.");
        if(tablo is "oda" or "hasta_odasi" or "yatis")
        {
            Kontrol(c,tr,"SELECT EXISTS(SELECT 1 FROM public.oda o LEFT JOIN public.hasta_odasi h USING(oda_no) LEFT JOIN public.doktor_odasi d USING(oda_no) LEFT JOIN public.hemsire_odasi n USING(oda_no) WHERE (h.oda_no IS NOT NULL)::int+(d.oda_no IS NOT NULL)::int+(n.oda_no IS NOT NULL)::int!=1 OR (o.tur='hasta')!=(h.oda_no IS NOT NULL) OR (o.tur='doktor')!=(d.oda_no IS NOT NULL) OR (o.tur='hemsire')!=(n.oda_no IS NOT NULL))","Oda türü ile alt oda kayıtları uyuşmuyor.");
            Kontrol(c,tr,"SELECT EXISTS(SELECT 1 FROM public.hasta_odasi h JOIN public.oda o USING(oda_no) WHERE h.dolu_yatak>o.kapasite OR h.dolu_yatak!=(SELECT count(*) FROM public.yatis y WHERE y.oda_no=h.oda_no AND y.cikis_tarihi IS NULL))","Dolu yatak sayısı kapasiteyi aşıyor veya aktif yatışlarla uyuşmuyor.");
        }
        if(tablo is "randevu" or "muayene")
            Kontrol(c,tr,"SELECT EXISTS(SELECT 1 FROM public.muayene m JOIN public.randevu r USING(randevu_no) WHERE r.durum!='tamamlandi' OR m.tarih!=r.tarih_saat::date)","Muayenesi olan randevu tamamlandi olmalı ve tarihler aynı olmalıdır.");
        if(tablo is "randevu" or "muayene" or "doktor" or "staj_programi" or "muayene_katilim")
            Kontrol(c,tr,"SELECT EXISTS(SELECT 1 FROM public.muayene_katilim k JOIN public.staj_programi s USING(staj_id) JOIN public.muayene m USING(muayene_no) JOIN public.randevu r USING(randevu_no) JOIN public.doktor d ON d.kisi_id=r.doktor_id WHERE m.tarih NOT BETWEEN s.baslangic_tarihi AND s.bitis_tarihi OR d.bolum_id!=s.bolum_id)","Mevcut öğrenci katılımının staj tarihi veya bölüm uyumu bozuluyor.");
    }
    private static void RandevuMuayeneKontrol(NpgsqlConnection c,NpgsqlTransaction tr,int randevu,DateTime tarih)
    {
        var dt=Oku(c,tr,"SELECT durum,tarih_saat::date AS tarih FROM public.randevu WHERE randevu_no=@r",I("r",randevu));
        if(dt.Rows.Count!=1) throw new InvalidOperationException("Randevu bulunamadı.");
        if((string)dt.Rows[0][0]=="iptal") throw new InvalidOperationException("İptal randevu için muayene oluşturulamaz.");
        if(Tarih(dt.Rows[0][1]).Date!=tarih.Date) throw new InvalidOperationException("Muayene ve randevu tarihleri aynı olmalıdır.");
    }
    public static string Ekle(Tablo t,Dictionary<string,object?> d,string? odaTipi,int? doktor,Dictionary<string,object?>? kisiDegerler=null)
    {
        if(!t.Ekle) throw new InvalidOperationException("Bu tabloya doğrudan ekleme yapılmaz.");
        return Islem((c,tr)=>{
            if(t.Ad=="degerlendirme") SorumluKontrol(c,tr,No(d["staj_id"]!),doktor);
            if(t.Ad=="randevu")
            {
                string mesaj=Convert.ToString(Skaler(c,tr,"SELECT public.\"randevuOlustur\"(@h,@d,@t)",I("h",No(d["hasta_id"]!)),I("d",No(d["doktor_id"]!)),("t",NpgsqlDbType.Timestamp,d["tarih_saat"])))??"";
                if(mesaj!="Randevu olusturuldu.") throw new InvalidOperationException(mesaj);
                IliskiKontrol(c,tr,t.Ad);return mesaj;
            }
            if(RolTablosu(t.Ad) && kisiDegerler is not null)
                d["kisi_id"]=No(EkleSql(c,tr,Model.Bul("kisi"),kisiDegerler)!);
            int id=No(EkleSql(c,tr,t,d)!);
            if(RolTablosu(t.Ad)) RolGuncelle(c,tr,t.Ad,id,true);
            if(t.Ad=="oda")
            {
                string tur=(string)d["tur"]!;
                if(tur=="hasta") Calistir(c,tr,"INSERT INTO public.hasta_odasi(oda_no,oda_tipi) VALUES(@i,@tip)",I("i",id),S("tip",odaTipi??"Tek Kişilik"));
                else if(tur is "doktor" or "hemsire") Calistir(c,tr,$"INSERT INTO {T(tur+"_odasi")}(oda_no) VALUES(@i)",I("i",id));
                else throw new InvalidOperationException("Oda türü geçersiz.");
            }
            IliskiKontrol(c,tr,t.Ad);return "Kayıt eklendi.";
        });
    }
    public static string Guncelle(Tablo t,DataRow secili,Dictionary<string,object?> d,int? doktor,Dictionary<string,object?>? kisiDegerler=null)
    {
        if(!t.Guncelle) throw new InvalidOperationException("Bu kayıt doğrudan güncellenemez.");
        return Islem((c,tr)=>{
            DataRow eski=Eski(c,tr,t,secili);
            if(t.Ad=="degerlendirme") SorumluKontrol(c,tr,No(eski["staj_id"]),doktor);
            if(t.Ad=="muayene") RandevuMuayeneKontrol(c,tr,No(eski["randevu_no"]),Tarih(d["tarih"]!));
            if(t.Ad=="recete_ilac")
            {
                int yeni=No(d["adet"]!);if(yeni<=0) throw new InvalidOperationException("Adet pozitif olmalıdır.");
                StokDegistir(c,tr,No(eski["ilac_id"]),No(eski["adet"])-yeni);
            }
            if(t.Ad=="yatis")
            {
                bool once=Bos(eski["cikis_tarihi"]),sonra=Bos(d["cikis_tarihi"]);
                int eskiOda=No(eski["oda_no"]),yeniOda=No(d["oda_no"]!);
                // Eski tetikleyici taburcu işlemini zaten yapar; sadece kapsamadığı hareketleri tamamla.
                if(once && sonra && eskiOda!=yeniOda) {YatakDegistir(c,tr,eskiOda,-1);YatakDegistir(c,tr,yeniOda,1);}
                else if(!once && sonra) YatakDegistir(c,tr,yeniOda,1);
            }
            if(RolTablosu(t.Ad) && kisiDegerler is not null)
            {
                var kisi=Model.Bul("kisi");
                var kisiEski=Eski(c,tr,kisi,eski);
                GuncelleSql(c,tr,kisi,kisiDegerler,kisiEski);
            }
            GuncelleSql(c,tr,t,d,eski);
            IliskiKontrol(c,tr,t.Ad);return "Kayıt güncellendi.";
        });
    }
    public static string Sil(Tablo t,DataRow secili,int? doktor)
    {
        if(!t.Sil) throw new InvalidOperationException("Bu kayıt doğrudan silinemez.");
        return Islem((c,tr)=>{
            DataRow eski=Eski(c,tr,t,secili);
            if(t.Ad=="degerlendirme") SorumluKontrol(c,tr,No(eski["staj_id"]),doktor);
            if(t.Ad=="oda")
            {
                int id=No(eski["oda_no"]);
                string tur=(string)eski["tur"];
                if(tur is not ("hasta" or "doktor" or "hemsire")) throw new InvalidOperationException("Oda türü geçersiz.");
                Calistir(c,tr,$"DELETE FROM {T(tur+"_odasi")} WHERE oda_no=@i",I("i",id));
            }
            SilSql(c,tr,t,eski);
            if(RolTablosu(t.Ad)) RolGuncelle(c,tr,t.Ad,No(eski["kisi_id"]),false);
            if(t.Ad=="recete_ilac") StokDegistir(c,tr,No(eski["ilac_id"]),No(eski["adet"]));
            if(t.Ad=="yatis" && Bos(eski["cikis_tarihi"])) YatakDegistir(c,tr,No(eski["oda_no"]),-1);
            IliskiKontrol(c,tr,t.Ad);return "Kayıt silindi.";
        });
    }
    public static string TaburcuEt(int no)=>Islem((c,tr)=>{
        string mesaj=Convert.ToString(Skaler(c,tr,"SELECT public.\"hastaTaburcuEt\"(@n)",I("n",no)))??"";
        IliskiKontrol(c,tr,"yatis");return mesaj;
    });
    public static DataTable DoktorDoluSaatler(int doktor,DateTime gun)
    {
        using var c=BaglantiGetir();c.Open();
        return Oku(c,null,"SELECT * FROM public.\"doktorDoluSaatler\"(@d,@g)",I("d",doktor),("g",NpgsqlDbType.Date,gun.Date));
    }
    public static string OgrenciOrtalama(int ogrenci)
    {
        using var c=BaglantiGetir();c.Open();
        object? deger=Skaler(c,null,"SELECT public.\"ogrenciOrtalama\"(@o)",I("o",ogrenci));
        return Bos(deger)?"Henüz değerlendirme yok.":Convert.ToDecimal(deger).ToString("0.00");
    }
}
