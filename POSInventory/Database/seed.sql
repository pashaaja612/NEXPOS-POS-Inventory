USE pos_inventory;

INSERT INTO roles (role_name, description) VALUES
('Admin','Akses pengelolaan aplikasi'),
('Kasir','Akses transaksi penjualan'),
('Gudang','Akses pembelian dan inventori');

-- Password hash di bawah hanya placeholder seed. Ganti melalui fitur pembuatan akun
-- aplikasi yang menggunakan algoritma hash password yang aman.
INSERT INTO users (role_id, full_name, username, password_hash) VALUES
(1,'Administrator','admin','PBKDF2$120000$W6IImoMO9Kqr4N/hOagt1Q==$kY/ag/Y+M0IneLLGyQQX3/QES6AuWJDthunlvy92yyE='),
(2,'Kasir Demo','kasir','PBKDF2$120000$33HIY0RyYrJMJ6EBdGXH6Q==$qly/cT8G18nYklbHHMe4zx2blplLmzV/4NkJ+b83l40='),
(3,'Petugas Gudang','gudang','PBKDF2$120000$V8aO8Fm7uJgvhTINg0IYZA==$BJ4osi0t6NlpeGlLFm87S/OzWwOtkB75Y7YkWoCWMNE=');

INSERT INTO categories (category_name, description) VALUES
('Makanan','Produk makanan'),
('Minuman','Produk minuman'),
('Perlengkapan','Produk perlengkapan toko');

INSERT INTO suppliers (supplier_name, phone, email, address) VALUES
('Supplier Utama','081234567890','supplier@example.com','Alamat supplier demo');

INSERT INTO customers (customer_name, phone, email, address) VALUES
('Pelanggan Umum',NULL,NULL,NULL),
('Pelanggan Demo','081298765432','customer@example.com','Alamat pelanggan demo');

INSERT INTO products
(category_id, product_code, barcode, product_name, description, purchase_price, selling_price, stock_qty, min_stock)
VALUES
(1,'PRD-001','899000000001','Produk Contoh A','Data contoh untuk pengujian',5000,7500,100,10),
(2,'PRD-002','899000000002','Produk Contoh B','Data contoh untuk pengujian',3000,5000,80,10),
(3,'PRD-003','899000000003','Produk Contoh C','Data contoh untuk pengujian',10000,15000,25,5);
