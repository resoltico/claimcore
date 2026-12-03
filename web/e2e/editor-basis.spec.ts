import { randomUUID } from "node:crypto";
import { openCase, startAct } from "./case-workflow";
import { expect, test } from "./fixtures";
import { currentCase } from "./localization-correction-workflow";
import { applyPeople } from "./people-setup";
import { login, openAuthenticated } from "./session-helpers";
import { operationId } from "../src/operation/operationId";

// The secondary principal's provider navigation carries credentials and identity tokens.
test.use({ trace: "off" });

test("keeps an open editor and its original values across a colleague's change and refreshes", async ({
  page,
  browser,
  baseURL,
}) => {
  test.setTimeout(110_000);
  if (baseURL === undefined) {
    throw new Error("Expected the published workspace origin.");
  }
  const colleague = await browser.newContext({ baseURL, ignoreHTTPSErrors: true });
  try {
    const other = await colleague.newPage();
    await other.goto("/", { waitUntil: "commit" });
    await login(other, "Cases", "Sign in", "synthetic-editor");
    await page.bringToFront();
    await openAuthenticated(page);
    const { caseReference } = await openCase(page, `EDITOR-${randomUUID().slice(0, 8)}`);
    const { caseId, revision } = await currentCase(page, caseReference);
    await startAct(page, "case.amendRegistration", "en");
    const dialog = page.getByRole("dialog");
    const policy = dialog.getByRole("textbox", { name: "Policy number", exact: true });
    await expect(policy).toHaveValue("Synthetic claimant");
    await policy.fill("My proposed policy number");

    await applyPeople(other, {
      operationId: operationId(),
      task: "case.amendRegistration",
      binding: { kind: "CASE", target: { kind: "ID", caseId }, expectedRevision: revision },
      inputs: { "field:policyNumber": "Colleague's policy number" },
    });
    for (let refresh = 0; refresh < 3; refresh += 1) {
      await page.waitForResponse((reply) => reply.ok() && reply.url().endsWith("/api/case.get"), {
        timeout: 22_000,
      });
      await expect(page.locator(".case-workspace")).toContainText("Colleague's policy number");
      await expect(policy).toHaveValue("My proposed policy number");
      await expect(dialog.getByText("This case changed after you opened the form.")).toBeVisible();
    }

    await dialog.getByRole("button", { name: "Review against latest", exact: true }).click();
    const row = dialog.getByRole("row").filter({ hasText: "Policy number" });
    await expect(row.getByRole("cell")).toHaveText([
      "Colleague's policy number",
      "Synthetic claimant",
      "My proposed policy number",
    ]);
  } finally {
    await colleague.close();
  }
});
