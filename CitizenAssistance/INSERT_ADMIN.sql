-- Insert default admin account
-- Username: admin
-- Password: admin123 (stored as plain text for now)
-- Note: In production, you should hash this password properly

INSERT INTO Admins (Username, PasswordHash, CreatedAt) 
VALUES ('admin', 'admin123', GETDATE());

-- Verify the insert
SELECT * FROM Admins;
