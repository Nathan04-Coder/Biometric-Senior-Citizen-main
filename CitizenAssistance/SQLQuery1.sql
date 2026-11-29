INSERT INTO Admins (Username, PasswordHash, CreatedAt) 
VALUES ('admin', 'admin123', GETDATE());

-- Insert a sample senior
INSERT INTO [dbo].[Seniors] 
    ([FullName], [SeniorIdNumber], [DateOfBirth], [Address], [ContactNumber], [VotersIdPath])
VALUES 
    ('Jonathan Bayutas Jr.',
     'SC-0001',
     '1950-05-14',
     '123 Barangay Mabuhay, Quezon City',
     '09171234567',
     '/uploads/voters_id/sc-0001.png');

-- Insert sample fingerprint for testing verification
INSERT INTO [dbo].[Fingerprints] 
    ([SeniorId], [FingerprintTemplate])
VALUES 
    (
        (SELECT [Id] FROM [dbo].[Seniors] WHERE [SeniorIdNumber] = 'SC-0001'),
        0x89504E470D0A1A0A  -- Binary literal format for SQL Server
    );