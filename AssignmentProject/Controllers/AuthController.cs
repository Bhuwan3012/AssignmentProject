using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Org.BouncyCastle.Crypto.Generators;
using System.Data.SqlClient;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace AssignmentProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _config;

        public AuthController(IConfiguration config)
        {
            _config = config;
        }

        // SIGNUP API
        [HttpPost("Signup")]
        public IActionResult Signup([FromBody] RegisterModel model)
        {
            string conStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection con = new SqlConnection(conStr))
            {
                con.Open();

                // Check username exists
                SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Username=@Username", con);
                checkCmd.Parameters.AddWithValue("@Username", model.Username);

                int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                if (count > 0)
                {
                    return BadRequest(new { message = "Username already exists!" });
                }

                // Generate UniqueId
                string uniqueId = GenerateUniqueId(con);

                // Hash Password
                string passwordHash = PasswordHasher.HashPassword(model.Password);

                // Insert user
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO Users (FullName, Username, PasswordHash, UniqueId) VALUES (@FullName,@Username,@PasswordHash,@UniqueId)",
                    con);

                cmd.Parameters.AddWithValue("@FullName", model.FullName);
                cmd.Parameters.AddWithValue("@Username", model.Username);
                cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
                cmd.Parameters.AddWithValue("@UniqueId", uniqueId);

                cmd.ExecuteNonQuery();
            }

            return Ok(new { message = "Signup Successful", uniqueId = "USR" });
        }

        // LOGIN API
        [HttpPost("Login")]
        public IActionResult Login([FromBody] LoginModel model)
        {
            string conStr = _config.GetConnectionString("DefaultConnection");

            int userId = 0;
            string fullName = "";
            string uniqueId = "";
            string storedHash = "";

            using (SqlConnection con = new SqlConnection(conStr))
            {
                con.Open();

                SqlCommand cmd = new SqlCommand("SELECT * FROM Users WHERE Username=@Username", con);
                cmd.Parameters.AddWithValue("@Username", model.Username);

                SqlDataReader dr = cmd.ExecuteReader();

                if (!dr.Read())
                {
                    return Unauthorized(new { message = "Invalid Username or Password" });
                }

                storedHash = dr["PasswordHash"].ToString();

                bool isValidPassword = PasswordHasher.VerifyPassword(model.Password, storedHash);

                if (!isValidPassword)
                {
                    return Unauthorized(new { message = "Invalid Username or Password" });
                }

                userId = Convert.ToInt32(dr["UserId"]);
                fullName = dr["FullName"].ToString();
                uniqueId = dr["UniqueId"].ToString();
            }

            var token = GenerateToken(userId.ToString(), model.Username);

            return Ok(new
            {
                token = token,
                username = model.Username,
                fullName = fullName,
                uniqueId = uniqueId
            });
        }

        // Generate UniqueId like USR001
        private string GenerateUniqueId(SqlConnection con)
        {
            string prefix = "USR";

            SqlCommand cmd = new SqlCommand(
                "SELECT TOP 1 UniqueId FROM Users WHERE UniqueId IS NOT NULL ORDER BY UserId DESC",
                con);

            object lastIdObj = cmd.ExecuteScalar();

            int nextNumber = 1;

            if (lastIdObj != null)
            {
                string lastId = lastIdObj.ToString(); // USR001
                string numericPart = lastId.Substring(3); // 001
                nextNumber = Convert.ToInt32(numericPart) + 1;
            }

            return prefix + nextNumber.ToString("D3");
        }

        // JWT Token
        private string GenerateToken(string userId, string username)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_config["Jwt:Key"]);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, userId),
                    new Claim(ClaimTypes.Name, username)
                }),
                Expires = DateTime.UtcNow.AddHours(5),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature
                )
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        public static class PasswordHasher
        {
            public static string HashPassword(string password)
            {
                return BCrypt.Net.BCrypt.HashPassword(password);
            }

            public static bool VerifyPassword(string enteredPassword, string storedHash)
            {
                return BCrypt.Net.BCrypt.Verify(enteredPassword, storedHash);
            }
        }
    }

    // Models
    public class RegisterModel
    {
        public string FullName { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public class LoginModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }
}

