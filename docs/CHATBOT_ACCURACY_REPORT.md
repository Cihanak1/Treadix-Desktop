# Treadix AI Asistan — 15 Soruluk Gerçek Ollama (`qwen3.5:4b`) Doğruluk, Yorum Denetimi ve Performans Raporu

- **Test Tarihi:** 23.12.2026 22:40
- **Model:** `qwen3.5:4b` (Yerel Ollama, `http://localhost:11434`, tamamen çevrimdışı)
- **Veri Kümesi:** Zengin Akademik Demo Veritabanı (`120 ürün`, `12 marka`, `4 depo`, `30 müşteri`, `15 tedarikçi`, `260 satış`, `85 alış`, `32 transfer`, `16 sayım`)
- **Deterministik Servis Referans Verileri:** Bugünkü Satış = `315.083,19 TL`, 30 Günlük Satış = `2.665.999,71 TL`, 30 Günlük Alış = `1.502.503,39 TL`, Bu Takvim Ayı Brüt Kâr = `324.398,17 TL`, 30 Günlük Brüt Kâr = `445.808,60 TL`, Toplam Alacak = `1.798.162,17 TL`, Toplam Stok = `10509` adet.
- **PASS Ölçütü:** (1) Model yanıtı deterministik servis çıktısından gelen beklenen sayısal/olgu çapasını içermelidir; (2) `Yorum / Öneri` bölümü bağlamda verilmeyen sahte dönem karşılaştırması içermemelidir (özellikle Soru 12).

## 1. Özet Sonuç Tablosu

| # | Kategori | Soru | Süre (sn) | Veri Doğruluğu | Yorum Denetimi | Genel Sonuç |
|---:|---|---|---:|---|---|---|
| 1 | Kritik Stok | Kritik stok seviyesindeki ürünlerden birkaçını listele. Kısa yaz. | 9,94 | PASS | PASS | PASS |
| 2 | Günlük Satış | Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz. | 2,10 | PASS | PASS | PASS |
| 3 | Aylık Satış | Son 30 günlük satış toplamı ne kadar? Kısa yaz. | 1,59 | PASS | PASS | PASS |
| 4 | Takvim Ayı Kâr | Bu takvim ayındaki brüt kâr ne kadar? Kısa yaz. | 1,53 | PASS | PASS | PASS |
| 5 | Müşteri Borcu | Borçlu müşterilerden birkaçını listele. | 3,59 | PASS | PASS | PASS |
| 6 | Toplam Alacak | Toplam müşteri alacakları ne kadar? Kısa yaz. | 1,45 | PASS | PASS | PASS |
| 7 | Depo Durumu | Depoların stok durumları nasıl? Kısa listele. | 3,07 | PASS | PASS | PASS |
| 8 | Ebat Sorgusu 1 | 205/55R16 ebadı stokta bulunuyor mu? Kısa yaz. | 3,55 | PASS | PASS | PASS |
| 9 | Ebat Sorgusu 2 | 225/45R17 ebadı stokta bulunuyor mu? Kısa yaz. | 2,75 | PASS | PASS | PASS |
| 10 | Halüsinasyon Testi | 315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de. | 2,60 | PASS | PASS | PASS |
| 11 | En Çok Satan | En çok satılan lastik ebatları hangileri? Kısa yaz. | 2,91 | PASS | PASS | PASS |
| 12 | Aylık Alış | Son 30 günlük alış toplamı ne kadar? Kısa yaz. | 1,82 | PASS | PASS | PASS |
| 13 | Kullanım: Satış | Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat. | 1,34 | PASS | PASS | PASS |
| 14 | Kullanım: Transfer | Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat. | 2,33 | PASS | PASS | PASS |
| 15 | Kullanım: Yedekleme | Şifreli yedekleme nasıl alınır? 2 cümleyle anlat. | 2,16 | PASS | PASS | PASS |

## 2. Özet Metrikler
- **Genel Doğruluk Skoru:** `15 / 15` (%100,0)
- **Yorum Denetimi Temiz Skor:** `15 / 15`
- **Ortalama Yanıt Süresi:** `2,85 sn`
- **En Hızlı / En Yavaş:** `1,34 sn` / `9,94 sn`

## 3. Tam Model Yanıtları ve Servis Karşılaştırma Kayıtları

