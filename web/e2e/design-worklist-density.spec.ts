import { expect, test } from "./fixtures";
import { configureDimension } from "./design-matrix-checks";
import { geometryReport, isWideTable, tableLayoutState } from "./design-geometry";
import { prepareWorklistDensity } from "./design-matrix-fixtures";
import { noHorizontalOverflow } from "./layout-support";

test("case state stays compact at 1280 and exposes all attention at 375", async ({
  browser,
  page,
  baseURL,
}) => {
  test.setTimeout(120_000);
  const { marker, cookies } = await prepareWorklistDensity(browser, baseURL!);
  await page.context().addCookies(cookies);

  for (const width of [1280, 375]) {
    await configureDimension(page, { width, language: "en", mode: "light", accent: "blue" });
    await page.goto(`/cases?view=ALL&q=${encodeURIComponent(marker)}`);
    const groups = page.locator(".worklist .chip-list[data-condensed][aria-label]:visible");
    await expect(groups).toHaveCount(5);
    await expect(groups.first().getByText("+1", { exact: true })).toBeVisible();
    await expect(groups.first()).toHaveAccessibleName(/.+,.+and.+/u);
    await expect(
      page.getByText("Sample claimant", { exact: true }).filter({ visible: true }),
    ).toHaveCount(1);
    if (width === 1280) {
      await expect(
        page.locator('.worklist .data-table-stack [data-stacked-column="claimants"]:visible'),
      ).toContainText("Sample claimant");
      expect(
        await groups.evaluateAll((lists) =>
          lists.map((list) => {
            const tops = [...list.querySelectorAll(".chip")].map((chip) =>
              Math.round(chip.getBoundingClientRect().top),
            );
            return new Set(tops).size;
          }),
        ),
      ).toEqual([1, 1, 1, 1, 1]);

      const lines = await page.locator(".worklist tbody tr:not(.table-group)").evaluateAll((rows) =>
        rows.map((row) => {
          const text = document.createTreeWalker(row, NodeFilter.SHOW_TEXT);
          const range = document.createRange();
          const centres: number[] = [];
          let node = text.nextNode();
          while (node !== null) {
            const content = node.textContent;
            if (
              content !== null &&
              content.trim() !== "" &&
              node.parentElement?.closest(".sr-only") === null
            ) {
              range.selectNodeContents(node);
              for (const box of range.getClientRects()) {
                const centre = box.top + box.height / 2;
                if (box.width > 0 && !centres.some((line) => Math.abs(line - centre) < 5)) {
                  centres.push(centre);
                }
              }
            }
            node = text.nextNode();
          }
          return centres.length;
        }),
      );
      expect(Math.max(...lines), JSON.stringify(lines)).toBeLessThanOrEqual(2);
    }
    await noHorizontalOverflow(page, width === 375 ? "narrow" : "cases");
    if (width === 375) {
      expect(
        await page
          .locator(".worklist .data-table")
          .evaluate((table) => table.scrollWidth <= table.clientWidth + 1),
      ).toBe(true);
    }
  }
});

test("ordinary wide worklists meet row and chip density", async ({ browser, page, baseURL }) => {
  test.setTimeout(120_000);
  const { marker, references, cookies } = await prepareWorklistDensity(browser, baseURL!);
  await page.context().addCookies(cookies);
  const query = `q=${encodeURIComponent(marker)}`;
  for (const width of [1440, 1366]) {
    await configureDimension(page, { width, language: "en", mode: "light", accent: "blue" });
    for (const [path, count] of [
      [`/cases?${query}`, 6],
      [`/cases?view=ALL&${query}`, 6],
      [`/cases?view=MINE&${query}`, 1],
      [`/reminders?${query}`, 2],
      [`/reminders?view=MINE&${query}`, 1],
      [`/people?${query}`, 1],
    ] as const) {
      await page.goto(path);
      const list = page.locator("main .data-table");
      const rows = list.locator("tbody tr:not(.table-group)");
      const cases = path.startsWith("/cases");
      const seededRows = cases ? rows : rows.filter({ hasText: marker });
      await expect(seededRows, path).toHaveCount(count);
      if (cases) {
        const actual = await rows.locator("a .identifier-value").allTextContents();
        expect(actual).toHaveLength(count);
        for (const reference of actual) {
          expect(references).toContain(reference);
        }
      }
      expect(isWideTable(await tableLayoutState(page)), path).toBe(true);
      if (path === `/cases?view=ALL&${query}`) {
        await expect(
          seededRows.filter({
            has: page.locator(".chip-list:has(li:nth-child(3)):not(:has(li:nth-child(4)))"),
          }),
        ).toHaveCount(5);
      }
      const { violations } = await geometryReport(page, {
        densityMarker: marker,
        caseReferences: references,
      });
      const failures = violations.filter((id) => ["G4", "G5", "G5b", "G5c", "G18"].includes(id));
      const rowsWithChips = failures.includes("G5b")
        ? await seededRows.locator(".chip-list").evaluateAll((groups) =>
            groups.map((group) => ({
              width: group.getBoundingClientRect().width,
              chips: [...group.querySelectorAll(".chip")].map((chip) => {
                const bounds = chip.getBoundingClientRect();
                return { top: bounds.top, width: bounds.width };
              }),
            })),
          )
        : [];
      expect(failures, `${path} at ${width}px ${JSON.stringify(rowsWithChips)}`).toEqual([]);
    }
  }
});
