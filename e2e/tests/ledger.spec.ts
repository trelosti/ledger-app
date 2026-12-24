import { expect, test, type APIRequestContext, type Page } from "@playwright/test";
import { randomUUID } from "node:crypto";

const newReference = () => `E2E-${randomUUID()}`;

const euros = (cents: number) =>
  new Intl.NumberFormat("en-IE", { style: "currency", currency: "EUR" }).format(cents / 100);

const readLedger = async (request: APIRequestContext) => (await request.get("/api/ledger")).json();

const rowOf = (page: Page, reference: string) => page.getByRole("row").filter({ hasText: reference });

async function expectBalances(page: Page, booked: number, reserved: number, available: number) {
  await expect(page.getByLabel("Booked balance")).toHaveText(euros(booked));
  await expect(page.getByLabel("Reserved balance")).toHaveText(euros(reserved));
  await expect(page.getByLabel("Available balance")).toHaveText(euros(available));
}

async function createSuspense(page: Page, reference: string, amount: string) {
  await page.getByLabel("Reference").fill(reference);
  await page.getByLabel("Amount").fill(amount);
  await page.getByRole("button", { name: "Create suspense" }).click();
}

test("creates a suspense and keeps it after a refresh", async ({ page, request }) => {
  const before = await readLedger(request);
  const reference = newReference();
  await page.goto("/");

  await createSuspense(page, reference, "12.34");

  for (const refresh of [false, true]) {
    if (refresh) await page.reload();
    const row = rowOf(page, reference);
    await expect(row).toContainText("€12.34");
    await expect(row).toContainText("Suspense");
    await expect(row.getByRole("button", { name: "Commit" })).toBeEnabled();
    await expect(row.getByRole("button", { name: "Unwind" })).toBeEnabled();
    await expectBalances(page, before.bookedMinor, before.reservedMinor + 1234, before.availableMinor - 1234);
  }
});

for (const { action, status, spent } of [
  { action: "Commit", status: "Committed", spent: 500 },
  { action: "Unwind", status: "Unwound", spent: 0 },
]) {
  test(`${action} finalizes an active suspense`, async ({ page, request }) => {
    const before = await readLedger(request);
    const reference = newReference();
    await page.goto("/");
    await createSuspense(page, reference, "5");

    const row = rowOf(page, reference);
    await row.getByRole("button", { name: action }).click();

    await expect(row).toContainText(status);
    await expect(row.getByRole("button")).toHaveCount(0);
    await expectBalances(page, before.bookedMinor - spent, before.reservedMinor, before.availableMinor - spent);
  });
}

test("explains a rejected reservation and keeps the balances", async ({ page, request }) => {
  const before = await readLedger(request);
  const reference = newReference();
  await page.goto("/");

  await createSuspense(page, reference, "1000000");

  await expect(page.getByText("The amount exceeds the available balance.")).toBeVisible();
  await expect(rowOf(page, reference)).toHaveCount(0);
  await expectBalances(page, before.bookedMinor, before.reservedMinor, before.availableMinor);
});

test("rejects a malformed amount before sending it", async ({ page }) => {
  await page.goto("/");

  await createSuspense(page, newReference(), "1.234");

  await expect(page.getByText("Enter an amount in euros")).toBeVisible();
});

test("shows the real state when another client finalized the suspense first", async ({ page, request }) => {
  const reference = newReference();
  await page.goto("/");
  await createSuspense(page, reference, "1");
  const row = rowOf(page, reference);
  await expect(row).toBeVisible();
  await request.post(`/api/suspenses/${reference}/unwind`);

  await row.getByRole("button", { name: "Commit" }).click();

  await expect(page.getByText("The transaction has already been finalized differently.")).toBeVisible();
  await expect(row).toContainText("Unwound");
  await expect(row.getByRole("button")).toHaveCount(0);
});

test("never presents stale balances when the ledger is unreachable", async ({ page }) => {
  await page.goto("/");
  await expect(page.getByLabel("Booked balance")).toContainText("€");
  await page.route("**/api/**", (route) => route.abort());

  await createSuspense(page, newReference(), "1");

  await expect(page.getByText("The ledger could not be reached.").first()).toBeVisible();
  await expect(page.getByLabel("Booked balance")).not.toContainText("€");

  await page.unroute("**/api/**");
  await page.getByRole("button", { name: "Try again" }).click();
  await expect(page.getByLabel("Booked balance")).toContainText("€");
});

test("explains an invalid reference next to its field without sending it", async ({ page }) => {
  let sent = 0;
  page.on("request", (request) => {
    if (request.method() === "POST") sent++;
  });
  await page.goto("/");

  await createSuspense(page, "", "1");
  await expect(page.getByLabel("Reference")).toHaveAccessibleDescription("Enter a reference.");
  await expect(page.getByLabel("Reference")).toBeFocused();

  await createSuspense(page, "TX 1", "1.234");
  await expect(page.getByLabel("Reference")).toHaveAccessibleDescription(/^Use only/);
  await expect(page.getByLabel("Amount")).toHaveAccessibleDescription(/^Enter an amount in euros/);

  await page.getByLabel("Reference").fill(newReference());
  await expect(page.getByLabel("Reference")).toHaveAccessibleDescription("");
  expect(sent).toBe(0);
});

test("shows server rejections next to the field they concern", async ({ page }) => {
  const reference = newReference();
  await page.goto("/");
  await createSuspense(page, reference, "1");
  await expect(rowOf(page, reference)).toBeVisible();

  await createSuspense(page, reference, "2");
  await expect(page.getByLabel("Reference")).toHaveAccessibleDescription(
    "The reference is already used with a different amount.",
  );

  await createSuspense(page, newReference(), "1000000");
  await expect(page.getByLabel("Amount")).toHaveAccessibleDescription("The amount exceeds the available balance.");
  await expect(page.getByLabel("Reference")).toHaveAccessibleDescription("");
});

test("confirms each successful operation and recognises a repeated one", async ({ page }) => {
  const reference = newReference();
  const message = page.getByRole("status");
  await page.goto("/");

  await createSuspense(page, reference, "1");
  await expect(message).toHaveText("Funds reserved.");

  await createSuspense(page, reference, "1");
  await expect(message).toHaveText("This transaction already exists. Nothing was changed.");

  await rowOf(page, reference).getByRole("button", { name: "Unwind" }).click();
  await expect(message).toHaveText("Reserved funds were released.");

  const second = newReference();
  await createSuspense(page, second, "1");
  await rowOf(page, second).getByRole("button", { name: "Commit" }).click();
  await expect(message).toHaveText("Reserved funds were spent.");

  await createSuspense(page, "", "1");
  await expect(message).toHaveText("");
});
