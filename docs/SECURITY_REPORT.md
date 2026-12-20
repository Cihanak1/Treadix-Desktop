# Treadix — Güvenlik Raporu

## Eski C++ Sürümünden Giderilen Güvenlik Sorunları
1. **Varsayılan Giriş Atlatma ve Yönetici Yükseltmesi:** Üretim modunda `bypassLogin` varsayılan olarak `false` yapıldı; sabit `admin/admin` fallback oturumu kaldırıldı.
2. **Rol İzin Matrisi Veri Kaybı Hatası:** `AuthAndRbacService.SaveRolePermissionsAsync` ile yalnızca seçili rolün farkları atomik olarak güncellenir; diğer rollerin yetkileri korunur.
3. **Etiket Şablonu Path Traversal Açığı:** `LabelDesignerEngine.ResolveSafeTemplatePath` ile dosya adı regex kontrolü ve kök dizin sınırlaması zorunlu kılındı.
4. **Yazdırma Önizlemede HTML Injection Riski:** Ham HTML birleştirme yerine `PDFsharp + MigraDoc` yapısal PDF üretimine geçildi.
5. **SQL Injection Önleme:** Tüm EF Core ve Dapper sorguları parametreli çalışır.
6. **Parola Güvenliği:** Eski `schema.sql` ile uyumlu PBKDF2-HMAC-SHA256 (10.000 iterasyon) doğrulaması + girişte şeffaf biçimde 100.000 iterasyonlu `v2$` biçimine yükseltme ve sabit zamanlı karşılaştırma eklendi.
7. **Yedek Bütünlüğü:** `.treadixbak` arşivlerinde SHA-256 doğrulaması ve isteğe bağlı AES-256-GCM şifreleme eklendi.
8. **Bağımlılık Güvenliği:** Transitive paketlerde tespit edilen `System.Security.Cryptography.Pkcs` (`10.0.16`) ve `SQLitePCLRaw.lib.e_sqlite3` (`2.1.14`) sürümleri yamalı güncel sürümlere sabitlendi.
