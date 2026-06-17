using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;

namespace WebApplication11
{
    public partial class Customers : System.Web.UI.Page
    {
        string cs = ConfigurationManager.ConnectionStrings["RestaurantDB"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["adminID"] == null)
            {
                Response.Redirect("AdminLogin.aspx");
                return;
            }

            try
            {
                using (SqlConnection con = new SqlConnection(cs))
                {
                    con.Open();
                    Response.Write("DB connected OK");
                }
            }
            catch (Exception ex)
            {
                Response.Write("DB ERROR: " + ex.Message);
            }

            if (!IsPostBack)
                LoadCustomers();
        }

        public bool IsLocked(object lockedUntil)
        {
            if (lockedUntil == null || lockedUntil == DBNull.Value)
                return false;

            DateTime lockTime = Convert.ToDateTime(lockedUntil);
            DateTime currentTime = DateTime.Now; 
            return lockTime > currentTime;
        }

        void LoadCustomers()
        {
            using (SqlConnection con = new SqlConnection(cs))
            {
                SqlDataAdapter da = new SqlDataAdapter(@"
                    SELECT 
                        CustomerID,
                        FirstName,
                        LastName,
                        Email,
                        Phone,
                        Address,
                        FailedAttempts,
                        LockedUntil
                    FROM Customers", con);

                DataTable dt = new DataTable();
                da.Fill(dt);

                gvCustomers.DataSource = dt;
                gvCustomers.DataBind();
            }
        }

        protected void btnBackAdmin_Click(object sender, EventArgs e)
        {
            Response.Redirect("AdminHome.aspx");
        }

        protected void gvCustomers_RowCommand(object sender, System.Web.UI.WebControls.GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Lock" && e.CommandName != "Unlock")
                return;

            if (!int.TryParse(e.CommandArgument.ToString(), out int id))
                return;

            using (SqlConnection con = new SqlConnection(cs))
            {
                con.Open();

                if (e.CommandName == "Unlock")
                {
                    SqlCommand cmd = new SqlCommand(@"
                        UPDATE Customers
                        SET FailedAttempts = 0,
                            LockedUntil = NULL
                        WHERE CustomerID = @id", con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
                else if (e.CommandName == "Lock")
                {
                    SqlCommand cmd = new SqlCommand(@"
                        UPDATE Customers
                        SET FailedAttempts = 0,
                            LockedUntil = @LU
                        WHERE CustomerID = @id", con);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.Parameters.AddWithValue("@LU", DateTime.Now.AddHours(1));
                    cmd.ExecuteNonQuery();
                }
            }

            LoadCustomers();
        }
    }
}