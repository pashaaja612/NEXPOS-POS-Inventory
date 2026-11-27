USE pos_inventory;

DROP VIEW IF EXISTS vw_sales_summary;
DROP VIEW IF EXISTS vw_inventory_summary;
DROP FUNCTION IF EXISTS fn_total_penjualan;
DROP PROCEDURE IF EXISTS sp_checkout;
DROP PROCEDURE IF EXISTS sp_receive_purchase;
DROP TRIGGER IF EXISTS trg_sales_after_insert;
DROP TRIGGER IF EXISTS trg_purchase_item_after_insert;

DELIMITER $$

CREATE FUNCTION fn_total_penjualan(p_sale_id BIGINT)
RETURNS DECIMAL(14,2)
READS SQL DATA
BEGIN
    DECLARE v_total DECIMAL(14,2) DEFAULT 0;
    SELECT COALESCE(SUM(line_total),0)
      INTO v_total
      FROM sale_items
     WHERE sale_id = p_sale_id;
    RETURN v_total;
END$$

CREATE TRIGGER trg_sales_after_insert
AFTER INSERT ON sales
FOR EACH ROW
BEGIN
    INSERT INTO audit_logs (user_id, action_name, table_name, record_id, action_detail)
    VALUES (NEW.user_id, 'CREATE', 'sales', NEW.sale_id,
            CONCAT('Invoice dibuat: ', NEW.invoice_no, ', total=', NEW.total_amount));
END$$

CREATE TRIGGER trg_purchase_item_after_insert
AFTER INSERT ON purchase_items
FOR EACH ROW
BEGIN
    INSERT INTO audit_logs (user_id, action_name, table_name, record_id, action_detail)
    SELECT p.user_id, 'CREATE', 'purchase_items', NEW.purchase_item_id,
           CONCAT('Item pembelian ditambahkan untuk purchase_id=', NEW.purchase_id)
      FROM purchases p WHERE p.purchase_id = NEW.purchase_id;
END$$

CREATE PROCEDURE sp_checkout(
    IN p_invoice_no VARCHAR(40),
    IN p_customer_id INT,
    IN p_user_id INT,
    IN p_payment_method VARCHAR(20),
    IN p_paid_amount DECIMAL(14,2),
    IN p_discount_amount DECIMAL(14,2)
)
BEGIN
    DECLARE v_sale_id BIGINT;
    DECLARE v_subtotal DECIMAL(14,2) DEFAULT 0;
    DECLARE v_total DECIMAL(14,2) DEFAULT 0;
    DECLARE v_count INT DEFAULT 0;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    CREATE TEMPORARY TABLE IF NOT EXISTS temp_checkout_items (
        product_id INT NOT NULL,
        quantity INT NOT NULL,
        unit_price DECIMAL(14,2) NOT NULL,
        discount_amount DECIMAL(14,2) NOT NULL DEFAULT 0
    ) ENGINE=MEMORY;

    SELECT COUNT(*) INTO v_count
      FROM temp_checkout_items;
    IF v_count = 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Keranjang transaksi kosong';
    END IF;

    SELECT COALESCE(SUM(quantity * unit_price - discount_amount),0)
      INTO v_subtotal
      FROM temp_checkout_items;

    SET v_total = v_subtotal - p_discount_amount;
    IF p_discount_amount < 0 OR v_total < 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Diskon tidak valid';
    END IF;
    IF p_paid_amount < v_total THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Pembayaran kurang';
    END IF;

    INSERT INTO sales
      (invoice_no, customer_id, user_id, subtotal, discount_amount,
       total_amount, paid_amount, change_amount, payment_method)
    VALUES
      (p_invoice_no, p_customer_id, p_user_id, v_subtotal, p_discount_amount,
       v_total, p_paid_amount, p_paid_amount-v_total, p_payment_method);

    SET v_sale_id = LAST_INSERT_ID();

    -- Format keranjang: isi temporary table temp_checkout_items pada koneksi/session yang sama.
    -- Lock setiap produk dan validasi stok sebelum mengurangi persediaan.
    BEGIN
        DECLARE done INT DEFAULT 0;
        DECLARE v_product_id INT;
        DECLARE v_qty INT;
        DECLARE v_price DECIMAL(14,2);
        DECLARE v_line_discount DECIMAL(14,2);
        DECLARE v_stock INT;
        DECLARE cur CURSOR FOR
            SELECT product_id, quantity, unit_price, discount_amount
              FROM temp_checkout_items;
        DECLARE CONTINUE HANDLER FOR NOT FOUND SET done = 1;

        OPEN cur;
        read_loop: LOOP
            FETCH cur INTO v_product_id, v_qty, v_price, v_line_discount;
            IF done = 1 THEN LEAVE read_loop; END IF;

            SELECT stock_qty INTO v_stock
              FROM products WHERE product_id = v_product_id FOR UPDATE;

            IF v_stock < v_qty THEN
                SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Stok produk tidak mencukupi';
            END IF;

            INSERT INTO sale_items
              (sale_id, product_id, quantity, unit_price, discount_amount, line_total)
            VALUES
              (v_sale_id, v_product_id, v_qty, v_price, v_line_discount,
               (v_qty * v_price) - v_line_discount);

            UPDATE products SET stock_qty = stock_qty - v_qty
             WHERE product_id = v_product_id;

            INSERT INTO stock_movements
              (product_id, user_id, movement_type, reference_type, reference_id,
               quantity, stock_before, stock_after, notes)
            VALUES
              (v_product_id, p_user_id, 'OUT', 'SALE', v_sale_id,
               v_qty, v_stock, v_stock-v_qty, CONCAT('Penjualan ',p_invoice_no));
        END LOOP;
        CLOSE cur;
    END;

    COMMIT;
