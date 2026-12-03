import { expect, test } from "./fixtures";
import { openAuthenticated } from "./session-helpers";

test("an Owner without Auditor sees the required role on the published audit route", async ({
  page,
}) => {
  await openAuthenticated(page);
  const reads: string[] = [];
  page.on("request", (request) => {
    if (new URL(request.url()).pathname === "/api/disclosure.trail") {
      reads.push(request.url());
    }
  });
  await page.goto("/disclosure-trail");
  await expect(page.getByRole("alert")).toHaveText(
    "You need the Auditor role to use this feature. Ask an owner for access.",
  );
  await expect(page.locator("main table")).toHaveCount(0);
  expect(reads).toEqual([]);
});
