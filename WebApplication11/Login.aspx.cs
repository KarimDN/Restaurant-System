using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.UI;

namespace WebApplication11
{
    public partial class Login : Page
    {
        private string cs = ConfigurationManager.ConnectionStrings["RestaurantDB"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text.Trim();

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ShowError("Please enter your email and password.");
                return;
            }

            using (SqlConnection conn = new SqlConnection(cs))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand(@"
                    SELECT CustomerID, FirstName, Password, FailedAttempts, LockedUntil
                    FROM Customers
                    WHERE Email = @Email", conn);

                cmd.Parameters.AddWithValue("@Email", email);

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        ShowError("Invalid email or password.");
                        return;
                    }

                    int customerID = Convert.ToInt32(reader["CustomerID"]);
                    int failedAttempts = Convert.ToInt32(reader["FailedAttempts"]);
                    string firstName = reader["FirstName"].ToString();
                    string storedHash = reader["Password"].ToString();

                    DateTime? lockedUntil =
                        reader["LockedUntil"] == DBNull.Value
                        ? (DateTime?)null
                        : Convert.ToDateTime(reader["LockedUntil"]);

                    reader.Close();

               
                    if (lockedUntil.HasValue && DateTime.Now < lockedUntil.Value)
                    {
                        int minutesLeft = (int)(lockedUntil.Value - DateTime.Now).TotalMinutes + 1;
                        ShowError($"Account locked. Try again in {minutesLeft} minute(s).");
                        return;
                    }

              
                    if (PasswordHelper.Verify(password, storedHash))
                    {
                        SqlCommand reset = new SqlCommand(@"
                            UPDATE Customers
                            SET FailedAttempts = 0,
                                LockedUntil = NULL
                            WHERE CustomerID = @ID", conn);

                        reset.Parameters.AddWithValue("@ID", customerID);
                        reset.ExecuteNonQuery();

                        Session["CustomerID"] = customerID;
                        Session["FirstName"] = firstName;

                        Response.Redirect("Home.aspx");
                        return;
                    }

                 
                    failedAttempts++;

                    SqlCommand update;

                    if (failedAttempts >= 5)
                    {
                        DateTime lockTime = DateTime.Now.AddHours(1);

                        update = new SqlCommand(@"
                            UPDATE Customers
                            SET FailedAttempts = @Attempts,
                                LockedUntil = @LockedUntil
                            WHERE CustomerID = @ID", conn);

                        update.Parameters.AddWithValue("@LockedUntil", lockTime);
                        ShowError("Too many failed attempts. Account locked for 1 hour.");
                    }
                    else
                    {
                        update = new SqlCommand(@"
                            UPDATE Customers
                            SET FailedAttempts = @Attempts
                            WHERE CustomerID = @ID", conn);

                        int remaining = 5 - failedAttempts;
                        ShowError($"Invalid password. {remaining} attempts remaining.");
                    }

                    update.Parameters.AddWithValue("@Attempts", failedAttempts);
                    update.Parameters.AddWithValue("@ID", customerID);
                    update.ExecuteNonQuery();
                }
            }
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
            lblError.Visible = true;
        }
    }
}