END$$

CREATE PROCEDURE sp_receive_purchase(IN p_purchase_id BIGINT)
BEGIN
    DECLARE v_status VARCHAR(20);
    DECLARE v_user_id INT;
    DECLARE v_done INT DEFAULT 0;
    DECLARE v_product_id INT;
    DECLARE v_qty INT;
    DECLARE v_stock INT;

    DECLARE cur_items CURSOR FOR
        SELECT product_id, quantity
          FROM purchase_items
         WHERE purchase_id = p_purchase_id;
    DECLARE CONTINUE HANDLER FOR NOT FOUND SET v_done = 1;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    SELECT purchase_status, user_id
      INTO v_status, v_user_id
      FROM purchases
     WHERE purchase_id = p_purchase_id
     FOR UPDATE;

    IF v_status <> 'ORDERED' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Status pembelian harus ORDERED';
    END IF;

    OPEN cur_items;
    receive_loop: LOOP
        FETCH cur_items INTO v_product_id, v_qty;
        IF v_done = 1 THEN LEAVE receive_loop; END IF;

        SELECT stock_qty INTO v_stock
          FROM products
         WHERE product_id = v_product_id
         FOR UPDATE;

        UPDATE products
           SET stock_qty = stock_qty + v_qty
         WHERE product_id = v_product_id;

        INSERT INTO stock_movements
          (product_id, user_id, movement_type, reference_type, reference_id,
           quantity, stock_before, stock_after, notes)
        VALUES
          (v_product_id, v_user_id, 'IN', 'PURCHASE', p_purchase_id,
           v_qty, v_stock, v_stock + v_qty,
           CONCAT('Penerimaan pembelian #', p_purchase_id));
    END LOOP;
    CLOSE cur_items;

    UPDATE purchases
       SET purchase_status = 'RECEIVED',
           received_date = NOW()
     WHERE purchase_id = p_purchase_id;

    COMMIT;
END$$

DELIMITER ;

CREATE OR REPLACE VIEW vw_sales_summary AS
SELECT s.sale_id, s.invoice_no, s.sale_date,
       c.customer_name, u.full_name AS cashier_name,
       s.subtotal, s.discount_amount, s.total_amount,
       s.payment_method, s.sale_status
FROM sales s
JOIN users u ON u.user_id = s.user_id
LEFT JOIN customers c ON c.customer_id = s.customer_id;

CREATE OR REPLACE VIEW vw_inventory_summary AS
SELECT p.product_id, p.product_code, p.product_name,
       c.category_name, p.stock_qty, p.min_stock,
       p.purchase_price, p.selling_price,
       CASE WHEN p.stock_qty <= p.min_stock THEN 'LOW STOCK'
            ELSE 'AVAILABLE' END AS stock_status
FROM products p
JOIN categories c ON c.category_id = p.category_id
WHERE p.is_active = TRUE;
