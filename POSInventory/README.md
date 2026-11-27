# NEXPOS — POS & Inventory (v8 audit patch)

Aplikasi desktop C# Windows Forms, .NET Framework 4.8, MySQL 8.x.

## Perubahan patch v8
- Kebijakan lockout disesuaikan dengan brief: akun dikunci 5 menit setelah 3 kali gagal login.
- Empat repository DAL tambahan yang sebelumnya ada di folder tetapi tidak dimasukkan ke project kini dicantumkan sebagai Compile Item.
- Struktur sumber v7 dipertahankan; patch ini bukan klaim bahwa seluruh requirement telah selesai.

## Persiapan
1. Pastikan MySQL Server 8.x berjalan.
2. Periksa `App.config` dan isi password MySQL lokal pada mesin sendiri. Jangan commit password.
3. Restore NuGet `MySql.Data` versi 8.4.0.
4. Buka `POSInventory.sln` di Visual Studio 2022.
5. Build Solution.

## Database — PERHATIAN
`Database/schema.sql` saat ini berisi `DROP TABLE IF EXISTS` untuk tabel-tabel aplikasi. Script ini bersifat destruktif dan dapat menghapus data lama. Jangan jalankan pada database yang sudah berisi data penting. Buat backup terlebih dahulu atau gunakan database uji baru.

Urutan setup database baru: `schema.sql` → `seed.sql` → `routines.sql`.

## Akun demo
- admin / Admin123!
- kasir / Kasir123!
- gudang / Gudang123!
Ganti password demo sebelum penggunaan nyata.

## Status terhadap brief dosen
Database berisi 12 tabel, 2 stored procedure, 2 trigger, 2 view, dan 1 function. Namun seed saat ini baru memasukkan 3 produk dan belum membuat 100 transaksi demo. UI penjualan/pembelian masih implementasi dasar (belum keranjang multi-produk penuh, diskon lengkap, grafik/rentang laporan, cetak struk, backup/restore UI). Belum ada 8 unit test BLL yang terverifikasi. Lihat `AUDIT_REQUIREMENTS.md`.

## Keamanan dan batasan
- Connection string lokal harus dijaga; jangan unggah password.
- Gunakan parameter SQL, jangan menyisipkan input pengguna ke query dengan string concatenation.
- Hak akses yang hanya menyembunyikan menu bukan pengganti otorisasi di BLL/DAL. Patch ini belum menambahkan lapisan otorisasi komprehensif.
- Jalankan seluruh test manual sebelum menyatakan sistem siap.
