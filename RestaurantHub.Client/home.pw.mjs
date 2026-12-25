import { test, expect } from "@playwright/test";
test.use({ channel: "chrome" });
test("home renders after menu requests settle", async ({ page }) => {
  const errors = [];
  page.on("pageerror", (e) => {
    errors.push(e.message);
    console.log(e.stack);
  });
  page.on("requestfailed", (r) => console.log(r.url(), r.failure()));
  page.on("console", (m) => {
    if (m.type() === "error") console.log(m.text().slice(0, 300));
  });
  await page.goto("http://localhost:5173/");
  await page.waitForLoadState("networkidle");
  console.log(await page.locator("body").innerText());
  expect(errors).toEqual([]);
  await expect(page.locator("article").first()).toBeVisible();
});

test("offline view retries without showing a sample catalog", async ({
  page,
}) => {
  await page.route("**/api/restaurants", (route) =>
    route.fulfill({ status: 503, json: {} }),
  );
  await page.goto("http://localhost:5173/");
  await expect(
    page.getByText("Restaurants are temporarily unavailable"),
  ).toBeVisible();
  await expect(page.locator("article")).toHaveCount(0);
  await page.route("**/api/restaurants", (route) =>
    route.fulfill({ json: [] }),
  );
  await page.getByRole("button", { name: "Try again" }).click();
  await expect(page.getByText("No restaurants available yet")).toBeVisible();
});
test("mobile navigation and old cart entries", async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.addInitScript(() =>
    localStorage.setItem(
      "rh-cart",
      JSON.stringify({ restaurant: -1, items: { "-10": 1 } }),
    ),
  );
  await page.goto("http://localhost:5173/");
  await expect(
    page.getByRole("link", { name: "Cart", exact: true }),
  ).toBeVisible();
  expect(
    await page.evaluate(() => document.documentElement.scrollWidth),
  ).toBeLessThanOrEqual(375);
  await page.getByRole("link", { name: "Cart", exact: true }).click();
  await expect(page.getByText("Your cart is empty")).toBeVisible();
});