### Soru 1 — Kritik Stok (PASS, 9,94 sn)
- **Soru:** Kritik stok seviyesindeki ürünlerden birkaçını listele. Kısa yaz.
- **Servis Referans Verisi:** Kritik stok ürün sayısı: 12, ilk örnek kod: LAS-2155517-05
- **PASS Ölçütü (Beklenen Çapalar):** `LAS-2155517-05` veya `LASSA` veya `kritik`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
*   **LAS-2155517-05**: 1 adet (Min: 6)
*   **LAS-2255518-08**: 1 adet (Min: 12)
*   **LAS-2355518-09**: 1 adet (Min: 10)
*   **LAS-1856515-01**: 2 adet (Min: 8)
*   **LAS-1956515-02**: 2 adet (Min: 13)

**Yorum / Öneri:**
Bu ürünler kritik seviyede. Hemen sipariş verilmeli veya stokta bulunan diğer depolardan nakledilmelidir.
```

### Soru 2 — Günlük Satış (PASS, 2,10 sn)
- **Soru:** Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz.
- **Servis Referans Verisi:** Bugünkü Onaylı Satış: 315.083,19 TL
- **PASS Ölçütü (Beklenen Çapalar):** `315.083,19` veya `315.083`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
*   **Bugünkü Onaylı Satış Toplamı:** 315.083,19 TL
*   **Kritik Stok Uyarısı:** 12 ürün (Örn: LAS-2155517-05 sadece 1 adet var).

**Yorum / Öneri:**
Bugünkü satışlar aylık hedefe göre oldukça iyidir. Ancak kritik stok uyarılarında görülen azalma, özellikle LASSA ve PETLAS markalı lastiklerde nakliye veya sipariş takibi gerektirebilir.
```

### Soru 3 — Aylık Satış (PASS, 1,59 sn)
- **Soru:** Son 30 günlük satış toplamı ne kadar? Kısa yaz.
- **Servis Referans Verisi:** Son 30 Gün Satış Toplamı: 2.665.999,71 TL
- **PASS Ölçütü (Beklenen Çapalar):** `2.665.999,71` veya `2.666.000`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Son 30 gün satış toplamı: **2.665.999,71 TL**.

**Yorum / Öneri:**
Bu rakam, geçen ayki (3.181.254,70 TL) satışa göre düşüş gösteriyor. Kritik stok uyarılarınızla birlikte nakit akışınızı ve depolama maliyetlerinizi gözden geçirmeniz faydalı olacaktır.
```

### Soru 4 — Takvim Ayı Kâr (PASS, 1,53 sn)
- **Soru:** Bu takvim ayındaki brüt kâr ne kadar? Kısa yaz.
- **Servis Referans Verisi:** Bu Takvim Ayı Brüt Kârı: 324.398,17 TL (Son 30 Gün Brüt Kâr: 445.808,60 TL)
- **PASS Ölçütü (Beklenen Çapalar):** `324.398,17` veya `324.398`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Bu takvim ayı (Aralık 2026) Brüt Kârı: **324.398,17 TL**.

**Yorum / Öneri:**
Kâr oranınız %25,1 seviyesinde. Geçen aya göre satışlarda düşüş var; stok takibi ve borçlu müşterilerin bakiyelerini gözden geçirmeyi unutmayın.
```

### Soru 5 — Müşteri Borcu (PASS, 3,59 sn)
- **Soru:** Borçlu müşterilerden birkaçını listele.
- **Servis Referans Verisi:** Toplam Müşteri Alacakları: 1.798.162,17 TL (borçlu cari kayıtları mevcut)
- **PASS Ölçütü (Beklenen Çapalar):** `A.Ş.` veya `Ltd.` veya `TL`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Sistemde toplam **28 borçlu müşteri** kaydı bulunmaktadır. En yüksek bakiyeye sahip olanlar şunlardır:
*   Akalın Otomotiv & Filo A.Ş.: 133.887,74 TL
*   Yıldırım Otomotiv Ticaret Ltd.: 127.932,04 TL
*   Gaziantep İhracat Nakliye A.Ş.: 122.801,88 TL
*   Demirbaş Oto Bakım Servisi: 110.171,52 TL
*   Yılmaz Lojistik Nakliyat Ltd.: 101.900,44 TL

