# Audit requirement dosen — NEXPOS source v7 → patch v8

Status berdasarkan pemeriksaan source, bukan asumsi dari tampilan aplikasi.

| Requirement brief | Bukti source saat ini | Status |
|---|---|---|
| 12 tabel, PK/FK/unique/check/index | `Database/schema.sql` mendefinisikan 12 tabel dan constraint/index | Ada; perlu validasi runtime |
| Seed 50 produk + 100 transaksi | `Database/seed.sql` hanya memasukkan 3 produk, belum 100 transaksi | Belum memenuhi |
| 2 SP dengan transaction, rollback, EXIT HANDLER | `routines.sql` mendefinisikan `sp_checkout`, `sp_receive_purchase`; keduanya punya handler/rollback | Ada; perlu uji SQL |
| 2 trigger, 2 view, 1 function | Didefinisikan dalam `routines.sql` | Ada; perlu uji SQL |
| UI/BLL/DAL/Models | BLL dan DAL ada; Models kosong; sejumlah file DAL semula tidak di-compile | Parsial |
| Semua query parameterized | Banyak query memakai parameter; wajib audit seluruh query sebelum klaim 100% | Belum terverifikasi |
| PBKDF2/BCrypt atau SHA256+salt unik | PasswordHasher memakai PBKDF2; perlu pastikan salt unik tiap user di data produksi | Ada; perlu verifikasi kebijakan |
| Lockout 3 kali gagal selama 5 menit | Sebelumnya 5 kali/15 menit; patch v8 mengubah threshold dan interval menjadi 3/5 | Diperbaiki di source; perlu uji |
| Role Admin/Kasir/Gudang, block di BLL | Menu disaring di UI; otorisasi BLL komprehensif belum ada | Belum memenuhi |
| Produk CRUD, debounce, filter, paging, gambar, barcode | CRUD dasar ada; seluruh fitur lanjutan belum terverifikasi/terpenuhi | Parsial |
| Penjualan master-detail, barcode, diskon, change, SP checkout | Penjualan dasar ada; UI belum memenuhi seluruh detail dan belum memanggil SP checkout | Parsial |
| Pembelian PO dan penerimaan | Implementasi dasar satu produk; belum PO multi-item penuh | Parsial |
| Retur sebagian dan total terkoreksi | Retur dasar ada; status full return perlu diperbaiki | Parsial |
| Kartu stok dan minimum stock | Ringkasan dan pergerakan ada; kartu stok/filter lengkap perlu verifikasi | Parsial |
| Laporan rentang tanggal, grafik 30 hari, CSV/Excel, cetak struk | Rekap harian dan CSV dasar | Belum memenuhi |
| Concurrency stok dengan FOR UPDATE/version | Ada penggunaan `FOR UPDATE` pada stored procedure checkout; UI tidak memanggil SP itu | Parsial |
| async/await, loading, logger file, ErrorProvider | Belum terimplementasi/terverifikasi menyeluruh | Belum memenuhi |
| Pooling, EXPLAIN, backup/restore UI | Belum ada bukti implementasi lengkap | Belum memenuhi |
| 8 unit test BLL | Belum ada project unit test | Belum memenuhi |
| 15 manual test case | Dokumen rencana dapat disusun; belum ada hasil aktual | Belum diuji |
| UI shortcut F2/F9/Esc dan responsive | UI dark theme; shortcut dan responsivitas semua form belum terpenuhi | Parsial |

## Catatan risiko
1. `Database/schema.sql` melakukan DROP TABLE. Jangan dijalankan ulang pada database yang menyimpan data penting.
2. Seed berisi 3 produk, bukan 50 produk/100 transaksi seperti brief.
3. File form/repository yang tidak di-compile sebelumnya tidak otomatis menjadi bagian executable. Patch v8 memasukkan repository DAL tambahan, tetapi UI duplikat yang berada di folder legacy sengaja tidak dimasukkan karena memiliki class name sama dengan `OperationsForms.cs`.
4. Patch belum dikompilasi pada Visual Studio Windows dalam lingkungan ini. Build dan uji runtime wajib dilakukan di mesin pengembang.

## Prioritas perbaikan berikutnya
1. BLL authorization dan role policy untuk setiap operasi.
2. Checkout multi-item harus menggunakan stored procedure dan transaksi aman; uji dua kasir stok terakhir.
3. Perbaiki status retur penuh/parsial dan validasi total.
4. Pembelian multi-item dan penerimaan PO.
5. Unit test BLL minimal 8; manual test minimal 15 dengan bukti hasil.
6. Lengkapi laporan, rentang tanggal, grafik, cetak struk, logging, backup/restore, EXPLAIN.
7. Seed 50 produk + 100 transaksi untuk data demo (pisahkan dari data produksi).
