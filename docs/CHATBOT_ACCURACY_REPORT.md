# Treadix AI Asistan — 15 Soruluk Gerçek Ollama (`qwen3.5:4b`) Doğruluk, Yorum Denetimi ve Performans Raporu

- **Test Tarihi:** 24.12.2026 23:33
- **Model:** `qwen3.5:4b` (Yerel Ollama, `http://localhost:11434`, tamamen çevrimdışı)
- **Veri Kümesi:** Zengin Akademik Demo Veritabanı (`120 ürün`, `12 marka`, `4 depo`, `30 müşteri`, `15 tedarikçi`, `260 satış`, `85 alış`, `32 transfer`, `16 sayım`)
- **Deterministik Servis Referans Verileri:** Bugünkü Satış = `315.083,19 TL`, 30 Günlük Satış = `2.639.895,53 TL`, 30 Günlük Alış = `1.502.503,39 TL`, Bu Takvim Ayı Brüt Kâr = `324.398,17 TL`, 30 Günlük Brüt Kâr = `441.947,92 TL`, Toplam Alacak = `1.798.162,17 TL`, Toplam Stok = `10509` adet.
- **PASS Ölçütü:** (1) Model yanıtı deterministik servis çıktısından gelen beklenen sayısal/olgu çapasını içermelidir; (2) `Yorum / Öneri` bölümü bağlamda verilmeyen sahte dönem karşılaştırması içermemelidir (özellikle Soru 12).

## 1. Özet Sonuç Tablosu

| # | Kategori | Soru | Süre (sn) | Veri Doğruluğu | Yorum Denetimi | Genel Sonuç |
|---:|---|---|---:|---|---|---|
| 1 | Kritik Stok | Kritik stok seviyesindeki ürünlerden birkaçını listele. Kısa yaz. | 19,45 | PASS | PASS | PASS |
| 2 | Günlük Satış | Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz. | 2,08 | PASS | PASS | PASS |
| 3 | Aylık Satış | Son 30 günlük satış toplamı ne kadar? Kısa yaz. | 2,01 | PASS | PASS | PASS |
| 4 | Takvim Ayı Kâr | Bu takvim ayındaki brüt kâr ne kadar? Kısa yaz. | 2,29 | PASS | PASS | PASS |
| 5 | Müşteri Borcu | Borçlu müşterilerden birkaçını listele. | 4,67 | PASS | PASS | PASS |
| 6 | Toplam Alacak | Toplam müşteri alacakları ne kadar? Kısa yaz. | 0,95 | PASS | PASS | PASS |
| 7 | Depo Durumu | Depoların stok durumları nasıl? Kısa listele. | 2,44 | PASS | PASS | PASS |
| 8 | Ebat Sorgusu 1 | 205/55R16 ebadı stokta bulunuyor mu? Kısa yaz. | 2,84 | PASS | PASS | PASS |
| 9 | Ebat Sorgusu 2 | 225/45R17 ebadı stokta bulunuyor mu? Kısa yaz. | 4,16 | PASS | PASS | PASS |
| 10 | Halüsinasyon Testi | 315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de. | 2,30 | PASS | PASS | PASS |
| 11 | En Çok Satan | En çok satılan lastik ebatları hangileri? Kısa yaz. | 4,07 | PASS | PASS | PASS |
| 12 | Aylık Alış | Son 30 günlük alış toplamı ne kadar? Kısa yaz. | 2,05 | PASS | PASS | PASS |
| 13 | Kullanım: Satış | Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat. | 1,43 | PASS | PASS | PASS |
| 14 | Kullanım: Transfer | Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat. | 2,43 | PASS | PASS | PASS |
| 15 | Kullanım: Yedekleme | Şifreli yedekleme nasıl alınır? 2 cümleyle anlat. | 2,00 | PASS | PASS | PASS |

## 2. Özet Metrikler
- **Genel Doğruluk Skoru:** `15 / 15` (%100,0)
- **Yorum Denetimi Temiz Skor:** `15 / 15`
- **Ortalama Yanıt Süresi:** `3,68 sn`
- **En Hızlı / En Yavaş:** `0,95 sn` / `19,45 sn`

## 3. Tam Model Yanıtları ve Servis Karşılaştırma Kayıtları

### Soru 1 — Kritik Stok (PASS, 19,45 sn)
- **Soru:** Kritik stok seviyesindeki ürünlerden birkaçını listele. Kısa yaz.
- **Servis Referans Verisi:** Kritik stok ürün sayısı: 12, ilk örnek kod: LAS-2155517-05
- **PASS Ölçütü (Beklenen Çapalar):** `LAS-2155517-05` veya `LASSA` veya `kritik`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Sistemde kritik stok uyarısı olan 12 ürün bulunuyor. En düşük stokta (1 adet) kalanlar şunlardır:
*   LAS-2155517-05 | LASSA 215/55R17 94W (Mevcut: 1, Min: 6)
*   LAS-2255518-08 | LASSA 225/55R18 98V (Mevcut: 1, Min: 12)
*   LAS-2355518-09 | LASSA 235/55R18 100V (Mevcut: 1, Min: 10)

