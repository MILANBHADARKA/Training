CREATE TABLE batch_modules (
    batch_module_id INT AUTO_INCREMENT PRIMARY KEY,
    batch_id INT NOT NULL,
    module_id INT NOT NULL,
    assigned_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UNIQUE KEY uq_batch_module (batch_id, module_id),
    CONSTRAINT fk_bm_batch FOREIGN KEY (batch_id) REFERENCES batches(batch_id),
    CONSTRAINT fk_bm_module FOREIGN KEY (module_id) REFERENCES modules(module_id)
);

DESCRIBE batch_modules;