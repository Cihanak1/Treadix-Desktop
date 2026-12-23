# Treadix — Nihai Teslim Kontrol Listesi (FINAL_DELIVERY_CHECKLIST)

- [x] Uygulama derleniyor ve çalışıyor (`Treadix.Desktop.DevExpress`, Debug & Release: 0 hata, 0 C# uyarısı)
- [x] Ana modüllerin tamamı (13 ekran + LoginForm) gerçek servislere DI üzerinden bağlı
- [x] Satış ve stok işlemleri atomik ve tutarlı (negatif stok engeli + iptal geri alımı testlerle doğrulandı)
- [x] Cari hesap işlemleri (borç/alacak/tahsilat/ödeme/ekstre/kâr-maliyet) doğru
- [x] Treadix AI Asistan gerçek yerel Ollama (`qwen3.5:4b`) üzerinden canlı yanıt veriyor (12 sn PASS)
- [x] Chatbot gerçek Treadix verilerini salt okunur, RBAC ve prompt injection kontrollü kullanıyor (10 test PASS)
- [x] PDF (Treadix amblemli, Türkçe karakterli, sayfa numaralı) ve Excel çıktıları çalışıyor
- [x] Açık (`WXI`) ve Koyu (`WXI Darkness`) tema geçişi ve kalıcı saklama hazır
- [x] Otomatik testler tamamlandı (**66 PASS, 0 FAIL, 7 SKIPPED** — 73 toplam test)
- [~] Görsel ekran görüntüleri: 9 diyagram ve referans kontrol paneli görsel olarak doğrulandı; 29 DevExpress ekranının arka plan yakalaması DevExpress değerlendirme açılış penceresi nedeniyle `--qa-capture` komutuyla kullanıcı tek-tık onayına hazır bırakıldı (lisans mekanizmasına müdahale edilmedi)
- [x] Akademik rapor (DOCX + PDF) Fırat Üniversitesi `NTP-Rapor Dosyası.docx` şablonuyla hazır
- [x] 5 zorunlu UML diyagramı + 2 ER diyagramı + Gantt diyagramı + Sistem Mimarisi hazır
- [x] Portable uygulama + Windows Kurulum/Kaldırma betiği + `TreadixSetup.iss` hazır ve temiz dizinde doğrulandı
- [x] Kaynak kod teslimi (`git archive`) temiz ve eksiksiz
- [x] Sunum rehberi ve 65 hoca sorusu hazır
- [x] Masaüstü `Treadix-Teslim/` klasörü ve `Treadix-Teslim.zip` arşivi oluşturuldu
- [x] Secret taraması tamamlandı (0 gerçek parola/anahtar/müşteri verisi sızıntısı)
- [x] GitHub (`Cihanak1/Treadix-Desktop`) senkronizasyonu doğrulandı
