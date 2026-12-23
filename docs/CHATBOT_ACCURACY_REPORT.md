# Treadix AI Asistan — 15 Soruluk Gerçek Ollama (`qwen3.5:4b`) Doğruluk ve Performans Raporu

- **Test Tarihi:** 23.12.2026 22:16
- **Model:** `qwen3.5:4b` (Yerel Ollama, `http://localhost:11434`, çevrimdışı)
- **Deterministik Referans Veriler:** Bugünkü Satış = `315.083,19 TL`, 30 Günlük Satış = `2.665.999,71 TL`, 30 Günlük Alış = `1.502.503,39 TL`, Brüt Kâr = `445.808,60 TL`, Toplam Alacak = `1.798.162,17 TL`, Toplam Stok = `10509` adet.

| # | Kategori | Soru | Süre (sn) | Doğruluk | Yanıt Özeti |
|---:|---|---|---:|---|---|
| 1 | Kritik Stok | Kritik stok seviyesindeki ürünlerden birkaçını listele. Kısa yaz. | 8,72 | PASS | **Gerçek Veriler:** *   **LAS-2155517-05:** 1 adet (Min: 6) *   **LAS-2255518-08:** 1 adet (Min: 12) *   **LAS-2355518-09:** 1 adet (Min: 10... |
| 2 | Günlük Satış | Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz. | 4,33 | PASS | **Gerçek Veriler:** *   **Bugünkü Onaylı Satış Toplamı:** 315.083,19 TL  **Yorum / Öneri:** Bugün satışlarınız geçen ayın ilk haftasına göre... |
| 3 | Aylık Satış | Son 30 günlük satış toplamı ne kadar? Kısa yaz. | 1,65 | PASS | **Gerçek Veriler:** Son 30 gün satış toplamı: **2.665.999,71 TL**.  **Yorum / Öneri:** Bu rakam, geçen ayki (3.181.254,70 TL) satışa göre ya... |
| 4 | Takvim Ayı Kâr | Bu takvim ayındaki brüt kâr ne kadar? Kısa yaz. | 2,03 | PASS | **Gerçek Veriler:** Bu takvim ayı (Aralık 2026) Brüt Kârı: **324.398,17 TL**.  **Yorum / Öneri:** Kâr marjininiz %25,1 seviyesinde. Geçen ay... |
| 5 | Müşteri Borcu | Borçlu müşterilerden birkaçını listele. | 3,38 | PASS | **Gerçek Veriler:** Sistemde toplam **24 borçlu müşteri** kaydı bulunmaktadır. En yüksek bakiyeye sahip olanlar şunlardır: *   Akalın Otomot... |
| 6 | Toplam Alacak | Toplam müşteri alacakları ne kadar? Kısa yaz. | 1,27 | PASS | **Gerçek Veriler:** Toplam Müşteri Alacakları: 1.798.162,17 TL  **Yorum / Öneri:** Bu tutar oldukça yüksek; borçlu müşterilerin toplam satış... |
| 7 | Depo Durumu | Depoların stok durumları nasıl? Kısa listele. | 2,89 | PASS | **Gerçek Veriler:** *   **Merkez Depo:** 4.286 adet *   **Mersin Lojistik:** 2.303 adet *   **Gaziantep Bölge Depo:** 2.039 adet *   **Adana... |
| 8 | Ebat Sorgusu 1 | 205/55R16 ebadı stokta bulunuyor mu? Kısa yaz. | 2,88 | PASS | **Gerçek Veriler:** Evet, **205/55R16** ebatında 9 farklı marka ve modelde toplamda **483 adet** stokta mevcuttur. En yüksek stokta YOKOHAMA... |
| 9 | Ebat Sorgusu 2 | 225/45R17 ebadı stokta bulunuyor mu? Kısa yaz. | 3,59 | PASS | **Gerçek Veriler:** Evet, **225/45R17** ebatında 9 farklı marka ve modelde toplamda **680 adet** stokta bulunmaktadır. En yüksek stoklu ürün... |
| 10 | Halüsinasyon Testi | 315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de. | 2,68 | PASS | **Gerçek Veriler:** *   **315/80R22.5** ebatında stok bulunmamaktadır. Sistemde bu kriterde kayıt yoktur.  **Yorum / Öneri:** Bu ebat şu an ... |
| 11 | En Çok Satan | En çok satılan lastik ebatları hangileri? Kısa yaz. | 3,71 | PASS | **Gerçek Veriler:** Son 7 gün en çok satan ebatlar şunlardır: *   **205/55R16:** 25 adet (Ciro: 100.092,17 TL) *   **235/55R18:** 24 adet (C... |
| 12 | Aylık Alış | Son 30 günlük alış toplamı ne kadar? Kısa yaz. | 1,90 | PASS | **Gerçek Veriler:** Son 30 gün Alış Toplamı: **1.502.503,39 TL**  **Yorum / Öneri:** Alış maliyetiniz geçen aydan (1.5M TL) oldukça düşüktür... |
| 13 | Kullanım: Satış | Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat. | 1,50 | PASS | Satış işlemleri için sol menüden "Operasyon ve Finans -> Satış İşlemleri" sekmesine gidip "Yeni Satış"a tıklayın, ardından müşteri/depo seçe... |
| 14 | Kullanım: Transfer | Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat. | 2,58 | PASS | **Gerçek Veriler:** Stok transferi için 'Sistem Yöneticisi' rolünde 'Stok ve Ürün -> Depo ve Transfer' ekranına girip 'Yeni Transfer' butonu... |
| 15 | Kullanım: Yedekleme | Şifreli yedekleme nasıl alınır? 2 cümleyle anlat. | 2,12 | PASS | **Gerçek Veriler:** Yedekleme işlemi için 'Sistem -> Kullanıcı & Güvenlik -> Şifreli Yedekleme (.treadixbak)' sekmesine gidin. İsteğe bağlı ... |

## Özet Metrikler
- **Doğruluk Skoru:** `15 / 15` (%100,0)
- **Ortalama Yanıt Süresi:** `3,02 sn`
- **En Hızlı / En Yavaş:** `1,27 sn` / `8,72 sn`
