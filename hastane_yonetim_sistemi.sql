--
-- PostgreSQL database dump
--

\restrict 5bhavoOuafW3armNikiqKA3646dp1gfFAbj9oKeulv7QjcOJvBAyQ7tS8bmsZVo

-- Dumped from database version 18.6
-- Dumped by pg_dump version 18.0

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

--
-- Name: doktorDoluSaatler(integer, date); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."doktorDoluSaatler"(doktorno integer, gun date) RETURNS TABLE(saat timestamp without time zone)
    LANGUAGE plpgsql
    AS $$
BEGIN
    RETURN QUERY SELECT "tarih_saat" FROM "randevu"
                 WHERE "doktor_id" = doktorNo
                 AND "tarih_saat"::DATE = gun
                 AND "durum" != 'iptal'
                 ORDER BY "tarih_saat";
END;
$$;


ALTER FUNCTION public."doktorDoluSaatler"(doktorno integer, gun date) OWNER TO postgres;

--
-- Name: hastaTaburcuEt(integer); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."hastaTaburcuEt"(yatisno integer) RETURNS text
    LANGUAGE plpgsql
    AS $$
BEGIN
    UPDATE "yatis" SET "cikis_tarihi" = CURRENT_DATE
    WHERE "yatis_id" = yatisNo AND "cikis_tarihi" IS NULL;

    IF NOT FOUND THEN
        RETURN 'Aktif yatis kaydi bulunamadi.';
    END IF;

    RETURN 'Taburcu islemi yapildi.';
END;
$$;


ALTER FUNCTION public."hastaTaburcuEt"(yatisno integer) OWNER TO postgres;

