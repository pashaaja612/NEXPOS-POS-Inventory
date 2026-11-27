\# Dokumentasi Database NEXPOS



\## 1. Database

Nama database: `pos\_inventory`



Database digunakan untuk menyimpan data pengguna, produk, transaksi, pembelian, dan persediaan barang.



\## 2. Struktur Tabel



Database NEXPOS memiliki 12 tabel utama:



1\. roles

2\. users

3\. categories

4\. suppliers

5\. customers

6\. products

7\. sales

8\. sale\_items

9\. purchases

10\. purchase\_items

11\. stock\_movements

12\. audit\_logs



\## 3. Script Database



Folder `POSInventory/Database` menyediakan tiga file SQL:



\- `schema.sql`: pembuatan database dan struktur tabel.

\- `seed.sql`: pengisian data awal.

\- `routines.sql`: pembuatan stored procedure, trigger, view, dan function.



\## 4. Relasi Data



Tabel saling terhubung menggunakan primary key dan foreign key untuk menjaga hubungan antar-data serta konsistensi database.



\## 5. Penggunaan



Database digunakan oleh aplikasi NEXPOS melalui koneksi MySQL yang dikonfigurasi pada `App.config`.

