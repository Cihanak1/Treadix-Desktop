# Treadix — Akademik Sunum ve Uçtan Uca Demo Senaryoları

Bu belge, Fırat Üniversitesi Yazılım Mühendisliği 2. sınıf proje sunumunda hocaya adım adım gösterilebilecek tutarlı ve sentetik demo senaryolarını özetler. (Tüm veriler tamamen sentetiktir; gerçek müşteri verisi içermez.)

## Demo İşletme Profili
- **Depolar:** Merkez Depo (`WH-MERKEZ`), Adana Şube Depo (`WH-ADANA`), Mersin Lojistik (`WH-MERSIN`)
- **Markalar:** LASSA, PETLAS, MICHELIN, BRIDGESTONE, CONTINENTAL
- **Tedarikçiler:** Brisa A.Ş., Petlas A.Ş., Michelin Türkiye
- **Müşteriler:** Akalın Otomotiv & Filo A.Ş., Yılmaz Lojistik Nakliyat Ltd., Güneş Perakende Lastik Servisi
- **Giriş Hesabı (Demo):** `admin` / `admin` (PBKDF2-HMAC-SHA256 doğrulamalı)

## Sunumda Gösterilecek 6 Uçtan Uca Senaryo

1. **Senaryo 1 — Kontrol Paneli ve Kritik Stok Takibi:**
   - Uygulama açıldığında 6 örnek lastik, 184 toplam stok, 2 kritik stok uyarısı (`BRIDGESTONE 225/45R17` ve `CONTINENTAL 205/55R16`), son 7 günlük alış/satış grafiği ve son işlem geçmişi canlı olarak gösterilir.
2. **Senaryo 2 — Akıllı Lastik Ebat ve DOT Ayrıştırma ile Ürün Ekleme:**
   - Ürün ekleme ekranında serbest metin olarak `205/55R16 91V` ve DOT `1226` girilir; `TireSizeParser` ve `DotCodeParser` değerleri otomatik ayrıştırır, hatalı format (`999/55R16` veya `5426`) girildiğinde doğrulama engeli gösterilir.
3. **Senaryo 3 — Satış Oluşturma, Onay, Otomatik Stok Düşüşü ve Yetersiz Stok Koruması:**
   - Akalın Otomotiv için 4 adet satış oluşturulur ve onaylanır; Merkez Depo stoğunun 4 adet düştüğü, `stock_movements` kaydının oluştuğu ve bugünkü satış cirosunun güncellendiği gösterilir. Ardından stoktan fazla miktarda satış denendiğinde tüm transaction'ın rollback olduğu kanıtlanır.
4. **Senaryo 4 — Depolar Arası Transfer, Fiziksel Sayım ve İptal Geri Alımı:**
   - Merkez Depo'dan Adana Şube'ye 6 adet transfer onaylanır; iki deponun stok farkı kontrol edilir. Transfer iptal edildiğinde stokların eski haline döndüğü gösterilir.
5. **Senaryo 5 — Müşteri Tahsilatı, Kâr/Maliyet Raporu ve PDF/Excel Çıktıları:**
   - Müşteri tahsilatı kaydedilerek cari bakiye düşürülür; dönemlik brüt kâr ve marj raporu hesaplanır; `PDFsharp + MigraDoc` ile ticari fatura PDF'i ve `ClosedXML` ile `.xlsx` ürün listesi üretilir.
6. **Senaryo 6 — ZPL II Termal Etiket ve Şifreli Yedekleme Doğrulaması:**
   - Bir lastik için ZPL II / EPL / ESC-POS etiket komutu üretilir; ardından SHA-256 doğrulamalı ve AES-256-GCM şifreli `.treadixbak` yedeği alınıp bütünlük doğrulaması gösterilir.
