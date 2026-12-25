
import { Link } from "react-router-dom";

interface RestaurantCardProps {
  id: number;
  name: string;
  description: string;
  address: string;
  phoneNumber: string;
}

function RestaurantCard({
  id,
  name,
  description,
  address,
  phoneNumber
}: RestaurantCardProps) {
  return (
    <Link
      to={`/restaurants/${id}`}
      className="restaurant-card-link"
    >
      <div className="restaurant-card">

        <div className="restaurant-image-placeholder">
          🍽️
        </div>

        <div className="restaurant-info">
          <h3>{name}</h3>

          <p>{description}</p>

          <p className="restaurant-address">
            📍 {address}
          </p>

          <div className="restaurant-meta">
            <span>📞 {phoneNumber}</span>
          </div>

          <span className="view-menu-link">
            View Menu →
          </span>
        </div>

      </div>
    </Link>
  );
}

export default RestaurantCard;
