
import { Link } from "react-router-dom";

function Navbar() {
  return (
    <nav className="navbar">
      <Link to="/" className="brand">
        <span>🍽️</span>
        <span>RestaurantHub</span>
      </Link>

      <div className="nav-links">
        <Link to="/">Home</Link>
        <a href="/#restaurants">Restaurants</a>
        <a href="/#about">About</a>
      </div>

      <div className="nav-actions">
        <Link to="/login" className="login-btn">
          Login
        </Link>

        <Link to="/register" className="register-btn">
          Register
        </Link>
      </div>
    </nav>
  );
}

export default Navbar;
