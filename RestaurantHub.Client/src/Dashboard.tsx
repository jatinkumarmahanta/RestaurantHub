import { QRCodeSVG } from "qrcode.react";
import { useState, type FormEvent } from "react";
import { useAuth } from "./context/useAuth";
import {
  api,
  useAction,
  useData,
  money,
  type Restaurant,
  type Dish,
} from "./services/api";
type Order = {
  assignedChefId?: string;
  id: number;
  restaurantId: number;
  createdAtUtc: string;
  status: number | string;
  totalAmount: number;
  items: { quantity: number; menuItemName: string; lineTotal: number }[];
};
const statuses = [
  "",
  "Pending",
  "Accepted",
  "Rejected",
  "Preparing",
  "Ready",
  "Completed",
  "Cancelled",
];
const transitions: Record<string, Record<string, string[]>> = {
  Customer: { Pending: ["cancel"] },
  Manager: { Pending: ["accept", "reject"], Ready: ["complete"] },
  Chef: { Accepted: ["start-preparing"], Preparing: ["mark-ready"] },
};
export default function Dashboard() {
  const { user } = useAuth();
  const roles = user!.roles.filter((r) => Object.hasOwn(transitions, r));
  const [tab, select] = useState(roles[0]);
  if (user!.roles.includes("PlatformAdmin")) return <Admin />;
  return (
    <>
      <h2>{user!.fullName || user!.email}</h2>
      <p>
        {user!.roles.join(", ")} · ID {user!.userId}
      </p>
      <div className="tabs">
        {roles.map((r) => (
          <button key={r} disabled={r === tab} onClick={() => select(r)}>
            {r === "Customer" ? "My" : r} orders
          </button>
        ))}
        {roles.includes("Manager") && (
          <button onClick={() => select("Manage")}>Manage restaurants</button>
        )}
      </div>
      {tab === "Manage" ? (
        <Manage />
      ) : tab ? (
        <Orders key={tab} role={tab} />
      ) : (
        <p>No order permissions.</p>
      )}
    </>
  );
}
function Orders({ role }: { role: string }) {
  const customer = role === "Customer",
    base = customer ? "/orders" : "/" + role.toLowerCase() + "/orders";
  const { data, error, reload } = useData<Order[]>(
    base + (customer ? "/my-orders" : ""),
    15000,
  );
  const action = useAction();
  async function download(id: number) {
    const url = URL.createObjectURL(
      await api<Blob>("/invoices/orders/" + id + "/pdf"),
    );
    const a = document.createElement("a");
    a.href = url;
    a.download = "Invoice-" + id + ".pdf";
    a.click();
    setTimeout(() => URL.revokeObjectURL(url), 30000);
  }
  return (
    <>
      <div className="row">
        <p>
          {error ||
            (!data
              ? "Loading…"
              : data.length
                ? data.length + " orders"
                : "No orders yet.")}
        </p>
        <button className="plain" onClick={reload}>
          Refresh
        </button>
      </div>
      <p role="alert">{action.error}</p>
      {data?.map((o) => {
        const status = statuses[Number(o.status)] || String(o.status);
        return (
          <section className="panel" key={o.id}>
            <div className="row">
              <h3>Order #{o.id}</h3>
              <strong>{status}</strong>
            </div>
            <p>
              Restaurant #{o.restaurantId} ·{" "}
              {new Date(o.createdAtUtc).toLocaleString()}
            </p>
            {role === "Manager" &&
              (status === "Accepted" ||
                (status === "Preparing" && !o.assignedChefId)) && (
                <Assign order={o} reload={reload} />
              )}
            {o.items.map((item, i) => (
              <p key={i} className="row">
                {item.quantity} × {item.menuItemName}
                <span>{money(item.lineTotal)}</span>
              </p>
            ))}
            <div className="row">
              <strong>{money(o.totalAmount)}</strong>
              {transitions[role][status]?.map((step) => (
                <button
                  key={step}
                  disabled={action.busy}
                  onClick={() =>
                    action.run(async () => {
                      if (
                        ["cancel", "reject"].includes(step) &&
                        !confirm(step + " order #" + o.id + "?")
                      )
                        return;
                      await api(base + "/" + o.id + "/" + step, "PATCH");
                      reload();
                    })
                  }
                >
                  {step.replace("-", " ")}
                </button>
              ))}
              {customer && status === "Completed" && (
                <button
                  disabled={action.busy}
                  onClick={() => action.run(() => download(o.id))}
                >
                  Download invoice
                </button>
              )}
            </div>
          </section>
        );
      })}
    </>
  );
}
function fields(e: FormEvent<HTMLFormElement>) {
  e.preventDefault();
  return Object.fromEntries(new FormData(e.currentTarget)) as Record<
    string,
    string
  >;
}
function Manage() {
  const list = useData<Restaurant[]>("/restaurants/my-restaurants");
  const [id, choose] = useState(0);
  const current = id || list.data?.[0]?.id;
  return (
    <>
      {list.error}
      {list.data?.length === 0 && (
        <p>No restaurant assigned. Contact your administrator.</p>
      )}
      {current && (
        <>
          <select
            aria-label="Restaurant"
            value={current}
            onChange={(e) => choose(Number(e.target.value))}
          >
            {list.data?.map((r) => (
              <option value={r.id} key={r.id}>
                {r.name}
              </option>
            ))}
          </select>
          <Settings key={current} id={current} />
        </>
      )}
    </>
  );
}
type Chef = { chefId: string; chefName: string; email: string };
type Gst = { isGstEnabled: boolean; gstRate: number; gstin?: string };
function Settings({ id }: { id: number }) {
  const base = "/manager/restaurants/" + id,
    menu = "/restaurants/" + id + "/menu-items";
  const dishes = useData<Dish[]>(menu),
    chefs = useData<Chef[]>(base + "/chefs"),
    gst = useData<Gst>(base + "/gst");
  const [edit, setEdit] = useState<Dish>(),
    [message, setMessage] = useState("");
  const action = useAction();
  function submit(
    path: string,
    method: string,
    body?: unknown,
    done?: () => void,
    photo?: File,
  ) {
    setMessage("");
    action.run(async () => {
      if (photo?.size)
        body = { ...(body as Dish), imageUrl: await resize(photo) };
      await api(path, method, body);
      done?.();
      setMessage("Changes saved.");
      if (path.startsWith(menu)) dishes.reload();
      else if (path.includes("/chefs")) chefs.reload();
      else gst.reload();
    });
  }
  function availability(key: number, isAvailable: boolean) {
    submit(menu + "/" + key + "/availability", "PATCH", { isAvailable });
  }
  const g = gst.data;
  return (
    <fieldset disabled={action.busy}>
      <MenuCode id={id} />
      <p className="feedback" role="status">
        {action.error || message}
      </p>
      <details className="panel">
        <summary>Kitchen team</summary>
        <form
          onSubmit={(e) => {
            const form = e.currentTarget;
            submit(base + "/chefs", "POST", fields(e), () => form.reset());
          }}
        >
          <Credentials role="Chef" />
          <button>Create chef</button>
        </form>
        {chefs.error}
        {chefs.data?.map((c) => (
          <p key={c.chefId} className="row">
            {c.chefName} {c.email}
            <button
              onClick={() => {
                if (confirm("Remove chef?"))
                  submit(
                    base + "/chefs/" + encodeURIComponent(c.chefId),
                    "DELETE",
                  );
              }}
            >
              Remove
            </button>
          </p>
        ))}
        <form
          onSubmit={(e) => {
            const form = e.currentTarget,
              v = fields(e);
            submit(
              base + "/chefs/" + encodeURIComponent(v.chefId.trim()),
              "POST",
              undefined,
              () => form.reset(),
            );
          }}
        >
          <label>
            Chef user ID
            <input required name="chefId" />
          </label>
          <button>Assign chef</button>
        </form>
      </details>
      <details className="panel">
        <summary>GST settings</summary>
        {gst.error}
        {g && (
          <form
            key={JSON.stringify(g)}
            onSubmit={(e) => {
              const v = fields(e);
              submit(base + "/gst", "PUT", {
                isGstEnabled: !!v.enabled,
                gstRate: Number(v.rate),
                gstin: v.gstin || null,
              });
            }}
          >
            <label>
              <input
                type="checkbox"
                defaultChecked={g.isGstEnabled}
                name="enabled"
              />{" "}
              Enable GST
            </label>
            <label>
              GST rate (%)
              <input
                type="number"
                min="0"
                max="100"
                step="0.01"
                required
                name="rate"
                defaultValue={g.gstRate}
              />
            </label>
            <label>
              GSTIN
              <input
                name="gstin"
                minLength={15}
                maxLength={15}
                defaultValue={g.gstin}
              />
            </label>
            <button>Save settings</button>
          </form>
        )}
      </details>
      <form
        id="editor"
        className="panel"
        key={edit?.id || 0}
        onSubmit={(e) => {
          const form = e.currentTarget,
            v = fields(e);
          const photo =
            form.querySelector<HTMLInputElement>("input[type=file]")
              ?.files?.[0];
          submit(
            edit ? menu + "/" + edit.id : menu,
            edit ? "PUT" : "POST",
            {
              ...v,
              price: Number(v.price),
              imageUrl: v.imageUrl || (v.keep ? edit?.imageUrl : null),
            },
            () => {
              form.reset();
              setEdit(undefined);
            },
            photo,
          );
        }}
      >
        <h3>{edit ? "Edit dish" : "Add dish"}</h3>
        <label>
          Name
          <input name="name" required defaultValue={edit?.name} />
        </label>
        <label>
          Price (₹)
          <input
            name="price"
            required
            type="number"
            min=".01"
            step=".01"
            defaultValue={edit?.price}
          />
        </label>
        <label>
          Category
          <input name="category" defaultValue={edit?.category} />
        </label>
        <label>
          Description
          <input name="description" defaultValue={edit?.description} />
        </label>
        <label>
          Dish photo (JPEG, PNG or WebP, up to 8 MB)
          <input type="file" accept="image/jpeg,image/png,image/webp" />
        </label>
        {edit?.imageUrl?.startsWith("data:") && (
          <label>
            <img width="100" src={edit.imageUrl} alt={edit.name} />
            <input type="checkbox" name="keep" defaultChecked /> Keep current
            photo
          </label>
        )}
        <label>
          Image URL (optional, uploaded photo takes priority)
          <input
            type="url"
            name="imageUrl"
            defaultValue={
              edit?.imageUrl?.startsWith("data:") ? "" : edit?.imageUrl
            }
          />
        </label>
        <button>Save dish</button>
        {edit && (
          <button type="button" onClick={() => setEdit(undefined)}>
            Cancel
          </button>
        )}
      </form>
      <h3>Available dishes</h3>
      {dishes.error}
      {dishes.data?.map((d) => (
        <div key={d.id} className="panel tabs">
          <strong>
            {d.imageUrl && <img width="60" src={d.imageUrl} alt="" />} #{d.id}{" "}
            {d.name} · {money(d.price)}
          </strong>
          <button
            onClick={() => {
              setEdit(d);
              document.getElementById("editor")?.scrollIntoView();
            }}
          >
            Edit
          </button>
          <button
            onClick={() => {
              if (
                confirm(
                  "Keep ID " + d.id + " to restore this dish later. Hide it?",
                )
              )
                availability(d.id, false);
            }}
          >
            Hide
          </button>
          <button
            onClick={() => {
              if (confirm("Delete " + d.name + "?"))
                submit(menu + "/" + d.id, "DELETE", undefined, () =>
                  setEdit(undefined),
                );
            }}
          >
            Delete
          </button>
        </div>
      ))}
      <form
        className="panel"
        onSubmit={(e) => availability(Number(fields(e).id), true)}
      >
        <label>
          Hidden dish ID
          <input name="id" type="number" min="1" required />
        </label>
        <button>Restore availability</button>
      </form>
    </fieldset>
  );
}

