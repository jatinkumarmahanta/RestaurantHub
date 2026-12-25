const API_BASE_URL = "https://localhost:7056/api";

export interface MenuItem {
  id: number;
  restaurantId: number;
  name: string;
  description: string;
  price: number;
  category: string;
  imageUrl: string;
  isAvailable: boolean;
  createdAtUtc: string;
}

export async function getRestaurantMenu(
  restaurantId: number
): Promise<MenuItem[]> {
  const response = await fetch(
    `${API_BASE_URL}/restaurants/${restaurantId}/menu-items`
  );

  if (!response.ok) {
    throw new Error("Unable to load restaurant menu.");
  }

  return response.json();
}