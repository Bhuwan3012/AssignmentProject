using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Data.SqlClient;
using System.Security.Claims;

namespace AssignmentProject.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TaskApiController : ControllerBase
    {
        private readonly IConfiguration _config;

        public TaskApiController(IConfiguration config)
        {
            _config = config;
        }

        private string GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        private string GetUserName()
        {
            return User.FindFirstValue(ClaimTypes.Name) ?? "User";
        }

        [HttpGet("GetAll")]
        public IActionResult GetAll()
        {
            List<TaskModel> tasks = new List<TaskModel>();
            string conStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection con = new SqlConnection(conStr))
            {
                SqlCommand cmd = new SqlCommand("SELECT * FROM Tasks ORDER BY TaskId DESC", con);
                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    tasks.Add(new TaskModel
                    {
                        TaskId = Convert.ToInt32(dr["TaskId"]),
                        TaskTitle = dr["TaskTitle"].ToString(),
                        TaskDescription = dr["TaskDescription"].ToString(),
                        TaskDueDate = Convert.ToDateTime(dr["TaskDueDate"]),
                        TaskStatus = dr["TaskStatus"].ToString(),
                        TaskRemarks = dr["TaskRemarks"].ToString(),
                        CreatedOn = Convert.ToDateTime(dr["CreatedOn"]),

                        LastUpdatedOn = dr["LastUpdatedOn"] == DBNull.Value ? null : Convert.ToDateTime(dr["LastUpdatedOn"]),

                        CreatedByName = dr["CreatedByName"].ToString(),
                        CreatedById = dr["CreatedById"].ToString(),

                        LastUpdatedByName = dr["LastUpdatedByName"] == DBNull.Value ? null : dr["LastUpdatedByName"].ToString(),
                        LastUpdatedById = dr["LastUpdatedById"] == DBNull.Value ? null : dr["LastUpdatedById"].ToString()
                    });
                }
            }

            return Ok(tasks);
        }

        [HttpPost("Create")]
        public IActionResult Create([FromBody] TaskModel task)
        {
            string conStr = _config.GetConnectionString("DefaultConnection");

            string userId = GetUserId();
            string userName = GetUserName();

            using (SqlConnection con = new SqlConnection(conStr))
            {
                string query = @"INSERT INTO Tasks 
        (TaskTitle, TaskDescription, TaskDueDate, TaskStatus, TaskRemarks,
         CreatedOn, CreatedByName, CreatedById)
        VALUES
        (@TaskTitle, @TaskDescription, @TaskDueDate, @TaskStatus, @TaskRemarks,
         GETDATE(), @CreatedByName, @CreatedById)";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@TaskTitle", task.TaskTitle);
                cmd.Parameters.AddWithValue("@TaskDescription", task.TaskDescription ?? "");
                cmd.Parameters.AddWithValue("@TaskDueDate", task.TaskDueDate);
                cmd.Parameters.AddWithValue("@TaskStatus", task.TaskStatus);
                cmd.Parameters.AddWithValue("@TaskRemarks", task.TaskRemarks ?? "");

                cmd.Parameters.AddWithValue("@CreatedByName", userName);
                cmd.Parameters.AddWithValue("@CreatedById", userId);

                con.Open();
                cmd.ExecuteNonQuery();
            }

            return Ok(new { message = "Task Created Successfully" });
        }

        [HttpPut("Update/{id}")]
        public IActionResult Update(int id, [FromBody] TaskModel task)
        {
            string conStr = _config.GetConnectionString("DefaultConnection");

            string userId = GetUserId();
            string userName = GetUserName();

            using (SqlConnection con = new SqlConnection(conStr))
            {
                string query = @"UPDATE Tasks SET
        TaskTitle=@TaskTitle,
        TaskDescription=@TaskDescription,
        TaskDueDate=@TaskDueDate,
        TaskStatus=@TaskStatus,
        TaskRemarks=@TaskRemarks,
        LastUpdatedOn=GETDATE(),
        LastUpdatedByName=@LastUpdatedByName,
        LastUpdatedById=@LastUpdatedById
        WHERE TaskId=@TaskId AND CreatedById=@CreatedById";

                SqlCommand cmd = new SqlCommand(query, con);

                cmd.Parameters.AddWithValue("@TaskId", id);
                cmd.Parameters.AddWithValue("@CreatedById", userId);

                cmd.Parameters.AddWithValue("@TaskTitle", task.TaskTitle);
                cmd.Parameters.AddWithValue("@TaskDescription", task.TaskDescription ?? "");
                cmd.Parameters.AddWithValue("@TaskDueDate", task.TaskDueDate);
                cmd.Parameters.AddWithValue("@TaskStatus", task.TaskStatus);
                cmd.Parameters.AddWithValue("@TaskRemarks", task.TaskRemarks ?? "");

                cmd.Parameters.AddWithValue("@LastUpdatedByName", userName);
                cmd.Parameters.AddWithValue("@LastUpdatedById", userId);

                con.Open();
                int rows = cmd.ExecuteNonQuery();

                if (rows == 0)
                    return Unauthorized(new { message = "You can update only your own task!" });
            }

            return Ok(new { message = "Task Updated Successfully" });
        }

        // DELETE TASK (ONLY OWNER CAN DELETE)
        [HttpDelete("Delete/{id}")]
        public IActionResult Delete(int id)
        {
            string conStr = _config.GetConnectionString("DefaultConnection");

            string userId = GetUserId();

            using (SqlConnection con = new SqlConnection(conStr))
            {
                SqlCommand cmd = new SqlCommand("DELETE FROM Tasks WHERE TaskId=@TaskId AND CreatedById=@CreatedById", con);

                cmd.Parameters.AddWithValue("@TaskId", id);
                cmd.Parameters.AddWithValue("@CreatedById", userId);

                con.Open();
                int rows = cmd.ExecuteNonQuery();

                if (rows == 0)
                    return Unauthorized(new { message = "You can delete only your own task!" });
            }

            return Ok(new { message = "Task Deleted Successfully" });
        }

        // SEARCH TASK (ALL USERS CAN SEARCH ALL TASKS)
        [HttpGet("Search/{text}")]
        public IActionResult Search(string text)
        {
            List<TaskModel> tasks = new List<TaskModel>();
            string conStr = _config.GetConnectionString("DefaultConnection");

            using (SqlConnection con = new SqlConnection(conStr))
            {
                string query = @"SELECT * FROM Tasks 
                             WHERE TaskTitle LIKE @text OR TaskStatus LIKE @text 
                             OR CreatedByName LIKE @text
                             ORDER BY TaskId DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@text", "%" + text + "%");

                con.Open();
                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    tasks.Add(new TaskModel
                    {
                        TaskId = Convert.ToInt32(dr["TaskId"]),
                        TaskTitle = dr["TaskTitle"].ToString(),
                        TaskDescription = dr["TaskDescription"].ToString(),
                        TaskDueDate = Convert.ToDateTime(dr["TaskDueDate"]),
                        TaskStatus = dr["TaskStatus"].ToString(),
                        TaskRemarks = dr["TaskRemarks"].ToString(),
                        CreatedOn = Convert.ToDateTime(dr["CreatedOn"]),
                        LastUpdatedOn = Convert.ToDateTime(dr["LastUpdatedOn"]),
                        CreatedByName = dr["CreatedByName"].ToString(),
                        CreatedById = dr["CreatedById"].ToString(),
                        LastUpdatedByName = dr["LastUpdatedByName"].ToString(),
                        LastUpdatedById = dr["LastUpdatedById"].ToString()
                    });
                }
            }

            return Ok(tasks);
        }
    }

    public class TaskModel
    {
        public int TaskId { get; set; }
        public string TaskTitle { get; set; }
        public string TaskDescription { get; set; }
        public DateTime TaskDueDate { get; set; }
        public string TaskStatus { get; set; }
        public string TaskRemarks { get; set; }

        public DateTime CreatedOn { get; set; }
        public DateTime? LastUpdatedOn { get; set; }   // nullable

        public string CreatedByName { get; set; }
        public string CreatedById { get; set; }

        public string? LastUpdatedByName { get; set; } // nullable
        public string? LastUpdatedById { get; set; }   // nullable
    }
}

