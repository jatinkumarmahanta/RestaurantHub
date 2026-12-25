// @vitest-environment jsdom
import { test, expect, afterEach, vi } from "vitest";
import {
  render,
  fireEvent,
  screen,
  cleanup,
  waitFor,
} from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { AuthProvider } from "./context/AuthContext";
import App from "./App";
afterEach(() => {
  cleanup();
  localStorage.clear();
  vi.unstubAllGlobals();
});
function mount(role = "", status = 1) {
  vi.stubGlobal("scrollTo", () => {});
  if (role) localStorage.setItem("accessToken", "test");
  const request = vi.fn(async (path: string, options: RequestInit) => {
    if (options.method !== "GET") return Response.json({});
    if (path.endsWith("/me"))
      return Response.json({ roles: [role], fullName: "Test" });
    if (path.endsWith("/chefs"))
      return Response.json([
        { chefId: "cook", chefName: "Asha", email: "asha@example.test" },
      ]);
    if (path.endsWith("/restaurants") || path.endsWith("/my-restaurants"))
      return Response.json([
        { id: 1, name: "Garden", address: "City" },
        { id: 2, name: "Cafe", address: "Town" },
      ]);
    if (path.endsWith("/menu-items"))
      return Response.json(
        path.includes("/1/")
          ? [{ id: 4, name: "Biryani", price: 299, isAvailable: true }]
          : [],
      );
    return Response.json([
      { id: 11, status, restaurantId: 1, totalAmount: 299, items: [] },
    ]);
  });
  vi.stubGlobal("fetch", request);
  render(
    <MemoryRouter initialEntries={[role ? "/dashboard" : "/"]}>
      <AuthProvider>
        <App />
      </AuthProvider>
    </MemoryRouter>,
  );
  return request;
}
test("search by dish, adjust cart and require login", async () => {
  mount();
  await screen.findByText("Cafe");
  fireEvent.change(screen.getByRole("searchbox"), {
    target: { value: "biryani" },
  });
  fireEvent.click(await screen.findByText("Garden"));
  fireEvent.click(await screen.findByText("Add +"));
  fireEvent.click(screen.getByText("+"));
  fireEvent.click(screen.getByText("View cart"));
  expect(await screen.findByText(/Subtotal.*598/)).toBeTruthy();
  fireEvent.click(screen.getByText("Sign in to order"));
  expect(await screen.findByText("Welcome back")).toBeTruthy();
});
test.each([
  ["Manager", 1, "accept", "manager/orders/11/accept"],
  ["Chef", 2, "start preparing", "chef/orders/11/start-preparing"],
  ["Customer", 1, "cancel", "orders/11/cancel"],
] as const)("%s order action", async (role, status, label, path) => {
  vi.stubGlobal("confirm", () => true);
  const request = mount(role, status);
  fireEvent.click(await screen.findByText(label));
  await waitFor(() =>
    expect(request).toHaveBeenCalledWith(
      "/api/" + path,
      expect.objectContaining({ method: "PATCH" }),
    ),
  );
});

test("manager assigns an accepted order to a kitchen team member", async () => {
  const request = mount("Manager", 2);
  await screen.findByText(/Asha/);
  fireEvent.change(screen.getByLabelText(/Assigned chef/), {
    target: { value: "cook" },
  });
  await waitFor(() =>
    expect(request).toHaveBeenCalledWith(
      "/api/manager/orders/11/chef",
      expect.objectContaining({
        method: "PATCH",
        body: JSON.stringify({ chefId: "cook" }),
      }),
    ),
  );
});
test("manager has QR, team and upload tools without onboarding", async () => {
  mount("Manager");
  fireEvent.click(await screen.findByText("Manage restaurants"));
  expect(await screen.findByText("Menu QR code")).toBeTruthy();
  expect(screen.getByText("Create chef")).toBeTruthy();
  expect(screen.getByLabelText(/Dish photo/)).toBeTruthy();
  expect(screen.queryByText("Explore")).toBeNull();
  expect(screen.queryByText("Create restaurant and manager")).toBeNull();
});
test("platform admin can onboard restaurants", async () => {
  mount("PlatformAdmin");
  expect(await screen.findByText("Create restaurant and manager")).toBeTruthy();
});
