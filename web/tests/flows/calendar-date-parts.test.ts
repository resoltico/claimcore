import { expect, it } from "vitest";
import { calendarDate, calendarDateParts } from "../../src/presentation/format";
import { createPresenter } from "../../src/presentation/presenter";
import { defaults } from "../../src/presentation/preferences";

it.each([
  ["en-GB", "5 Nov 2026"],
  ["en-US", "Nov 5, 2026"],
  ["lv-LV", "2026. gada 5. nov."],
  ["ar-EG", "٠٥\u200f/١١\u200f/٢٠٢٦"],
  ["ar-AE", "05\u200f/11\u200f/2026"],
  ["de-DE", "05.11.2026"],
  ["fr-FR", "5 nov. 2026"],
  ["ko-KR", "2026. 11. 5."],
  ["zh-CN", "2026年11月5日"],
  ["zh-TW", "2026年11月5日"],
  ["zh-HK", "2026年11月5日"],
  ["ja-JP", "2026/11/05"],
  ["es-ES", "5 nov 2026"],
  ["es-MX", "5 nov 2026"],
  ["es-AR", "5 nov 2026"],
  ["de-AT", "05.11.2026"],
  ["de-CH", "05.11.2026"],
] as const)("renders the same medium date and parts in %s", (locale, expected) => {
  const presenter = createPresenter({ ...defaults, displayLocale: locale });
  expect(presenter.date("2026-11-05")).toBe(expected);
  expect(
    presenter
      .dateParts("2026-11-05")
      .map(({ value }) => value)
      .join(""),
  ).toBe(expected);
});

it("retains years without wrapping and leaves invalid values untouched", () => {
  expect(calendarDateParts("0001-01-01", "ar-EG")).toEqual([
    { type: "day", value: "٠١" },
    { type: "literal", value: "\u200f/" },
    { type: "month", value: "٠١" },
    { type: "literal", value: "\u200f/" },
    { type: "year", value: "٠٠٠١" },
  ]);
  expect(calendarDate("0099-12-31", "lv-LV")).toBe("0099. gada 31. dec.");
  expect(calendarDate("9999-12-31", "en-GB")).toBe("31 Dec 9999");
  for (const value of ["", "0000-01-01", "2025-02-29", "2026-02-30", "1-01-01"]) {
    expect(calendarDateParts(value, "ar-EG")).toEqual([{ type: "literal", value }]);
    expect(calendarDate(value, "ar-EG")).toBe(value);
  }
});
