\# NEXPOS - POS \& Inventory Management System



NEXPOS merupakan aplikasi desktop Point of Sale (POS) dan manajemen inventaris yang dikembangkan menggunakan C# Windows Forms dan MySQL.



\## Tujuan

Membantu proses pengelolaan produk, transaksi penjualan, pembelian, dan persediaan barang dalam satu aplikasi.



\## Teknologi

\- C#

\- Windows Forms

\- .NET Framework 4.8

\- MySQL 8.x

\- Visual Studio 2022



\## Fitur Aplikasi

\- Login dan autentikasi pengguna

\- Manajemen pengguna dan hak akses

\- Manajemen produk dan kategori

\- Transaksi penjualan

\- Pengelolaan pembelian

\- Pengelolaan stok barang

\- Retur penjualan

\- Laporan

\- Audit log



\## Struktur Project

\- `POSInventory/` — source code aplikasi

\- `POSInventory.Tests/` — project pengujian

\- `POSInventory/Database/` — script database

\- `packages/` — dependensi project

\- `POSInventory.sln` — solution Visual Studio



\## Persyaratan

\- Windows

\- Visual Studio 2022

\- .NET Framework 4.8 Developer Pack

\- MySQL Server 8.x

\- MySQL Workbench



\## Instalasi

1\. Clone repository NEXPOS.

2\. Buka `POSInventory.sln` menggunakan Visual Studio.

3\. Pastikan dependensi NuGet sudah tersedia.

4\. Jalankan MySQL Server.

5\. Import script SQL dari folder `POSInventory/Database/` sesuai urutan:

&#x20;  - `schema.sql`

&#x20;  - `seed.sql`

&#x20;  - `routines.sql`

6\. Sesuaikan koneksi database pada `App.config`.

7\. Build Solution.

8\. Jalankan aplikasi.



\## Pengujian

Project pengujian tersedia pada folder `POSInventory.Tests`. Pengujian dapat dijalankan melalui Test Explorer di Visual Studio.



\## Status

Project masih dalam tahap pengembangan dan pengujian.



\## Pengembang

Tim NEXPOS

