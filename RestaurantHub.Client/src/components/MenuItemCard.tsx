import type { MenuItem } from "../services/menuService";

interface Props {
  item: MenuItem;
}

function MenuItemCard({ item }: Props) {
  return (
    <div className="menu-item-card">
      <img
        src={item.imageUrl}
        alt={item.name}
        className="menu-item-image"
      />

      <div className="menu-item-content">
        <span className="menu-category">{item.category}</span>

        <h3>{item.name}</h3>

        <p>{item.description}</p>

        <div className="menu-item-footer">
          <strong>₹{item.price.toFixed(2)}</strong>

          <span className={item.isAvailable ? "available" : "unavailable"}>
            {item.isAvailable ? "Available" : "Unavailable"}
          </span>
        </div>
      </div>
    </div>
  );
}

export default MenuItemCard;