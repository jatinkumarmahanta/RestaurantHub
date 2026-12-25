import { useState, useEffect, createContext, useContext } from "react";
import {
  Routes,
  Route,
  Link,
  NavLink,
  Navigate,
  useLocation,
  useNavigate,
  useParams,
  useSearchParams,
} from "react-router-dom";
import {
  Utensils,
  ShoppingBag,
  Heart,
  Compass,
  ReceiptText,
  Search,
  MapPin,
  ArrowUpRight,
  ArrowLeft,
  LayoutGrid,
  UserRound,
  SlidersHorizontal,
} from "lucide-react";
import {
  api,
  useAction,
  useData,
  useStored,
  money,
  type Restaurant,
  type Dish,
} from "./services/api";
import { useAuth } from "./context/useAuth";

import Dashboard from "./Dashboard";
import "./App.css";

type Cart = { restaurant: number; items: Record<number, number> };
const empty: Cart = { restaurant: 0, items: {} };
function validImage(url?: string) {
  return (
    url &&
    !url.includes("example.com/") &&
    (/^https?:\/\//i.test(url) || url.startsWith("data:image/jpeg;base64,"))
  );
}
function useShop() {
  const catalog = useData<Restaurant[]>("/restaurants");
  const [storedCart, save] = useStored("rh-cart", empty);
  const [saved, star] = useStored<number[]>("rh-saved", []);
  const cart = storedCart.restaurant > 0 ? storedCart : empty;
  function change(restaurant: number, id: number, quantity: number) {
    if (
      cart.restaurant &&
      cart.restaurant !== restaurant &&
      !confirm("Replace your cart with items from this restaurant?")
    )
      return;
    const items = cart.restaurant === restaurant ? { ...cart.items } : {};
    if (quantity) items[id] = quantity;
    else delete items[id];
    save(Object.keys(items).length ? { restaurant, items } : empty);
  }
  return {
    catalog,
    restaurants: (catalog.data || []).filter(
      (r) => r.id > 0 && r.isActive !== false,
    ),
    cart,
    change,
    clear: () => save(empty),
    saved,
    toggle: (id: number) =>
      star(saved.includes(id) ? saved.filter((n) => n !== id) : [...saved, id]),
  };
}
const Shop = createContext<ReturnType<typeof useShop>>(null!);
export default function App() {
  const shop = useShop(),
    { user, logout, loading } = useAuth(),
    { pathname } = useLocation();
  useEffect(() => {
    void window.scrollTo(0, 0);
  }, [pathname]);
  const staff = user?.roles.some((r) => r !== "Customer");
  const count = Object.values(shop.cart.items).reduce((a, b) => a + b, 0);
  return (
    <Shop.Provider value={shop}>
      <header>
        <nav>
          <Link className="brand" to="/">
            <i>
              <Utensils />
            </i>
            Restaurant<span>Hub</span>
          </Link>
          <div className="links">
            {!staff && (
              <>
                <NavLink to="/">
                  <Compass />
                  Explore
                </NavLink>
                <NavLink to="/saved">
                  <Heart />
                  Saved
                </NavLink>
              </>
            )}
            <NavLink to="/dashboard">
              <ReceiptText />
              {user?.roles.some((r) => r !== "Customer")
                ? "Dashboard"
                : "Orders"}
            </NavLink>
          </div>
          {user ? (
            <button
              className="plain"
              onClick={() => {
                logout();
                shop.clear();
              }}
            >
              Sign out
            </button>
          ) : (
            <Link to="/login">
              <UserRound />
              Sign in
            </Link>
          )}
          {!staff && (
            <Link className="button" to="/cart">
              <ShoppingBag />
              Cart {count > 0 && count}
            </Link>
          )}
        </nav>
      </header>
      <main>
        {loading ? (
          <p>Loading account…</p>
        ) : staff && pathname !== "/dashboard" ? (
          <Navigate to="/dashboard" replace />
        ) : (
          <Routes>
            <Route path="/" element={<Home />} />
            <Route path="/saved" element={<Home savedOnly />} />
            <Route path="/restaurants/:id" element={<Menu />} />
            <Route path="/cart" element={<Menu checkout />} />
            <Route path="/login" element={<Account />} />
            <Route path="/register" element={<Account register />} />
            <Route
              path="/dashboard"
              element={user ? <Dashboard /> : <Navigate to="/login" replace />}
            />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        )}
      </main>
    </Shop.Provider>
  );
}
function Home({ savedOnly = false }: { savedOnly?: boolean }) {
  const { restaurants, saved, toggle, catalog } = useContext(Shop);
  const [params, update] = useSearchParams();
  const query = params.get("q") || "",
    category = params.get("category") || "";
  function filter(key: string, value: string) {
    if (value) params.set(key, value);
    else params.delete(key);
    update(params, { replace: true });
  }
  const [sort, setSort] = useState("");
  const [menus, setMenus] = useState<Record<number, Dish[]>>({});
  useEffect(() => {
    let active = true;
    async function loadMenus() {
      const entries: [number, Dish[]][] = [];
      const rows = (catalog.data || []).filter(
        (r) => r.id > 0 && r.isActive !== false,
      );
      for (let i = 0; active && i < rows.length; i += 4) {
        await Promise.all(
          rows.slice(i, i + 4).map(async (r) => {
            try {
              const dishes = await api<Dish[]>(
                "/restaurants/" + r.id + "/menu-items",
              );
              entries.push([r.id, dishes]);
            } catch {
              /* A restaurant can have no public menu. */
            }
          }),
        );
        if (active) setMenus(Object.fromEntries(entries));
      }
    }
    void loadMenus();
    return () => {
      active = false;
    };
  }, [catalog.data]);
  const labels = Array.from(
    new Set(
      Object.values(menus)
        .flat()
        .map((d) => d.category?.trim() || "")
        .filter((c) => c && c !== "string"),
    ),
  ).sort();
  const list = restaurants.filter(
    (r) =>
      (!savedOnly || saved.includes(r.id)) &&
      (!category ||
        menus[r.id]?.some((d) => d.category?.trim() === category)) &&
      [
        r.name,
        r.address,
        r.description,
        ...(menus[r.id] || []).flatMap((d) => [
          d.category,
          d.name,
          d.description,
        ]),
      ]
        .join(" ")
        .toLowerCase()
        .includes(query.trim().toLowerCase()),
  );
  if (sort)
    list.sort(
      (a, b) => a.name.localeCompare(b.name) * (sort === "az" ? 1 : -1),
    );
  return (
    <>
      {!savedOnly && (
        <>
          <section className="hero">
            <small>LOCAL RESTAURANTS</small>
            <h1>
              What are you
              <br />
              craving <em>today?</em>
            </h1>
            <form
              className="search"
              onSubmit={(e) => {
                e.preventDefault();
                document
                  .getElementById("results")
                  ?.scrollIntoView({ behavior: "smooth" });
              }}
            >
              <Search />
              <input
                type="search"
                aria-label="Search restaurants"
                placeholder="Find food or places"
                value={query}
                onChange={(e) => filter("q", e.target.value)}
              />
              <button>Search</button>
            </form>
          </section>
          {labels.length > 0 && (
            <div className="chips">
              {["", ...labels].map((c) => (
                <button
                  key={c}
                  aria-pressed={category === c}
                  onClick={() => filter("category", category === c ? "" : c)}
                >
                  {!c && <LayoutGrid />}
                  {c || "All dishes"}
                </button>
              ))}
            </div>
          )}
        </>
      )}
      <div className="row" id="results">
        <h2>
          {savedOnly
            ? "Saved restaurants"
            : query || category
              ? "Search results"
              : "Explore restaurants"}
        </h2>
        {list.length > 1 && (
          <label className="sort">
            <SlidersHorizontal />
            <select
              aria-label="Sort restaurants"
              value={sort}
              onChange={(e) => setSort(e.target.value)}
            >
              <option value="">Sort by</option>
              <option value="az">Name A–Z</option>
              <option value="za">Name Z–A</option>
            </select>
          </label>
        )}
      </div>
      <div className="grid">
        {list.map((r) => {
          const dishes = menus[r.id];
          const cover = dishes?.find((d) => validImage(d.imageUrl))?.imageUrl;
          return (
            <article key={r.id}>
              <Link to={"/restaurants/" + r.id}>
                <div className={"art tone" + (r.id % 3)}>
                  <span aria-hidden="true">
                    {r.name
                      .split(/\s+/)
                      .slice(0, 2)
                      .map((w) => w[0])
                      .join("")
                      .toUpperCase()}
                  </span>
                  {cover && (
                    <img
                      key={cover}
                      className="cover"
                      loading="lazy"
                      alt=""
                      src={cover}
                      onError={(e) => (e.currentTarget.hidden = true)}
                    />
                  )}
                </div>
                <div className="info">
                  <div className="row">
                    <h3>{r.name}</h3>
                    <ArrowUpRight />
                  </div>
                  {r.description === "string" ? null : r.description}
                  <p>
                    <MapPin />
                    {r.address === "string" ? "" : r.address}
                  </p>
                  {dishes && (
                    <div className="priceLine">
                      {dishes.length ? (
                        <>
                          <span>
                            {dishes.length}{" "}
                            {dishes.length === 1 ? "dish" : "dishes"}
                          </span>
                          <b>
                            From{" "}
                            {money(Math.min(...dishes.map((d) => d.price)))}
                          </b>
                        </>
                      ) : (
                        "Menu coming soon"
                      )}
                    </div>
                  )}{" "}
                </div>
              </Link>
              <button
                className="heart"
                aria-label={"Save " + r.name}
                aria-pressed={saved.includes(r.id)}
                onClick={() => toggle(r.id)}
              >
                <Heart />
              </button>
            </article>
          );
        })}
      </div>
      {!list.length && (
        <section className="message" role="status">
          {catalog.error ? (
            <>
              <Utensils />
              <h3>Restaurants are temporarily unavailable</h3>
              <p>Check your connection and try again.</p>
              <button onClick={catalog.reload}>Try again</button>
            </>
          ) : !catalog.data ? (
            <p>Loading restaurants...</p>
          ) : savedOnly ? (
            <>
              <Heart />
              <h3>No saved restaurants yet</h3>
              <p>Tap the heart on a restaurant to keep it here.</p>
              <Link className="button" to="/">
                Explore restaurants
              </Link>
            </>
          ) : query || category ? (
            <>
              <Search />
              <h3>No matches found</h3>
              <p>Try another dish or location.</p>
              <button onClick={() => update({})}>Clear filters</button>
            </>
          ) : (
            <>
              <Utensils />
              <h3>No restaurants available yet</h3>
              <p>Check back soon for new menus.</p>
              <button onClick={catalog.reload}>Refresh</button>
            </>
          )}
        </section>
      )}
    </>
  );
}
function Menu({ checkout = false }: { checkout?: boolean }) {
  const { cart, change, clear, restaurants } = useContext(Shop),
    params = useParams(),
    { user } = useAuth(),
    navigate = useNavigate();
  const id = checkout ? cart.restaurant : Number(params.id),
    restaurant: Restaurant | undefined = restaurants.find((r) => r.id === id);
  const { data, error, reload } = useData<Dish[]>(
    id > 0 ? "/restaurants/" + id + "/menu-items" : "",
  );
  const dishes = data;
  const action = useAction();
  if (!Number.isInteger(id) || id <= 0)
    return (
      <>
        <h2>{checkout ? "Your cart is empty" : "Menu unavailable"}</h2>
        <Link to="/">Explore restaurants</Link>
      </>
    );
  if (!dishes)
    return (
      <p>
        {error || "Loading menu…"}{" "}
        {error && <button onClick={reload}>Retry</button>}
      </p>
    );
  const qty = (n: number) => (cart.restaurant === id ? cart.items[n] || 0 : 0);
  const selected = dishes.filter((d) => qty(d.id));
  const missing =
    cart.restaurant === id &&
    selected.length !== Object.keys(cart.items).length;
  return (
    <>
      <Link to={checkout ? "/restaurants/" + id : "/"}>
        <ArrowLeft />
        {checkout ? "Back to menu" : "Restaurants"}
      </Link>
      <h2>
        {checkout ? "Your cart · " : ""}
        {restaurant?.name || "Menu"}
      </h2>
      <p>
        {restaurant?.address}{" "}
        {restaurant?.phoneNumber === "string" ? null : restaurant?.phoneNumber}
      </p>
      {missing && (
        <p>
          Some items are unavailable.{" "}
          <button onClick={clear}>Clear cart</button>
        </p>
      )}
      {!dishes.length && (
        <p>This restaurant has no dishes available right now.</p>
      )}
      {(checkout ? selected : dishes).map((d) => (
        <section className="panel row dish" key={d.id}>
          {validImage(d.imageUrl) && (
            <img
              className="thumb"
              alt=""
              src={d.imageUrl}
              loading="lazy"
              onError={(e) => (e.currentTarget.hidden = true)}
            />
          )}
          <div className="grow">
            {d.category}
            <h3>{d.name}</h3>
            {d.description}
            <p>{money(d.price)}</p>
          </div>
          {qty(d.id) > 0 && (
            <>
              <button
                disabled={action.busy}
                onClick={() => change(id, d.id, qty(d.id) - 1)}
              >
                −
              </button>
              {qty(d.id)}
            </>
          )}
          <button
            disabled={action.busy || qty(d.id) >= 100 || !d.isAvailable}
            onClick={() => change(id, d.id, qty(d.id) + 1)}
          >
            {qty(d.id) ? "+" : "Add +"}
          </button>
        </section>
      ))}
      {!!selected.length && (
        <section className="panel row">
          <strong>
            Subtotal{" "}
            {money(selected.reduce((s, d) => s + d.price * qty(d.id), 0))}
          </strong>
          {!checkout ? (
            <Link className="button" to="/cart">
              View cart
            </Link>
          ) : !user ? (
            <Link className="button" to="/login" state={{ from: "/cart" }}>
              Sign in to order
            </Link>
          ) : (
            <button
              disabled={
                missing || action.busy || !user.roles.includes("Customer")
              }
              onClick={() =>
                action.run(async () => {
                  await api("/orders", "POST", {
                    restaurantId: id,
                    items: selected.map((d) => ({
                      menuItemId: d.id,
                      quantity: qty(d.id),
                    })),
                  });
                  clear();
                  navigate("/dashboard");
                })
              }
            >
              Place order
            </button>
          )}
        </section>
      )}
      <p role="alert">{action.error}</p>
    </>
  );
}
function Account({ register = false }: { register?: boolean }) {
  const { login, user } = useAuth(),
    { state } = useLocation(),
    navigate = useNavigate(),
    action = useAction();
  if (user) return <Navigate to={state?.from || "/dashboard"} replace />;
  return (
    <form
      className="panel account"
      onSubmit={(e) => {
        e.preventDefault();
        const values = Object.fromEntries(
          new FormData(e.currentTarget),
        ) as Record<string, string>;
        action.run(async () => {
          if (register) {
            await api("/auth/register", "POST", values);
            navigate("/login", { state: { ...state, created: true } });
          } else
            await login({ email: values.email, password: values.password });
        });
      }}
    >
      <h2>{register ? "Create account" : "Welcome back"}</h2>
      {!register && state?.created && (
        <p>Account created. Sign in to continue.</p>
      )}
      {register && (
        <label>
          Full name
          <input name="fullName" required maxLength={100} />
        </label>
      )}
      <label>
        Email
        <input type="email" name="email" required />
      </label>
      <label>
        Password
        <input
          type="password"
          name="password"
          required
          minLength={register ? 8 : 1}
        />
      </label>
      <p role="alert">{action.error}</p>
      <button disabled={action.busy}>
        {register ? "Create account" : "Sign in"}
      </button>{" "}
      <Link to={register ? "/login" : "/register"} state={state}>
        {register ? "Sign in" : "Create account"}
      </Link>
    </form>
  );
}
