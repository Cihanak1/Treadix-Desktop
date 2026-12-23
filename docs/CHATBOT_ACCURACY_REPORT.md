# Treadix AI Asistan — 15 Soruluk Gerçek Ollama (`qwen3.5:4b`) Doğruluk ve Performans Raporu

- **Test Tarihi:** 23.12.2026 21:19
- **Model:** `qwen3.5:4b` (Yerel Ollama, `http://localhost:11434`, çevrimdışı)
- **Deterministik Referans Veriler:** Bugünkü Satış = `30.692,16 TL`, 30 Günlük Satış = `56.684,16 TL`, 30 Günlük Alış = `85.740,00 TL`, Brüt Kâr = `10.316,80 TL`, Toplam Alacak = `19.050,00 TL`, Toplam Stok = `184` adet.

| # | Kategori | Soru | Süre (sn) | Doğruluk | Yanıt Özeti |
|---:|---|---|---:|---|---|
| 1 | Kritik Stok | Kritik stok seviyesindeki ürünler hangileri? Kısa yaz. | 12,82 | PASS | ### Gerçek Veriler *   **BRD-2254517-T005** (BRIDGESTONE 225/45R17): Mevcut 3 adet, Min 6. *   **CON-2055516-TS870** (CONTINENTAL 205/55R16)... |
| 2 | Günlük Satış | Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz. | 4,65 | PASS | **Gerçek Veriler:** *   **Bugünkü Onaylı Satış Toplamı:** 30.692,16 TL *   **Özet:** Bugün 6 farklı ürün satıldı. Kritik stok uyarısı olan B... |
| 3 | Aylık Satış | Son 30 günlük satış toplamı ne kadar? Kısa yaz. | 1,78 | PASS | **Gerçek Veriler:** Son 30 gün satış toplamı **56.684,16 TL**.  **Yorum / Öneri:** Bu rakam, bu ayın (Aralık 2026) toplam cironuzla eşleşiyo... |
| 4 | Brüt Kâr | Bu ayki (son 30 gün) brüt kâr ne kadar? Kısa yaz. | 1,94 | PASS | **Gerçek Veriler:** Son 30 günün brüt kârı **10.316,80 TL**.  **Yorum / Öneri:** Kâr oranınız (%27,9) oldukça sağlıklı. Ancak alış tutarının... |
| 5 | Müşteri Borcu | Hangi müşterilerin borcu var? Kısa listele. | 2,41 | PASS | **Gerçek Veriler:** *   **Akalın Otomotiv & Filo A.Ş.:** Bakiye 14.850,00 TL (Toplam Satış: 25.992,00 TL) *   **Güneş Perakende Lastik Servi... |
| 6 | Toplam Alacak | Toplam müşteri alacakları ne kadar? Kısa yaz. | 1,52 | PASS | **Gerçek Veriler:** Toplam Müşteri Alacakları: 19.050,00 TL  **Yorum / Öneri:** Bu tutarın yaklaşık %38'i (7.425 TL) borçlu müşterilerden ol... |
| 7 | Depo Durumu | Depoların stok durumları nasıl? Kısa listele. | 2,13 | PASS | **Gerçek Veriler:** *   **Merkez Depo:** 149 adet *   **Mersin Lojistik:** 20 adet *   **Adana Şube Depo:** 15 adet *   **Toplam Stok:** 184... |
| 8 | Ebat Sorgusu 1 | 205/55R16 ebadı stokta bulunuyor mu? Hangi markalar var? | 3,62 | PASS | **Gerçek Veriler:** Evet, **205/55R16** ebatında 3 farklı ürün stokta bulunmaktadır. Mevcut marka ve stok durumu şöyledir:  *   **CONTINENTA... |
| 9 | Ebat Sorgusu 2 | 225/45R17 ebadı stokta kaç adet var? Kısa yaz. | 1,33 | PASS | **Gerçek Veriler:** *   **Stok Adedi:** 3 adet (Ürün: BRD-2254517-T005)  **Yorum / Öneri:** Bu ebat için minimum stok seviyesi 6'dır. Mevcut... |
| 10 | Halüsinasyon Testi | 315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de. | 1,42 | PASS | **Gerçek Veriler:** *   **315/80R22.5** ebatında stok bulunmamaktadır. Sistemde bu kriterde kayıt yoktur.  **Yorum / Öneri:** Bu ebat şu an ... |
| 11 | En Çok Satan | En çok satılan lastik ebatları hangileri? Kısa yaz. | 2,21 | PASS | **Gerçek Veriler:** Son 7 günde en çok satanlar şunlardır: *   **205/55R16:** 12 adet (45.912,00 TL) *   **195/65R15:** 4 adet (10.772,16 TL... |
| 12 | Aylık Alış | Son 30 günlük alış toplamı ne kadar? Kısa yaz. | 1,87 | PASS | **Gerçek Veriler:** Son 30 gün alış toplamı: **85.740,00 TL**.  **Yorum / Öneri:** Alışlarınız satışlara göre (%152) daha yüksek. Bu durum s... |
| 13 | Kullanım: Satış | Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat. | 3,44 | PASS | Satış işlemleri için sol menüden "Operasyon ve Finans -> Satış İşlemleri" sekmesine gidip "Yeni Satış"a tıklayarak müşteri, depo ve ürün bil... |
| 14 | Kullanım: Transfer | Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat. | 1,52 | PASS | **Gerçek Veriler:** Stok transferi için 'Stok ve Ürün -> Depo ve Transfer' ekranına girip 'Yeni Transfer' butonuna tıklayın; kaynak depodaki... |
| 15 | Kullanım: Yedekleme | Şifreli yedekleme nasıl alınır? 2 cümleyle anlat. | 2,37 | PASS | **Gerçek Veriler:** Yedekleme işlemi için 'Sistem -> Kullanıcı & Güvenlik -> Şifreli Yedekleme (.treadixbak)' sekmesine gidin, isteğe bağlı ... |

## Özet Metrikler
- **Doğruluk Skoru:** `15 / 15` (%100,0)
- **Ortalama Yanıt Süresi:** `3,00 sn`
- **En Hızlı / En Yavaş:** `1,33 sn` / `12,82 sn`
