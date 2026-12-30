import { useState, useEffect } from "react";
export const apiBase = (import.meta.env.VITE_API_URL || "/api").replace(/\/+$/, "");
export async function api<T = unknown>(
  path: string,
  method = "GET",
  body?: unknown,
): Promise<T> {
  const token = localStorage.getItem("accessToken");
  const auth = token && !path.startsWith("/auth/l");
  const response = await fetch(
    apiBase + path,
    {
      method,
      headers: {
        ...(auth ? { Authorization: "Bearer " + token } : {}),
        ...(body ? { "Content-Type": "application/json" } : {}),
      },
      body: JSON.stringify(body),
    },
  );
  if (
    response.status === 401 &&
    auth &&
    localStorage.getItem("accessToken") === token
  )
    window.dispatchEvent(new Event("expired"));
  if (response.ok && path.endsWith("/pdf")) return (await response.blob()) as T;
  const data = await response.json().catch(() => null);
  if (!response.ok)
    throw Error(
      data?.message ||
        (data?.errors && Object.values(data.errors).flat().join(" ")) ||
        (response.status >= 500
          ? "RestaurantHub is offline. Try again shortly."
          : "Request failed (" + response.status + ")"),
    );
  return data;
}
export function useData<T>(path: string, interval = 0) {
  const [state, set] = useState<{ path: string; data?: T; error?: string }>({
    path,
  });
  const [version, bump] = useState(0);
  useEffect(() => {
    let active = true;
    let pending = false;
    async function read() {
      if (pending || (interval && document.hidden)) return;
      pending = true;
      try {
        const data = await api<T>(path);
        if (active) set({ path, data });
      } catch (e) {
        if (active) set({ path, error: (e as Error).message });
      } finally {
        pending = false;
      }
    }
    if (path) void read();
    const timer = interval && setInterval(read, interval);
    if (interval && path) document.addEventListener("visibilitychange", read);
    return () => {
      active = false;
      document.removeEventListener("visibilitychange", read);
      clearInterval(timer);
    };
  }, [path, version, interval]);
  return {
    ...(state.path === path ? state : {}),
    reload: () => bump((v) => v + 1),
  };
}
export function useAction() {
  const [busy, set] = useState(false),
    [error, fail] = useState("");
  async function run(fn: () => Promise<void>) {
    if (busy) return;
    set(true);
    fail("");
    try {
      await fn();
    } catch (e) {
      fail((e as Error).message);
    } finally {
      set(false);
    }
  }
  return { busy, error, run };
}
export function useStored<T>(key: string, initial: T) {
  const [value, set] = useState<T>(() => {
    try {
      return JSON.parse(localStorage.getItem(key) ?? "null") ?? initial;
    } catch {
      return initial;
    }
  });
  return [
    value,
    (next: T) => {
      localStorage.setItem(key, JSON.stringify(next));
      set(next);
    },
  ] as const;
}
export const money = (value: number) =>
  "₹" + value.toLocaleString("en-IN", { maximumFractionDigits: 2 });
export type Restaurant = {
  id: number;
  name: string;
  address: string;
  description?: string;
  phoneNumber?: string;
  isActive: boolean;
};
export type Dish = {
  id: number;
  name: string;
  description?: string;
  price: number;
  category?: string;
  imageUrl?: string;
  isAvailable: boolean;
};