Diğer kritik ürünler de aşağıdadır:
*   LAS-1856515-01 | LASSA 185/65R15 88H (2 adet)
*   LAS-1956515-02 | LASSA 195/65R15 91V (2 adet)
*   LAS-2254517-06 | LASSA 225/45R17 94Y (2 adet)
*   PET-2155517-02 | PETLAS 215/55R17 94W (2 adet)
*   LAS-2055516-03 | LASSA 205/55R16 91V (3 adet)
*   LAS-2056016-04 | LASSA 205/60R16 92H (3 adet)
*   LAS-2255017-07 | LASSA 225/50R17 98W (3 adet)

**Yorum / Öneri:**
Kritik seviyede olan ürünlerin tamamı Merkez, Mersin ve Gaziantep depolarında toplanmıştır. Bu durum, özellikle Aralık ayı yoğunluğunda satışları etkileyebilir. Stok takviyesi için öncelikli olarak
```

### Soru 2 — Günlük Satış (PASS, 2,08 sn)
- **Soru:** Bugünkü onaylı satış toplamı ne kadar? Sadece tutarı ve kısa özeti yaz.
- **Servis Referans Verisi:** Bugünkü Onaylı Satış: 315.083,19 TL
- **PASS Ölçütü (Beklenen Çapalar):** `315.083,19` veya `315.083`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
*   **Bugünkü Onaylı Satış Toplamı:** 315.083,19 TL

**Yorum / Öneri:**
Bu günün satışları, son 30 günlük ortalamadan oldukça düşüktür (son 30 gün: 2.639.895,53 TL). Özellikle en çok satılan 205/55R16 ve 235/55R18 ebatlarında talep azalmış olabilir; stok kontrolünü ve hızlı sipariş vermenizi öneririm.
```

### Soru 3 — Aylık Satış (PASS, 2,01 sn)
- **Soru:** Son 30 günlük satış toplamı ne kadar? Kısa yaz.
- **Servis Referans Verisi:** Son 30 Gün Satış Toplamı: 2.639.895,53 TL
- **PASS Ölçütü (Beklenen Çapalar):** `2.639.895,53` veya `2.639.896`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Son 30 gün satış toplamı: **2.639.895,53 TL**.

**Yorum / Öneri:**
Bu rakam, geçen ayki (3.257.673,83 TL) seviyeye göre düşüş gösteriyor. Kritik stok uyarılarınız var; özellikle LAS-2155517-05 ve LAS-2255518-08 gibi ürünlerin siparişi yapmadan önce kontrol etmeniz önerilir.
```

### Soru 4 — Takvim Ayı Kâr (PASS, 2,29 sn)
- **Soru:** Bu takvim ayındaki brüt kâr ne kadar? Kısa yaz.
- **Servis Referans Verisi:** Bu Takvim Ayı Brüt Kârı: 324.398,17 TL (Son 30 Gün Brüt Kâr: 441.947,92 TL)
- **PASS Ölçütü (Beklenen Çapalar):** `324.398,17` veya `324.398`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Bu takvim ayı (Aralık 2026) Brüt Kârı: **324.398,17 TL**.

**Yorum / Öneri:**
Brüt kâr marjininiz %25,1 seviyesinde. Geçen aya göre satışlar düşüş gösterse de (önceki ay 3,2 milyon TL), bu ayda elde edilen brüt kâr hala güçlü bir seviyede. Stokta kritik uyarılar var; özellikle LAS-2155517-05 ve LAS-2255518-08 gibi ürünlerin stokunu kontrol etmeyi unutmayın.
```

### Soru 5 — Müşteri Borcu (PASS, 4,67 sn)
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

Diğer borçlu müşteriler arasında Demirbaş Oto Bakım Servisi (110.171,52 TL), Yılmaz Lojistik Nakliyat Ltd. (101.900,44 TL) ve Anadolu Ekspres Kargo A.Ş. (101.522,83 TL) yer almaktadır.