function Credentials({ role }: { role: string }) {
  return (
    <>
      <label>
        {role} name
        <input required name="fullName" maxLength={100} />
      </label>
      <label>
        Email
        <input required type="email" name="email" />
      </label>
      <label>
        Password
        <input
          required
          type="password"
          autoComplete="new-password"
          name="password"
          minLength={8}
        />
      </label>
      <small>
        Use 8+ characters with uppercase, lowercase, a number and a symbol.
      </small>
    </>
  );
}

function Admin() {
  const action = useAction(),
    [created, set] = useState<Restaurant>();
  return (
    <>
      <h2>Restaurant onboarding</h2>
      <form
        className="panel"
        onSubmit={(e) => {
          const form = e.currentTarget;
          const { fullName, email, password, ...restaurant } = fields(e);
          set(undefined);
          action.run(async () => {
            set(
              await api<Restaurant>("/admin/restaurants", "POST", {
                restaurant,
                manager: { fullName, email, password },
              }),
            );
            form.reset();
          });
        }}
      >
        <label>
          Restaurant name
          <input name="name" required />
        </label>
        <label>
          Address
          <input name="address" required />
        </label>
        <label>
          Phone number
          <input name="phoneNumber" type="tel" />
        </label>
        <label>
          Description
          <input name="description" />
        </label>
        <Credentials role="Manager" />
        <button disabled={action.busy}>Create restaurant and manager</button>
        <p role="alert">{action.error}</p>
      </form>
      {created && (
        <section className="panel">
          <h3>{created.name} is ready</h3>
          <p>The manager can sign in and add dishes and chefs.</p>
          <MenuCode id={created.id} />
        </section>
      )}
    </>
  );
}

