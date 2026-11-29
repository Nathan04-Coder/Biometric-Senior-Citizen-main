using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;
using CitizenAssistance.Models;

namespace CitizenAssistance.Controllers
{
    public class AccountController : Controller
    {
        private readonly string connectionString = @"Data Source=(LocalDB)\MSSQLLocalDB;AttachDbFilename=|DataDirectory|\Database2.mdf;Integrated Security=True";

        // GET: Account/Login
        [AllowAnonymous]
        public ActionResult Login()
        {
            // If already authenticated, redirect to dashboard
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // Find admin by username
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        string query = "SELECT Id, Username, PasswordHash FROM Admins WHERE Username = @Username";
                        
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@Username", model.Username);
                            
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    int adminId = Convert.ToInt32(reader["Id"]);
                                    string username = reader["Username"].ToString();
                                    string storedPassword = reader["PasswordHash"].ToString();
                                    
                                    if (VerifyPassword(model.Password, storedPassword))
                                    {
                                        // Create authentication ticket
                                        FormsAuthentication.SetAuthCookie(model.Username, model.RememberMe);

                                        // Store admin info in session
                                        Session["AdminId"] = adminId;
                                        Session["AdminUsername"] = username;

                                        // Debug logging
                                        System.Diagnostics.Debug.WriteLine($"Login successful for user: {username}, redirecting to Dashboard");

                                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                                        {
                                            return Redirect(returnUrl);
                                        }

                                        return RedirectToAction("Index", "Dashboard");
                                    }
                                    else
                                    {
                                        System.Diagnostics.Debug.WriteLine($"Password verification failed for user: {username}");
                                    }
                                }
                                else
                                {
                                    System.Diagnostics.Debug.WriteLine($"User not found: {model.Username}");
                                }
                            }
                        }
                    }

                    ModelState.AddModelError("", "Invalid username or password");
                }
                catch (Exception ex)
                {
                    // Log the actual error for debugging
                    System.Diagnostics.Debug.WriteLine($"Login error: {ex.Message}");
                    ModelState.AddModelError("", "Connection error: " + ex.Message);
                }
            }

            return View(model);
        }

        // GET: Account/Logout
        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Login", "Account");
        }

        private bool VerifyPassword(string inputPassword, string storedPassword)
        {
            // For now, simple comparison
            // In production, use proper password hashing (BCrypt, PBKDF2, etc.)
            return inputPassword == storedPassword;
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
        }
    }
}
