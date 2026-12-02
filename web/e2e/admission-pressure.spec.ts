import { randomUUID } from "node:crypto";
import { openCase } from "./case-workflow";
import { expect, test } from "./fixtures";
import { login, openAuthenticated } from "./session-helpers";

// Exercise published authentication and page reads with three independent principals.
test("three signed-in browsers can open the same case together", async ({
  browser,
  page,
  baseURL,
}) => {
  test.setTimeout(180_000);
  if (baseURL === undefined) {
    throw new Error("Expected the published workspace URL.");
  }
  await openAuthenticated(page);
  const marker = `Admission ${randomUUID()}`;
  const { caseReference } = await openCase(page, marker);
  const caseURL = page.url();
  const sessions = [];
  try {
    for (const username of ["synthetic-steward", "synthetic-reader"]) {
      const session = await browser.newContext({ baseURL, ignoreHTTPSErrors: true });
      sessions.push(session);
      const visitor = await session.newPage();
      await visitor.goto("/", { waitUntil: "commit" });
      await login(visitor, "Cases", "Sign in", username);
    }
    const tabs = [page, ...sessions.flatMap((session) => session.pages())];
    const refused: string[] = [];
    for (const tab of tabs) {
      await tab.goto("/");
      await expect(
        tab.getByRole("heading", { name: "Cases", exact: true, level: 1 }),
      ).toBeVisible();
      tab.on("response", (response) => {
        const path = new URL(response.url()).pathname;
        if (path.startsWith("/api/") && response.status() === 429) {
          refused.push(path);
        }
      });
    }
    await Promise.all(tabs.map((tab) => tab.goto(caseURL, { waitUntil: "commit" })));
    await Promise.all(
      tabs.map(async (tab) => {
        await expect(tab.locator("#case-detail-title")).toHaveText(caseReference);
        await expect(tab.locator(".case-workspace")).toContainText(marker);
      }),
    );
    expect(refused).toEqual([]);
  } finally {
    await Promise.all(sessions.map((session) => session.close()));
  }
});
