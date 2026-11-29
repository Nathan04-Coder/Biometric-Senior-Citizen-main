using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using CitizenAssistance.Models;

namespace CitizenAssistance.Controllers
{
    [Authorize]
    public class SeniorsController : Controller
    {
        private readonly string connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Database2.mdf;Integrated Security=True";

        // GET: Seniors
        public ActionResult Index()
        {
            var viewModel = new SeniorListViewModel();
            viewModel.Seniors = new List<Senior>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT s.Id, s.SeniorIdNumber, s.FullName, s.DateOfBirth, s.Address, 
                           s.ContactNumber, s.VotersIdPath, s.RegisteredAt,
                           (SELECT COUNT(*) FROM Fingerprints f WHERE f.SeniorId = s.Id) as FingerprintCount
                    FROM Seniors s
                    ORDER BY s.RegisteredAt DESC", conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var senior = new Senior
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                SeniorIdNumber = reader["SeniorIdNumber"].ToString(),
                                FullName = reader["FullName"].ToString(),
                                DateOfBirth = reader["DateOfBirth"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateOfBirth"]) : null,
                                Address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                ContactNumber = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                VotersIdPath = reader["VotersIdPath"] != DBNull.Value ? reader["VotersIdPath"].ToString() : "",
                                RegisteredAt = Convert.ToDateTime(reader["RegisteredAt"]),
                                HasFingerprint = Convert.ToInt32(reader["FingerprintCount"]) > 0
                            };
                            viewModel.Seniors.Add(senior);
                        }
                    }
                }
            }

            viewModel.TotalCount = viewModel.Seniors.Count;

            return View(viewModel);
        }

        // GET: Seniors/GetAllSeniors (JSON API)
        [AllowAnonymous]
        public JsonResult GetAllSeniors()
        {
            var seniors = new List<object>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT s.Id, s.SeniorIdNumber, s.FullName, s.DateOfBirth, s.Address, 
                           s.ContactNumber, s.VotersIdPath, s.RegisteredAt,
                           (SELECT COUNT(*) FROM Fingerprints f WHERE f.SeniorId = s.Id) as HasFingerprint
                    FROM Seniors s
                    ORDER BY s.RegisteredAt DESC", conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            seniors.Add(new
                            {
                                id = Convert.ToInt32(reader["Id"]),
                                fullName = reader["FullName"].ToString(),
                                seniorIdNumber = reader["SeniorIdNumber"].ToString(),
                                dateOfBirth = reader["DateOfBirth"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateOfBirth"]) : null,
                                address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                contactNumber = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                votersIdPath = reader["VotersIdPath"] != DBNull.Value ? reader["VotersIdPath"].ToString() : "",
                                registeredAt = Convert.ToDateTime(reader["RegisteredAt"]),
                                hasFingerprint = Convert.ToInt32(reader["HasFingerprint"]) > 0
                            });
                        }
                    }
                }
            }

            return Json(new { seniors = seniors }, JsonRequestBehavior.AllowGet);
        }

        // GET: Seniors/GetAll (JSON API for Index page)
        [AllowAnonymous]
        public JsonResult GetAll()
        {
            var seniors = new List<object>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT s.Id, s.SeniorIdNumber, s.FullName, s.DateOfBirth, s.Address, 
                           s.ContactNumber, s.VotersIdPath, s.RegisteredAt,
                           (SELECT COUNT(*) FROM Fingerprints f WHERE f.SeniorId = s.Id) as FingerprintCount
                    FROM Seniors s
                    ORDER BY s.RegisteredAt DESC", conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            seniors.Add(new
                            {
                                SeniorID = Convert.ToInt32(reader["Id"]),
                                FullName = reader["FullName"].ToString(),
                                SeniorIDNumber = reader["SeniorIdNumber"].ToString(),
                                DateOfBirth = reader["DateOfBirth"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateOfBirth"]) : null,
                                Address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                ContactNumber = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                VotersIdPath = reader["VotersIdPath"] != DBNull.Value ? reader["VotersIdPath"].ToString() : "",
                                RegistrationDate = reader["RegisteredAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["RegisteredAt"]) : null,
                                FingerprintEnrolled = Convert.ToInt32(reader["FingerprintCount"]) > 0
                            });
                        }
                    }
                }
            }

            return Json(seniors, JsonRequestBehavior.AllowGet);
        }

        // GET: Seniors/Add
        public ActionResult Add()
        {
            return View();
        }

        // POST: Seniors/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(Senior senior, HttpPostedFileBase voters_id)
        {
            try
            {
                // Remove Age from ModelState if it exists (it's calculated, not input)
                ModelState.Remove("Age");

                if (ModelState.IsValid)
                {
                    // Handle voter's ID file upload
                    if (voters_id != null && voters_id.ContentLength > 0)
                    {
                        // Validate file type
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
                        var fileExtension = Path.GetExtension(voters_id.FileName).ToLower();

                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            ModelState.AddModelError("voters_id", "Only JPG, PNG, and PDF files are allowed for Voter's ID");
                            return View(senior);
                        }

                        // Validate file size (max 5MB)
                        if (voters_id.ContentLength > 5 * 1024 * 1024)
                        {
                            ModelState.AddModelError("voters_id", "File size must not exceed 5MB");
                            return View(senior);
                        }

                        var uploadsFolder = Server.MapPath("~/uploads/voters_id");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }

                        var fileName = Guid.NewGuid() + "_" + Path.GetFileName(voters_id.FileName);
                        var filePath = Path.Combine(uploadsFolder, fileName);
                        voters_id.SaveAs(filePath);

                        senior.VotersIdPath = fileName;
                    }

                    // Generate senior ID if not provided
                    if (string.IsNullOrWhiteSpace(senior.SeniorIdNumber))
                    {
                        senior.SeniorIdNumber = GenerateSeniorId();
                    }

                    // Check if senior ID already exists
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Seniors WHERE SeniorIdNumber = @SeniorIdNumber", conn))
                        {
                            cmd.Parameters.AddWithValue("@SeniorIdNumber", senior.SeniorIdNumber);
                            int count = (int)cmd.ExecuteScalar();

                            if (count > 0)
                            {
                                ModelState.AddModelError("SeniorIdNumber", "Senior ID number already exists");
                                return View(senior);
                            }
                        }

                        senior.RegisteredAt = DateTime.Now;

                        // Insert senior
                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO Seniors (SeniorIdNumber, FullName, DateOfBirth, Address, ContactNumber, VotersIdPath, RegisteredAt) 
                            VALUES (@SeniorIdNumber, @FullName, @DateOfBirth, @Address, @ContactNumber, @VotersIdPath, @RegisteredAt);
                            SELECT SCOPE_IDENTITY();", conn))
                        {
                            cmd.Parameters.AddWithValue("@SeniorIdNumber", senior.SeniorIdNumber);
                            cmd.Parameters.AddWithValue("@FullName", senior.FullName ?? "");
                            cmd.Parameters.AddWithValue("@DateOfBirth", senior.DateOfBirth.HasValue ? (object)senior.DateOfBirth.Value : DBNull.Value);
                            cmd.Parameters.AddWithValue("@Address", senior.Address ?? "");
                            cmd.Parameters.AddWithValue("@ContactNumber", senior.ContactNumber ?? "");
                            cmd.Parameters.AddWithValue("@VotersIdPath", senior.VotersIdPath ?? "");
                            cmd.Parameters.AddWithValue("@RegisteredAt", senior.RegisteredAt);

                            senior.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }

                    // Store the new senior ID for fingerprint enrollment
                    ViewBag.NewSeniorId = senior.Id;
                    ViewBag.SuccessMessage = "Senior citizen registered successfully! You can now enroll their fingerprint.";
                    TempData["SuccessMessage"] = "Senior citizen added successfully!";
                    TempData["NewSeniorId"] = senior.Id;

                    // Return view with modal to prompt fingerprint enrollment
                    return View(senior);
                }

                return View(senior);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error adding senior: " + ex.Message);
                return View(senior);
            }
        }

        // Helper method to generate unique senior ID
        private string GenerateSeniorId()
        {
            var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            var randomNum = new Random().Next(100, 999);
            return $"SC-{timestamp.Substring(2)}-{randomNum}";
        }

        // POST: Seniors/AddQuick - For seamless enrollment workflow (returns JSON with senior ID)
        [HttpPost]
        public JsonResult AddQuick(Senior senior, HttpPostedFileBase voters_id)
        {
            try
            {
                // Remove Age from ModelState if it exists (it's calculated, not input)
                ModelState.Remove("Age");

                if (ModelState.IsValid)
                {
                    // Handle voter's ID file upload
                    if (voters_id != null && voters_id.ContentLength > 0)
                    {
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
                        var fileExtension = Path.GetExtension(voters_id.FileName).ToLower();

                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            return Json(new { success = false, message = "Only JPG, PNG, and PDF files are allowed for Voter's ID" });
                        }

                        if (voters_id.ContentLength > 5 * 1024 * 1024)
                        {
                            return Json(new { success = false, message = "File size must not exceed 5MB" });
                        }

                        var uploadsFolder = Server.MapPath("~/uploads/voters_id");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }

                        var fileName = Guid.NewGuid() + "_" + Path.GetFileName(voters_id.FileName);
                        var filePath = Path.Combine(uploadsFolder, fileName);
                        voters_id.SaveAs(filePath);

                        senior.VotersIdPath = fileName;
                    }

                    // Generate senior ID if not provided
                    if (string.IsNullOrWhiteSpace(senior.SeniorIdNumber))
                    {
                        senior.SeniorIdNumber = GenerateSeniorId();
                    }

                    // Check if senior ID already exists
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Seniors WHERE SeniorIdNumber = @SeniorIdNumber", conn))
                        {
                            cmd.Parameters.AddWithValue("@SeniorIdNumber", senior.SeniorIdNumber);
                            int count = (int)cmd.ExecuteScalar();

                            if (count > 0)
                            {
                                return Json(new { success = false, message = "Senior ID number already exists" });
                            }
                        }

                        senior.RegisteredAt = DateTime.Now;

                        // Insert senior
                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO Seniors (SeniorIdNumber, FullName, DateOfBirth, Address, ContactNumber, VotersIdPath, RegisteredAt) 
                            VALUES (@SeniorIdNumber, @FullName, @DateOfBirth, @Address, @ContactNumber, @VotersIdPath, @RegisteredAt);
                            SELECT SCOPE_IDENTITY();", conn))
                        {
                            cmd.Parameters.AddWithValue("@SeniorIdNumber", senior.SeniorIdNumber);
                            cmd.Parameters.AddWithValue("@FullName", senior.FullName ?? "");
                            cmd.Parameters.AddWithValue("@DateOfBirth", senior.DateOfBirth.HasValue ? (object)senior.DateOfBirth.Value : DBNull.Value);
                            cmd.Parameters.AddWithValue("@Address", senior.Address ?? "");
                            cmd.Parameters.AddWithValue("@ContactNumber", senior.ContactNumber ?? "");
                            cmd.Parameters.AddWithValue("@VotersIdPath", senior.VotersIdPath ?? "");
                            cmd.Parameters.AddWithValue("@RegisteredAt", senior.RegisteredAt);

                            senior.Id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }

                    return Json(new { 
                        success = true, 
                        message = "Senior citizen registered successfully!",
                        seniorId = senior.Id,
                        seniorIdNumber = senior.SeniorIdNumber
                    });
                }

                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                return Json(new { success = false, message = "Validation failed: " + string.Join(", ", errors) });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error adding senior: " + ex.Message });
            }
        }

        // GET: Seniors/GetSeniorByIdNumber - Helper for retrieving senior by ID number
        [HttpGet]
        public JsonResult GetSeniorByIdNumber(string idNumber)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    using (SqlCommand cmd = new SqlCommand("SELECT Id, SeniorIdNumber, FullName FROM Seniors WHERE SeniorIdNumber = @IdNumber", conn))
                    {
                        cmd.Parameters.AddWithValue("@IdNumber", idNumber);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return Json(new
                                {
                                    success = true,
                                    Id = reader.GetInt32(0),
                                    SeniorIdNumber = reader.GetString(1),
                                    FullName = reader.GetString(2)
                                }, JsonRequestBehavior.AllowGet);
                            }
                        }
                    }
                }

                return Json(new { success = false, message = "Senior not found" }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Seniors/Edit/5
        public ActionResult Edit(int id)
        {
            Senior senior = null;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                using (SqlCommand cmd = new SqlCommand("SELECT Id, SeniorIdNumber, FullName, DateOfBirth, Address, ContactNumber, VotersIdPath, RegisteredAt FROM Seniors WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            senior = new Senior
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                SeniorIdNumber = reader["SeniorIdNumber"].ToString(),
                                FullName = reader["FullName"].ToString(),
                                DateOfBirth = reader["DateOfBirth"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateOfBirth"]) : null,
                                Address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                ContactNumber = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                VotersIdPath = reader["VotersIdPath"] != DBNull.Value ? reader["VotersIdPath"].ToString() : "",
                                RegisteredAt = Convert.ToDateTime(reader["RegisteredAt"])
                            };
                        }
                    }
                }
            }

            if (senior == null)
            {
                return HttpNotFound();
            }

            return View(senior);
        }

        // POST: Seniors/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Senior senior, HttpPostedFileBase voters_id)
        {
            try
            {
                // Remove Age from ModelState if it exists (it's calculated, not input)
                ModelState.Remove("Age");

                if (ModelState.IsValid)
                {
                    // Get existing voter's ID path if no new file uploaded
                    string existingVotersIdPath = senior.VotersIdPath;

                    // Handle voter's ID file upload
                    if (voters_id != null && voters_id.ContentLength > 0)
                    {
                        // Validate file type
                        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
                        var fileExtension = Path.GetExtension(voters_id.FileName).ToLower();

                        if (!allowedExtensions.Contains(fileExtension))
                        {
                            ModelState.AddModelError("voters_id", "Only JPG, PNG, and PDF files are allowed for Voter's ID");
                            return View(senior);
                        }

                        // Validate file size (max 5MB)
                        if (voters_id.ContentLength > 5 * 1024 * 1024)
                        {
                            ModelState.AddModelError("voters_id", "File size must not exceed 5MB");
                            return View(senior);
                        }

                        var uploadsFolder = Server.MapPath("~/uploads/voters_id");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }

                        var fileName = Guid.NewGuid() + "_" + Path.GetFileName(voters_id.FileName);
                        var filePath = Path.Combine(uploadsFolder, fileName);
                        voters_id.SaveAs(filePath);

                        // Delete old file if exists
                        if (!string.IsNullOrEmpty(existingVotersIdPath))
                        {
                            var oldFilePath = Path.Combine(uploadsFolder, existingVotersIdPath);
                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }

                        senior.VotersIdPath = fileName;
                    }

                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        // Build UPDATE query dynamically based on whether file was uploaded
                        string updateQuery;
                        if (voters_id != null && voters_id.ContentLength > 0)
                        {
                            updateQuery = @"
                                UPDATE Seniors 
                                SET SeniorIdNumber = @SeniorIdNumber, 
                                    FullName = @FullName, 
                                    DateOfBirth = @DateOfBirth, 
                                    Address = @Address, 
                                    ContactNumber = @ContactNumber, 
                                    VotersIdPath = @VotersIdPath 
                                WHERE Id = @Id";
                        }
                        else
                        {
                            updateQuery = @"
                                UPDATE Seniors 
                                SET SeniorIdNumber = @SeniorIdNumber, 
                                    FullName = @FullName, 
                                    DateOfBirth = @DateOfBirth, 
                                    Address = @Address, 
                                    ContactNumber = @ContactNumber 
                                WHERE Id = @Id";
                        }

                        using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@Id", senior.Id);
                            cmd.Parameters.AddWithValue("@SeniorIdNumber", senior.SeniorIdNumber ?? "");
                            cmd.Parameters.AddWithValue("@FullName", senior.FullName ?? "");
                            cmd.Parameters.AddWithValue("@DateOfBirth", senior.DateOfBirth.HasValue ? (object)senior.DateOfBirth.Value : DBNull.Value);
                            cmd.Parameters.AddWithValue("@Address", senior.Address ?? "");
                            cmd.Parameters.AddWithValue("@ContactNumber", senior.ContactNumber ?? "");

                            if (voters_id != null && voters_id.ContentLength > 0)
                            {
                                cmd.Parameters.AddWithValue("@VotersIdPath", senior.VotersIdPath ?? "");
                            }

                            cmd.ExecuteNonQuery();
                        }
                    }

                    TempData["SuccessMessage"] = "Senior citizen updated successfully!";
                    return RedirectToAction("Index");
                }

                return View(senior);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error updating senior: " + ex.Message);
                return View(senior);
            }
        }

        // POST: Seniors/Update - AJAX endpoint for updating senior from Index page
        [HttpPost]
        public JsonResult Update(Senior senior)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(senior.FullName))
                {
                    return Json(new { success = false, message = "Full name is required" });
                }

                if (string.IsNullOrWhiteSpace(senior.SeniorIdNumber))
                {
                    return Json(new { success = false, message = "Senior ID is required" });
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Check if senior ID already exists for another senior
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Seniors WHERE SeniorIdNumber = @SeniorIdNumber AND Id != @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorIdNumber", senior.SeniorIdNumber);
                        cmd.Parameters.AddWithValue("@Id", senior.Id);
                        int count = (int)cmd.ExecuteScalar();

                        if (count > 0)
                        {
                            return Json(new { success = false, message = "Senior ID number already exists" });
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE Seniors 
                        SET SeniorIdNumber = @SeniorIdNumber, 
                            FullName = @FullName, 
                            DateOfBirth = @DateOfBirth, 
                            Address = @Address, 
                            ContactNumber = @ContactNumber 
                        WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", senior.Id);
                        cmd.Parameters.AddWithValue("@SeniorIdNumber", senior.SeniorIdNumber);
                        cmd.Parameters.AddWithValue("@FullName", senior.FullName);
                        cmd.Parameters.AddWithValue("@DateOfBirth", senior.DateOfBirth.HasValue ? (object)senior.DateOfBirth.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Address", senior.Address ?? "");
                        cmd.Parameters.AddWithValue("@ContactNumber", senior.ContactNumber ?? "");

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            return Json(new { success = true, message = "Senior updated successfully" });
                        }
                        else
                        {
                            return Json(new { success = false, message = "Senior not found" });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error updating senior: " + ex.Message });
            }
        }

        // POST: Seniors/UpdateAjax - AJAX endpoint for updating senior from Index page
        [HttpPost]
        public JsonResult UpdateAjax(int id, string fullName, string seniorIdNumber, DateTime? dateOfBirth, string address, string contactNumber)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(fullName))
                {
                    return Json(new { success = false, message = "Full name is required" });
                }

                if (string.IsNullOrWhiteSpace(seniorIdNumber))
                {
                    return Json(new { success = false, message = "Senior ID is required" });
                }

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Check if senior ID already exists for another senior
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Seniors WHERE SeniorIdNumber = @SeniorIdNumber AND Id != @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorIdNumber", seniorIdNumber);
                        cmd.Parameters.AddWithValue("@Id", id);
                        int count = (int)cmd.ExecuteScalar();

                        if (count > 0)
                        {
                            return Json(new { success = false, message = "Senior ID number already exists" });
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE Seniors 
                        SET SeniorIdNumber = @SeniorIdNumber, 
                            FullName = @FullName, 
                            DateOfBirth = @DateOfBirth, 
                            Address = @Address, 
                            ContactNumber = @ContactNumber 
                        WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.Parameters.AddWithValue("@SeniorIdNumber", seniorIdNumber);
                        cmd.Parameters.AddWithValue("@FullName", fullName);
                        cmd.Parameters.AddWithValue("@DateOfBirth", dateOfBirth.HasValue ? (object)dateOfBirth.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Address", address ?? "");
                        cmd.Parameters.AddWithValue("@ContactNumber", contactNumber ?? "");

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            return Json(new { success = true, message = "Senior updated successfully" });
                        }
                        else
                        {
                            return Json(new { success = false, message = "Senior not found" });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error updating senior: " + ex.Message });
            }
        }

        // POST: Seniors/Delete/5
        [HttpPost]
        public JsonResult Delete(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Check if senior exists and get file path
                    string votersIdPath = null;
                    using (SqlCommand cmd = new SqlCommand("SELECT VotersIdPath FROM Seniors WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        var result = cmd.ExecuteScalar();

                        if (result == null)
                        {
                            return Json(new { success = false, message = "Senior not found" });
                        }

                        votersIdPath = result != DBNull.Value ? result.ToString() : null;
                    }

                    // Delete related fingerprints first (if any)
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM Fingerprints WHERE SeniorId = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }

                    // Delete related assistance records (if any)
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM AssistanceRecords WHERE SeniorId = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }

                    // Delete senior
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM Seniors WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }

                    // Delete voter's ID file if exists
                    if (!string.IsNullOrEmpty(votersIdPath))
                    {
                        var uploadsFolder = Server.MapPath("~/uploads/voters_id");
                        var filePath = Path.Combine(uploadsFolder, votersIdPath);
                        if (System.IO.File.Exists(filePath))
                        {
                            try
                            {
                                System.IO.File.Delete(filePath);
                            }
                            catch
                            {
                                // File deletion failed, but we already deleted the record
                                // Log this if you have logging, but don't fail the request
                            }
                        }
                    }
                }

                return Json(new { success = true, message = "Senior deleted successfully" });
            }
            catch (SqlException ex)
            {
                // Check if it's a foreign key constraint violation
                if (ex.Number == 547)
                {
                    return Json(new { success = false, message = "Cannot delete senior: There are related records that must be removed first" });
                }
                return Json(new { success = false, message = "Database error: " + ex.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error deleting senior: " + ex.Message });
            }
        }

        // GET: Seniors/Details/5
        public ActionResult Details(int id)
        {
            Senior senior = null;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Get senior details
                using (SqlCommand cmd = new SqlCommand("SELECT Id, SeniorIdNumber, FullName, DateOfBirth, Address, ContactNumber, VotersIdPath, RegisteredAt FROM Seniors WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            senior = new Senior
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                SeniorIdNumber = reader["SeniorIdNumber"].ToString(),
                                FullName = reader["FullName"].ToString(),
                                DateOfBirth = reader["DateOfBirth"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateOfBirth"]) : null,
                                Address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                ContactNumber = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                VotersIdPath = reader["VotersIdPath"] != DBNull.Value ? reader["VotersIdPath"].ToString() : "",
                                RegisteredAt = Convert.ToDateTime(reader["RegisteredAt"]),
                                Fingerprints = new List<Fingerprint>(),
                                AssistanceRecords = new List<AssistanceRecord>()
                            };
                        }
                    }
                }

                if (senior != null)
                {
                    // Get fingerprints
                    using (SqlCommand cmd = new SqlCommand("SELECT Id, SeniorId, FingerprintTemplate, EnrolledAt FROM Fingerprints WHERE SeniorId = @SeniorId", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorId", id);
                        
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                senior.Fingerprints.Add(new Fingerprint
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    SeniorId = Convert.ToInt32(reader["SeniorId"]),
                                    FingerprintTemplate = (byte[])reader["FingerprintTemplate"],
                                    EnrolledAt = Convert.ToDateTime(reader["EnrolledAt"])
                                });
                            }
                        }
                    }                    // Get assistance records
                    using (SqlCommand cmd = new SqlCommand("SELECT RecordId, SeniorId, Amount, DateOfClaim, ClaimedAt, Status FROM AssistanceRecords WHERE SeniorId = @SeniorId", conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorId", id);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                senior.AssistanceRecords.Add(new AssistanceRecord
                                {
                                    RecordId = Convert.ToInt32(reader["RecordId"]),
                                    SeniorId = Convert.ToInt32(reader["SeniorId"]),
                                    Amount = Convert.ToDecimal(reader["Amount"]),
                                    DateOfClaim = Convert.ToDateTime(reader["DateOfClaim"]),
                                    ClaimedAt = reader["ClaimedAt"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["ClaimedAt"]) : null,
                                    Status = reader["Status"].ToString()
                                });
                            }
                        }
                    }
                }
            }

            if (senior == null)
            {
                return HttpNotFound();
            }

            return View(senior);
        }

        // GET: Seniors/GetSenior/5 - AJAX endpoint for getting a single senior
        [HttpGet]
        public JsonResult GetSenior(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT s.Id, s.SeniorIdNumber, s.FullName, s.DateOfBirth, s.Address, 
                               s.ContactNumber, s.VotersIdPath, s.RegisteredAt,
                               (SELECT COUNT(*) FROM Fingerprints f WHERE f.SeniorId = s.Id) as FingerprintCount
                        FROM Seniors s
                        WHERE s.Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                var senior = new
                                {
                                    id = Convert.ToInt32(reader["Id"]),
                                    seniorIdNumber = reader["SeniorIdNumber"].ToString(),
                                    fullName = reader["FullName"].ToString(),
                                    dateOfBirth = reader["DateOfBirth"] != DBNull.Value ? ((DateTime)reader["DateOfBirth"]).ToString("yyyy-MM-dd") : null,
                                    address = reader["Address"] != DBNull.Value ? reader["Address"].ToString() : "",
                                    contactNumber = reader["ContactNumber"] != DBNull.Value ? reader["ContactNumber"].ToString() : "",
                                    votersIdPath = reader["VotersIdPath"] != DBNull.Value ? reader["VotersIdPath"].ToString() : "",
                                    registeredAt = ((DateTime)reader["RegisteredAt"]).ToString("yyyy-MM-dd"),
                                    fingerprintEnrolled = Convert.ToInt32(reader["FingerprintCount"]) > 0
                                };

                                return Json(new { success = true, data = senior }, JsonRequestBehavior.AllowGet);
                            }
                            else
                            {
                                return Json(new { success = false, message = "Senior not found" }, JsonRequestBehavior.AllowGet);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error retrieving senior: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Seniors/CheckSeniorId - Check if senior ID already exists
        [HttpGet]
        public JsonResult CheckSeniorId(string seniorIdNumber, int? currentId = null)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = currentId.HasValue
                        ? "SELECT COUNT(*) FROM Seniors WHERE SeniorIdNumber = @SeniorIdNumber AND Id != @CurrentId"
                        : "SELECT COUNT(*) FROM Seniors WHERE SeniorIdNumber = @SeniorIdNumber";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@SeniorIdNumber", seniorIdNumber);
                        if (currentId.HasValue)
                        {
                            cmd.Parameters.AddWithValue("@CurrentId", currentId.Value);
                        }

                        int count = (int)cmd.ExecuteScalar();
                        bool exists = count > 0;

                        return Json(new { exists = exists }, JsonRequestBehavior.AllowGet);
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = true, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // GET: Seniors/GetStatistics - Get statistics for dashboard
        [HttpGet]
        public JsonResult GetStatistics()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    var stats = new
                    {
                        totalSeniors = 0,
                        withFingerprint = 0,
                        withoutFingerprint = 0,
                        averageAge = 0,
                        registeredThisMonth = 0,
                        registeredThisYear = 0
                    };

                    // Get total seniors
                    using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM Seniors", conn))
                    {
                        stats = new
                        {
                            totalSeniors = (int)cmd.ExecuteScalar(),
                            withFingerprint = stats.withFingerprint,
                            withoutFingerprint = stats.withoutFingerprint,
                            averageAge = stats.averageAge,
                            registeredThisMonth = stats.registeredThisMonth,
                            registeredThisYear = stats.registeredThisYear
                        };
                    }

                    // Get seniors with fingerprint
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT COUNT(DISTINCT SeniorId) FROM Fingerprints", conn))
                    {
                        stats = new
                        {
                            totalSeniors = stats.totalSeniors,
                            withFingerprint = (int)cmd.ExecuteScalar(),
                            withoutFingerprint = stats.withoutFingerprint,
                            averageAge = stats.averageAge,
                            registeredThisMonth = stats.registeredThisMonth,
                            registeredThisYear = stats.registeredThisYear
                        };
                    }

                    stats = new
                    {
                        totalSeniors = stats.totalSeniors,
                        withFingerprint = stats.withFingerprint,
                        withoutFingerprint = stats.totalSeniors - stats.withFingerprint,
                        averageAge = stats.averageAge,
                        registeredThisMonth = stats.registeredThisMonth,
                        registeredThisYear = stats.registeredThisYear
                    };

                    // Get average age
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT AVG(DATEDIFF(YEAR, DateOfBirth, GETDATE())) 
                        FROM Seniors 
                        WHERE DateOfBirth IS NOT NULL", conn))
                    {
                        var avgAge = cmd.ExecuteScalar();
                        stats = new
                        {
                            totalSeniors = stats.totalSeniors,
                            withFingerprint = stats.withFingerprint,
                            withoutFingerprint = stats.withoutFingerprint,
                            averageAge = avgAge != DBNull.Value ? Convert.ToInt32(avgAge) : 0,
                            registeredThisMonth = stats.registeredThisMonth,
                            registeredThisYear = stats.registeredThisYear
                        };
                    }

                    // Get registered this month
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT COUNT(*) FROM Seniors 
                        WHERE YEAR(RegisteredAt) = YEAR(GETDATE()) 
                        AND MONTH(RegisteredAt) = MONTH(GETDATE())", conn))
                    {
                        stats = new
                        {
                            totalSeniors = stats.totalSeniors,
                            withFingerprint = stats.withFingerprint,
                            withoutFingerprint = stats.withoutFingerprint,
                            averageAge = stats.averageAge,
                            registeredThisMonth = (int)cmd.ExecuteScalar(),
                            registeredThisYear = stats.registeredThisYear
                        };
                    }

                    // Get registered this year
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT COUNT(*) FROM Seniors 
                        WHERE YEAR(RegisteredAt) = YEAR(GETDATE())", conn))
                    {
                        stats = new
                        {
                            totalSeniors = stats.totalSeniors,
                            withFingerprint = stats.withFingerprint,
                            withoutFingerprint = stats.withoutFingerprint,
                            averageAge = stats.averageAge,
                            registeredThisMonth = stats.registeredThisMonth,
                            registeredThisYear = (int)cmd.ExecuteScalar()
                        };
                    }

                    return Json(new { success = true, data = stats }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error retrieving statistics: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
