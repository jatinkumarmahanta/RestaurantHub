
import { useEffect, useState } from "react";
import RestaurantCard from "./RestaurantCard";
import { apiBase } from "../services/api";

interface Restaurant {
  id: number;
  name: string;
  description: string;
  address: string;
  phoneNumber: string;
  isActive: boolean;
  createdAtUtc: string;
}

interface RestaurantListProps {
  searchTerm: string;
}

function RestaurantList({ searchTerm }: RestaurantListProps) {

  const [restaurants, setRestaurants] = useState<Restaurant[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {

    const fetchRestaurants = async () => {
      try {
        const response = await fetch(
          apiBase + "/Restaurants"
        );

        if (!response.ok) {
          throw new Error("Failed to fetch restaurants.");
        }

        const data: Restaurant[] = await response.json();

        setRestaurants(
          data.filter(restaurant => restaurant.isActive)
        );

      } catch (error) {
        setError(
          error instanceof Error
            ? error.message
            : "Something went wrong."
        );
      } finally {
        setLoading(false);
      }
    };

    fetchRestaurants();

  }, []);

  const filteredRestaurants = restaurants.filter(restaurant =>
    restaurant.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
    restaurant.description.toLowerCase().includes(searchTerm.toLowerCase()) ||
    restaurant.address.toLowerCase().includes(searchTerm.toLowerCase())
  );

  if (loading) {
    return <p>Loading restaurants...</p>;
  }

  if (error) {
    return <p className="error-message">{error}</p>;
  }

  return (
    <section className="restaurants-section" id="restaurants">

      <h2>Popular Restaurants</h2>

      <p className="section-description">
        Discover the best restaurants around you.
      </p>

      <div className="restaurant-grid">

        {filteredRestaurants.map(restaurant => (
          <RestaurantCard
  key={restaurant.id}
  id={restaurant.id}
  name={restaurant.name}
  description={restaurant.description}
  address={restaurant.address}
  phoneNumber={restaurant.phoneNumber}
/>
        ))}

      </div>

      {filteredRestaurants.length === 0 && (
        <p>No matching restaurants found.</p>
      )}

    </section>
  );
}

export default RestaurantList;