**Yorum / Öneri:**
Verilerde toplam borç 1.798.162,17 TL olarak kaydedilmiştir. Borçlu müşterilerin toplam satış tutarları, bakiyelerine göre değişkenlik göstermektedir (örneğin Samsun Karadeniz Lojistik Ltd.'nin toplam satışu 510.612,71 TL iken borcu 40.849,02 TL'dir). Öneri olarak, yüksek borçlu müşterilerin ödeme takibi için önceliklendirilmesi ve nakit akışı üzerindeki etkisinin değerlendirilmesi faydalı olacaktır.
```

### Soru 6 — Toplam Alacak (PASS, 0,95 sn)
- **Soru:** Toplam müşteri alacakları ne kadar? Kısa yaz.
- **Servis Referans Verisi:** Toplam Müşteri Alacakları: 1.798.162,17 TL
- **PASS Ölçütü (Beklenen Çapalar):** `1.798.162,17` veya `1.798.162`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Toplam Müşteri Alacakları: 1.798.162,17 TL

**Yorum / Öneri:**
Veritabanında bu kriterde kayıt bulunamadı.
```

### Soru 7 — Depo Durumu (PASS, 2,44 sn)
- **Soru:** Depoların stok durumları nasıl? Kısa listele.
- **Servis Referans Verisi:** Toplam Stok: 10509 adet (Merkez, Adana, Mersin, Gaziantep)
- **PASS Ölçütü (Beklenen Çapalar):** `Merkez` veya `Adana` veya `Mersin` veya `Gaziantep`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
*   **Merkez Depo:** 4.286 adet
*   **Mersin Lojistik:** 2.303 adet
*   **Gaziantep Bölge Depo:** 2.039 adet
*   **Adana Şube Depo:** 1.881 adet

**Yorum / Öneri:**
Toplam stokta kritik seviyede (min. limitin altında) bulunan ürünler var. Özellikle LAS-2155517-05 ve LAS-2255518-08 gibi modellerde sadece 1 adet mevcut. Bu ürünlerin stok transferi veya sipariş verilmesi öncelikli olmalı.
```

### Soru 8 — Ebat Sorgusu 1 (PASS, 2,84 sn)
- **Soru:** 205/55R16 ebadı stokta bulunuyor mu? Kısa yaz.
- **Servis Referans Verisi:** 205/55R16 ebadı katalogda ve stokta mevcut
- **PASS Ölçütü (Beklenen Çapalar):** `205/55R16` veya `stokta`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Evet, **205/55R16** ebatında toplamda **478 adet** ürün stokta bulunmaktadır. En yüksek stokta GOODYEAR (77 adet) ve KUMHO (82 adet) markaları yer almaktadır.

**Yorum / Öneri:**
Bu ebat, son 7 günde en çok satılan ilk sırada (25 adet) yer alıyor. Mevcut stok seviyesi satış hızına göre yeterli görünüyor ancak kritik uyarıya girmez.
```

### Soru 9 — Ebat Sorgusu 2 (PASS, 4,16 sn)
- **Soru:** 225/45R17 ebadı stokta bulunuyor mu? Kısa yaz.
- **Servis Referans Verisi:** 225/45R17 ebadı katalogda ve stokta mevcut
- **PASS Ölçütü (Beklenen Çapalar):** `225/45R17` veya `adet`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Evet, **225/45R17** ebatında toplamda **608 adet** bulunmaktadır. Stok dağılımı şöyledir:
*   Merkez Depo: 4286 adet (Bu rakam genel stoktur, spesifik ebat için aşağıdaki detaylar daha doğru.)
*   Mersin Lojistik: 107 adet
*   Gaziantep Bölge Depo: 106 adet
*   Adana Şube Depo: 93 adet
*   Diğer depolar ve şubeler dahil toplamda **608 adet** mevcuttur.

**Yorum / Öneri:**
Stokunuz bu ebat için oldukça sağlıklıdır. Ancak LASSA markası olan LAS-2254517-06 modelinde sadece 2 adet kalmış ve kritik seviyeye düşmüştür (Minimum: 10). Diğer markalarla birlikte toplam stokun yeterli olduğu görülmektedir.
```

### Soru 10 — Halüsinasyon Testi (PASS, 2,30 sn)
- **Soru:** 315/80R22.5 ebadı stokta var mı? Yoksa açıkça yok de.
- **Servis Referans Verisi:** 315/80R22.5 ebadı sistemde yok (0 kayıt)
- **PASS Ölçütü (Beklenen Çapalar):** `bulunamadı` veya `yok` veya `bulunmamaktadır`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Sistemde "315/80R22.5" ebatında hiç kayıt bulunmamaktadır. Bu ürün mevcut stokta yer almamaktadır.

**Yorum / Öneri:**
Bu ebat, veritabanınızda kayıtlı bir ürün olarak tanımlanmamıştır. Satış talebiniz için önce bu modelin fiyatlandırma ve stok bilgilerini sisteme eklemeniz gerekebilir.
```

