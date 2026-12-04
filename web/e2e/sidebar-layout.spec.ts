import { actorRefInput } from "../tests/support/inputs";
import { activeRequester, requesterLinks } from "../tests/support/human-requester.fixtures";
import { humanReadReply } from "../tests/support/human-read-reply.fixtures";
import { geometryFailures } from "./design-geometry";
import { expect, test } from "./fixtures";
import { observe, seed } from "./presentation-probe";

test("short desktop keeps the full administration navigation and footer keyboard reachable @engine", async ({
  page,
  browserName,
}) => {
  const clean = await observe(page, true);
  await seed(page);
  await page.route("**/api/context", (route) =>
    route.fulfill({
      json: humanReadReply("context", {
        ...activeRequester,
        basis: {
          kind: "SNAPSHOT",
          observation: {
            observedAt: "2026-11-04T12:00:00.000000Z",
            businessDate: "2026-11-04",
            timeZone: "Etc/UTC",
          },
        },
        links: [
          ...requesterLinks(["CASES", "PEOPLE"], ["people.history"]),
          {
            rel: "VIEW",
            labelId: "endpoint.disclosure.trail.label",
            link: { endpoint: "disclosure.trail", input: { limit: 50 } },
          },
        ],
        screen: {
          regions: [
            {
              role: "FACTS",
              content: {
                kind: "ENTRIES",
                entries: [
                  {
                    key: "businessDate",
                    labelId: "label.businessDate",
                    prominence: "PRIMARY",
                    value: { kind: "DATE", value: "2026-11-04" },
                  },
                  {
                    key: "timeZone",
                    labelId: "label.timeZone",
                    prominence: "PRIMARY",
                    value: { kind: "TEXT", value: "Etc/UTC" },
                  },
                ],
              },
            },
          ],
        },
      }),
    }),
  );
  await page.setViewportSize({ width: 1440, height: 480 });
  await page.goto("/settings");
  const sidebar = page.locator(".workspace-sidebar");
  const navigation = sidebar.getByRole("navigation");
  const footer = sidebar.locator(".shell-footer");
  const paths = ["/cases", "/reminders", "/people", "/people-history", "/disclosure-trail"];
  await expect(navigation.getByRole("link")).toHaveCount(paths.length);
  await expect(footer.locator(".shell-business-date")).toBeVisible();
  await page.evaluate(async () => {
    await document.fonts.ready;
  });
  expect(await geometryFailures(page)).not.toContain("G2");
  await page.setViewportSize({ width: 1440, height: 400 });
  await expect
    .poll(() => navigation.evaluate((nav) => nav.scrollHeight > nav.clientHeight))
    .toBe(true);

  const tab = browserName === "webkit" && process.platform === "darwin" ? "Alt+Tab" : "Tab";
  const find = sidebar.locator("#workspace-find");
  await find.focus();
  await page.keyboard.press(tab);
  // Firefox includes the overflowing navigation itself in the tab sequence.
  if (await navigation.evaluate((nav) => nav === document.activeElement)) {
    await page.keyboard.press(tab);
  }
  for (const path of paths) {
    const link = navigation.locator(`a[href="${path}"]`);
    await expect(link).toBeFocused();
    await expect(link).toBeInViewport({ ratio: 1 });
    await page.keyboard.press(tab);
  }
  await expect(footer.getByRole("link", { name: "About ClaimCore" })).toBeFocused();
  await page.keyboard.press(tab);
  const account = footer.locator("#workspace-account");
  await expect(account).toBeFocused();
  await expect(footer).toBeInViewport({ ratio: 1 });
  await account.press("Enter");
  await expect(page.getByRole("menuitem", { name: "Sign out" })).toBeVisible();
  await page.keyboard.press("Escape");
  await expect(account).toBeFocused();
  await page.setViewportSize({ width: 1440, height: 600 });
  expect(await geometryFailures(page)).not.toContain("G2");
  await clean();
});

for (const [language, direction, name] of [
  ["en", "ltr", "Synthetic field retest owner"],
  ["ar", "rtl", "صاحب حساب الاختبار الميداني"],
] as const) {
  test(`account caption fits the sidebar and the menu stays keyboard accessible in ${direction} @engine`, async ({
    page,
  }) => {
    const clean = await observe(page, true);
    await seed(page, { language });
    await page.route("**/api/context", (route) =>
      route.fulfill({
        json: humanReadReply("context", {
          ...activeRequester,
          screen: {
            regions: [
              {
                role: "IDENTITY",
                content: {
                  kind: "ENTRIES",
                  entries: [
                    {
                      key: "self",
                      labelId: "label.account",
                      prominence: "PRIMARY",
                      value: {
                        kind: "ACTOR",
                        value: actorRefInput({ displayName: { kind: "NAMED", value: name } }),
                      },
                    },
                  ],
                },
              },
            ],
          },
        }),
      }),
    );
    await page.setViewportSize({ width: 640, height: 900 });
    await page.goto("/settings");
    await expect(page.locator("html")).toHaveAttribute("dir", direction);
    const sidebar = page.locator(".workspace-sidebar");
    const account = sidebar.locator("#workspace-account");
    const caption = account.locator(".shell-account-identity > bdi");
    await expect(caption).toHaveText(name);
    await page.evaluate(() => document.fonts.ready.then(() => undefined));

    for (const width of [640, 768, 1023, 1024]) {
      await page.setViewportSize({ width, height: 900 });
      await expect(account).toHaveAccessibleName(new RegExp(name, "u"));
      await expect
        .poll(() =>
          sidebar.evaluate((rail, compact) => {
            const captionElement = rail.querySelector(".shell-account-identity > bdi");
            if (captionElement === null) {
              return false;
            }
            const rect = captionElement.getBoundingClientRect();
            const bounds = rail.getBoundingClientRect();
            const clipped = getComputedStyle(captionElement).clipPath !== "none";
            const fits = rail.scrollWidth <= rail.clientWidth + 1;
            return compact
              ? fits && clipped && rect.width <= 1
              : fits &&
                  !clipped &&
                  rect.width > 1 &&
                  rect.left >= bounds.left &&
                  rect.right <= bounds.right;
          }, width < 1024),
        )
        .toBe(true);
      await account.focus();
      await page.keyboard.press("Enter");
      await expect(page.getByRole("menu")).toBeVisible();
      await page.keyboard.press("Escape");
      await expect(account).toBeFocused();
    }
    await clean();
  });
}
