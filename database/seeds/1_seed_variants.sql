-- ============================================
-- SEED VARIANTS - Simple Copy-Paste Version
-- ============================================
-- Just copy and paste this entire file into phpMyAdmin SQL tab
-- ============================================

USE ricemill_db;

-- Dinorado variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Dinorado', 42.00, 1050.00, 25),
('Dinorado', 42.00, 2100.00, 50),
('Dinorado', 42.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- Jasmine variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Jasmine', 44.00, 1100.00, 25),
('Jasmine', 44.00, 2200.00, 50),
('Jasmine', 44.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- Rc 222 variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Rc 222', 37.00, 925.00, 25),
('Rc 222', 37.00, 1850.00, 50),
('Rc 222', 37.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- Rc 216 variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Rc 216', 38.00, 950.00, 25),
('Rc 216', 38.00, 1900.00, 50),
('Rc 216', 38.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- Premium Rice variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Premium Rice', 48.00, 1200.00, 25),
('Premium Rice', 48.00, 2400.00, 50),
('Premium Rice', 48.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- Zinc Rice variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Zinc Rice', 45.00, 1125.00, 25),
('Zinc Rice', 45.00, 2250.00, 50),
('Zinc Rice', 45.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- Sinandomeng variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Sinandomeng', 39.00, 975.00, 25),
('Sinandomeng', 39.00, 1950.00, 50),
('Sinandomeng', 39.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- Malagkit variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Malagkit', 41.00, 1025.00, 25),
('Malagkit', 41.00, 2050.00, 50),
('Malagkit', 41.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- IR 64 variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('IR 64', 36.00, 900.00, 25),
('IR 64', 36.00, 1800.00, 50),
('IR 64', 36.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

-- Standard Rice variants
INSERT INTO variants (Name, PricePerKilo, PricePerSack, SackSize) VALUES
('Standard Rice', 35.00, 875.00, 25),
('Standard Rice', 35.00, 1750.00, 50),
('Standard Rice', 35.00, NULL, 0)
ON DUPLICATE KEY UPDATE 
    PricePerKilo = VALUES(PricePerKilo),
    PricePerSack = VALUES(PricePerSack);

