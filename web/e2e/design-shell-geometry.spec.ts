import { expect, test } from "./fixtures";
import { configureDimension, headingOffsetFailures, visitRoute } from "./design-matrix-checks";
import { prepareDesignDataset, type DesignDataset } from "./design-matrix-fixtures";
import type { Dimension } from "./design-matrix-plan";

let dataset: DesignDataset;
test.beforeAll(async ({ browser, baseURL }) => {
  test.setTimeout(120_000);
  dataset = await prepareDesignDataset(browser, baseURL!);
});
test.afterAll(async () => {
  await dataset?.close();
});

const registerShellGeometry = (language: "en" | "ar") => {
  test(`desktop shell and title share their inline geometry in ${language}`, async ({ page }) => {
    test.setTimeout(60_000);
    const dimension: Dimension = { language, width: 1024, mode: "light", accent: "green" };
    await page.context().addCookies(dataset.cookies);
    await configureDimension(page, dimension);
    const widths = [1024, 1280, 1440, 1920];
    const starts = widths.map((): number[] => []);
    for (const id of ["cases-all", "case-undecided", "people-list", "cases-summary"]) {
      const route = dataset.routes.find((candidate) => candidate.id === id)!;
      await page.setViewportSize({ width: dimension.width, height: 900 });
      await visitRoute(page, route, dimension);
      for (const [index, width] of widths.entries()) {
        await page.setViewportSize({ width, height: 900 });
        const geometry = await page.locator(".workspace-main h1").evaluate((heading) => {
          const sidebar = document.querySelector(".workspace-sidebar")!.getBoundingClientRect();
          const title = heading.getBoundingClientRect();
          const rootSize = parseFloat(getComputedStyle(document.documentElement).fontSize);
          return {
            sidebarRem: sidebar.width / rootSize,
            titleStart: getComputedStyle(heading).direction === "rtl" ? title.right : title.left,
          };
        });
        expect.soft(geometry.sidebarRem, `${id} sidebar at ${width}px`).toBeCloseTo(15, 2);
        starts[index]!.push(geometry.titleStart);
        if (id === "cases-all") {
          const secondary = page.locator('.worklist th[data-prominence="SECONDARY"]').first();
          if (width === 1920) {
            await expect(secondary).toBeVisible();
          } else {
            await expect(secondary).toBeHidden();
          }
        }
      }
    }
    for (const [index, offsets] of starts.entries()) {
      expect
        .soft(headingOffsetFailures(offsets), `${widths[index]}px ${JSON.stringify(offsets)}`)
        .toEqual([]);
    }
  });
};

(["en", "ar"] as const).forEach(registerShellGeometry);