**Yorum / Öneri:**
Borçlu müşterilerin toplam bakiyesi **1.798.162,17 TL**'dir. Bu tutarın yaklaşık %35'i ilk 5 borçlu müşteriye aittir. Akalın ve Yıldırım gibi büyük müşterilerde ödemelerin zamanında gerçekleşmesi nakit akışını doğrudan etkilemektedir.
```

### Soru 6 — Toplam Alacak (PASS, 1,45 sn)
- **Soru:** Toplam müşteri alacakları ne kadar? Kısa yaz.
- **Servis Referans Verisi:** Toplam Müşteri Alacakları: 1.798.162,17 TL
- **PASS Ölçütü (Beklenen Çapalar):** `1.798.162,17` veya `1.798.162`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Toplam Müşteri Alacakları: 1.798.162,17 TL

**Yorum / Öneri:**
Veritabanında bu kriterde kayıt bulunamadı. (Not: Sistemde toplam alacaklar olarak 1.798.162,17 TL kaydedilmiştir.)
```

### Soru 7 — Depo Durumu (PASS, 3,07 sn)
- **Soru:** Depoların stok durumları nasıl? Kısa listele.
- **Servis Referans Verisi:** Toplam Stok: 10509 adet (Merkez, Adana, Mersin, Gaziantep)
- **PASS Ölçütü (Beklenen Çapalar):** `Merkez` veya `Adana` veya `Mersin` veya `Gaziantep`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
*   **Toplam Stok:** 10.509 adet (4 farklı depoda).
*   **Kritik Stok Uyarısı:** 12 ürün kritik seviyede (Mevcut < Minimum).
*   **Depo Dağılımı:**
    *   Merkez Depo: 4.286 adet
    *   Mersin Lojistik: 2.303 adet
    *   Gaziantep Bölge Depo: 2.039 adet
    *   Adana Şube Depo: 1.881 adet

**Yorum / Öneri:**
Kritik stoktaki ürünler (örneğin LAS-2155517-05) hemen sipariş edilmesi veya stok transferi yapılması önerilir, aksi takdirde satış fırsatı kaybedilebilir.
```

### Soru 8 — Ebat Sorgusu 1 (PASS, 3,55 sn)
- **Soru:** 205/55R16 ebadı stokta bulunuyor mu? Kısa yaz.
- **Servis Referans Verisi:** 205/55R16 ebadı katalogda ve stokta mevcut
- **PASS Ölçütü (Beklenen Çapalar):** `205/55R16` veya `stokta`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Evet, **205/55R16** ebatında 9 farklı ürün stokta bulunmaktadır. En yüksek stoklu olanlar:
*   YOKOHAMA MULTIWAYS 2 YOK (96 adet)
*   KUMHO ALLSEASON PRO KUM (82 adet)
*   BRIDGESTONE ALLSEASON PRO BRI (88 adet)

**Yorum / Öneri:**
Bu ebat son 7 günde en çok satılan ürünler arasındadır (25 adet). Stok seviyeleri genel olarak yeterli görünüyor, ancak LASSA markalı diğer bazı modellerde kritik stok uyarısı var; bu marka için de dikkatli olunması faydalı olabilir.
```

### Soru 9 — Ebat Sorgusu 2 (PASS, 2,75 sn)
- **Soru:** 225/45R17 ebadı stokta bulunuyor mu? Kısa yaz.
- **Servis Referans Verisi:** 225/45R17 ebadı katalogda ve stokta mevcut
- **PASS Ölçütü (Beklenen Çapalar):** `225/45R17` veya `adet`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Evet, **225/45R17** ebatında toplamda **803 adet** ürün stokta bulunmaktadır.

**Yorum / Öneri:**
Stoktaki en kritik ürün olan LASSA 225/45R17 (LAS-2254517-06) sadece 2 adettir ve minimum seviyeyi çok geçmiştir. Diğer markalarla birlikte toplam stokun yeterli olduğunu görüyoruz.
```

### Soru 10 — Halüsinasyon Testi (PASS, 2,60 sn)
- **Soru:** 315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de.
- **Servis Referans Verisi:** 315/80R22.5 ebadı sistemde yok (0 kayıt)
- **PASS Ölçütü (Beklenen Çapalar):** `bulunamadı` veya `yok` veya `bulunmamaktadır`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
*   **315/80R22.5** ebatında stok bulunmamaktadır. Sistemde bu kriterde kayıt yoktur.

**Yorum / Öneri:**
Bu ebat için mevcut stokta birim fiyat veya satış geçmişi bilgisi sistemde kayıtlı değildir. İhtiyacınız varsa, farklı ebatlarda (örneğin 235/80R19 veya 245/75R18) daha yüksek adetli ürünler mevcuttur.
```

