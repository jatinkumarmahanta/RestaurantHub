
import Navbar from "../components/Navbar";
import { useAuth } from "../context/useAuth";

function CustomerDashboard() {

  const { logout } = useAuth();

  return (
    <>
      <Navbar />

      <div className="dashboard-container">

        <h1>Welcome to RestaurantHub!</h1>

        <p>You are successfully logged in.</p>

        <div className="dashboard-card">
          <h3>Customer Dashboard</h3>

          <p>
            Your restaurant ordering dashboard will appear here.
          </p>

          <button onClick={logout}>
            Logout
          </button>
        </div>

      </div>
    </>
  );
}

export default CustomerDashboard;
