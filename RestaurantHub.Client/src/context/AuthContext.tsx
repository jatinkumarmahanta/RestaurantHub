import { Auth, type User } from "./useAuth";
import { useState, useEffect, type ReactNode } from "react";
import { api } from "../services/api";
export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, set] = useState<User | null>(null),
    [loading, wait] = useState(!!localStorage.getItem("accessToken"));
  function logout() {
    localStorage.removeItem("accessToken");
    set(null);
  }
  useEffect(() => {
    let active = true;
    window.addEventListener("expired", logout);
    if (localStorage.getItem("accessToken"))
      api<User>("/auth/me")
        .then((u) => {
          if (active) set(u);
        })
        .catch(() => {})
        .finally(() => {
          if (active) wait(false);
        });
    return () => {
      active = false;
      window.removeEventListener("expired", logout);
    };
  }, []);
  async function login(data: { email: string; password: string }) {
    const result = await api<{ accessToken: string }>(
      "/auth/login",
      "POST",
      data,
    );
    localStorage.setItem("accessToken", result.accessToken);
    try {
      set(await api<User>("/auth/me"));
    } catch (e) {
      logout();
      throw e;
    }
  }
  return (
    <Auth.Provider
      value={{ user, loading, isAuthenticated: !!user, logout, login }}
    >
      {children}
    </Auth.Provider>
  );
}