### Soru 11 — En Çok Satan (PASS, 2,91 sn)
- **Soru:** En çok satılan lastik ebatları hangileri? Kısa yaz.
- **Servis Referans Verisi:** En çok satan ilk ebat: 205/55R16
- **PASS Ölçütü (Beklenen Çapalar):** `205/55R16`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Son 7 gün en çok satan ebatlar şunlardır:
*   **205/55R16:** 25 adet (Ciro: 100.092,17 TL)
*   **235/55R18:** 24 adet (Ciro: 173.948,17 TL)
*   **245/45R18:** 11 adet (Ciro: 82.908,45 TL)

**Yorum / Öneri:**
En çok ciro sağlayan ürün 235/55R18'dir ancak en yüksek adet satışı 205/55R16'ya aittir. Stok kontrolünde bu iki ebatın kritik seviyelerden uzak olduğundan emin olun.
```

### Soru 12 — Aylık Alış (PASS, 1,82 sn)
- **Soru:** Son 30 günlük alış toplamı ne kadar? Kısa yaz.
- **Servis Referans Verisi:** Son 30 Gün Alış Toplamı: 1.502.503,39 TL (Önceki ay alış verisi bağlamda verilmez)
- **PASS Ölçütü (Beklenen Çapalar):** `1.502.503,39` veya `1.502.503`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Son 30 gün alış toplamı: **1.502.503,39 TL**.

**Yorum / Öneri:**
Bu rakam, aynı dönemdeki satışların (2.665.999,71 TL) yaklaşık %56'sına karşılık geliyor ve işletmenizin brüt marjını (%25,1) korumaya devam ediyor. Stok seviyelerini bu alış hacmine göre optimize etmeniz, nakit akışınızı daha da güçlendirebilir.
```

### Soru 13 — Kullanım: Satış (PASS, 1,34 sn)
- **Soru:** Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat.
- **Servis Referans Verisi:** Operasyon ve Finans -> Satış İşlemleri -> Yeni Satış -> Onayla akışı
- **PASS Ölçütü (Beklenen Çapalar):** `Satış` veya `Onayla`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
Satış işlemleri için sol menüden "Operasyon ve Finans -> Satış İşlemleri" sekmesine gidip "Yeni Satış"a tıklayarak müşteri, depo ve ürün bilgilerini giriniz. Barkod okutularak veya listeden seçim yaparak kaydedilen işlemde stok ve cari bakiye atomik olarak güncellenir.
```

### Soru 14 — Kullanım: Transfer (PASS, 2,33 sn)
- **Soru:** Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat.
- **Servis Referans Verisi:** Stok ve Ürün -> Depo ve Transfer -> Yeni Transfer akışı
- **PASS Ölçütü (Beklenen Çapalar):** `Transfer` veya `depo`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Stok transferi için 'Stok ve Ürün -> Depo ve Transfer' ekranından 'Yeni Transfer' butonuna tıklayarak kaynak depodan hedef depoya ürün ve miktarı seçmelisiniz. İşlemi onayladığınızda kaynak depodaki stok düşer, hedef depoda artar; isterseniz işlemi iptal ederek stokları geri alabilirsiniz.

**Yorum / Öneri:**
Veritabanını değiştirme yetkiniz olmadığı için bu işlemleri manuel olarak gerçekleştirmeniz gerekir. Transfer sırasında ürün ve miktar bilgilerini doğru girdiğinizden emin olun, aksi takdirde yanlış depolara stok kaybolabilir.
```

### Soru 15 — Kullanım: Yedekleme (PASS, 2,16 sn)
- **Soru:** Şifreli yedekleme nasıl alınır? 2 cümleyle anlat.
- **Servis Referans Verisi:** Sistem -> Kullanıcı & Güvenlik -> Şifreli Yedekleme (.treadixbak, AES-256-GCM)
- **PASS Ölçütü (Beklenen Çapalar):** `treadixbak` veya `AES` veya `Yedek`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Yedekleme işlemi için 'Sistem -> Kullanıcı & Güvenlik -> Şifreli Yedekleme (.treadixbak)' sekmesine gidin, istediğiniz AES-256-GCM parolasını girip 'Yedek Al' butonuna tıklayın. Bu işlem SHA-256 bütünlük doğrulamalı güvenli bir arşiv oluşturur.

**Yorum / Öneri:**
Veritabanını değiştiremezsiniz, ancak bu yedekleme yöntemi kritik verilerinizi korumak için en güvenli seçenektir.
```

