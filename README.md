# Hastane ve Staj Yönetim Sistemi

## Proje Hakkında

Bu proje, BSM 211 Veritabanı Yönetim Sistemleri dersi kapsamında geliştirilmiştir. Projenin amacı, hastane işlemlerinin ve stajyer öğrencilerin staj süreçlerinin tek bir sistem üzerinden yönetilmesidir.

## Kullanılan Teknolojiler

- C#
- Windows Forms
- PostgreSQL
- Npgsql
- Visual Studio
- .NET 10

## Projenin Özellikleri

- Hasta, doktor, hemşire ve stajyer öğrenci yönetimi
- Randevu ve muayene işlemleri
- Reçete ve ilaç stok yönetimi
- Hasta yatış ve taburcu işlemleri
- Staj programı ve öğrenci değerlendirme işlemleri
- Arama, ekleme, silme ve güncelleme işlemleri
- Randevu işlem kayıtlarının tutulması

## Veritabanı

Veritabanı Database-First yaklaşımı ile tasarlanmıştır.

- 23 tablo
- 29 yabancı anahtar
- 2 özel indeks
- 4 fonksiyon
- 6 tetikleyici
- Kalıtım ilişkileri

## Veritabanı Dokümantasyonu

Veritabanı tasarımına ait ek dokümanlar `docs` klasöründe yer almaktadır.

- [İlişkisel Şema](docs/iliskisel-sema.txt)
- [İş Kuralları](docs/is-kurallari.txt)

## Varlık-Bağıntı (ER) Diyagramı

![Varlık-Bağıntı Diyagramı](docs/er-diagram.png)

## Projenin Çalıştırılması

1. Proje dosyalarını bilgisayarınıza indirin.
2. PostgreSQL üzerinde `hastane_yonetim_sistemi` adlı bir veritabanı oluşturun.
3. `hastane_yonetim_sistemi.sql` dosyasını çalıştırın.
4. `HastaneYonetimSistemi/HastaneYonetimSistemi.sln` dosyasını Visual Studio ile açın.
5. Gerekli NuGet paketlerini yükleyin.
6. Uygulamayı çalıştırarak veritabanı bağlantı bilgilerini girin.

## Ders Bilgileri

- **Üniversite:** Sakarya Üniversitesi
- **Fakülte:** Bilgisayar ve Bilişim Bilimleri Fakültesi
- **Bölüm:** Bilgisayar Mühendisliği
- **Ders:** BSM 211 – Veritabanı Yönetim Sistemleri

## Geliştiriciler

Bu proje; veritabanı tasarımı, iş kuralları, SQL kodları, C# arayüz geliştirme ve dokümantasyon aşamalarının tamamında iki geliştirici tarafından ortaklaşa hazırlanmıştır.

- [Hamid Hajhamid](https://github.com/Hamid-207)
- [Mohyeddin Hoor](https://github.com/MohyeddinHoor)