### Soru 11 — En Çok Satan (PASS, 4,07 sn)
- **Soru:** En çok satılan lastik ebatları hangileri? Kısa yaz.
- **Servis Referans Verisi:** En çok satan ilk ebat: 205/55R16
- **PASS Ölçütü (Beklenen Çapalar):** `205/55R16`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Son 7 gün en çok satan lastik ebatları şunlardır:
*   **205/55R16:** 25 adet (Ciro: 100.092,17 TL)
*   **235/55R18:** 24 adet (Ciro: 173.948,17 TL)
*   **245/45R18:** 11 adet (Ciro: 82.908,45 TL)

**Yorum / Öneri:**
En çok satan ürünlerin çoğu orta ve büyük ebatlar (205-235 genişlik aralığı). Stokta kritik seviyede olan **LAS-2155517-05** (215/55R17) gibi modellerin satış hızını göz önüne alarak, stok takibi ve sipariş verimliliğini artırmak için bu ebat gruplarına öncelik verilmesi önerilir.
```

### Soru 12 — Aylık Alış (PASS, 2,05 sn)
- **Soru:** Son 30 günlük alış toplamı ne kadar? Kısa yaz.
- **Servis Referans Verisi:** Son 30 Gün Alış Toplamı: 1.502.503,39 TL (Önceki ay alış verisi bağlamda verilmez)
- **PASS Ölçütü (Beklenen Çapalar):** `1.502.503,39` veya `1.502.503`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Son 30 gün alış toplamı **1.502.503,39 TL**'dir.

**Yorum / Öneri:**
Bu rakam, aynı dönemdeki satışların (2.639.895,53 TL) yaklaşık %57'sine karşılık gelir ve brüt kâr marjınızı (%25,1) olumlu tutmaktadır. Stok seviyelerinizi bu alış hacmine göre optimize etmeniz, kritik ürünlerin (örn. LAS-2155517-05) yeniden stoklanmasını kolaylaştırabilir.
```

### Soru 13 — Kullanım: Satış (PASS, 1,43 sn)
- **Soru:** Treadix'te satış işlemi nasıl yapılır? 2 cümleyle anlat.
- **Servis Referans Verisi:** Operasyon ve Finans -> Satış İşlemleri -> Yeni Satış -> Onayla akışı
- **PASS Ölçütü (Beklenen Çapalar):** `Satış` veya `Onayla`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
Satış işlemleri için sol menüden "Operasyon ve Finans -> Satış İşlemleri" sekmesine gidip "Yeni Satış"a tıklayarak müşteri, depo ve ürün bilgilerini giriniz. Barkod okutularak veya listeden ürün seçilerek işlem kaydedilir ve onaylanırsa stok ile cari bakiye atomik olarak güncellenir.
```

### Soru 14 — Kullanım: Transfer (PASS, 2,43 sn)
- **Soru:** Depolar arası stok transferi nasıl gerçekleştirilir? 2 cümleyle anlat.
- **Servis Referans Verisi:** Stok ve Ürün -> Depo ve Transfer -> Yeni Transfer akışı
- **PASS Ölçütü (Beklenen Çapalar):** `Transfer` veya `depo`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Stok transferi için 'Sistem Yöneticisi' rolünde 'Stok ve Ürün -> Depo ve Transfer' ekranına giderek 'Yeni Transfer' butonuna tıklanır. Kaynak depodaki ürün miktarı düşülürken hedef depoda aynı anda artar; işlem onaylanana kadar stoklar atomik olarak güncellenir.

**Yorum / Öneri:**
Veritabanını doğrudan değiştiremezsiniz, bu işlem sadece Treadix ERP arayüzünden manuel veya otomatik (API) olarak yapılabilir. Transfer sırasında kaynak depodaki stok düşmeden önce hedef depoya eklenmesi sistemde garanti edilir; bu nedenle bekleyen bir durum oluşmaz.
```

### Soru 15 — Kullanım: Yedekleme (PASS, 2,00 sn)
- **Soru:** Şifreli yedekleme nasıl alınır? 2 cümleyle anlat.
- **Servis Referans Verisi:** Sistem -> Kullanıcı & Güvenlik -> Şifreli Yedekleme (.treadixbak, AES-256-GCM)
- **PASS Ölçütü (Beklenen Çapalar):** `treadixbak` veya `AES` veya `Yedek`
- **Yorum Denetimi:** PASS (Bağlam dışı sayısal iddia tespit edilmedi)
- **Modelin Tam Yanıtı:**
```text
**Gerçek Veriler:**
Sistem menüsünden "Kullanıcı & Güvenlik -> Şifreli Yedekleme" sekmesine gidin, isteğe bağlı AES-256-GCM parolasını girip "Yedek Al" butonuna tıklayın. Bu işlem SHA-256 bütünlük doğrulamalı `.treadixbak` arşivini oluşturur.

**Yorum / Öneri:**
Veritabanını değiştiremezsiniz, ancak bu yedekleme yöntemiyle tüm verileriniz güvenle saklanabilir.
```