--
-- Name: ilacStokGuncelle(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."ilacStokGuncelle"() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
DECLARE
    mevcut INT;
BEGIN
    SELECT "stok" INTO mevcut FROM "ilac" WHERE "ilac_id" = NEW."ilac_id";

    IF mevcut < NEW."adet" THEN
        RAISE EXCEPTION 'Ilac stogu yetersiz.';
    END IF;

    UPDATE "ilac" SET "stok" = "stok" - NEW."adet"
    WHERE "ilac_id" = NEW."ilac_id";

    RETURN NEW;
END;
$$;


ALTER FUNCTION public."ilacStokGuncelle"() OWNER TO postgres;

--
-- Name: katilimKontrol(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."katilimKontrol"() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
DECLARE
    stajBolum INT;
    stajBaslangic DATE;
    stajBitis DATE;
    muayeneTarihi DATE;
    doktorBolum INT;
BEGIN
    SELECT "bolum_id", "baslangic_tarihi", "bitis_tarihi"
    INTO stajBolum, stajBaslangic, stajBitis
    FROM "staj_programi" WHERE "staj_id" = NEW."staj_id";

    SELECT "muayene"."tarih", "doktor"."bolum_id"
    INTO muayeneTarihi, doktorBolum
    FROM "muayene", "randevu", "doktor"
    WHERE "muayene"."muayene_no" = NEW."muayene_no"
    AND "muayene"."randevu_no" = "randevu"."randevu_no"
    AND "randevu"."doktor_id" = "doktor"."kisi_id";

    IF muayeneTarihi < stajBaslangic OR muayeneTarihi > stajBitis THEN
        RAISE EXCEPTION 'Staj programi bu muayene tarihinde aktif degil.';
    END IF;

    IF doktorBolum != stajBolum THEN
        RAISE EXCEPTION 'Ogrencinin staj bolumu ile muayene bolumu farkli.';
    END IF;

    RETURN NEW;
END;
$$;


ALTER FUNCTION public."katilimKontrol"() OWNER TO postgres;

--
-- Name: muayeneKontrol(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."muayeneKontrol"() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
DECLARE
    randevuDurum VARCHAR(15);
    randevuTarih DATE;
BEGIN
    SELECT "durum", "tarih_saat"::DATE INTO randevuDurum, randevuTarih
    FROM "randevu" WHERE "randevu_no" = NEW."randevu_no";

    IF randevuDurum = 'iptal' THEN
        RAISE EXCEPTION 'Iptal edilen randevu icin muayene olusturulamaz.';
    END IF;

    IF randevuTarih != NEW."tarih" THEN
        RAISE EXCEPTION 'Muayene tarihi randevu tarihi ile ayni olmali.';
    END IF;

    UPDATE "randevu" SET "durum" = 'tamamlandi'
    WHERE "randevu_no" = NEW."randevu_no";

    RETURN NEW;
END;
$$;


ALTER FUNCTION public."muayeneKontrol"() OWNER TO postgres;

--
-- Name: ogrenciOrtalama(integer); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."ogrenciOrtalama"(ogrencino integer) RETURNS numeric
    LANGUAGE plpgsql
    AS $$
DECLARE
    ortalama NUMERIC;
BEGIN
    SELECT AVG("puan") INTO ortalama
    FROM "degerlendirme", "staj_programi"
    WHERE "degerlendirme"."staj_id" = "staj_programi"."staj_id"
    AND "staj_programi"."ogrenci_id" = ogrenciNo;

    RETURN ortalama;
END;
$$;


ALTER FUNCTION public."ogrenciOrtalama"(ogrencino integer) OWNER TO postgres;

--
-- Name: randevuCakismaKontrol(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."randevuCakismaKontrol"() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
DECLARE
    sayi INT;
BEGIN
    IF NEW."durum" != 'iptal' THEN
        SELECT COUNT(*) INTO sayi FROM "randevu"
        WHERE "doktor_id" = NEW."doktor_id"
        AND "tarih_saat" = NEW."tarih_saat"
        AND "durum" != 'iptal'
        AND "randevu_no" != NEW."randevu_no"; -- kendisi haric

        IF sayi > 0 THEN
            RAISE EXCEPTION 'Doktorun bu saatte baska bir randevusu var.';
        END IF;
    END IF;

    RETURN NEW;
END;
$$;


ALTER FUNCTION public."randevuCakismaKontrol"() OWNER TO postgres;

--
-- Name: randevuLogYaz(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."randevuLogYaz"() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
BEGIN
    IF TG_OP = 'DELETE' THEN
        INSERT INTO "islem_log"("tablo_adi", "islem_turu", "kayit_id")
        VALUES ('randevu', 'DELETE', OLD."randevu_no");
        RETURN OLD;
    END IF;

    INSERT INTO "islem_log"("tablo_adi", "islem_turu", "kayit_id")
    VALUES ('randevu', TG_OP, NEW."randevu_no");
    RETURN NEW;
END;
$$;


ALTER FUNCTION public."randevuLogYaz"() OWNER TO postgres;

--
-- Name: randevuOlustur(integer, integer, timestamp without time zone); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."randevuOlustur"(hastano integer, doktorno integer, tarihsaat timestamp without time zone) RETURNS text
    LANGUAGE plpgsql
    AS $$
DECLARE
    sayi INT;
BEGIN
    SELECT COUNT(*) INTO sayi FROM "randevu"
    WHERE "doktor_id" = doktorNo AND "tarih_saat" = tarihSaat AND "durum" != 'iptal';

    IF sayi > 0 THEN
        RETURN 'Doktor bu saatte dolu.';
    END IF;

    INSERT INTO "randevu"("hasta_id", "doktor_id", "tarih_saat")
    VALUES (hastaNo, doktorNo, tarihSaat);
    RETURN 'Randevu olusturuldu.';
END;
$$;


ALTER FUNCTION public."randevuOlustur"(hastano integer, doktorno integer, tarihsaat timestamp without time zone) OWNER TO postgres;

--
-- Name: yatisDoluYatakGuncelle(); Type: FUNCTION; Schema: public; Owner: postgres
--

CREATE FUNCTION public."yatisDoluYatakGuncelle"() RETURNS trigger
    LANGUAGE plpgsql
    AS $$
DECLARE
    dolu INT;
    kap INT;
BEGIN
    IF TG_OP = 'INSERT' THEN
        IF NEW."cikis_tarihi" IS NULL THEN -- sadece aktif yatis
            SELECT "dolu_yatak" INTO dolu FROM "hasta_odasi" WHERE "oda_no" = NEW."oda_no";
            SELECT "kapasite" INTO kap FROM "oda" WHERE "oda_no" = NEW."oda_no";

            IF dolu >= kap THEN
                RAISE EXCEPTION 'Oda dolu, yatis yapilamaz.';
            END IF;

            UPDATE "hasta_odasi" SET "dolu_yatak" = "dolu_yatak" + 1
            WHERE "oda_no" = NEW."oda_no";
        END IF;
    ELSE
        IF OLD."cikis_tarihi" IS NULL AND NEW."cikis_tarihi" IS NOT NULL THEN -- taburcu
            UPDATE "hasta_odasi" SET "dolu_yatak" = "dolu_yatak" - 1
            WHERE "oda_no" = OLD."oda_no";
        END IF;
    END IF;

    RETURN NEW;
END;
$$;


ALTER FUNCTION public."yatisDoluYatakGuncelle"() OWNER TO postgres;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: bolum; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.bolum (
    bolum_id integer NOT NULL,
    bolum_kodu character varying(10) NOT NULL,
    bolum_adi character varying(80) NOT NULL
);


ALTER TABLE public.bolum OWNER TO postgres;

--
-- Name: bolum_bolum_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.bolum_bolum_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.bolum_bolum_id_seq OWNER TO postgres;

--
-- Name: bolum_bolum_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.bolum_bolum_id_seq OWNED BY public.bolum.bolum_id;


--
-- Name: degerlendirme; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.degerlendirme (
    degerlendirme_no integer NOT NULL,
    staj_id integer NOT NULL,
    puan smallint NOT NULL,
    yorum text,
    CONSTRAINT "degerlendirmePuanCheck" CHECK (((puan >= 0) AND (puan <= 100)))
);


ALTER TABLE public.degerlendirme OWNER TO postgres;

--
-- Name: degerlendirme_degerlendirme_no_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.degerlendirme_degerlendirme_no_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.degerlendirme_degerlendirme_no_seq OWNER TO postgres;

--
-- Name: degerlendirme_degerlendirme_no_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.degerlendirme_degerlendirme_no_seq OWNED BY public.degerlendirme.degerlendirme_no;


--
-- Name: doktor; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.doktor (
    kisi_id integer NOT NULL,
    sicil_no character varying(20) NOT NULL,
    unvan character varying(30) NOT NULL,
    bolum_id integer NOT NULL,
    uzmanlik_id integer NOT NULL,
    oda_no integer NOT NULL
);


ALTER TABLE public.doktor OWNER TO postgres;

--
-- Name: doktor_odasi; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.doktor_odasi (
    oda_no integer NOT NULL
);


ALTER TABLE public.doktor_odasi OWNER TO postgres;

--
-- Name: hasta; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.hasta (
    kisi_id integer NOT NULL,
    kan_grubu character varying(5) NOT NULL,
    sigorta_turu character varying(30) NOT NULL,
    CONSTRAINT "hastaKanGrubuCheck" CHECK (((kan_grubu)::text = ANY ((ARRAY['A+'::character varying, 'A-'::character varying, 'B+'::character varying, 'B-'::character varying, 'AB+'::character varying, 'AB-'::character varying, 'O+'::character varying, 'O-'::character varying])::text[])))
);


ALTER TABLE public.hasta OWNER TO postgres;

--
-- Name: hasta_odasi; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.hasta_odasi (
    oda_no integer NOT NULL,
    oda_tipi character varying(15) NOT NULL,
    dolu_yatak smallint DEFAULT 0 NOT NULL,
    CONSTRAINT "hastaOdasiDoluYatakCheck" CHECK ((dolu_yatak >= 0)),
    CONSTRAINT "hastaOdasiTipCheck" CHECK (((oda_tipi)::text = ANY ((ARRAY['Tek Kişilik'::character varying, 'Çift Kişilik'::character varying, 'Yoğun Bakım'::character varying])::text[])))
);


ALTER TABLE public.hasta_odasi OWNER TO postgres;

--
-- Name: hemsire; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.hemsire (
    kisi_id integer NOT NULL,
    sicil_no character varying(20) NOT NULL,
    bolum_id integer NOT NULL,
    oda_no integer NOT NULL
);


ALTER TABLE public.hemsire OWNER TO postgres;

--
-- Name: hemsire_odasi; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.hemsire_odasi (
    oda_no integer NOT NULL
);


ALTER TABLE public.hemsire_odasi OWNER TO postgres;

--
-- Name: ilac; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.ilac (
    ilac_id integer NOT NULL,
    ilac_kodu character varying(15) NOT NULL,
    ilac_adi character varying(100) NOT NULL,
    stok integer DEFAULT 0 NOT NULL,
    CONSTRAINT "ilacStokCheck" CHECK ((stok >= 0))
);


ALTER TABLE public.ilac OWNER TO postgres;

--
-- Name: ilac_ilac_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.ilac_ilac_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.ilac_ilac_id_seq OWNER TO postgres;

--
-- Name: ilac_ilac_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.ilac_ilac_id_seq OWNED BY public.ilac.ilac_id;


--
-- Name: islem_log; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.islem_log (
    log_id integer NOT NULL,
    tablo_adi character varying(50) NOT NULL,
    islem_turu character varying(10) NOT NULL,
    kayit_id integer NOT NULL,
    islem_tarihi timestamp without time zone DEFAULT CURRENT_TIMESTAMP NOT NULL,
    CONSTRAINT "islemLogTurCheck" CHECK (((islem_turu)::text = ANY ((ARRAY['INSERT'::character varying, 'UPDATE'::character varying, 'DELETE'::character varying])::text[])))
);


ALTER TABLE public.islem_log OWNER TO postgres;

--
-- Name: islem_log_log_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.islem_log_log_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.islem_log_log_id_seq OWNER TO postgres;

--
-- Name: islem_log_log_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.islem_log_log_id_seq OWNED BY public.islem_log.log_id;


--
-- Name: kisi; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.kisi (
    kisi_id integer NOT NULL,
    tc_no character(11) NOT NULL,
    ad character varying(50) NOT NULL,
    soyad character varying(50) NOT NULL,
    cinsiyet character(1) NOT NULL,
    telefon character varying(20) NOT NULL,
    doktor boolean DEFAULT false NOT NULL,
    hasta boolean DEFAULT false NOT NULL,
    hemsire boolean DEFAULT false NOT NULL,
    stajyer boolean DEFAULT false NOT NULL,
    CONSTRAINT "kisiCinsiyetCheck" CHECK ((cinsiyet = ANY (ARRAY['E'::bpchar, 'K'::bpchar]))),
    CONSTRAINT "kisiTcCheck" CHECK ((tc_no ~ '^[0-9]{11}$'::text))
);


ALTER TABLE public.kisi OWNER TO postgres;

--
-- Name: kisi_kisi_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.kisi_kisi_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.kisi_kisi_id_seq OWNER TO postgres;

--
-- Name: kisi_kisi_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.kisi_kisi_id_seq OWNED BY public.kisi.kisi_id;


--
-- Name: muayene; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.muayene (
    muayene_no integer NOT NULL,
    randevu_no integer NOT NULL,
    tarih date NOT NULL,
    bulgular text
);


ALTER TABLE public.muayene OWNER TO postgres;

--
-- Name: muayene_katilim; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.muayene_katilim (
    katilim_id integer NOT NULL,
    staj_id integer NOT NULL,
    muayene_no integer NOT NULL,
    rol character varying(10) NOT NULL,
    CONSTRAINT "muayeneKatilimRolCheck" CHECK (((rol)::text = ANY ((ARRAY['gozlemci'::character varying, 'asistan'::character varying])::text[])))
);


ALTER TABLE public.muayene_katilim OWNER TO postgres;

--
-- Name: muayene_katilim_katilim_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.muayene_katilim_katilim_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.muayene_katilim_katilim_id_seq OWNER TO postgres;

--
-- Name: muayene_katilim_katilim_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.muayene_katilim_katilim_id_seq OWNED BY public.muayene_katilim.katilim_id;


--
-- Name: muayene_muayene_no_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.muayene_muayene_no_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.muayene_muayene_no_seq OWNER TO postgres;

--
-- Name: muayene_muayene_no_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.muayene_muayene_no_seq OWNED BY public.muayene.muayene_no;


--
-- Name: muayene_teshis; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.muayene_teshis (
    muayene_no integer NOT NULL,
    teshis_id integer NOT NULL
);


ALTER TABLE public.muayene_teshis OWNER TO postgres;

--
-- Name: oda; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.oda (
    oda_no integer NOT NULL,
    bolum_id integer NOT NULL,
    kapasite smallint NOT NULL,
    tur character varying(10) NOT NULL,
    CONSTRAINT "odaDoktorKapasiteCheck" CHECK ((((tur)::text <> 'doktor'::text) OR (kapasite = 1))),
    CONSTRAINT "odaKapasiteCheck" CHECK ((kapasite >= 1)),
    CONSTRAINT "odaTurCheck" CHECK (((tur)::text = ANY ((ARRAY['hasta'::character varying, 'doktor'::character varying, 'hemsire'::character varying])::text[])))
);


ALTER TABLE public.oda OWNER TO postgres;

--
-- Name: oda_oda_no_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.oda_oda_no_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.oda_oda_no_seq OWNER TO postgres;

--
-- Name: oda_oda_no_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.oda_oda_no_seq OWNED BY public.oda.oda_no;


--
-- Name: randevu; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.randevu (
    randevu_no integer NOT NULL,
    hasta_id integer NOT NULL,
    doktor_id integer NOT NULL,
    tarih_saat timestamp without time zone NOT NULL,
    durum character varying(15) DEFAULT 'bekliyor'::character varying NOT NULL,
    CONSTRAINT "randevuDurumCheck" CHECK (((durum)::text = ANY ((ARRAY['bekliyor'::character varying, 'tamamlandi'::character varying, 'iptal'::character varying])::text[]))),
    CONSTRAINT "randevuKisiCheck" CHECK ((hasta_id <> doktor_id)),
    CONSTRAINT "randevuSaatCheck" CHECK (((tarih_saat)::time without time zone = ANY (ARRAY['09:00:00'::time without time zone, '09:30:00'::time without time zone, '10:00:00'::time without time zone, '10:30:00'::time without time zone, '11:00:00'::time without time zone, '11:30:00'::time without time zone, '12:00:00'::time without time zone, '12:30:00'::time without time zone, '13:00:00'::time without time zone, '13:30:00'::time without time zone, '14:00:00'::time without time zone, '14:30:00'::time without time zone, '15:00:00'::time without time zone, '15:30:00'::time without time zone, '16:00:00'::time without time zone, '16:30:00'::time without time zone])))
);


ALTER TABLE public.randevu OWNER TO postgres;

--
-- Name: randevu_randevu_no_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.randevu_randevu_no_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.randevu_randevu_no_seq OWNER TO postgres;

--
-- Name: randevu_randevu_no_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.randevu_randevu_no_seq OWNED BY public.randevu.randevu_no;


--
-- Name: recete; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.recete (
    recete_no integer NOT NULL,
    muayene_no integer NOT NULL,
    olusturma_tarihi date DEFAULT CURRENT_DATE NOT NULL
);


ALTER TABLE public.recete OWNER TO postgres;

--
-- Name: recete_ilac; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.recete_ilac (
    recete_no integer NOT NULL,
    ilac_id integer NOT NULL,
    doz character varying(50) NOT NULL,
    adet smallint NOT NULL,
    CONSTRAINT "receteIlacAdetCheck" CHECK ((adet > 0))
);


ALTER TABLE public.recete_ilac OWNER TO postgres;

--
-- Name: recete_recete_no_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.recete_recete_no_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.recete_recete_no_seq OWNER TO postgres;

--
-- Name: recete_recete_no_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.recete_recete_no_seq OWNED BY public.recete.recete_no;


--
-- Name: staj_programi; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.staj_programi (
    staj_id integer NOT NULL,
    ogrenci_id integer NOT NULL,
    bolum_id integer NOT NULL,
    doktor_id integer NOT NULL,
    baslangic_tarihi date NOT NULL,
    bitis_tarihi date NOT NULL,
    CONSTRAINT "stajProgramiKisiCheck" CHECK ((ogrenci_id <> doktor_id)),
    CONSTRAINT "stajProgramiTarihCheck" CHECK ((bitis_tarihi >= baslangic_tarihi))
);


ALTER TABLE public.staj_programi OWNER TO postgres;

--
-- Name: staj_programi_staj_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.staj_programi_staj_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.staj_programi_staj_id_seq OWNER TO postgres;

--
-- Name: staj_programi_staj_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.staj_programi_staj_id_seq OWNED BY public.staj_programi.staj_id;


--
-- Name: stajyer; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.stajyer (
    kisi_id integer NOT NULL,
    sinif smallint NOT NULL,
    universite character varying(100) NOT NULL,
    CONSTRAINT "stajyerSinifCheck" CHECK (((sinif >= 1) AND (sinif <= 6)))
);


ALTER TABLE public.stajyer OWNER TO postgres;

--
-- Name: teshis; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.teshis (
    teshis_id integer NOT NULL,
    teshis_kodu character varying(10) NOT NULL,
    teshis_adi character varying(120) NOT NULL,
    aciklama text
);


ALTER TABLE public.teshis OWNER TO postgres;

--
-- Name: teshis_teshis_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.teshis_teshis_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.teshis_teshis_id_seq OWNER TO postgres;

--
-- Name: teshis_teshis_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.teshis_teshis_id_seq OWNED BY public.teshis.teshis_id;


--
-- Name: uzmanlik; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.uzmanlik (
    uzmanlik_id integer NOT NULL,
    uzmanlik_kodu character varying(10) NOT NULL,
    uzmanlik_adi character varying(80) NOT NULL
);


ALTER TABLE public.uzmanlik OWNER TO postgres;

--
-- Name: uzmanlik_uzmanlik_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.uzmanlik_uzmanlik_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.uzmanlik_uzmanlik_id_seq OWNER TO postgres;

--
-- Name: uzmanlik_uzmanlik_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.uzmanlik_uzmanlik_id_seq OWNED BY public.uzmanlik.uzmanlik_id;


--
-- Name: yatis; Type: TABLE; Schema: public; Owner: postgres
--

CREATE TABLE public.yatis (
    yatis_id integer NOT NULL,
    hasta_id integer NOT NULL,
    oda_no integer NOT NULL,
    giris_tarihi date DEFAULT CURRENT_DATE NOT NULL,
    cikis_tarihi date,
    CONSTRAINT "yatisTarihCheck" CHECK (((cikis_tarihi IS NULL) OR (cikis_tarihi >= giris_tarihi)))
);


ALTER TABLE public.yatis OWNER TO postgres;

--
-- Name: yatis_yatis_id_seq; Type: SEQUENCE; Schema: public; Owner: postgres
--

CREATE SEQUENCE public.yatis_yatis_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


ALTER SEQUENCE public.yatis_yatis_id_seq OWNER TO postgres;

--
-- Name: yatis_yatis_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: postgres
--

ALTER SEQUENCE public.yatis_yatis_id_seq OWNED BY public.yatis.yatis_id;


--
-- Name: bolum bolum_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.bolum ALTER COLUMN bolum_id SET DEFAULT nextval('public.bolum_bolum_id_seq'::regclass);


--
-- Name: degerlendirme degerlendirme_no; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.degerlendirme ALTER COLUMN degerlendirme_no SET DEFAULT nextval('public.degerlendirme_degerlendirme_no_seq'::regclass);


--
-- Name: ilac ilac_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.ilac ALTER COLUMN ilac_id SET DEFAULT nextval('public.ilac_ilac_id_seq'::regclass);


--
-- Name: islem_log log_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.islem_log ALTER COLUMN log_id SET DEFAULT nextval('public.islem_log_log_id_seq'::regclass);


--
-- Name: kisi kisi_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.kisi ALTER COLUMN kisi_id SET DEFAULT nextval('public.kisi_kisi_id_seq'::regclass);


--
-- Name: muayene muayene_no; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene ALTER COLUMN muayene_no SET DEFAULT nextval('public.muayene_muayene_no_seq'::regclass);


--
-- Name: muayene_katilim katilim_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene_katilim ALTER COLUMN katilim_id SET DEFAULT nextval('public.muayene_katilim_katilim_id_seq'::regclass);


--
-- Name: oda oda_no; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.oda ALTER COLUMN oda_no SET DEFAULT nextval('public.oda_oda_no_seq'::regclass);


--
-- Name: randevu randevu_no; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.randevu ALTER COLUMN randevu_no SET DEFAULT nextval('public.randevu_randevu_no_seq'::regclass);


--
-- Name: recete recete_no; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.recete ALTER COLUMN recete_no SET DEFAULT nextval('public.recete_recete_no_seq'::regclass);


--
-- Name: staj_programi staj_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.staj_programi ALTER COLUMN staj_id SET DEFAULT nextval('public.staj_programi_staj_id_seq'::regclass);


--
-- Name: teshis teshis_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.teshis ALTER COLUMN teshis_id SET DEFAULT nextval('public.teshis_teshis_id_seq'::regclass);


--
-- Name: uzmanlik uzmanlik_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.uzmanlik ALTER COLUMN uzmanlik_id SET DEFAULT nextval('public.uzmanlik_uzmanlik_id_seq'::regclass);


--
-- Name: yatis yatis_id; Type: DEFAULT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.yatis ALTER COLUMN yatis_id SET DEFAULT nextval('public.yatis_yatis_id_seq'::regclass);


--
-- Data for Name: bolum; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.bolum VALUES
	(1, 'BLM01', 'Kardiyoloji'),
	(2, 'BLM02', 'Noroloji'),
	(3, 'BLM03', 'Ortopedi'),
	(4, 'BLM04', 'Dahiliye'),
	(5, 'BLM05', 'Acil Servis');


--
-- Data for Name: degerlendirme; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.degerlendirme VALUES
	(1, 1, 90, 'Basarili ve dikkatli bir ogrenci.'),
	(2, 2, 85, 'Staj surecinde iyi performans gosterdi.'),
	(3, 3, 80, 'Mesleki bilgisi yeterli.');


--
-- Data for Name: doktor; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.doktor VALUES
	(1, 'DR001', 'Prof. Dr.', 1, 1, 1),
	(2, 'DR002', 'Doc. Dr.', 2, 2, 2),
	(3, 'DR003', 'Uzman Dr.', 3, 3, 3);


--
-- Data for Name: doktor_odasi; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.doktor_odasi VALUES
	(1),
	(2),
	(3),
	(10);


--
-- Data for Name: hasta; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.hasta VALUES
	(4, 'O+', 'SGK'),
	(5, 'AB-', 'Ozel Sigorta');


--
-- Data for Name: hasta_odasi; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.hasta_odasi VALUES
	(7, 'Yoğun Bakım', 0),
	(6, 'Çift Kişilik', 1),
	(5, 'Tek Kişilik', 0),
	(4, 'Çift Kişilik', 0);


--
-- Data for Name: hemsire; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.hemsire VALUES
	(6, 'HM001', 1, 8),
	(7, 'HM002', 2, 9);


--
-- Data for Name: hemsire_odasi; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.hemsire_odasi VALUES
	(8),
	(9);


--
-- Data for Name: ilac; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.ilac VALUES
	(5, 'ILC05', 'Ibuprofen', 150),
	(1, 'ILC01', 'Amlodipin', 70),
	(2, 'ILC02', 'Parasetamol', 190),
	(3, 'ILC03', 'Betahistin', 60),
	(4, 'ILC04', 'Metoprolol', 100);


--
-- Data for Name: islem_log; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.islem_log VALUES
	(1, 'randevu', 'INSERT', 1, '2026-12-12 21:49:13.212819'),
	(2, 'randevu', 'INSERT', 2, '2026-12-12 21:49:13.212819'),
	(3, 'randevu', 'INSERT', 3, '2026-12-12 21:49:13.212819'),
	(4, 'randevu', 'INSERT', 4, '2026-12-12 21:49:13.212819'),
	(5, 'randevu', 'INSERT', 5, '2026-12-12 21:49:13.212819'),
	(6, 'randevu', 'INSERT', 6, '2026-12-12 21:49:13.212819'),
	(7, 'randevu', 'UPDATE', 1, '2026-12-12 21:49:13.212819'),
	(8, 'randevu', 'UPDATE', 2, '2026-12-12 21:49:13.212819'),
	(9, 'randevu', 'UPDATE', 3, '2026-12-12 21:49:13.212819'),
	(11, 'randevu', 'UPDATE', 1, '2026-12-13 14:45:49.638333'),
	(12, 'randevu', 'UPDATE', 6, '2026-12-13 14:45:51.59024'),
	(13, 'randevu', 'UPDATE', 6, '2026-12-13 14:46:09.591517'),
	(14, 'randevu', 'INSERT', 8, '2026-12-13 15:18:01.537867'),
	(15, 'randevu', 'INSERT', 9, '2026-12-13 16:37:41.220488'),
	(16, 'randevu', 'UPDATE', 4, '2026-12-13 16:37:55.657772'),
	(17, 'randevu', 'UPDATE', 8, '2026-12-13 16:38:01.636188'),
	(18, 'randevu', 'UPDATE', 9, '2026-12-13 16:38:05.861335'),
	(21, 'randevu', 'UPDATE', 6, '2026-12-13 16:38:55.602266'),
	(22, 'randevu', 'UPDATE', 4, '2026-12-13 16:39:03.734993'),
	(23, 'randevu', 'UPDATE', 8, '2026-12-13 16:39:08.273741'),
	(24, 'randevu', 'UPDATE', 9, '2026-12-13 16:39:12.295312'),
	(25, 'randevu', 'UPDATE', 5, '2026-12-13 16:39:17.119882'),
	(26, 'randevu', 'DELETE', 9, '2026-12-13 16:43:10.82653'),
	(27, 'randevu', 'DELETE', 8, '2026-12-13 16:43:14.336116'),
	(28, 'randevu', 'DELETE', 6, '2026-12-13 16:43:16.931415'),
	(29, 'randevu', 'DELETE', 5, '2026-12-13 16:43:19.503636'),
	(30, 'randevu', 'DELETE', 4, '2026-12-13 16:43:22.32991'),
	(31, 'randevu', 'DELETE', 3, '2026-12-13 16:45:16.502782');


--
-- Data for Name: kisi; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.kisi VALUES
	(1, '00000000001', 'Ahmet', 'Yilmaz', 'E', '05000000001', true, false, false, false),
	(2, '00000000002', 'Ayse', 'Demir', 'K', '05000000002', true, false, false, false),
	(4, '00000000004', 'Fatma', 'Celik', 'K', '05000000004', false, true, false, false),
	(5, '00000000005', 'Ali', 'Sahin', 'E', '05000000005', false, true, false, false),
	(6, '00000000006', 'Zeynep', 'Aydin', 'K', '05000000006', false, false, true, false),
	(7, '00000000007', 'Emre', 'Arslan', 'E', '05000000007', false, false, true, false),
	(8, '00000000008', 'Elif', 'Yildiz', 'K', '05000000008', false, false, false, true),
	(9, '00000000009', 'Burak', 'Koc', 'E', '05000000009', false, false, false, true),
	(10, '00000000010', 'Murat', 'Dogan', 'E', '05000000010', false, false, false, false),
	(3, '00000000003', 'Mehmet', 'Kaya', 'E', '05000000003', true, false, false, false);


--
-- Data for Name: muayene; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.muayene VALUES
	(1, 1, '2026-12-10', 'Yuksek tansiyon ve carpinti.'),
	(2, 2, '2026-12-10', 'Bas agrisi ve bas donmesi.');


--
-- Data for Name: muayene_katilim; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.muayene_katilim VALUES
	(1, 1, 1, 'gozlemci'),
	(3, 2, 2, 'gozlemci');


--
-- Data for Name: muayene_teshis; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.muayene_teshis VALUES
	(1, 1),
	(2, 2),
	(2, 4);


--
-- Data for Name: oda; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.oda VALUES
	(1, 1, 1, 'doktor'),
	(2, 2, 1, 'doktor'),
	(3, 3, 1, 'doktor'),
	(4, 1, 2, 'hasta'),
	(5, 2, 1, 'hasta'),
	(6, 3, 2, 'hasta'),
	(7, 5, 4, 'hasta'),
	(8, 1, 3, 'hemsire'),
	(9, 2, 3, 'hemsire'),
	(10, 1, 1, 'doktor');


--
-- Data for Name: randevu; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.randevu VALUES
	(2, 5, 2, '2026-12-10 09:30:00', 'tamamlandi'),
	(1, 4, 1, '2026-12-10 09:00:00', 'tamamlandi');


--
-- Data for Name: recete; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.recete VALUES
	(1, 1, '2026-12-10'),
	(2, 2, '2026-12-10');


--
-- Data for Name: recete_ilac; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.recete_ilac VALUES
	(1, 1, '5 mg', 30),
	(1, 4, '25 mg', 20),
	(2, 2, '500 mg', 10),
	(2, 3, '16 mg', 20);


--
-- Data for Name: staj_programi; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.staj_programi VALUES
	(1, 8, 1, 1, '2026-12-01', '2026-12-12'),
	(2, 9, 2, 2, '2026-12-01', '2026-12-12'),
	(3, 8, 3, 3, '2026-11-01', '2026-11-30');


--
-- Data for Name: stajyer; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.stajyer VALUES
	(8, 4, 'Sakarya Universitesi'),
	(9, 5, 'Istanbul Universitesi');


--
-- Data for Name: teshis; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.teshis VALUES
	(1, 'TSH01', 'Hipertansiyon', 'Kan basincinin normalden yuksek olmasi.'),
	(2, 'TSH02', 'Migren', 'Tekrarlayan siddetli bas agrisi.'),
	(3, 'TSH03', 'Aritmi', 'Kalp ritminin duzensiz olmasi.'),
	(4, 'TSH04', 'Vertigo', 'Bas donmesi ve denge kaybi.'),
	(5, 'TSH05', 'Anemi', 'Hemoglobin duzeyinin dusuk olmasi.');


--
-- Data for Name: uzmanlik; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.uzmanlik VALUES
	(1, 'UZM01', 'Kardiyoloji'),
	(2, 'UZM02', 'Noroloji'),
	(3, 'UZM03', 'Ortopedi ve Travmatoloji'),
	(4, 'UZM04', 'Ic Hastaliklari'),
	(5, 'UZM05', 'Acil Tip');


--
-- Data for Name: yatis; Type: TABLE DATA; Schema: public; Owner: postgres
--

INSERT INTO public.yatis VALUES
	(3, 5, 6, '2026-12-12', NULL),
	(2, 4, 5, '2026-12-11', '2026-12-12');


--
-- Name: bolum_bolum_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.bolum_bolum_id_seq', 5, true);


--
-- Name: degerlendirme_degerlendirme_no_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.degerlendirme_degerlendirme_no_seq', 3, true);


--
-- Name: ilac_ilac_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.ilac_ilac_id_seq', 7, true);


--
-- Name: islem_log_log_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.islem_log_log_id_seq', 32, true);


--
-- Name: kisi_kisi_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.kisi_kisi_id_seq', 25, true);


--
-- Name: muayene_katilim_katilim_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.muayene_katilim_katilim_id_seq', 4, true);


--
-- Name: muayene_muayene_no_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.muayene_muayene_no_seq', 3, true);


--
-- Name: oda_oda_no_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.oda_oda_no_seq', 10, true);


--
-- Name: randevu_randevu_no_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.randevu_randevu_no_seq', 9, true);


--
-- Name: recete_recete_no_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.recete_recete_no_seq', 3, true);


--
-- Name: staj_programi_staj_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.staj_programi_staj_id_seq', 3, true);


--
-- Name: teshis_teshis_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.teshis_teshis_id_seq', 5, true);


--
-- Name: uzmanlik_uzmanlik_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.uzmanlik_uzmanlik_id_seq', 5, true);


--
-- Name: yatis_yatis_id_seq; Type: SEQUENCE SET; Schema: public; Owner: postgres
--

SELECT pg_catalog.setval('public.yatis_yatis_id_seq', 5, true);


--
-- Name: bolum bolumKodUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.bolum
    ADD CONSTRAINT "bolumKodUnique" UNIQUE (bolum_kodu);


--
-- Name: bolum bolumPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.bolum
    ADD CONSTRAINT "bolumPK" PRIMARY KEY (bolum_id);


--
-- Name: degerlendirme degerlendirmePK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.degerlendirme
    ADD CONSTRAINT "degerlendirmePK" PRIMARY KEY (degerlendirme_no);


--
-- Name: degerlendirme degerlendirmeStajUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.degerlendirme
    ADD CONSTRAINT "degerlendirmeStajUnique" UNIQUE (staj_id);


--
-- Name: doktor doktorKisiBolumUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor
    ADD CONSTRAINT "doktorKisiBolumUnique" UNIQUE (kisi_id, bolum_id);


--
-- Name: doktor doktorOdaUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor
    ADD CONSTRAINT "doktorOdaUnique" UNIQUE (oda_no);


--
-- Name: doktor_odasi doktorOdasiPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor_odasi
    ADD CONSTRAINT "doktorOdasiPK" PRIMARY KEY (oda_no);


--
-- Name: doktor doktorPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor
    ADD CONSTRAINT "doktorPK" PRIMARY KEY (kisi_id);


--
-- Name: doktor doktorSicilUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor
    ADD CONSTRAINT "doktorSicilUnique" UNIQUE (sicil_no);


--
-- Name: hasta_odasi hastaOdasiPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hasta_odasi
    ADD CONSTRAINT "hastaOdasiPK" PRIMARY KEY (oda_no);


--
-- Name: hasta hastaPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hasta
    ADD CONSTRAINT "hastaPK" PRIMARY KEY (kisi_id);


--
-- Name: hemsire_odasi hemsireOdasiPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hemsire_odasi
    ADD CONSTRAINT "hemsireOdasiPK" PRIMARY KEY (oda_no);


--
-- Name: hemsire hemsirePK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hemsire
    ADD CONSTRAINT "hemsirePK" PRIMARY KEY (kisi_id);


--
-- Name: hemsire hemsireSicilUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hemsire
    ADD CONSTRAINT "hemsireSicilUnique" UNIQUE (sicil_no);


--
-- Name: ilac ilacKodUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.ilac
    ADD CONSTRAINT "ilacKodUnique" UNIQUE (ilac_kodu);


--
-- Name: ilac ilacPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.ilac
    ADD CONSTRAINT "ilacPK" PRIMARY KEY (ilac_id);


--
-- Name: islem_log islemLogPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.islem_log
    ADD CONSTRAINT "islemLogPK" PRIMARY KEY (log_id);


--
-- Name: kisi kisiPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.kisi
    ADD CONSTRAINT "kisiPK" PRIMARY KEY (kisi_id);


--
-- Name: kisi kisiTcUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.kisi
    ADD CONSTRAINT "kisiTcUnique" UNIQUE (tc_no);


--
-- Name: muayene_katilim muayeneKatilimPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene_katilim
    ADD CONSTRAINT "muayeneKatilimPK" PRIMARY KEY (katilim_id);


--
-- Name: muayene_katilim muayeneKatilimUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene_katilim
    ADD CONSTRAINT "muayeneKatilimUnique" UNIQUE (staj_id, muayene_no);


--
-- Name: muayene muayenePK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene
    ADD CONSTRAINT "muayenePK" PRIMARY KEY (muayene_no);


--
-- Name: muayene muayeneRandevuUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene
    ADD CONSTRAINT "muayeneRandevuUnique" UNIQUE (randevu_no);


--
-- Name: muayene_teshis muayeneTeshisPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene_teshis
    ADD CONSTRAINT "muayeneTeshisPK" PRIMARY KEY (muayene_no, teshis_id);


--
-- Name: oda odaPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.oda
    ADD CONSTRAINT "odaPK" PRIMARY KEY (oda_no);


--
-- Name: randevu randevuPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.randevu
    ADD CONSTRAINT "randevuPK" PRIMARY KEY (randevu_no);


--
-- Name: recete_ilac receteIlacPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.recete_ilac
    ADD CONSTRAINT "receteIlacPK" PRIMARY KEY (recete_no, ilac_id);


--
-- Name: recete receteMuayeneUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.recete
    ADD CONSTRAINT "receteMuayeneUnique" UNIQUE (muayene_no);


--
-- Name: recete recetePK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.recete
    ADD CONSTRAINT "recetePK" PRIMARY KEY (recete_no);


--
-- Name: staj_programi stajProgramiPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.staj_programi
    ADD CONSTRAINT "stajProgramiPK" PRIMARY KEY (staj_id);


--
-- Name: stajyer stajyerPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.stajyer
    ADD CONSTRAINT "stajyerPK" PRIMARY KEY (kisi_id);


--
-- Name: teshis teshisKodUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.teshis
    ADD CONSTRAINT "teshisKodUnique" UNIQUE (teshis_kodu);


--
-- Name: teshis teshisPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.teshis
    ADD CONSTRAINT "teshisPK" PRIMARY KEY (teshis_id);


--
-- Name: uzmanlik uzmanlikKodUnique; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.uzmanlik
    ADD CONSTRAINT "uzmanlikKodUnique" UNIQUE (uzmanlik_kodu);


--
-- Name: uzmanlik uzmanlikPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.uzmanlik
    ADD CONSTRAINT "uzmanlikPK" PRIMARY KEY (uzmanlik_id);


--
-- Name: yatis yatisPK; Type: CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.yatis
    ADD CONSTRAINT "yatisPK" PRIMARY KEY (yatis_id);


--
-- Name: randevuCakismaIndex; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "randevuCakismaIndex" ON public.randevu USING btree (doktor_id, tarih_saat) WHERE ((durum)::text <> 'iptal'::text);


--
-- Name: randevuDoktorSaatIndex; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "randevuDoktorSaatIndex" ON public.randevu USING btree (doktor_id, tarih_saat) WHERE ((durum)::text <> 'iptal'::text);


--
-- Name: yatisAktifIndex; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "yatisAktifIndex" ON public.yatis USING btree (hasta_id) WHERE (cikis_tarihi IS NULL);


--
-- Name: yatisHastaIndex; Type: INDEX; Schema: public; Owner: postgres
--

CREATE UNIQUE INDEX "yatisHastaIndex" ON public.yatis USING btree (hasta_id) WHERE (cikis_tarihi IS NULL);


--
-- Name: recete_ilac ilacStokTrigger; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER "ilacStokTrigger" BEFORE INSERT ON public.recete_ilac FOR EACH ROW EXECUTE FUNCTION public."ilacStokGuncelle"();


--
-- Name: muayene_katilim katilimTrigger; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER "katilimTrigger" BEFORE INSERT ON public.muayene_katilim FOR EACH ROW EXECUTE FUNCTION public."katilimKontrol"();


--
-- Name: muayene muayeneTrigger; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER "muayeneTrigger" BEFORE INSERT ON public.muayene FOR EACH ROW EXECUTE FUNCTION public."muayeneKontrol"();


--
-- Name: randevu randevuCakismaTrigger; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER "randevuCakismaTrigger" BEFORE INSERT OR UPDATE ON public.randevu FOR EACH ROW EXECUTE FUNCTION public."randevuCakismaKontrol"();


--
-- Name: randevu randevuLogTrigger; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER "randevuLogTrigger" AFTER INSERT OR DELETE OR UPDATE ON public.randevu FOR EACH ROW EXECUTE FUNCTION public."randevuLogYaz"();


--
-- Name: yatis yatisTrigger; Type: TRIGGER; Schema: public; Owner: postgres
--

CREATE TRIGGER "yatisTrigger" BEFORE INSERT OR UPDATE ON public.yatis FOR EACH ROW EXECUTE FUNCTION public."yatisDoluYatakGuncelle"();


--
-- Name: degerlendirme degerlendirmeStajFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.degerlendirme
    ADD CONSTRAINT "degerlendirmeStajFK" FOREIGN KEY (staj_id) REFERENCES public.staj_programi(staj_id);


--
-- Name: doktor doktorBolumFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor
    ADD CONSTRAINT "doktorBolumFK" FOREIGN KEY (bolum_id) REFERENCES public.bolum(bolum_id);


--
-- Name: doktor doktorKisiFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor
    ADD CONSTRAINT "doktorKisiFK" FOREIGN KEY (kisi_id) REFERENCES public.kisi(kisi_id) ON UPDATE CASCADE ON DELETE CASCADE;


--
-- Name: doktor doktorOdaFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor
    ADD CONSTRAINT "doktorOdaFK" FOREIGN KEY (oda_no) REFERENCES public.doktor_odasi(oda_no);


--
-- Name: doktor_odasi doktorOdasiOdaFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor_odasi
    ADD CONSTRAINT "doktorOdasiOdaFK" FOREIGN KEY (oda_no) REFERENCES public.oda(oda_no) ON UPDATE CASCADE ON DELETE CASCADE;


--
-- Name: doktor doktorUzmanlikFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.doktor
    ADD CONSTRAINT "doktorUzmanlikFK" FOREIGN KEY (uzmanlik_id) REFERENCES public.uzmanlik(uzmanlik_id);


--
-- Name: hasta hastaKisiFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hasta
    ADD CONSTRAINT "hastaKisiFK" FOREIGN KEY (kisi_id) REFERENCES public.kisi(kisi_id) ON UPDATE CASCADE ON DELETE CASCADE;


--
-- Name: hasta_odasi hastaOdasiOdaFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hasta_odasi
    ADD CONSTRAINT "hastaOdasiOdaFK" FOREIGN KEY (oda_no) REFERENCES public.oda(oda_no) ON UPDATE CASCADE ON DELETE CASCADE;


--
-- Name: hemsire hemsireBolumFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hemsire
    ADD CONSTRAINT "hemsireBolumFK" FOREIGN KEY (bolum_id) REFERENCES public.bolum(bolum_id);


--
-- Name: hemsire hemsireKisiFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hemsire
    ADD CONSTRAINT "hemsireKisiFK" FOREIGN KEY (kisi_id) REFERENCES public.kisi(kisi_id) ON UPDATE CASCADE ON DELETE CASCADE;


--
-- Name: hemsire hemsireOdaFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hemsire
    ADD CONSTRAINT "hemsireOdaFK" FOREIGN KEY (oda_no) REFERENCES public.hemsire_odasi(oda_no);


--
-- Name: hemsire_odasi hemsireOdasiOdaFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.hemsire_odasi
    ADD CONSTRAINT "hemsireOdasiOdaFK" FOREIGN KEY (oda_no) REFERENCES public.oda(oda_no) ON UPDATE CASCADE ON DELETE CASCADE;


--
-- Name: muayene_katilim muayeneKatilimMuayeneFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene_katilim
    ADD CONSTRAINT "muayeneKatilimMuayeneFK" FOREIGN KEY (muayene_no) REFERENCES public.muayene(muayene_no);


--
-- Name: muayene_katilim muayeneKatilimStajFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene_katilim
    ADD CONSTRAINT "muayeneKatilimStajFK" FOREIGN KEY (staj_id) REFERENCES public.staj_programi(staj_id);


--
-- Name: muayene muayeneRandevuFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene
    ADD CONSTRAINT "muayeneRandevuFK" FOREIGN KEY (randevu_no) REFERENCES public.randevu(randevu_no);


--
-- Name: muayene_teshis muayeneTeshisMuayeneFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene_teshis
    ADD CONSTRAINT "muayeneTeshisMuayeneFK" FOREIGN KEY (muayene_no) REFERENCES public.muayene(muayene_no);


--
-- Name: muayene_teshis muayeneTeshisTeshisFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.muayene_teshis
    ADD CONSTRAINT "muayeneTeshisTeshisFK" FOREIGN KEY (teshis_id) REFERENCES public.teshis(teshis_id);


--
-- Name: oda odaBolumFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.oda
    ADD CONSTRAINT "odaBolumFK" FOREIGN KEY (bolum_id) REFERENCES public.bolum(bolum_id);


--
-- Name: randevu randevuDoktorFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.randevu
    ADD CONSTRAINT "randevuDoktorFK" FOREIGN KEY (doktor_id) REFERENCES public.doktor(kisi_id);


--
-- Name: randevu randevuHastaFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.randevu
    ADD CONSTRAINT "randevuHastaFK" FOREIGN KEY (hasta_id) REFERENCES public.hasta(kisi_id);


--
-- Name: recete_ilac receteIlacIlacFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.recete_ilac
    ADD CONSTRAINT "receteIlacIlacFK" FOREIGN KEY (ilac_id) REFERENCES public.ilac(ilac_id);


--
-- Name: recete_ilac receteIlacReceteFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.recete_ilac
    ADD CONSTRAINT "receteIlacReceteFK" FOREIGN KEY (recete_no) REFERENCES public.recete(recete_no);


--
-- Name: recete receteMuayeneFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.recete
    ADD CONSTRAINT "receteMuayeneFK" FOREIGN KEY (muayene_no) REFERENCES public.muayene(muayene_no);


--
-- Name: staj_programi stajProgramiBolumFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.staj_programi
    ADD CONSTRAINT "stajProgramiBolumFK" FOREIGN KEY (bolum_id) REFERENCES public.bolum(bolum_id);


--
-- Name: staj_programi stajProgramiDoktorFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.staj_programi
    ADD CONSTRAINT "stajProgramiDoktorFK" FOREIGN KEY (doktor_id, bolum_id) REFERENCES public.doktor(kisi_id, bolum_id);


--
-- Name: staj_programi stajProgramiOgrenciFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.staj_programi
    ADD CONSTRAINT "stajProgramiOgrenciFK" FOREIGN KEY (ogrenci_id) REFERENCES public.stajyer(kisi_id);


--
-- Name: stajyer stajyerKisiFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.stajyer
    ADD CONSTRAINT "stajyerKisiFK" FOREIGN KEY (kisi_id) REFERENCES public.kisi(kisi_id) ON UPDATE CASCADE ON DELETE CASCADE;


--
-- Name: yatis yatisHastaFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.yatis
    ADD CONSTRAINT "yatisHastaFK" FOREIGN KEY (hasta_id) REFERENCES public.hasta(kisi_id);


--
-- Name: yatis yatisOdaFK; Type: FK CONSTRAINT; Schema: public; Owner: postgres
--

ALTER TABLE ONLY public.yatis
    ADD CONSTRAINT "yatisOdaFK" FOREIGN KEY (oda_no) REFERENCES public.hasta_odasi(oda_no);


--
-- PostgreSQL database dump complete
--

\unrestrict 5bhavoOuafW3armNikiqKA3646dp1gfFAbj9oKeulv7QjcOJvBAyQ7tS8bmsZVo

