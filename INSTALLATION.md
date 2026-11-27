\# Panduan Instalasi NEXPOS



\## 1. Persiapan

Siapkan perangkat dengan:

\- Windows

\- Visual Studio 2022

\- .NET Framework 4.8 Developer Pack

\- MySQL Server 8.x

\- MySQL Workbench



\## 2. Mendapatkan Project

Clone repository:



```bash

git clone https://github.com/pashaaja612/NEXPOS-POS-Inventory.git

```



Buka file `POSInventory.sln` menggunakan Visual Studio 2022.



\## 3. Membuat Database

1\. Jalankan MySQL Server.

2\. Buka MySQL Workbench.

3\. Hubungkan ke server lokal.

4\. Buka script SQL pada folder `POSInventory/Database`.

5\. Jalankan `schema.sql`.

6\. Jalankan `seed.sql`.

7\. Jalankan `routines.sql`.



\## 4. Konfigurasi Koneksi

Buka `POSInventory/App.config`.



Sesuaikan konfigurasi koneksi berdasarkan MySQL lokal:



\- Server: localhost

\- Database: pos\_inventory

\- Username: root

\- Password: password MySQL masing-masing



Jangan membagikan password database pribadi ke repository.



\## 5. Build dan Menjalankan Aplikasi

1\. Buka solution di Visual Studio.

2\. Pastikan dependensi project tersedia.

3\. Pilih Build Solution.

4\. Pastikan tidak terdapat error.

5\. Jalankan aplikasi menggunakan tombol Start atau F5.



\## 6. Troubleshooting

Jika koneksi database gagal:

\- Pastikan MySQL Server berjalan.

\- Periksa nama database.

\- Periksa username dan password.

\- Pastikan konfigurasi App.config sesuai.



Jika project gagal di-build:

\- Periksa target .NET Framework.

\- Pastikan dependensi NuGet berhasil dipulihkan.

\- Periksa pesan error di Visual Studio.

