import { createContext, useContext } from "react";
export type User = {
  fullName: string;
  email: string;
  roles: string[];
  userId: string;
};
export const Auth = createContext<{
  user: User | null;
  loading: boolean;
  isAuthenticated: boolean;
  logout: () => void;
  login: (data: { email: string; password: string }) => Promise<void>;
} | null>(null);
export function useAuth() {
  const value = useContext(Auth);
  if (!value) throw Error("AuthProvider missing");
  return value;
}
