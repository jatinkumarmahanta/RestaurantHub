import { useEffect, useState } from "react";
import { useParams } from "react-router-dom";
import MenuItemCard from "../components/MenuItemCard";
import {
  getRestaurantMenu,
  type MenuItem,
} from "../services/menuService";
import Navbar from "../components/Navbar";

function RestaurantDetails() {
  const { restaurantId } = useParams<{ restaurantId: string }>();

  const [menuItems, setMenuItems] = useState<MenuItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    async function loadMenu() {
      try {
        if (!restaurantId || !Number.isInteger(Number(restaurantId))) {
          throw new Error("Invalid restaurant ID.");
        }

        const data = await getRestaurantMenu(Number(restaurantId));
        setMenuItems(data);
      } catch (err) {
        setError(
          err instanceof Error ? err.message : "Something went wrong."
        );
      } finally {
        setLoading(false);
      }
    }

    loadMenu();
  }, [restaurantId]);

  return (
    <>
      <Navbar />

      <main className="restaurant-details-page">
        <h1>Restaurant Menu</h1>

        {loading && <p>Loading menu...</p>}

        {error && <p className="error-message">{error}</p>}

        {!loading && !error && menuItems.length === 0 && (
          <p>No menu items available.</p>
        )}

        {!loading && !error && menuItems.length > 0 && (
          <div className="menu-grid">
            {menuItems.map((item) => (
              <MenuItemCard key={item.id} item={item} />
            ))}
          </div>
        )}
      </main>
    </>
  );
}

export default RestaurantDetails;