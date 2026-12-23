# Treadix AI Asistan — 15 Soruluk Gerçek Ollama (`qwen3.5:4b`) Doğruluk ve Performans Raporu

- **Test Tarihi:** 23.12.2026 20:39
- **Model:** `qwen3.5:4b` (Yerel Ollama, `http://localhost:11434`, çevrimdışı)
- **Deterministik Referans Veriler:** Bugünkü Satış = `30.692,16 TL`, 30 Günlük Satış = `56.684,16 TL`, 30 Günlük Alış = `85.740,00 TL`, Brüt Kâr = `10.316,80 TL`, Toplam Alacak = `19.050,00 TL`, Toplam Stok = `184` adet.

| # | Kategori | Soru | Süre (sn) | Doğruluk | Yanıt Özeti |
|---:|---|---|---:|---|---|
| 1 | Kritik Stok | Kritik stok seviyesindeki ürünler hangileri? Kısa yaz. | 5,52 | PASS | ### Gerçek Veriler Sistemde kritik stok uyarısı olan 2 ürün bulunmaktadır: *   **BRD-2254517-T005** (Bridgestone): Mevcut 3 adet, Minimum 6.... |
| 2 | Günlük Satış | Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz. | 2,45 | PASS | **Gerçek Veriler:** *   **Bugünkü Onaylı Satış Toplamı:** 30.692,16 TL *   **Özet:** Bugün toplamda 30.692,16 TL ciro sağlandı. Kritik stokt... |
| 3 | Aylık Satış | Son 30 günlük satış toplamı ne kadar? Kısa yaz. | 3,96 | PASS | **Gerçek Veriler:** Son 30 gün satış toplamı: **56.684,16 TL**.  **Yorum / Öneri:** Bu ciro, son 30 günlük alış tutarına (85.740,00 TL) göre... |
| 4 | Brüt Kâr | Bu ayki (son 30 gün) brüt kâr ne kadar? Kısa yaz. | 2,05 | PASS | **Gerçek Veriler:** Son 30 günlük brüt kâr **10.316,80 TL**.  **Yorum / Öneri:** Brüt marjınız %27,9 seviyesinde. Alış maliyetlerinin (85.74... |
| 5 | Müşteri Borcu | Hangi müşterilerin borcu var? Kısa listele. | 1,72 | PASS | ### Gerçek Veriler **Borçlu Müşteriler:** *   **Akalın Otomotiv & Filo A.Ş.:** 14.850,00 TL *   **Güneş Perakende Lastik Servisi:** 4.200,00... |
| 6 | Toplam Alacak | Toplam müşteri alacakları ne kadar? Kısa yaz. | 1,82 | PASS | **Gerçek Veriler:** Toplam Müşteri Alacakları: **19.050,00 TL**  **Yorum / Öneri:** Bu tutar borçlu müşterilerin toplam bakiyesidir. Özellik... |
| 7 | Depo Durumu | Depoların stok durumları nasıl? Kısa listele. | 2,31 | PASS | **Gerçek Veriler:** *   **Merkez Depo:** 149 adet *   **Mersin Lojistik:** 20 adet *   **Adana Şube Depo:** 15 adet *   *Toplam:* 184 adet (... |
| 8 | Ebat Sorgusu 1 | 205/55R16 ebadı stokta bulunuyor mu? Hangi markalar var? | 3,82 | PASS | **Gerçek Veriler:** Evet, **205/55R16** ebatında 3 farklı marka ve toplamda 63 adet stokta mevcuttur. *   **Continental:** TS870 (Kış) - Sto... |
| 9 | Ebat Sorgusu 2 | 225/45R17 ebadı stokta kaç adet var? Kısa yaz. | 1,70 | PASS | **Gerçek Veriler:** Stokta **3 adet** BRD-2254517-T005 (BRIDGESTONE 225/45R17 94Y) bulunmaktadır.  **Yorum / Öneri:** Bu stok seviyesi kriti... |
| 10 | Halüsinasyon Testi | 315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de. | 1,76 | PASS | **Gerçek Veriler:** Sistemde "315/80R22.5" ebatında kayıt bulunmamaktadır. Mevcut stokta bu ürün yer almıyor.  **Yorum / Öneri:** Bu ebat, s... |
| 11 | En Çok Satan | En çok satılan lastik ebatları hangileri? Kısa yaz. | 2,13 | PASS | **Gerçek Veriler:** Son 7 gün en çok satanlar: *   **205/55R16:** 12 adet (45.912 TL) *   **195/65R15:** 4 adet (10.772,16 TL)  **Yorum / Ön... |
| 12 | Aylık Alış | Son 30 günlük alış toplamı ne kadar? Kısa yaz. | 1,71 | PASS | **Gerçek Veriler:** Son 30 gün alış toplamı **85.740,00 TL**'dir.  **Yorum / Öneri:** Bu miktar, aynı dönemdeki satışların (56.684,16 TL) üz... |
| 13 | Kullanım: Satış | Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat. | 2,18 | PASS | **Gerçek Veriler:** Satış işlemleri Sol menüden "Operasyon ve Finans -> Satış İşlemleri" sekmesinden başlar; burada müşteri ve depo seçilir,... |
| 14 | Kullanım: Transfer | Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat. | 2,08 | PASS | **Gerçek Veriler:** Stok transferi için 'Stok ve Ürün -> Depo ve Transfer' ekranına girip 'Yeni Transfer' butonuna basarak kaynak, hedef dep... |
| 15 | Kullanım: Yedekleme | Şifreli yedekleme nasıl alınır? 2 cümleyle anlat. | 2,61 | PASS | **Gerçek Veriler:** Sistem menüsünden 'Kullanıcı & Güvenlik -> Şifreli Yedekleme (.treadixbak)' sekmesine gidin, istediğiniz AES-256-GCM par... |

## Özet Metrikler
- **Doğruluk Skoru:** `15 / 15` (%100,0)
- **Ortalama Yanıt Süresi:** `2,52 sn`
- **En Hızlı / En Yavaş:** `1,70 sn` / `5,52 sn`
