CREATE TABLE IF NOT EXISTS sales_returns (
    return_id BIGINT AUTO_INCREMENT PRIMARY KEY,
    return_no VARCHAR(40) NOT NULL UNIQUE,
    sale_id BIGINT NOT NULL,
    user_id INT NOT NULL,
    return_date DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    total_refund DECIMAL(14,2) NOT NULL DEFAULT 0,
    notes VARCHAR(255),
    CONSTRAINT fk_returns_sale
        FOREIGN KEY (sale_id) REFERENCES sales(sale_id),
    CONSTRAINT fk_returns_user
        FOREIGN KEY (user_id) REFERENCES users(user_id),
    CONSTRAINT chk_returns_total CHECK (total_refund >= 0),
    INDEX idx_returns_sale (sale_id),
    INDEX idx_returns_date (return_date)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS sales_return_items (
    return_item_id BIGINT AUTO_INCREMENT PRIMARY KEY,
    return_id BIGINT NOT NULL,
    sale_item_id BIGINT NOT NULL,
    product_id INT NOT NULL,
    quantity INT NOT NULL,
    unit_refund DECIMAL(14,2) NOT NULL,
    line_refund DECIMAL(14,2) NOT NULL,
    CONSTRAINT fk_return_items_return
        FOREIGN KEY (return_id) REFERENCES sales_returns(return_id)
        ON DELETE CASCADE,
    CONSTRAINT fk_return_items_sale_item
        FOREIGN KEY (sale_item_id) REFERENCES sale_items(sale_item_id),
    CONSTRAINT fk_return_items_product
        FOREIGN KEY (product_id) REFERENCES products(product_id),
    CONSTRAINT chk_return_items_quantity CHECK (quantity > 0),
    CONSTRAINT chk_return_items_amount
        CHECK (unit_refund >= 0 AND line_refund >= 0),
    INDEX idx_return_items_return (return_id),
    INDEX idx_return_items_sale_item (sale_item_id)
) ENGINE=InnoDB;