function Assign({ order, reload }: { order: Order; reload: () => void }) {
  const chefs = useData<Chef[]>(
      "/manager/restaurants/" + order.restaurantId + "/chefs",
    ),
    action = useAction();
  return (
    <div>
      <label>
        Assigned chef
        <select
          disabled={action.busy}
          value={order.assignedChefId || ""}
          onChange={(e) => {
            const chefId = e.target.value;
            action.run(async () => {
              await api("/manager/orders/" + order.id + "/chef", "PATCH", {
                chefId,
              });
              reload();
            });
          }}
        >
          <option disabled value="">
            Choose a chef
          </option>
          {chefs.data?.map((c) => (
            <option key={c.chefId} value={c.chefId}>
              {c.chefName} ({c.email})
            </option>
          ))}
        </select>
      </label>
      {chefs.data?.length === 0 && (
        <p>Add a chef under Manage restaurants → Kitchen team.</p>
      )}
      <p role="alert">{action.error || chefs.error}</p>
    </div>
  );
}

function MenuCode({ id }: { id: number }) {
  const link = new URL(
    "/restaurants/" + id,
    import.meta.env.VITE_PUBLIC_URL || location.origin,
  );
  return (
    <details className="panel">
      <summary>Menu QR code</summary>
      <QRCodeSVG
        id={"qr-" + id}
        value={link.href}
        size={220}
        marginSize={4}
        level="M"
      />
      <p>
        <a href={link.href} target="_blank" rel="noreferrer">
          {link.href}
        </a>
      </p>
      {["localhost", "127.0.0.1", "[::1]"].includes(link.hostname) && (
        <p>
          Phone scanning requires a reachable site. Set VITE_PUBLIC_URL before
          printing.
        </p>
      )}
      <button
        type="button"
        onClick={() => {
          const svg = document.getElementById("qr-" + id)!;
          const a = document.createElement("a");
          a.download = "menu-" + id + ".svg";
          a.href =
            "data:image/svg+xml;charset=utf-8," +
            encodeURIComponent(new XMLSerializer().serializeToString(svg));
          a.click();
        }}
      >
        Download QR code
      </button>
    </details>
  );
}

async function resize(file: File) {
  if (
    file.size > 8 * 1024 * 1024 ||
    !["image/jpeg", "image/png", "image/webp"].includes(file.type)
  )
    throw Error("Choose a JPEG, PNG or WebP up to 8 MB.");
  const image = await createImageBitmap(file);
  try {
    const scale = Math.min(1, 800 / Math.max(image.width, image.height));
    const canvas = document.createElement("canvas");
    canvas.width = Math.max(1, Math.round(image.width * scale));
    canvas.height = Math.max(1, Math.round(image.height * scale));
    const ctx = canvas.getContext("2d")!;
    ctx.fillStyle = "white";
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    ctx.drawImage(image, 0, 0, canvas.width, canvas.height);
    return canvas.toDataURL("image/jpeg", 0.78);
  } finally {
    image.close();
  }
}
